using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Collections;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static class M3RegressionChecks {
  static void Check(bool v,string s){if(!v)throw new Exception("[M3 check] "+s);}
  static M0bMatchSnapshot Match(M3Settings c,M1MovementSettings move,int slot,bool jump=false) {
   var m=M0bMatchRules.Create("m3-offline","A",0);m.Right.AuthenticationId=new FixedString64Bytes("B");m.Right.Present=true;m.Round=1;m.Phase=M0bPhase.Playing;
   var loop=AssetDatabase.LoadAssetAtPath<M2BallSettings>(M2ProjectTools.SettingsPath);var physics=AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M1/BallSettings.asset");
   M2BallRules.Initialize(ref m,loop,physics,0,0);M3Rules.Ensure(ref m,c,0);
   for(int i=0;i<2;i++){var b=m.Bodies.Body(i);b.Motion=M1MovementRules.Create(move,"m3-offline",i==0?"A":"B",i,0);b.Motion.BodyGeneration=b.Generation;b.Motion.Stamina=.7f;b.Motion.StaminaWait=.6f;b.Motion.DashCooldown=2.2f;
    if(i==slot&&jump){b.Motion.Jumping=true;b.Motion.Grounded=false;b.Motion.Feet.y=1.4f;b.Motion.Velocity=Vector3.up*2;}
    m.Bodies.Set(i,b);
   }
   return m;
  }
  static M0bMatchSnapshot Wire(M0bMatchSnapshot m) {
   using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(m);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot c);Check(c.Equals(m),"complete body/config/root/joints/resources wire snapshot");return c;}}
  }
  public static void Run() {
   Check(M0a.M0aRoomReadiness.Evaluate(false,true,false)==M0a.M0aMemberReadiness.LobbyOnly,"Lobby member/stale snapshot cannot count as game connected/ready");
   Check(M0a.M0aRoomReadiness.Evaluate(true,false,false)==M0a.M0aMemberReadiness.Synchronizing,"NGO connected without current room snapshot is not ready");
   Check(M0a.M0aRoomReadiness.Evaluate(true,true,false)==M0a.M0aMemberReadiness.Ready,"current connected snapshot is ready");
   Check(M0a.M0aRoomReadiness.Evaluate(true,true,true)==M0a.M0aMemberReadiness.MatchStopped,"terminal snapshot is not ready");
   var hashType=typeof(NetworkManager).Assembly.GetType("Unity.Netcode.XXHash");
   var hash=(uint)hashType.GetMethod("Hash32",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static,null,new[]{typeof(string)},null).Invoke(null,new object[]{M3ProjectTools.ScenePath});
   Check(hash==4185264901u,"reported missing scene hash maps to exact M3 gameplay asset path");
   Debug.Log("[M3 join check] PASS: readiness gates and installed NGO scene hash4185264901 = "+M3ProjectTools.ScenePath+"; offline.");

   double now=DodgeDislodge.M0c.M0cRecoveryRules.AdvanceClock(10,20,32.9,31,true);
   Check(now==31,"normal connected clock aligns network");
   now=DodgeDislodge.M0c.M0cRecoveryRules.AdvanceClock(10,20,32.9,31,false);
   Check(Math.Abs(now-22.9)<1e-6&&now<25,"recovery 12.9s with new NGO clock cannot expire original15s lease");
   now=DodgeDislodge.M0c.M0cRecoveryRules.AdvanceClock(now,32.9,35,100,false);Check(Math.Abs(now-25)<1e-6,"expiry remains exactly15 real seconds despite new binding sample");
   Check(M3NetworkScenes.LocalOnly("M3 private body 0 regression")&&!M3NetworkScenes.LocalOnly("M3RagdollPrototype")&&!M3NetworkScenes.LocalOnly(""),"only local PhysX excluded; game scene retained");
   var c=AssetDatabase.LoadAssetAtPath<M3Settings>(M3ProjectTools.SettingsPath);var move=AssetDatabase.LoadAssetAtPath<M1MovementSettings>(M1ProjectTools.SettingsPath);
   var ball=AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M1/BallSettings.asset");
   for(int slot=0;slot<2;slot++)for(int stance=0;stance<4;stance++){
    var m=Match(c,move,slot,stance==2);var original=m;var body=m.Bodies.Body(slot);
    if(stance==1){body.Motion.Crouched=true;body.Motion.Height=move.CrouchingHeight;m.Bodies.Set(slot,body);}
    if(stance==3){body.Motion.Velocity=Vector3.forward*4.5f;m.Bodies.Set(slot,body);}
    Vector3 direction=slot==0?Vector3.left:Vector3.right;var center=body.Motion.Feet+Vector3.up*body.Motion.Height*.5f;
    var victim=new M0dTargetPose{Present=true,HasGeometry=true,Radius=move.Radius,Height=body.Motion.Height,Before=center,After=center+(stance==3?Vector3.forward*.1f:Vector3.zero)};
    var b=m.Ball;b.Mode=M0dBallMode.Attack;b.CanDamage=true;b.ShotId=1;b.ThrowerSlot=1-slot;b.Velocity=direction*22;b.Gravity=0;b.LaunchSpeed=22;b.Position=body.Motion.Feet-direction+Vector3.up*(stance==2?.25f:.45f);m.Ball=b;
    M0dBallRules.Step(ref m,ball,.1f,slot==0?victim:default,slot==1?victim:default);
    var hit=m.Bodies.Body(slot);
    Check(m.Slot(slot).Hp==2&&m.Ball.HitCount==1&&hit.HitEvent==1&&hit.Phase==M3Phase.Ragdoll,"swept hit one HP/body event for stance");
    Check(hit.ImpactVelocity.magnitude<=22.001f&&hit.Kick.magnitude<=c.MaximumLinearSpeed&&Vector3.Dot(m.Ball.Velocity,direction)<0,"actual impact kick plus retained ball bounce");
    Check(hit.Motion.Stamina==.7f&&hit.Motion.DashCooldown==2.2f&&!hit.Motion.Jumping&&!hit.Motion.Dashing,"hit cancels actions without resource reset");
    Check(!M3Rules.BeginHit(ref m,slot,1,Vector3.zero,direction*22,0)&&!M0dBallRules.Hit(ref m,slot),"duplicate hit rejected");
    Check(!M2BallRules.CanPickup(m,slot,m.Ball.Position)&&!M3Rules.Allows(m,slot)&&M3Rules.Allows(m,1-slot),"only victim locked; no pickup");
    // A second live attack passes through the protected target WITHOUT spending its damage.
    var transparent=m;transparent.Ball=m.Ball;transparent.Ball.Mode=M0dBallMode.Attack;transparent.Ball.CanDamage=true;transparent.Ball.HasTouchedFloor=false;
    transparent.Ball.ShotId=2;transparent.Ball.Gravity=0;transparent.Ball.Velocity=direction*22;transparent.Ball.Position=body.Motion.Feet-direction+Vector3.up*.45f;
    M0dBallRules.Step(ref transparent,ball,.15f,slot==0?victim:default,slot==1?victim:default);
    Check(transparent.Slot(slot).Hp==2&&transparent.Ball.CanDamage&&transparent.Ball.HitCount==1,"protected sweep is transparent not a spent contact");
    Wire(m);
    using(var reader=new M3PhysicsRig(hit,m.Bodies.Parameters,10,6,null,false)){
     Check(reader.VisualsMatch(hit),"six unsimulated reader renderers immediately publish snapshot WORLD pose, rotation and scale");
     var shifted=hit;M3Rules.Layout(ref shifted,hit.Motion.Feet+new Vector3(.4f,1.2f,.3f),Quaternion.Euler(30,45,60),Vector3.zero,Vector3.zero);
     reader.Load(shifted);Check(reader.VisualsMatch(shifted),"reader pose updates while frozen without private physics simulation");
     reader.SetDynamic(true,shifted);Check(reader.VisualsMatch(shifted),"takeover publishes held pose before simulation");
     reader.SetDynamic(false,hit);Check(reader.VisualsMatch(hit),"handoff back to reader publishes current six-block pose");
    }
    M3PhysicsRig rig=null;
    try{
     var p=m.Bodies.Parameters;rig=new M3PhysicsRig(hit,p,10,6,null,true);
     Check(rig.Scene.GetPhysicsScene()!=Physics.defaultPhysicsScene&&rig.Parts.Length==M3RigDefinition.Count,"isolated actual PhysX rig");
     Check(rig.Parts[1].GetComponent<ConfigurableJoint>()!=null&&rig.Parts[0].maxAngularVelocity==c.MaximumAngularSpeed,"joint limits and velocity bounds");
     for(int step=0;step<24;step++)M3Simulation.Advance(ref hit,p,move,ref rig,.025f,10,6,null,false);
     var frozen=hit;var sample=m;
     sample.Bodies.Set(slot,hit);M3Rules.FreezeClock(ref sample.Bodies,hit.LastGameplayClock+2);
     var anchored=Wire(sample).Bodies.Body(slot);
     Check(anchored.Deadline==hit.Deadline&&anchored.SimulatedSeconds==hit.SimulatedSeconds&&anchored.Torso.Equals(hit.Torso)&&anchored.Motion.Equals(hit.Motion)&&anchored.LastGameplayClock==hit.LastGameplayClock+2,"pause/takeover rebases game anchor without advancing pose/phase/protection/resources");sample.Bodies.Set(slot,hit);var copy=Wire(sample).Bodies.Body(slot);
     M3Simulation.Advance(ref hit,p,move,ref rig,2,10,6,null,true);Check(hit.Equals(frozen),"pause does not move/time/refill body");
     rig.Dispose();rig=new M3PhysicsRig(copy,p,10,6,null,true);hit=copy;Check(hit.Equals(frozen),"takeover/reconnect preserves all bone velocities/progress");
     ulong oldgen=hit.Generation;bool sawFall=false,sawUp=false;
     int budget=0;
     while(hit.Phase!=M3Phase.Playing&&budget++<300){
      M3Simulation.Advance(ref hit,p,move,ref rig,.025f,10,6,null,false);
      if(hit.Phase==M3Phase.Falling){sawFall=true;Check(hit.Generation==oldgen+1&&rig.Generation==hit.Generation,"replacement removes old generation immediately");}
      if(hit.Phase==M3Phase.GettingUp)sawUp=true;
      for(int i=0;i<M3RigDefinition.Count;i++)Check(M0dBallRules.Finite(hit.Bone(i).Position)&&hit.Bone(i).Velocity.magnitude<=c.MaximumLinearSpeed+.01f,"bounded no explosion physics");
     }
     Check(sawFall&&sawUp&&hit.Phase==M3Phase.Playing,"physical fall/landing/getup completed");
     double total=hit.SimulatedSeconds-hit.HitAt;
     Check(total>=4&&total<=5,"default control return 4-5s, actual="+total);
     Check(hit.Motion.Stamina>.7f&&hit.Motion.Stamina<move.StaminaCapacity&&hit.Motion.DashCooldown==0,"normal resource progression not instant refill/reset");
     Check(hit.Motion.Feet==M3Rules.CourtCenter(slot,10,6)&&!hit.Protected,"safe return collider pose, no extra immunity");
     m.Bodies.Set(slot,hit);Check(M3Rules.Allows(m,slot),"normal hit permission returns exactly with control");
     Check(!M3Rules.InputCurrent(m,slot,hit.Generation,hit.InputGeneration-1)&&M3Rules.InputCurrent(m,slot,hit.Generation,hit.InputGeneration),"late protected action rejected after return without changing body generation");
     var live=hit.Motion;Check(M3Rules.LiveMotion(hit,live,"m3-offline",slot==0?"A":"B",live.Epoch),"new generation permitted");
     live.BodyGeneration--;Check(!M3Rules.LiveMotion(hit,live,"m3-offline",slot==0?"A":"B",live.Epoch),"old generation action rejected");
     Debug.Log($"[M3 check] PhysX slot={slot} stance={stance} return={total:F3}s safety={hit.SafetyReason} PASS");
    }finally{rig?.Dispose();}
   }
   var fast=Match(c,move,0);var slow=fast;fast.Left.Hp=slow.Left.Hp=2;
   M3Rules.BeginHit(ref fast,0,50,Vector3.zero,Vector3.left*22,0);M3Rules.BeginHit(ref slow,0,50,Vector3.zero,Vector3.left*12,0);
   Check(fast.Bodies.Left.Kick.magnitude>slow.Bodies.Left.Kick.magnitude,"22 contact gives stronger kick than12, not damage");
   var terminal=M3Rules.TerminalView(fast);
   Check(terminal.Phase==M0bPhase.MatchEnd&&terminal.GameplayPaused&&terminal.Bodies.Left.Phase==M3Phase.Stopped&&terminal.Left.Hp==fast.Left.Hp&&terminal.Bodies.Left.HitEvent==fast.Bodies.Left.HitEvent&&!M3Rules.InputCurrent(terminal,0,fast.Bodies.Left.Generation,fast.Bodies.Left.InputGeneration),"local timeout view preserves HP/event but never exposes gameplay/return/input");
   Check(M3Rules.TerminalView(terminal).Equals(terminal)&&fast.Bodies.Left.Phase==M3Phase.Ragdoll,"terminal view is idempotent and does not forge network snapshot/result");
   var killed=fast;M3Rules.Stop(ref killed.Bodies);var pending=killed.Bodies.Left;Check(!M3Rules.DueReplacement(ref pending,killed.Bodies.Parameters,100)&&pending.Phase==M3Phase.Stopped,"late replacement invalidated by terminal state");
   // HP zero stays eliminated; old corpse can leave the floor without affecting remaining HP.
   for(int slot=0;slot<2;slot++){
    var m=Match(c,move,slot);if(slot==0)m.Left.Hp=1;else m.Right.Hp=1;
    m.Ball.Mode=M0dBallMode.Attack;m.Ball.CanDamage=true;m.Ball.ShotId=9;m.Ball.ThrowerSlot=1-slot;m.Ball.Velocity=Vector3.right*12;
    Check(M0dBallRules.Hit(ref m,slot),"final HP hit");var b=m.Bodies.Body(slot);Check(b.Phase==M3Phase.Eliminated&&m.Slot(slot).Hp==0,"eliminated");
    var rig=new M3PhysicsRig(b,m.Bodies.Parameters,10,6,null,true);
    try{M3Simulation.Advance(ref b,m.Bodies.Parameters,move,ref rig,6,10,6,null,false);Check(b.Phase==M3Phase.Eliminated&&b.Generation==m.Bodies.Body(slot).Generation,"no replacement at zero HP");}finally{rig.Dispose();}
    var old=m.Bodies;M3Rules.Stop(ref m.Bodies);var stopped=m.Bodies;M3Rules.Stop(ref m.Bodies);Check(m.Bodies.Equals(stopped)&&!M3Rules.DueReplacement(ref b,m.Bodies.Parameters,100),"terminal idempotence");
    m.Round++;m.Left.Hp=m.Right.Hp=3;M3Rules.Ensure(ref m,c,100);Check(m.Bodies.Body(slot).Phase==M3Phase.Playing&&m.Bodies.Body(slot).Generation>old.Body(slot).Generation,"only new round revives");
   }
   // Safety guard while falling; it cannot award a new hit/HP/body generation.
   var safe=Match(c,move,0);safe.Left.Hp=2;M3Rules.BeginHit(ref safe,0,5,Vector3.zero,Vector3.right*12,0);var sb=safe.Bodies.Left;
   M3Rules.DueReplacement(ref sb,safe.Bodies.Parameters,sb.Deadline);ulong gen=sb.Generation;var torso=sb.Torso;torso.Position.x=20;sb.Torso=torso;
   var sr=new M3PhysicsRig(sb,safe.Bodies.Parameters,10,6,null,true);
   try{M3Simulation.Advance(ref sb,safe.Bodies.Parameters,move,ref sr,.02f,10,6,null,false);Check(sb.Phase==M3Phase.GettingUp&&sb.SafetyReason==M3SafetyReason.OutsideCourt&&sb.Generation==gen&&safe.Left.Hp==2,"outside safety no extra event");}finally{sr.Dispose();}
   Debug.Log("[M3] Pure/native PhysX PASS: swept stance hit one HP, speed-based bounded impulse, ball bounce, transparent protection, actual joint/drop/landing/getup 4-5s, zero HP no replacement, safe recovery, resources/timers, full wire/takeover/pause and stale body generation/terminal guards. Offline, NOT GUI/Cloud.");
  }
 }
}
