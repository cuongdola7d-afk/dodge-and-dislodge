using System;
using UnityEngine;
using DodgeDislodge.M0b;
using DodgeDislodge.M1;
namespace DodgeDislodge.M3 {
 public static class M3Rules {
  public static bool Allows(M0bMatchSnapshot m,int slot)=>slot>=0&&slot<2&&(!m.Bodies.Enabled || (m.Bodies.Body(slot).Enabled&&m.Bodies.Body(slot).Phase==M3Phase.Playing&&m.Bodies.Body(slot).AuthenticationId.Equals(m.Slot(slot).AuthenticationId)&&m.Slot(slot).Hp>0));
  // Seam for later shrink: bounds describe the surviving rectangle of this slot.
  public static Vector3 CourtCenter(int slot,float halfWidth,float halfDepth)=>CenterOfBounds(slot==0?-halfWidth:0,slot==0?0:halfWidth,-halfDepth,halfDepth);
  public static Vector3 CenterOfBounds(float minX,float maxX,float minZ,float maxZ)=>new Vector3((minX+maxX)*.5f,0,(minZ+maxZ)*.5f);
  public static bool Ensure(ref M0bMatchSnapshot m,M3Settings c,double now) {
   var s=m.Bodies;var old=s;if(!s.Enabled){s.Enabled=true;s.Parameters=M3Parameters.From(c);}
   for(int slot=0;slot<2;slot++){
    var b=s.Body(slot);
    if(!b.Enabled||b.Round!=m.Round||!b.AuthenticationId.Equals(m.Slot(slot).AuthenticationId)) {
     var saved=b.Motion;ulong gen=b.Generation+1;
     b=new M3Body{Enabled=true,AuthenticationId=m.Slot(slot).AuthenticationId,Slot=slot,Round=m.Round,Generation=gen,InputGeneration=b.InputGeneration+1,Phase=M3Phase.Playing,Motion=saved,SimulatedSeconds=now,LastGameplayClock=now};
     if(saved.Enabled){b.Motion.BodyGeneration=gen;CancelActions(ref b.Motion);}
     s.Set(slot,b);
    }
   }
   m.Bodies=s;return !s.Equals(old);
  }
  public static Vector3 Offset(int i)=>M3RigDefinition.Center(i);
  public static Vector3 Size(int i)=>M3RigDefinition.Size(i);
  public static void Layout(ref M3Body b,Vector3 feet,Quaternion rotation,Vector3 velocity,Vector3 spin) {
   for(int i=0;i<M3RigDefinition.Count;i++)b.SetBone(i,new M3Bone{Position=feet+rotation*Offset(i),Rotation=rotation*M3RigDefinition.RestRotation(i),Velocity=velocity,AngularVelocity=i<2?spin:Vector3.zero});
  }
  public static void CancelActions(ref M1MovementSnapshot m){m.Jumping=m.Dashing=m.Sprinting=m.Crouched=false;m.Grounded=true;m.JumpElapsed=m.DashElapsed=0;m.Velocity=default;}
  // Called atomically with the single ball HP decision. HP has already been decremented.
  public static bool BeginHit(ref M0bMatchSnapshot m,int slot,ulong shot,Vector3 at,Vector3 velocity,double now) {
   if(!m.Bodies.Enabled)return false;
   var s=m.Bodies;var b=s.Body(slot);var p=s.Parameters;
   if(!b.Enabled||b.Phase!=M3Phase.Playing||b.HitShot==shot||shot==0||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   var motion=b.Motion;bool airborne=motion.Jumping||!motion.Grounded;
   Vector3 horizontal=new Vector3(velocity.x,0,velocity.z);
   if(horizontal.sqrMagnitude>.00001f)horizontal=horizontal.normalized;
   float speed=velocity.magnitude;
   b.Kick=horizontal*Mathf.Min(p.MaximumHorizontalKick,p.KnockbackPerSpeed*speed)+Vector3.up*(p.UpwardKick+p.UpwardPerSpeed*speed+(airborne?p.JumpUpwardBonus:0));
   b.Kick=Vector3.ClampMagnitude(b.Kick,p.MaximumLinearSpeed);
   b.ImpactPosition=at;b.ImpactVelocity=velocity;b.HitShot=shot;b.HitEvent++;b.Generation++;b.InputGeneration++;b.HitAt=b.PhaseAt=b.SimulatedSeconds=b.LastGameplayClock=now;
   b.Phase=m.Slot(slot).Hp<=0?M3Phase.Eliminated:M3Phase.Ragdoll;b.Deadline=now+p.RagdollSeconds;
   b.SafetyReason=M3SafetyReason.None;
   Quaternion facing=Quaternion.LookRotation(motion.Aim.sqrMagnitude>.01f?motion.Aim:Vector3.forward);
   // Velocity impulse once per accepted HitShot. No second AddForce during creation/restore.
   // Preserve locomotion momentum; apply impact torque only to the body, limbs follow joints.
   var lever=Vector3.ClampMagnitude(at-(motion.Feet+facing*Offset(0)),.65f);
   var spin=Vector3.ClampMagnitude(Vector3.Cross(lever,b.Kick)*p.Spin+Vector3.Cross(Vector3.up,horizontal)*.5f,p.MaximumAngularSpeed);
   var momentum=motion.Dashing&&motion.DashSeconds>.001f?motion.DashDirection*(motion.DashDistance/motion.DashSeconds):motion.Velocity;
   Layout(ref b,motion.Feet,facing,Vector3.ClampMagnitude(momentum+b.Kick,p.MaximumLinearSpeed),spin);
   b.Motion=motion;CancelActions(ref b.Motion);b.Motion.BodyGeneration=b.Generation;
   b.SafeFeet=m.Arena.Enabled?DodgeDislodge.M4c.M4cFloor.Safe(m.Arena,slot):CourtCenter(slot,m.Ball.Loop.Enabled?m.Ball.Loop.HalfWidth:10,m.Ball.Loop.Enabled?m.Ball.Loop.HalfDepth:6);
   s.Set(slot,b);m.Bodies=s;return true;
  }
  public static bool DueReplacement(ref M3Body b,M3Parameters p,double now) {
   if(b.Phase!=M3Phase.Ragdoll||now<b.Deadline-1e-7)return false;
   b.Generation++;b.Motion.BodyGeneration=b.Generation;b.Phase=M3Phase.Falling;b.PhaseAt=now;b.Deadline=now+p.FallingGuardSeconds;
   Layout(ref b,b.SafeFeet+Vector3.up*p.DropHeight,Quaternion.identity,Vector3.zero,Vector3.zero);return true;
  }
  public static void GettingUp(ref M3Body b,M3Parameters p,double now,M3SafetyReason reason) {
   if(reason!=M3SafetyReason.None){b.SafetyReason=reason;b.SafetyCount++;}
   b.Phase=M3Phase.GettingUp;b.PhaseAt=now;b.Deadline=now+p.GetUpSeconds;
  }
  public static bool Complete(ref M3Body b,double now) {
   if(b.Phase!=M3Phase.GettingUp||now<b.Deadline-1e-7)return false;
   b.Phase=M3Phase.Playing;b.InputGeneration++;b.PhaseAt=now;b.Deadline=0;b.Motion.Feet=b.SafeFeet;b.Motion.BodyGeneration=b.Generation;
   CancelActions(ref b.Motion);b.Motion.Height=1.8f;b.Motion.Revision++;return true;
  }
  // Rebase the gameplay clock without advancing private physics or consuming respawn progress.
  public static void FreezeClock(ref M3Snapshot s,double clock){if(!s.Enabled)return;for(int i=0;i<2;i++){var b=s.Body(i);b.LastGameplayClock=clock;s.Set(i,b);}}
  public static void Stop(ref M3Snapshot s) {
   if(!s.Enabled)return;
   for(int i=0;i<2;i++){var b=s.Body(i);if(b.Phase!=M3Phase.Stopped){b.Phase=M3Phase.Stopped;b.Generation++;b.InputGeneration++;b.Motion.BodyGeneration=b.Generation;b.Deadline=0;s.Set(i,b);}}
  }
  public static M0bMatchSnapshot TerminalView(M0bMatchSnapshot m){if(!m.Initialized||m.Phase==M0bPhase.MatchEnd)return m;m.GameplayPaused=true;m.Phase=M0bPhase.MatchEnd;Stop(ref m.Bodies);DodgeDislodge.M2.M2BallRules.Stop(ref m.Ball);DodgeDislodge.M4b.M4bRules.End(ref m.Utilities);return m;}
  public static bool InputCurrent(M0bMatchSnapshot m,int slot,ulong bodyGeneration,ulong inputGeneration)=>!m.Bodies.Enabled || (Allows(m,slot)&&m.Bodies.Body(slot).Generation==bodyGeneration&&m.Bodies.Body(slot).InputGeneration==inputGeneration);
  public static bool LiveMotion(M3Body b,M1MovementSnapshot motion,string room,string auth,ulong epoch)
   =>b.Phase==M3Phase.Playing&&motion.BodyGeneration==b.Generation&&M1MovementRules.Valid(motion,room,auth,epoch);
 }
}
