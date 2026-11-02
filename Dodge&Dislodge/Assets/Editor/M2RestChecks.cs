using System;
using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Collections;using Unity.Netcode;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2RestChecks {
  static void Check(bool ok,string why){if(!ok)throw new Exception("[M2 rest] "+why);}
  static M0bMatchSnapshot Shot(M2BallSettings c,M0dBallSettings p,int slot) {
   var m=M0bMatchRules.Create("rest-test","A",0);m.Right.AuthenticationId=new FixedString64Bytes("B");
   m.Right.Present=true;m.Phase=M0bPhase.Playing;m.Round=1;M2BallRules.Initialize(ref m,c,p,slot,0);
   var motion=new M1MovementSnapshot{Enabled=true,Grounded=true,RoomId=m.RoomId,AuthenticationId=m.Slot(slot).AuthenticationId,
    Epoch=1,Revision=1,Feet=new Vector3(slot==0?-4:4,0,2),Aim=slot==0?Vector3.left:Vector3.right,Height=1.8f,Radius=.35f};
   // Pickup feet at the actual ball, then aim the first accepted throw into the thrower's court.
   Check(M2BallRules.Pickup(ref m,slot,new Vector3(slot==0?-4:4,0,0),(ulong)slot+1,1,0,m.Ball.ResetGeneration,0),"pickup");
   Check(M2BallRules.Throw(ref m,p,slot,motion,motion.Aim,M0dShotKind.Low,0,(ulong)slot+1,2,0,m.Ball.ResetGeneration,0),"throw");
   return m;
  }
  static M0bMatchSnapshot RoundTrip(M0bMatchSnapshot m) {
   using(var w=new FastBufferWriter(65536,Allocator.Temp)){w.WriteNetworkSerializable(m);
    using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadNetworkSerializable(out M0bMatchSnapshot copy);
     Check(copy.Equals(m),"complete wait/config/anchor snapshot wire");return copy;}}
  }
  static void Step(ref M0bMatchSnapshot m,M0dBallSettings p,float dt)=>M0dBallRules.Step(ref m,p,dt,default,default);
  public static void Run() {
   var c=ScriptableObject.CreateInstance<M2BallSettings>();var p=ScriptableObject.CreateInstance<M0dBallSettings>();
   try {for(int slot=0;slot<2;slot++) {
    float sign=slot==0?-1:1;var m=Shot(c,p,slot);
    Check(m.Ball.Loop.RetrievalStopSpeed==.1f&&m.Ball.Loop.RetrievalWaitSeconds==2,"captured defaults");
    m.Ball.Position=new Vector3(sign*3,p.Radius,2);m.Ball.Grounded=m.Ball.HasTouchedFloor=true;
    m.Ball.Velocity=Vector3.forward*12;
    Step(ref m,p,.01f);
    Check(m.Ball.CanDamage&&m.Ball.Position.x==sign*3&&m.Ball.Loop.Recalls==0&&!m.Ball.Loop.RetrievalWaiting,"floor still damaging not retrieved");
    m.Ball.Velocity=Vector3.forward*7.9f;Step(ref m,p,.01f);
    Check(!m.Ball.CanDamage&&m.Ball.Mode==M0dBallMode.Free&&m.Ball.Velocity.magnitude>7&&m.Ball.Loop.Recalls==0,"spent rolling not retrieved");
    // Above stop threshold continues exponential rolling. Crossing threshold sleeps only on wrong side.
    m.Ball.Position=new Vector3(sign*3,p.Radius,0);m.Ball.Velocity=Vector3.forward*.11f;Step(ref m,p,.05f);
    Check(!m.Ball.Loop.RetrievalWaiting&&m.Ball.Velocity.magnitude>.1f,"stop threshold adjustable, no premature sleep");
    Step(ref m,p,.1f);
    Check(m.Ball.Loop.RetrievalWaiting&&m.Ball.Velocity==Vector3.zero,"floor stable sleep, wait begins after threshold");
    double deadline=m.Ball.Loop.RetrievalDeadline;Vector3 anchor=m.Ball.Position;
    var baseline=m.Ball;ulong generation=baseline.ResetGeneration;
    Check(!M2BallRules.Tick(ref m,p,100)&&m.Ball.Loop.RetrievalDeadline==deadline,"newer input clock cannot complete physical wait early");
    Check(!M2BallRules.CanPickup(m,slot,new Vector3(anchor.x,0,anchor.z)),"thrower cannot pickup pending Free");
    Step(ref m,p,.65f);
    Check(m.Ball.Position==anchor&&m.Ball.Loop.RetrievalRemaining(m.Ball.SimulatedSeconds)>1.25,"stationary continuous progress");
    var frozen=m.Ball;double remaining=frozen.Loop.RetrievalRemaining(frozen.SimulatedSeconds);
    m.GameplayPaused=true;Step(ref m,p,50);M2BallRules.Tick(ref m,p,100);
    Check(m.Ball.Equals(frozen),"pause/countdown freezes wait, anchor, motion, HP");
    m=RoundTrip(m);M0bMatchRules.TakeOver(ref m,m.Slot(1-slot).AuthenticationId.ToString(),true);
    Check(m.Ball.Equals(frozen)&&m.Ball.Loop.RetrievalRemaining(m.Ball.SimulatedSeconds)==remaining,"takeover and restored snapshot retain remaining");
    m.GameplayPaused=false;
    Step(ref m,p,(float)remaining-.01f);
    Check(m.Ball.Loop.Recalls==0&&m.Ball.Position==anchor&&m.Ball.Loop.RetrievalWaiting,"no retrieval before full 2 gameplay seconds");
    Step(ref m,p,.02f);
    Check(m.Ball.Loop.Recalls==1&&m.Ball.ResetGeneration==generation+1&&!m.Ball.Loop.RetrievalWaiting
      &&m.Ball.Position.x==-sign*4&&m.Ball.Loop.ReceiverSlot==1-slot&&m.Ball.Loop.Turn==2&&m.Ball.Loop.Transfers==1
      &&m.Left.Hp==3&&m.Right.Hp==3,"complete exactly once, unchanged receiver/turn/HP");
    Step(ref m,p,9);Check(m.Ball.Loop.Recalls==1&&m.Ball.Position.x==-sign*4,"no old Free8 or duplicate wait callback");
    Check(!M2BallRules.Recall(ref m,p,200,M2RecallReason.WrongReceiverSide),"old retrieval callback invalid");
    // Any new motion cancels remaining time; below-threshold movement starts a fresh continuous rest.
    m=Shot(c,p,slot);m.Ball.Mode=M0dBallMode.Free;m.Ball.CanDamage=false;
    m.Ball.Position=new Vector3(sign*3,p.Radius,0);m.Ball.Grounded=m.Ball.HasTouchedFloor=true;m.Ball.Velocity=default;
    M2BallRules.Tick(ref m,p,0);Step(ref m,p,.9f);deadline=m.Ball.Loop.RetrievalDeadline;
    m.Ball.Velocity=Vector3.forward*.5f;Step(ref m,p,.1f);
    Check(!m.Ball.Loop.RetrievalWaiting&&m.Ball.Loop.RetrievalDeadline==0,"rolling again cancels wait");
    m.Ball.Velocity=default;M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    Check(m.Ball.Loop.RetrievalDeadline>deadline+.9,"new stable rest requires full 2 continuous seconds");
    // Continuous path invalidation catches leave-and-return inside one step, not just final position.
    var from=m.Ball.Position;M2BallRules.TrackPath(ref m.Ball,from,from+Vector3.forward*.01f,m.Ball.SimulatedSeconds,m.Ball.SimulatedSeconds);
    Check(!m.Ball.Loop.RetrievalWaiting,"zero-time physical displacement cancels wait");
    M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    // A moving capsule is transparent to Free, even immediately before retrieval.
    Step(ref m,p,1.99f);var center=m.Ball.Position+new Vector3(sign*.46f,.75f,0);
    var moving=new M0dTargetPose{Present=true,HasGeometry=true,Radius=.35f,Height=1.8f,Before=center,After=center-Vector3.right*sign*.3f};
    M0dBallRules.Step(ref m,p,.2f,slot==0?moving:default,slot==1?moving:default);
    Check(m.Ball.Loop.Recalls==1&&m.Ball.Position.x==-sign*4&&!m.Ball.Loop.RetrievalWaiting,
      "moving capsule cannot push Free or postpone the old rest deadline");
    m=Shot(c,p,slot);m.Ball.Mode=M0dBallMode.Free;m.Ball.CanDamage=false;
    m.Ball.Position=new Vector3(sign*3,p.Radius,0);m.Ball.Velocity=default;
    // Airborne low-speed Free isn't resting merely because it passes floor height.
    m.Ball.Grounded=false;m.Ball.Velocity=Vector3.zero;M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    Check(!m.Ball.Loop.RetrievalWaiting,"real supported floor state required");
    // Receiver-side rolling Free may be picked immediately without stopping or waiting.
    m.Ball.Grounded=m.Ball.HasTouchedFloor=true;m.Ball.Position=new Vector3(-sign*4,p.Radius,0);m.Ball.Velocity=Vector3.forward*3;
    M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);
    Check(!m.Ball.Loop.RetrievalWaiting&&m.Ball.Velocity.magnitude==3&&M2BallRules.CanPickup(m,1-slot,new Vector3(-sign*4,0,0)),"receiver can pickup rolling Free");
    // Free crossing later to thrower keeps rolling until it stops, then starts the same wait.
    m.Ball.Position=new Vector3(-sign*.01f,p.Radius,0);m.Ball.Velocity=Vector3.right*sign*2;
    Step(ref m,p,.03f);Check(m.Ball.Position.x*sign>0&&!m.Ball.Loop.RetrievalWaiting&&m.Ball.Loop.Recalls==0,"later return keeps real motion");
    m.Ball.Velocity=default;M2BallRules.Tick(ref m,p,m.Ball.SimulatedSeconds);Step(ref m,p,2.01f);
    Check(m.Ball.Loop.Recalls==1&&m.Ball.Loop.ReceiverSlot==1-slot&&m.Ball.Loop.Transfers==1,"later Free return waits and never transfers again");
    // Outside fallback ignores speed/rest; preparation timeout unchanged, no new wait.
    m.Ball.Position.y=11;m.Ball.Grounded=false;m.Ball.Velocity=Vector3.up*22;
    double outsideAt=m.Ball.SimulatedSeconds;
    M2BallRules.Tick(ref m,p,outsideAt);Check(!M2BallRules.Tick(ref m,p,outsideAt+.99)&&M2BallRules.Tick(ref m,p,outsideAt+1)
      &&m.Ball.Loop.Recalls==2&&!m.Ball.Loop.RetrievalWaiting,"outside1 remains immediate");
    m=Shot(c,p,slot);m.Ball.Mode=M0dBallMode.Free;m.Ball.CanDamage=false;
    m.Ball.Position=new Vector3(sign*3,p.Radius,0);m.Ball.Grounded=true;m.Ball.Velocity=default;
    M2BallRules.Tick(ref m,p,0);M2BallRules.Stop(ref m.Ball);m.Phase=M0bPhase.MatchEnd;var stopped=m.Ball;
    Check(!stopped.Loop.RetrievalWaiting&&!M2BallRules.Tick(ref m,p,100)
      &&!M2BallRules.Recall(ref m,p,100,M2RecallReason.WrongReceiverSide)&&m.Ball.Equals(stopped),"MatchEnd/Stop invalidates pending placement");
    var fresh=Shot(c,p,1-slot);Check(!fresh.Ball.Loop.RetrievalWaiting&&fresh.Ball.Loop.Recalls==0,"new round/room has no pending wait");
   }
   Debug.Log("[M2 rest] Pure PASS both directions: damage/rolling preserved, floor sleep .1m/s then 2 continuous simulation seconds, no early RPC clock, wire/pause/takeover remaining, disturbance/reset, moving-capsule cannot delay rest completion, receiver rolling pickup, later return, outside1, idempotence and terminal invalidation.");
   }finally{UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(p);}
  }
 }
}
