using System;
using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Collections;using Unity.Netcode;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2RegressionChecks {
  static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("[M2 regression] "+why);}
  static M0bMatchSnapshot Fresh(M2BallSettings c,M0dBallSettings p,int side=0) {
   var m=M0bMatchRules.Create("m2-test","auth-A",0);m.Right.AuthenticationId=new FixedString64Bytes("auth-B");
   m.Right.Present=true;m.Phase=M0bPhase.Playing;m.Round=1;M2BallRules.Initialize(ref m,c,p,side,0);return m;
  }
  static bool Pick(ref M0bMatchSnapshot m,int slot,Vector3 feet,ulong seq=1,double now=0)
    =>M2BallRules.Pickup(ref m,slot,feet,(ulong)slot+1,seq,m.Ball.ShotId,m.Ball.ResetGeneration,now);
  static M1MovementSnapshot Motion(int slot=0) {
   var c=ScriptableObject.CreateInstance<M1MovementSettings>();
   var s=M1MovementRules.Create(c,"m2-test",slot==0?"auth-A":"auth-B",slot,1);
   s.Feet=new Vector3(slot==0?-4:4,0,0);UnityEngine.Object.DestroyImmediate(c);return s;
  }
  public static void Run() {
   var c=ScriptableObject.CreateInstance<M2BallSettings>();var p=ScriptableObject.CreateInstance<M0dBallSettings>();
   p.CapsuleRadius=.35f;p.CapsuleHeight=1.8f;
   try {
    M2TurnChecks.Run();M2RestChecks.Run();M2PickupChecks.Run();
    var m=Fresh(c,p);Check(m.Ball.Mode==M0dBallMode.Free&&m.Ball.Position==new Vector3(-4,.15f,0),"initial free side");
    m.Round=2;M2BallRules.Initialize(ref m,c,p,1,0);Check(m.Ball.Position.x==4&&m.Ball.Loop.FirstSide==0,"alternate draw round");
    m.Round=3;M2BallRules.Initialize(ref m,c,p,1,0);Check(m.Ball.Position.x==-4,"alternate again");
    Check(!Pick(ref m,1,new Vector3(-4,0,0))&&!Pick(ref m,0,new Vector3(-7,0,0),2),"wrong half/range");
    m.Ball.CanDamage=true;Check(!Pick(ref m,0,new Vector3(-4,0,0),3),"damaging ball rejected");
    m.Ball.CanDamage=false;m.Ball.Position.x=0;var generation=m.Ball.ResetGeneration;
    Check(Pick(ref m,0,new Vector3(-.35f,0,0),4),"center first pickup");
    Check(!M2BallRules.Pickup(ref m,1,new Vector3(.35f,0,0),2,1,0,generation,0)&&m.Ball.Loop.HolderSlot==0,"atomic center loser");
    Check(!M2BallRules.Pickup(ref m,0,new Vector3(-.35f,0,0),1,4,0,generation,0),"duplicate");
    m=Fresh(c,p);Check(Pick(ref m,0,Motion().Feet),"pickup");
    double deadline=m.Ball.Loop.ControlDeadline;generation=m.Ball.ResetGeneration;
    Check(M2BallRules.Throw(ref m,p,0,Motion(),Vector3.left,M0dShotKind.Low,0,1,2,0,generation,2)
     &&m.Ball.LaunchSpeed==12&&m.Ball.CanDamage&&!m.Ball.Loop.ControlActive
     &&m.Ball.Loop.ReceiverSlot==1&&m.Ball.Loop.Turn==2&&m.Ball.Loop.Transfers==1,"own-side throw transfers immediately");
    m.Ball.CanDamage=false;m.Ball.Mode=M0dBallMode.Free;m.Ball.Position=new Vector3(-4,.15f,0);m.Ball.Loop.FreeSince=4;
    Check(!Pick(ref m,0,Motion().Feet,3,4)&&m.Ball.Position.x==-4&&m.Ball.Loop.ReceiverSlot==1,"thrower cannot re-pick while wrong-side Free rolls");
    m.Ball.Velocity=default;m.Ball.Grounded=m.Ball.HasTouchedFloor=true;
    M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);M0dBallRules.Step(ref m,p,2.01f,default,default);
    Check(Pick(ref m,1,Motion(1).Feet,1,4.1)&&m.Ball.Loop.ControlDeadline==34.1&&m.Ball.Loop.Turn==2,"receiver starts own 30 only at pickup after retrieval");
    generation=m.Ball.ResetGeneration;
    Check(M2BallRules.Throw(ref m,p,1,Motion(1),Vector3.forward,M0dShotKind.High,1,2,2,m.Ball.ShotId,generation,5)
     &&m.Ball.LaunchSpeed==22&&m.Ball.Velocity.z==22&&m.Ball.Loop.ReceiverSlot==0,"full/aim at release transfers reverse");
    Check(!M2BallRules.Throw(ref m,p,1,Motion(1),Vector3.left,M0dShotKind.Low,1,2,3,m.Ball.ShotId,generation,6),"stale throw");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);var bad=Motion();bad.Sprinting=true;
    Check(!M2BallRules.Throw(ref m,p,0,bad,Vector3.right,M0dShotKind.Low,1,1,2,0,m.Ball.ResetGeneration,0),"sprint gate");
    bad=Motion();bad.Jumping=true;Check(!M2BallRules.Throw(ref m,p,0,bad,Vector3.right,M0dShotKind.Low,1,1,3,0,m.Ball.ResetGeneration,0),"jump gate");
    bad=Motion();bad.Dashing=true;Check(!M2BallRules.Throw(ref m,p,0,bad,Vector3.right,M0dShotKind.Low,1,1,4,0,m.Ball.ResetGeneration,0),"dash gate");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);m.Left.Hp=2;m.Left.Wins=1;m.MatchSeconds=10;
    Check(M2BallRules.Tick(ref m,p,30)&&m.Ball.Loop.RecallReason==M2RecallReason.ControlExpired
     &&m.Ball.Position.x==4&&m.Left.Hp==2&&m.Left.Wins==1&&m.MatchSeconds==10&&!m.Ball.Loop.ControlActive,"30 recall preserves state");
    ulong recalls=m.Ball.Loop.Recalls;Check(!M2BallRules.Tick(ref m,p,30)&&m.Ball.Loop.Recalls==recalls,"one recall");
    Check(!M2BallRules.Pickup(ref m,0,Motion().Feet,1,10,0,1,30),"old pickup after recall");
    m=Fresh(c,p,1);var waiting=m.Ball;
    Check(!M2BallRules.Tick(ref m,p,8)&&m.Ball.Equals(waiting)&&m.Ball.Loop.ReceiverSlot==1,"no old Free8 recall before pickup deadline, first receiver unchanged");
    m.Round=2;M2BallRules.Initialize(ref m,c,p,0,80);Check(m.Ball.Position.x==-4&&m.Ball.Loop.ReceiverSlot==0,"alternate current round receiver");
    m=Fresh(c,p);m.Ball.Position.y=11;M2BallRules.Tick(ref m,p,0);
    Check(!M2BallRules.Tick(ref m,p,.9)&&M2BallRules.Tick(ref m,p,1)&&m.Ball.Loop.RecallReason==M2RecallReason.OutsideExpired,"outside1");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);m.Ball.Position.y=11;M2BallRules.Tick(ref m,p,29);
    M2BallRules.Tick(ref m,p,30);Check(m.Ball.Loop.RecallReason==M2RecallReason.ControlExpired&&m.Ball.Loop.Recalls==1,"recall priority");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);
    Check(M2BallRules.Throw(ref m,p,0,Motion(),Vector3.right,M0dShotKind.Low,1,1,2,0,m.Ball.ResetGeneration,0),"cross test throw");
    m.Ball.HasTouchedFloor=false;m.Ball.Grounded=true;m.Ball.Position=new Vector3(-.1f,.15f,0);m.Ball.Velocity=Vector3.right*22;
    p.CourtHalfWidth=.5f;p.MaxStep=.01f;m.Ball.Loop.HalfWidth=.5f;
    M0dBallRules.Step(ref m,p,.12f,default,default);
    Check(m.Ball.Loop.ReceiverSlot==1&&m.Ball.Loop.Transfers==1&&m.Ball.Loop.Turn==2
      &&m.Ball.CanDamage&&m.Ball.WallBounces>=3,"many center crossings/bounces never transfer again or consume damage");
    p.CourtHalfWidth=10;p.MaxStep=1f/120;
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);var frozen=m.Ball;m.GameplayPaused=true;
    Check(!M2BallRules.Tick(ref m,p,100),"paused deadline");M0dBallRules.Step(ref m,p,2,default,default);Check(m.Ball.Equals(frozen),"pause exact held");
    M0bMatchRules.TakeOver(ref m,"auth-B",true);Check(m.Ball.Equals(frozen),"takeover ball/holder/deadline");
    m.GameplayPaused=false;M2BallRules.Stop(ref m.Ball);Check(!m.Ball.Loop.ControlActive&&m.Ball.Loop.HolderSlot==-1&&!m.Ball.CanDamage&&m.Ball.ResetGeneration>frozen.ResetGeneration,"terminal invalidation");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);frozen=m.Ball;
    using(var writer=new FastBufferWriter(65536,Unity.Collections.Allocator.Temp)) {
     writer.WriteNetworkSerializable(m);using(var reader=new FastBufferReader(writer,Unity.Collections.Allocator.Temp)){reader.ReadNetworkSerializable(out M0bMatchSnapshot copy);Check(copy.Equals(m),"complete snapshot wire roundtrip");}
    }
    Check(m.Ball.Kind==M0dShotKind.None,"private type held");
    m=Fresh(c,p);var stationary=new M0dTargetPose{Present=true,HasGeometry=true,Radius=.35f,Height=1.8f,Before=new Vector3(-4,.9f,0),After=new Vector3(-4,.9f,0)};
    M0dBallRules.Step(ref m,p,.1f,stationary,default);Check(m.Ball.SimulatedSeconds>.099&&m.Ball.Position.y>=p.Radius,"free beneath capsule does not stall timer");
    var charge=new M2ChargeState();M0dShotKind kind=default;float power=0;
    bool Input(bool low,bool high,bool pl=false,bool ph=false,bool cancel=false,bool valid=true,bool can=true,bool paused=false,float dt=.2f)
     =>charge.Update(low,high,pl,ph,cancel,valid,can,paused,true,1,dt,1,out kind,out power);
    Check(!Input(true,false,true)&&charge.Active,"start charge");
    Check(!Input(true,true,false,true,dt:2)&&charge.Active&&charge.Seconds==1&&charge.Kind==M0dShotKind.Low,"full hold/second ignored");
    Check(Input(false,true)&&kind==M0dShotKind.Low&&power==1,"release");
    Input(true,false,true);Input(true,false,cancel:true);Check(!Input(false,false)&&!charge.Active,"R no late release");
    Input(true,false,true);Input(true,false,can:false);Check(!Input(false,false)&&!charge.Active,"action cancel no late");
    Input(true,false,true);Input(true,false,paused:true,dt:5);Check(charge.Active&&charge.Seconds==0,"paused charge frozen");
    Check(!Input(false,false,paused:true)&&!charge.Active&&!Input(false,false),"paused release not queued");
    Input(true,false,true);Input(true,false,valid:false);Check(!Input(false,false)&&!charge.Active,"focus/menu cancellation");
    // Regression: a rejected UI press followed by a NEW court press must start
    // immediately, even though the previous frame did not allow gameplay input.
    Check(!DodgeDislodge.M0a.M0aSessionController.BlocksGameplayInput(false,false,123)
      &&DodgeDislodge.M0a.M0aSessionController.BlocksGameplayInput(false,true,123)
      &&DodgeDislodge.M0a.M0aSessionController.BlocksGameplayInput(true,false,0),
      "hidden text focus cannot block Playing; visible text and menu still block");
    var legacy=new M2ChargeState();
    // Replay the old controller: previous frame over UI set _armed=false,
    // so its only real press was passed as false, then holding has no new edge.
    legacy.Update(true,false,false,false,false,true,true,false,true,1,.02f,1,out kind,out power);
    legacy.Update(true,false,false,false,false,true,true,false,true,1,1.2f,1,out kind,out power);
    Check(!legacy.Active,"old previous-frame arming deterministically drops first court press");
    charge=new M2ChargeState();var events=new System.Collections.Generic.List<string>();charge.Transition+=events.Add;
    Check(!Input(true,false,true,valid:false)&&!charge.Active&&events.Count==1
      &&events[0].Contains("START rejected"),"UI press rejected with reason");
    Check(!Input(true,false,valid:true)&&!charge.Active,"UI-origin hold cannot become court charge");
    Input(false,false);Check(!Input(true,false,true)&&charge.Active,"first court press after UI accepted without previous-frame arming");
    int count=events.Count;for(int i=0;i<12;i++)Input(true,false,dt:.2f);
    Check(charge.Active&&charge.Seconds==1&&events.Count==count,"full hold silent and no auto throw");
    Check(Input(false,false)&&events.Count==count+1&&!Input(false,false),"one release event and exactly one throw");
    Input(true,false,true);Input(true,false,valid:false);
    Check(events[events.Count-1].Contains("CANCEL reason=InputBlocked")&&!Input(false,false),"menu/focus cancel carries reason, no delayed throw");
    Input(true,false,true);Input(true,false,can:false);
    Check(events[events.Count-1].Contains("InvalidStance")&&!Input(false,false),"stance cancel diagnostic");
    Input(false,true,false,true);Input(false,true,cancel:true);
    Check(events[events.Count-1].Contains("CANCEL reason=R")&&!Input(false,false),"right charge R no late throw");
    Input(true,false,true);
    Check(!charge.Update(true,false,false,false,false,true,true,false,true,2,.1f,1,out kind,out power)
      &&!charge.Active&&events[events.Count-1].Contains("GenerationChanged"),"recall generation cancels old charge");
    Check(!Input(false,false),"old generation release cannot fire");
    Input(true,false,true);charge.Cancel("RoomChanged");
    Check(!Input(true,false)&&!Input(false,false),"old room hold/release not carried into new room");
    Check(!Input(true,false,true,paused:true)&&!charge.Active,"paused start rejected");
    Input(false,false);Input(false,true,false,true);Input(false,true,paused:true,dt:3);
    Check(charge.Active&&charge.Seconds==0&&!Input(false,false,paused:true)&&!Input(false,false),"countdown freezes charge and discards release");
    charge=new M2ChargeState();charge.FenceHeldButtons(true,true);
    Check(!Input(true,false,true)&&!charge.Active,"focus resync held button cannot become a new charge");
    Input(false,false);Check(!Input(false,true,false,true)&&charge.Active,"new press after focus neutral accepted");
    charge.Cancel("FocusLost");Check(!Input(false,false),"focus loss release discarded");
    Check(M2Prototype.PointerInView(new Vector2(1,1),800,600)
      &&!M2Prototype.PointerInView(new Vector2(-1,1),800,600)
      &&!M2Prototype.PointerInView(new Vector2(800,1),800,600)
      &&!M2Prototype.PointerInView(new Vector2(1,600),800,600),"mouse outside Game view rejected");
    Debug.Log("[M2 input] Regression PASS: first valid press after UI, UI-held fence, full hold silent, one release, R/menu/focus/stance/generation/room cancellation, paused release and Game view bounds. Scripted offline; NOT GUI.");
    foreach(var mode in new[]{M0dBallMode.Free,M0dBallMode.Attack,M0dBallMode.Held}) {
     m=Fresh(c,p);m.Ball.Mode=mode;m.Ball.Velocity=new Vector3(22,1,0);m.Ball.HasTouchedFloor=true;
     m.Ball.Loop.ControlActive=true;m.Ball.Loop.ControlDeadline=1;m.Ball.Loop.OutsideActive=true;m.Ball.Loop.OutsideSince=0;
     var preserved=m.Ball;m.GameplayPaused=true;M0dBallRules.Step(ref m,p,5,default,default);M2BallRules.Tick(ref m,p,5);
     Check(m.Ball.Equals(preserved),"pause preserves "+mode+" velocity/damage/idle/outside");
    }
    m=Fresh(c,p);m.Revision=100;var takeover=m;takeover.Revision=91;takeover.WriterAuthenticationId=takeover.Right.AuthenticationId;
    var lease=new DodgeDislodge.M0c.M0cRecoverySnapshot{RoomId=m.RoomId,Armed=true,Epoch=2,FrozenMatchRevision=90,Stage=DodgeDislodge.M0c.M0cRecoveryStage.ResumeCountdown};
    Check(!DodgeDislodge.M0c.M0cRecoveryRules.MatchesHeldIdentity(m,takeover)
      &&DodgeDislodge.M0c.M0cRecoveryRules.MatchesTakeoverCheckpoint(m,takeover,1,lease,true),"new bound writer checkpoint supersedes unflushed local minimum");
    Check(!DodgeDislodge.M0c.M0cRecoveryRules.MatchesTakeoverCheckpoint(m,takeover,2,lease,true)
      &&!DodgeDislodge.M0c.M0cRecoveryRules.MatchesTakeoverCheckpoint(m,takeover,1,lease,false),"old epoch/unbound writer cannot bypass revision guard");
    var stale=takeover;stale.Right.AuthenticationId=new FixedString64Bytes("wrong-auth");
    Check(!DodgeDislodge.M0c.M0cRecoveryRules.MatchesTakeoverCheckpoint(m,stale,1,lease,true),"checkpoint must preserve Auth slots");
    takeover.Revision=89;Check(!DodgeDislodge.M0c.M0cRecoveryRules.MatchesTakeoverCheckpoint(m,takeover,1,lease,true),"checkpoint below frozen revision rejected");
    var clipped=M2BallRules.SafePoint(0,2,1,4,.15f);Check(clipped.x<0&&Mathf.Abs(clipped.x)<=1.85f&&clipped.z==0,"safe point current region");
    m=Fresh(c,p);var denied=m.Ball.ResetGeneration;Pick(ref m,0,new Vector3(-8,0,0),10);
    Check(!M2BallRules.Pickup(ref m,0,Motion().Feet,1,10,0,denied,0),"replayed rejected pickup cannot become valid");
    m=Fresh(c,p);Pick(ref m,0,Motion().Feet);bad=Motion();bad.Dashing=true;
    Check(!M2BallRules.Throw(ref m,p,0,bad,Vector3.right,M0dShotKind.Low,1,1,2,0,m.Ball.ResetGeneration,0)
      &&!M2BallRules.Throw(ref m,p,0,Motion(),Vector3.right,M0dShotKind.Low,1,1,2,0,m.Ball.ResetGeneration,0),"replayed denied throw after action end");
    Debug.Log("[M2] Pure regression PASS: receiver-only pickup/scope, charge/gates/privacy, 30/1 retrieval, crossing independent turns, pause/takeover, wire snapshot and terminal invalidation. Offline only.");
   }finally{UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(p);}
  }
 }
}