using System;
using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Collections;using Unity.Netcode;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2TurnChecks {
  static void Check(bool ok,string why){if(!ok)throw new Exception("[M2 turn] "+why);}
  static M0bMatchSnapshot Fresh(M2BallSettings c,M0dBallSettings p,int side) {
   var m=M0bMatchRules.Create("turn-test","A",0);m.Right.AuthenticationId=new FixedString64Bytes("B");
   m.Right.Present=true;m.Phase=M0bPhase.Playing;m.Round=1;M2BallRules.Initialize(ref m,c,p,side,0);return m;
  }
  static M1MovementSnapshot Motion(int slot)=>new M1MovementSnapshot{Enabled=true,Grounded=true,RoomId=new FixedString64Bytes("turn-test"),
   AuthenticationId=new FixedString64Bytes(slot==0?"A":"B"),Epoch=1,Revision=1,Feet=new Vector3(slot==0?-4:4,0,0),
   Aim=slot==0?Vector3.right:Vector3.left,Height=1.8f,Radius=.35f,Stamina=2,DashCooldown=1};
  static bool Pick(ref M0bMatchSnapshot m,int slot,ulong seq,double now)
   =>M2BallRules.Pickup(ref m,slot,Motion(slot).Feet,(ulong)slot+1,seq,m.Ball.ShotId,m.Ball.ResetGeneration,now);
  static void WireAndTakeover(M0bMatchSnapshot m,string label) {
   var frozen=m.Ball;m.GameplayPaused=true;
   M0bMatchRules.TakeOver(ref m,m.Right.AuthenticationId.ToString(),true);
   Check(m.Ball.Equals(frozen),"takeover exact "+label);
   using(var w=new FastBufferWriter(65536,Allocator.Temp)) {
    w.WriteNetworkSerializable(m);using(var r=new FastBufferReader(w,Allocator.Temp)){
     r.ReadNetworkSerializable(out M0bMatchSnapshot copy);
     Check(copy.Equals(m)&&copy.Ball.Loop.ReceiverSlot==frozen.Loop.ReceiverSlot
      &&copy.Ball.Loop.PreparationRemaining(10)==frozen.Loop.PreparationRemaining(10),"wire receiver/deadline/shot "+label);
    }
   }
  }
  public static void Run() {
   var c=ScriptableObject.CreateInstance<M2BallSettings>();var p=ScriptableObject.CreateInstance<M0dBallSettings>();
   try {for(int side=0;side<2;side++) {
    int other=1-side;float sign=side==0?-1:1;Vector3 toOther=Vector3.right*-sign;
    var m=Fresh(c,p,side);var original=m.Ball;
    Check(!M2BallRules.Tick(ref m,p,8)&&m.Ball.Equals(original),"initial Free no old Free8 timer before pickup deadline");
    m.Ball.Position=Vector3.up*p.Radius;
    Check(!M2BallRules.CanPickup(m,other,new Vector3(-sign*.35f,0,0))
      &&M2BallRules.CanPickup(m,side,new Vector3(sign*.35f,0,0)),"center only assigned receiver");
    m=Fresh(c,p,side);Check(Pick(ref m,side,1,3),"receiver pickup");
    Check(m.Ball.Loop.Turn==1&&m.Ball.Loop.PreparationRemaining(3)==30,"pickup begins preparation, same turn");
    double deadline=m.Ball.Loop.ControlDeadline;ulong gen=m.Ball.ResetGeneration;
    var bad=Motion(side);bad.Sprinting=true;
    Check(!M2BallRules.Throw(ref m,p,side,bad,toOther,M0dShotKind.Low,1,(ulong)side+1,2,0,gen,4)
      &&m.Ball.Loop.ControlDeadline==deadline&&m.Ball.Loop.Turn==1&&m.Ball.Loop.ReceiverSlot==side,"invalid stance does not spend turn");
    Check(!M2BallRules.Throw(ref m,p,side,Motion(side),toOther,M0dShotKind.Low,1,(ulong)side+1,2,0,gen,4),"rejected token cannot replay after stance ends");
    Check(!M2BallRules.Throw(ref m,p,side,Motion(side),Vector3.zero,M0dShotKind.High,1,(ulong)side+1,3,0,gen,4)
      &&m.Ball.Loop.ControlDeadline==deadline&&m.Ball.Loop.Transfers==0,"invalid direction keeps deadline and right");
    WireAndTakeover(m,"preparing");
    Check(M2BallRules.Throw(ref m,p,side,Motion(side),-toOther,M0dShotKind.High,1,(ulong)side+1,4,0,gen,5),"valid throw into own court");
    Check(m.Ball.Mode==M0dBallMode.Attack&&m.Ball.CanDamage&&m.Ball.Loop.ReceiverSlot==other
      &&m.Ball.Loop.Turn==2&&m.Ball.Loop.Transfers==1&&!m.Ball.Loop.ControlActive,"accepted throw transfers before crossing or hit");
    var shot=m.Ball;
    Check(!M2BallRules.Throw(ref m,p,side,Motion(side),toOther,M0dShotKind.Low,0,(ulong)side+1,4,0,gen,5)&&m.Ball.Equals(shot),"duplicate old throw no extra shot/transfer");
    Check(!M2BallRules.CanPickup(m,side,Motion(side).Feet)&&!M2BallRules.CanPickup(m,other,Motion(other).Feet),"Attack never pickup");
    m.Ball.Position=new Vector3(sign*3,1.6f,0);var attackPosition=m.Ball.Position;
    Check(!M2BallRules.Tick(ref m,p,5.1)&&m.Ball.Position==attackPosition&&m.Ball.CanDamage,"Attack own court not relocated");
    for(int i=0;i<8;i++)M2BallRules.TrackPath(ref m.Ball,new Vector3(-sign*2,1,0),new Vector3(sign*2,1,0),5+i*.01,5+(i+1)*.01);
    Check(m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Turn==2&&m.Ball.Loop.Transfers==1,"crossing never changes right");
    WireAndTakeover(m,"flying after transfer");
    m.Ball.Mode=M0dBallMode.Free;m.Ball.CanDamage=false;m.Ball.Position=new Vector3(-sign*2,p.Radius,1);
    m.Ball.Grounded=m.Ball.HasTouchedFloor=true;m.Ball.Velocity=toOther*2;
    var free=m.Ball;
    M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    M0dBallRules.Step(ref m,p,9,default,default);
    Check(m.Ball.Loop.Recalls==0&&m.Ball.Loop.ReceiverSlot==other,"valid Free no old Free8 timer before pickup deadline");
    M0dBallRules.Step(ref m,p,.1f,default,default);
    Check(m.Ball.Position!=free.Position&&m.Ball.Velocity.magnitude>0&&m.Ball.Loop.Recalls==0,"valid Free continues rolling");
    M2BallRules.TrackPath(ref m.Ball,m.Ball.Position,new Vector3(sign*2,p.Radius,0),m.Ball.SimulatedSeconds,m.Ball.SimulatedSeconds);
    m.Ball.Position=new Vector3(sign*2,p.Radius,0);m.Ball.Velocity=toOther*2;
    Check(!M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds)&&m.Ball.Position.x==sign*2&&!m.Ball.Loop.RetrievalWaiting,"wrong-side rolling Free not retrieved");
    m.Ball.Velocity=default;M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    M0dBallRules.Step(ref m,p,2.01f,default,default);
    Check(m.Ball.Position.x==-sign*4&&m.Ball.Loop.ReceiverSlot==other
      &&m.Ball.Loop.Transfers==1&&m.Ball.Loop.Turn==2&&!m.Ball.CanDamage,"wrong-side stopped Free waits then retrieves to same receiving turn");
    ulong recalls=m.Ball.Loop.Recalls;
    Check(!M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds)&&!M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds+.2)&&m.Ball.Loop.Recalls==recalls,"retrieval idempotent, no idle timer afterwards");
    // Free rolls across the line later; same turn is retained.
    m.Ball.Position=new Vector3(-sign*.01f,p.Radius,0);m.Ball.Velocity=Vector3.right*sign*2;
    m.Ball.Grounded=m.Ball.HasTouchedFloor=true;
    M0dBallRules.Step(ref m,p,.03f,default,default);
    Check(m.Ball.Position.x*sign>0&&Mathf.Abs(m.Ball.Position.x)<.1f
      &&!m.Ball.Loop.RetrievalWaiting&&m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Transfers==1,"later Free crossing keeps rolling, never another transfer");
    // Below-cutoff speed spends the attack, but does not teleport a still-rolling ball.
    m.Ball.Mode=M0dBallMode.Attack;m.Ball.CanDamage=true;m.Ball.Position=new Vector3(sign*3,p.Radius,0);
    m.Ball.Velocity=Vector3.right*sign*7.9f;m.Ball.Grounded=m.Ball.HasTouchedFloor=true;
    M0dBallRules.Step(ref m,p,.01f,default,default);
    Check(!m.Ball.CanDamage&&m.Ball.Mode==M0dBallMode.Free&&m.Ball.Position.x*sign>3&&!m.Ball.Loop.RetrievalWaiting
      &&m.Left.Hp==3&&m.Right.Hp==3,"spent on thrower side continues rolling without hit");
    WireAndTakeover(m,"Free after retrieval");
    m.Ball.Position.y=11;M2BallRules.Tick(ref m,p,30);
    Check(!M2BallRules.Tick(ref m,p,30.99)&&M2BallRules.Tick(ref m,p,31)
      &&m.Ball.Position.x==-sign*4&&m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Transfers==1,"outside one second returns same receiver");
    Check(!M2BallRules.Tick(ref m,p,31),"outside repeated callback no extra retrieval");
    // A real hit consumes 1HP, never another turn or another HP.
    m=Fresh(c,p,side);Pick(ref m,side,1,0);gen=m.Ball.ResetGeneration;
    M2BallRules.Throw(ref m,p,side,Motion(side),toOther,M0dShotKind.Low,0,(ulong)side+1,2,0,gen,1);
    m.Ball.Position=new Vector3(-sign*3,.45f,0);
    Check(M0dBallRules.Hit(ref m,other)&&m.Slot(other).Hp==2&&!M0dBallRules.Hit(ref m,other),"one hit and spent");
    M0dBallRules.Step(ref m,p,.01f,default,default);
    Check(m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Transfers==1&&m.Slot(other).Hp==2
      &&Mathf.Abs(m.Ball.Position.x+sign*4)>.1f,"hit on receiving court stays physical");
    // Charge cancellation/retry consumes neither time window nor preparation turn.
    m=Fresh(c,p,side);Pick(ref m,side,1,5);gen=m.Ball.ResetGeneration;deadline=m.Ball.Loop.ControlDeadline;
    var charge=new M2ChargeState();M0dShotKind kind;float power;
    charge.Update(true,false,true,false,false,true,true,false,true,gen,0,1,out kind,out power);
    charge.Update(true,false,false,false,true,true,true,false,true,gen,1,1,out kind,out power);
    charge.Update(false,false,false,false,false,true,true,false,true,gen,1,1,out kind,out power);
    charge.Update(true,false,true,false,false,true,true,false,true,gen,0,1,out kind,out power);
    Check(m.Ball.Loop.ControlDeadline==deadline&&m.Ball.Loop.Turn==1,"cancel/recharge never resets timer");
    var frozen=m.Ball;m.GameplayPaused=true;
    Check(!M2BallRules.Tick(ref m,p,100),"pause timeout stopped");
    M0dBallRules.Step(ref m,p,5,default,default);Check(m.Ball.Equals(frozen),"pause physical state exact");
    m.GameplayPaused=false;gen=m.Ball.ResetGeneration;
    Check(!M2BallRules.Throw(ref m,p,side,Motion(side),toOther,M0dShotKind.Low,1,(ulong)side+1,2,0,gen,35)
      &&m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Turn==2&&m.Ball.Loop.Transfers==1
      &&m.Ball.Loop.ControlDeadline==0&&m.Ball.Mode==M0dBallMode.Free,"release/timeout race: expiry first, one transfer");
    Check(!charge.Update(true,false,false,false,false,true,true,false,false,m.Ball.ResetGeneration,.1f,1,out kind,out power)
      &&!charge.Update(false,false,false,false,false,true,true,false,false,m.Ball.ResetGeneration,.1f,1,out kind,out power),"timeout cancels held input, no late release");
    recalls=m.Ball.Loop.Recalls;
    Check(!M2BallRules.Recall(ref m,p,36,M2RecallReason.ControlExpired)&&m.Ball.Loop.Recalls==recalls,"late timeout callback cannot flip recipient");
    Check(Pick(ref m,other,1,40)&&m.Ball.Loop.ControlDeadline==70&&m.Ball.Loop.Turn==2,"new recipient must pickup to start next 30");
    m.Phase=M0bPhase.MatchEnd;frozen=m.Ball;
    Check(!M2BallRules.Tick(ref m,p,100)&&!M2BallRules.Recall(ref m,p,100,M2RecallReason.TestReset)
      &&!M2BallRules.Throw(ref m,p,other,Motion(other),-toOther,M0dShotKind.High,1,(ulong)other+1,10,m.Ball.ShotId,m.Ball.ResetGeneration,100)
      &&m.Ball.Equals(frozen),"MatchEnd requests/callbacks cannot start next turn");
   }
   Debug.Log("[M2 turn] Pure PASS both directions: explicit receiver, one accepted throw/transfer, reject/replay, center-only right, no Free8 timer, wrong-side stop/wait placement and spent rolling, outside1, timeout/release race, pause and full wire/takeover snapshots.");
   }finally{UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(p);}
  }
 }
}
