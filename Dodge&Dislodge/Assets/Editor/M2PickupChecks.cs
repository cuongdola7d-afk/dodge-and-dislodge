using System;
using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Collections;using Unity.Netcode;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2PickupChecks {
  static void Check(bool ok,string why){if(!ok)throw new Exception("[M2 pickup] "+why);}
  static bool Near(double a,double b,double eps=.0001)=>Math.Abs(a-b)<eps;
  static M0bMatchSnapshot Fresh(M2BallSettings c,M0dBallSettings p,int side) {
   var m=M0bMatchRules.Create("pickup-test","A",0);m.Right.AuthenticationId=new FixedString64Bytes("B");
   m.Right.Present=true;m.Phase=M0bPhase.Playing;m.Round=1;M2BallRules.Initialize(ref m,c,p,side,0);return m;
  }
  static bool Pick(ref M0bMatchSnapshot m,int side,ulong seq,double now)
   =>M2BallRules.Pickup(ref m,side,new Vector3(side==0?-4:4,0,0),(ulong)side+1,seq,m.Ball.ShotId,m.Ball.ResetGeneration,now);
  static M0bMatchSnapshot Wire(M0bMatchSnapshot m) {
   using(var w=new FastBufferWriter(65536,Allocator.Temp)){w.WriteNetworkSerializable(m);
    using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadNetworkSerializable(out M0bMatchSnapshot copy);Check(copy.Equals(m),"full pickup clock snapshot wire");return copy;}}
  }
  static void Move(ref M0bMatchSnapshot m,Vector3 to,double start,double end) {
   M2BallRules.TrackPath(ref m.Ball,m.Ball.Position,to,start,end);m.Ball.Position=to;m.Ball.SimulatedSeconds=end;
  }
  static void Step(ref M0bMatchSnapshot m,M0dBallSettings p,float dt)=>M0dBallRules.Step(ref m,p,dt,default,default);
  public static void Run() {
   var c=ScriptableObject.CreateInstance<M2BallSettings>();var p=ScriptableObject.CreateInstance<M0dBallSettings>();
   var movement=ScriptableObject.CreateInstance<M1MovementSettings>();
   try {for(int side=0;side<2;side++) {
    int other=1-side;float sign=side==0?-1:1;var m=Fresh(c,p,side);
    Check(c.PickupSeconds==15&&m.Ball.Loop.PickupTimerRunning&&m.Ball.Loop.PickupDeadline==15,"initial Playing Free starts default 15");
    var gen=m.Ball.ResetGeneration;var before=m;
    Check(!M2BallRules.Tick(ref m,p,14.999)&&m.Ball.Loop.ReceiverSlot==side,"no early pickup expiry");
    Check(M2BallRules.Tick(ref m,p,15)&&m.Ball.Loop.RecallReason==M2RecallReason.PickupExpired
      &&m.Ball.Loop.ReceiverSlot==other&&m.Ball.Position.x==-sign*4&&m.Ball.Loop.Transfers==1&&m.Ball.Loop.Turn==2
      &&m.Ball.ResetGeneration==gen+1&&Near(m.Ball.Loop.PickupRemaining(15),15)
      &&m.Left.Hp==3&&m.Right.Hp==3&&m.MatchSeconds==before.MatchSeconds,"15 expires once, transfer with fresh pickup window only");
    var after=m.Ball;
    Check(!M2BallRules.Recall(ref m,p,15,M2RecallReason.PickupExpired)&&m.Ball.Equals(after),"duplicate old timeout cannot transfer again");
    Check(!M2BallRules.Pickup(ref m,side,new Vector3(sign*4,0,0),(ulong)side+1,1,0,gen,15.1)
      &&m.Ball.Loop.ReceiverSlot==other&&m.Ball.Loop.Transfers==1,"old pickup token after losing right rejected");
    Check(Pick(ref m,other,1,15.1)&&!m.Ball.Loop.PickupWindowStarted&&!m.Ball.Loop.PickupTimerRunning
      &&m.Ball.Loop.PickupRemaining(15.1)==0&&Near(m.Ball.Loop.ControlDeadline,45.1),"pickup ends15 and starts30 at accepted F");
    M2BallRules.Tick(ref m,p,45.1);
    Check(m.Ball.Loop.RecallReason==M2RecallReason.ControlExpired&&m.Ball.Loop.ReceiverSlot==side
      &&Near(m.Ball.Loop.PickupRemaining(45.1),15)&&m.Ball.Loop.Transfers==2,"30 timeout opens15 after immediate placement");
    m=Fresh(c,p,side);gen=m.Ball.ResetGeneration;
    Check(Pick(ref m,side,1,14.9)&&Near(m.Ball.Loop.ControlDeadline,44.9),"pickup just before expiry");
    m=Fresh(c,p,side);gen=m.Ball.ResetGeneration;
    Check(!M2BallRules.Pickup(ref m,side,new Vector3(sign*4,0,0),(ulong)side+1,1,0,gen,15)
      &&m.Ball.Loop.ReceiverSlot==other&&!m.Ball.Loop.ControlActive,"expiry wins against F at deadline");
    // Menu/focus/player distance never enter the authoritative availability calculation.
    m=Fresh(c,p,side);double deadline=m.Ball.Loop.PickupDeadline;
    Check(!M2BallRules.Pickup(ref m,side,new Vector3(sign*9,0,0),(ulong)side+1,1,0,m.Ball.ResetGeneration,3)
      &&!M2BallRules.Pickup(ref m,side,new Vector3(sign*4,0,0),(ulong)side+1,1,0,m.Ball.ResetGeneration,4)
      &&m.Ball.Loop.PickupDeadline==deadline,"invalid F and replay never reset deadline");
    m.Ball.HasTouchedFloor=m.Ball.Grounded=true;m.Ball.Velocity=Vector3.forward*3;Step(ref m,p,4);
    Check(m.Ball.Loop.PickupDeadline==deadline&&Near(m.Ball.Loop.PickupRemaining(4),11)
      &&m.Ball.Velocity.magnitude>0,"rolling consumes existing budget without position reset");
    // Continuous wrong-side crossing suspends exactly at the geometry boundary.
    m=Fresh(c,p,side);m.Ball.Position=new Vector3(sign,p.Radius,0);m.Ball.SimulatedSeconds=4;
    Move(ref m,new Vector3(-sign,p.Radius,0),4,5);
    double crossing=4+.5005,remaining=15-crossing;
    Check(m.Ball.Loop.PickupWindowStarted&&!m.Ball.Loop.PickupTimerRunning
      &&Near(m.Ball.Loop.PickupRemaining(5),remaining),"valid path prefix only, wrong side suspends budget");
    m.Ball.Velocity=Vector3.forward*2;M2BallRules.Tick(ref m,p,5);
    Check(!m.Ball.Loop.RetrievalWaiting&&Near(m.Ball.Loop.PickupRemaining(50),remaining),"wrong-side rolling suspends, no new window");
    m.Ball.Velocity=default;m.Ball.Grounded=m.Ball.HasTouchedFloor=true;
    M2BallRules.Tick(ref m,p,5);Step(ref m,p,1);
    var frozen=m.Ball;m.GameplayPaused=true;m=Wire(m);M0bMatchRules.TakeOver(ref m,m.Slot(other).AuthenticationId.ToString(),true);
    Step(ref m,p,20);M2BallRules.Tick(ref m,p,100);
    Check(m.Ball.Equals(frozen)&&Near(m.Ball.Loop.PickupRemaining(100),remaining),"suspended budget and partial2 survive pause/wire/takeover");
    m.GameplayPaused=false;Step(ref m,p,1.001f);
    Check(m.Ball.Loop.Recalls==1&&m.Ball.Loop.ReceiverSlot==side
      &&m.Ball.Loop.PickupTimerRunning&&Near(m.Ball.Loop.PickupRemaining(m.Ball.SimulatedSeconds),remaining-.001,.0002)
      &&m.Ball.Loop.Transfers==0,"same receiver after2 resumes old remaining, never full15");
    // Outside1 is also a suspension, not another receiver transfer or full-window reset.
    m=Fresh(c,p,side);m.Ball.SimulatedSeconds=14;
    Move(ref m,new Vector3(sign*4,11,0),14,14.01);
    remaining=m.Ball.Loop.PickupRemaining(14.01);
    Check(remaining>0&&remaining<1&&!m.Ball.Loop.PickupTimerRunning,"outside suspends near expiry");
    double outsideAt=m.Ball.Loop.OutsideSince;
    Check(M2BallRules.Tick(ref m,p,outsideAt+1)&&m.Ball.Loop.RecallReason==M2RecallReason.OutsideExpired
      &&m.Ball.Loop.ReceiverSlot==side&&m.Ball.Loop.Transfers==0
      &&Near(m.Ball.Loop.PickupRemaining(outsideAt+1),remaining),"outside1 restores remaining, same receiver");
    // Running deadline near expiry survives snapshot/owner handoff and countdown.
    m=Fresh(c,p,side);Step(ref m,p,14.75f);remaining=m.Ball.Loop.PickupRemaining(m.Ball.SimulatedSeconds);
    Check(Near(remaining,.25),"near-expiry fixture");
    m.GameplayPaused=true;frozen=m.Ball;m=Wire(m);M0bMatchRules.TakeOver(ref m,m.Slot(other).AuthenticationId.ToString(),true);
    Step(ref m,p,30);Check(m.Ball.Equals(frozen),"running pickup deadline held through recovery/countdown");
    m.GameplayPaused=false;Step(ref m,p,.2f);
    Check(m.Ball.Loop.Transfers==0&&m.Ball.Loop.PickupRemaining(m.Ball.SimulatedSeconds)<.051,"resume remaining, not full15");
    Step(ref m,p,.051f);Check(m.Ball.Loop.Transfers==1&&m.Ball.Loop.ReceiverSlot==other,"resume expiry one transfer");
    M2BallRules.Stop(ref m.Ball);m.Phase=M0bPhase.MatchEnd;frozen=m.Ball;
    Check(!frozen.Loop.PickupWindowStarted&&frozen.Loop.PickupDeadline==0&&!M2BallRules.Tick(ref m,p,200)
      &&!M2BallRules.Recall(ref m,p,200,M2RecallReason.PickupExpired)&&m.Ball.Equals(frozen),"terminal invalidation");
    var fresh=Fresh(c,p,side);Check(fresh.Ball.Loop.Transfers==0&&fresh.Ball.Loop.PickupDeadline==15,"fresh match has no retired deadline");
    // All M1 action poses/direct capsule movement are transparent to Free, stationary AND rolling.
    foreach(int action in new[]{0,1,2,3,4})foreach(bool rolling in new[]{false,true}) {
     m=Fresh(c,p,side);m.Ball.HasTouchedFloor=m.Ball.Grounded=true;m.Ball.Velocity=rolling?Vector3.forward*3:Vector3.zero;
     var motion=M1MovementRules.Create(movement,"pickup-test",side==0?"A":"B",side,1);
     motion.Feet=new Vector3(sign*4,0,-.15f);motion.Aim=Vector3.forward;
     var prior=motion;var input=new M1MovementInput{Direction=Vector3.forward,Aim=Vector3.forward,
      Sprint=action==1,Crouch=action==2,JumpPressed=action==3,DashPressed=action==4};
     M1MovementRules.Step(ref motion,movement,input,.15f,side,false);
     var pose=new M0dTargetPose{Present=true,HasGeometry=true,Radius=motion.Radius,Height=motion.Height,
      Before=prior.Feet+Vector3.up*prior.Height*.5f,After=motion.Feet+Vector3.up*motion.Height*.5f};
     var unobstructed=m;
     M0dBallRules.Step(ref m,p,.15f,side==0?pose:default,side==1?pose:default);Step(ref unobstructed,p,.15f);
     Check(m.Ball.Equals(unobstructed.Ball)&&m.Left.Hp==3&&m.Right.Hp==3,"Free ignores M1 action/capsule path "+action+" rolling="+rolling);
    }
    // First Playing tick starts15; preparing or an Attack never consumes it.
    m=Fresh(c,p,side);m.Round=2;m.Phase=M0bPhase.Preparing;M2BallRules.Initialize(ref m,c,p,side,0);
    Check(!m.Ball.Loop.PickupWindowStarted&&!M2BallRules.Tick(ref m,p,100),"Preparing doesn't start pickup timer");
    m.Phase=M0bPhase.Playing;M2BallRules.Tick(ref m,p,0);Check(m.Ball.Loop.PickupDeadline==15,"Playing starts timer once");
    c.PickupSeconds=7;m=Fresh(c,p,side);Check(m.Ball.Loop.PickupDeadline==7,"Inspector duration captured in snapshot");c.PickupSeconds=15;
   }
   HitReaction(c,p);
   Debug.Log("[M2 pickup] Pure PASS default15 both sides: initial/new receiver, F/expiry race, repeated callbacks/tokens, suspension at swept geometry crossing and outside1, resumed budget after2, pause/wire/takeover near deadline,30 timeout, terminal scope; M1 walk/sprint/crouch/jump/dash Free pass-through.");
   }finally{UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(p);UnityEngine.Object.DestroyImmediate(movement);}
  }
  static void HitReaction(M2BallSettings c,M0dBallSettings p) {
   float oldGravity=p.Gravity;p.Gravity=0;
   try {for(int side=0;side<2;side++)foreach(int posture in new[]{0,1,2,3})foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High}) {
    int other=1-side;float direction=side==0?1:-1;var m=Fresh(c,p,side);Pick(ref m,side,1,0);
    var motion=new M1MovementSnapshot{Enabled=true,Grounded=true,RoomId=m.RoomId,AuthenticationId=m.Slot(side).AuthenticationId,
     Epoch=1,Revision=1,Feet=new Vector3(-direction*.75f,0,0),Aim=Vector3.right*direction,Height=1.8f,Radius=.35f};
    Check(M2BallRules.Throw(ref m,p,side,motion,motion.Aim,kind,1,(ulong)side+1,2,0,m.Ball.ResetGeneration,0),"hit throw");
    float height=posture==1?.8f:1.8f;float feetY=posture==2?1.4f:0;
    var center=new Vector3(direction*.8f,feetY+height*.5f,0);
    var victim=new M0dTargetPose{Present=true,HasGeometry=true,Radius=.35f,Height=height,
     Before=center+(posture==3?Vector3.back*.15f:Vector3.zero),After=center+(posture==3?Vector3.forward*.15f:Vector3.zero)};
    bool expected=!(posture==1&&kind==M0dShotKind.High)&&!(posture==2&&kind==M0dShotKind.Low);
    M0dBallRules.Step(ref m,p,.06f,side==1?victim:default,side==0?victim:default);
    Check(m.Slot(other).Hp==(expected?2:3)&&m.Ball.HitCount==(expected?1UL:0UL),"M1 posture geometry determines hit "+posture+" "+kind);
    if(expected) {
     Check(!m.Ball.CanDamage&&m.Ball.Mode==M0dBallMode.Free&&m.Ball.Velocity.x*direction<0
      &&m.Ball.Velocity.magnitude>0&&m.Ball.Velocity.magnitude<=22.001,"one bounded normal bounce retained after hit");
     var absent=m;M0dBallRules.Step(ref m,p,.1f,victim,victim);Step(ref absent,p,.1f);
     Check(m.Ball.Equals(absent.Ball)&&m.Slot(other).Hp==2&&!M0dBallRules.Hit(ref m,other),"post-hit Free cannot be pushed or hit again");
     m.Ball.Gravity=9.81f;Step(ref m,p,2.5f);
     Check(m.Ball.HasTouchedFloor&&!m.Ball.CanDamage&&m.Ball.Velocity.sqrMagnitude>0,"post-hit ball keeps falling/bouncing/rolling");
    }
   }
   // Damage spending before a tentative capsule contact also makes that contact transparent.
   var spent=Fresh(c,p,0);Pick(ref spent,0,1,0);
   var motion2=new M1MovementSnapshot{Enabled=true,Grounded=true,RoomId=spent.RoomId,AuthenticationId=spent.Left.AuthenticationId,
    Epoch=1,Revision=1,Feet=new Vector3(-4,0,0),Height=1.8f,Radius=.35f,Aim=Vector3.right};
   M2BallRules.Throw(ref spent,p,0,motion2,Vector3.right,M0dShotKind.Low,0,1,2,0,spent.Ball.ResetGeneration,0);
   spent.Ball.Position=new Vector3(.1f,p.Radius,0);spent.Ball.HasTouchedFloor=spent.Ball.Grounded=true;spent.Ball.Velocity=Vector3.right*8.1f;
   var noTarget=spent;
   var target=new M0dTargetPose{Present=true,HasGeometry=true,Radius=.35f,Height=1.8f,Before=new Vector3(.85f,.9f,0),After=new Vector3(.85f,.9f,0)};
   M0dBallRules.Step(ref spent,p,.05f,default,target);Step(ref noTarget,p,.05f);
   Check(spent.Ball.Equals(noTarget.Ball)&&spent.Right.Hp==3,"spent during sweep no Free deflection/HP");
   Debug.Log("[M2 hit] Pure PASS both directions standing/crouch/jump/moving geometry, bounded reflection coefficient0.45, exactly1HP; after-hit Free pass-through/fall/roll, cutoff-before-contact transparent.");
   }finally{p.Gravity=oldGravity;}
  }
 }
}
