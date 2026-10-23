using System;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.M3 {
 public static class M3Simulation {
  public static void Advance(ref M3Body b,M3Parameters p,M1MovementSettings movement,ref M3PhysicsRig rig,float duration,float width,float depth,Material material,bool paused,DodgeDislodge.M4c.M4cSnapshot arena=default) {
   if(paused||b.Phase==M3Phase.Playing||b.Phase==M3Phase.Stopped||duration<=0)return;
   float remaining=duration;
   while(remaining>1e-7f) {
    if(arena.Enabled)rig.SetFloor(arena.InitialWidth,arena.InitialDepth);
    // Retarget only a replacement falling body after safe bounds change, before it lands.
    // Preserve every vertical pose/velocity, generation and deadline; ragdoll stays physical.
    if(arena.Enabled&&b.Phase==M3Phase.Falling&&!M4c.M4cFloor.Contains(arena,b.Torso.Position)){
     Vector3 shift=b.SafeFeet-b.Torso.Position;shift.y=0;
     for(int i=0;i<M3RigDefinition.Count;i++){var bone=b.Bone(i);bone.Position+=shift;b.SetBone(i,bone);}rig.Load(b);
     Trace(b,"replacement safe landing retarget after zone shrink");
    }
    float dt=Mathf.Min(p.PhysicsStep,remaining);
    if(b.Phase==M3Phase.Ragdoll||b.Phase==M3Phase.Falling||b.Phase==M3Phase.GettingUp)
     dt=(float)Math.Min(dt,Math.Max(1e-6,b.Deadline-b.SimulatedSeconds));
    bool dynamic=b.Phase==M3Phase.Ragdoll||b.Phase==M3Phase.Falling||b.Phase==M3Phase.Eliminated;
    rig.SetDynamic(dynamic,b);if(dynamic)rig.Step(ref b,p,dt);
    var held=b.Motion;if(held.Enabled){M1MovementRules.Step(ref held,movement,new M1MovementInput{Aim=held.Aim},dt,b.Slot,false);b.Motion=held;}
    b.SimulatedSeconds+=dt;b.LastGameplayClock+=dt;remaining-=dt;
    if(M3Rules.DueReplacement(ref b,p,b.SimulatedSeconds)){
     rig.Dispose();rig=new M3PhysicsRig(b,p,width,depth,material,true);Trace(b,"replacement: old corpse removed, physical fall begins");
    }
    if(b.Phase==M3Phase.Falling) {
     bool invalid=!Finite(b),outside=Outside(b,width,depth);
     var reason=invalid?M3SafetyReason.InvalidPhysics:outside?M3SafetyReason.OutsideCourt:b.SimulatedSeconds>=b.Deadline?M3SafetyReason.FallStuck:M3SafetyReason.None;
     if(reason!=M3SafetyReason.None || (b.SimulatedSeconds-b.PhaseAt>.1&&rig.Landed)){
      M3Rules.GettingUp(ref b,p,b.SimulatedSeconds,reason);rig.SetDynamic(false,b);Trace(b,reason==M3SafetyReason.None?"landed":"SAFETY recovery "+reason);
     }
    }
    if(b.Phase==M3Phase.GettingUp){
     if(!Finite(b)||b.SimulatedSeconds>=b.PhaseAt+p.GetUpGuardSeconds){b.SafetyReason=M3SafetyReason.GetUpStuck;b.SafetyCount++;Trace(b,"SAFETY get-up guard");}
     rig.GetUp(ref b,Mathf.Clamp01((float)((b.SimulatedSeconds-b.PhaseAt)/p.GetUpSeconds)));
     if(M3Rules.Complete(ref b,b.SimulatedSeconds)){b.Motion.Height=movement.StandingHeight;Trace(b,"control returned; protection ends immediately");break;}
    }
   }
  }
  private static bool Finite(M3Body b){for(int i=0;i<M3RigDefinition.Count;i++)if(!M0d.M0dBallRules.Finite(b.Bone(i).Position)||!M0d.M0dBallRules.Finite(b.Bone(i).Velocity))return false;return true;}
  private static bool Outside(M3Body b,float w,float d){var root=b.Torso.Position;return root.y<-.3f||root.y>20||root.z<-d||root.z>d||root.x<(b.Slot==0?-w:0)||root.x>(b.Slot==0?0:w);}
  private static void Trace(M3Body b,string why)=>Debug.Log($"[M3] slot={b.Slot} gen={b.Generation} shot={b.HitShot} phase={b.Phase} game={b.SimulatedSeconds:F3} {why}");
 }
}
