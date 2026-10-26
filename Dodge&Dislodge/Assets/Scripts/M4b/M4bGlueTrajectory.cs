using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.M4b {
 // Shared by authority, private preview and public flight. No collision queries.
 public static class M4bGlueTrajectory {
  public static Vector3 HoldOffset(float crouch)=>new Vector3(.57f,1.48f-.57f*Mathf.SmoothStep(0,1,Mathf.Clamp01(crouch)),.50f);
  public static Vector3 GloveOffset=>Resources.Load<DodgeDislodge.M1.M1GloveVisualSettings>("GloveVisualSettings")?.GlueLaunchOffset??new Vector3(0,.05f,.025f);
  public static Quaternion Rotation(Vector3 aim,float spin=0)=>Quaternion.LookRotation(aim.sqrMagnitude>.001f?aim.normalized:Vector3.forward)*Quaternion.Euler(-12,180+spin,0);
  public static Vector3 Start(M1MovementSnapshot motion,bool glove=false){var aim=motion.Aim;aim.y=0;return motion.Feet+Quaternion.LookRotation(aim.sqrMagnitude>.001f?aim.normalized:Vector3.forward)*(HoldOffset(motion.Crouch.Progress)+(glove?GloveOffset:Vector3.zero));}
  public static void Configure(ref M4bZone z,M4bParameters p){float distance=Vector3.Distance(z.Start,z.Center);z.ArcHeight=Mathf.Clamp((p.GlueArcBase>0?p.GlueArcBase:.7f)+distance*(p.GlueArcPerMeter>0?p.GlueArcPerMeter:.10f),.1f,p.GlueArcMax>0?p.GlueArcMax:2.4f);z.FlightSeconds=Mathf.Clamp(distance/Mathf.Max(1,p.GlueFlightSpeed>0?p.GlueFlightSpeed:15),p.GlueFlightMin>0?p.GlueFlightMin:.45f,p.GlueFlightMax>0?p.GlueFlightMax:1.6f);z.ImpactAt=z.ReleaseAt+z.FlightSeconds;z.ExpiresAt=z.ImpactAt+p.GlueSeconds;}
  public static Vector3 Evaluate(M4bZone z,float t){t=Mathf.Clamp01(t);return Vector3.Lerp(z.Start,z.Center,t)+Vector3.up*(4*z.ArcHeight*t*(1-t));}
  public static Vector3 At(M4bZone z,double clock)=>Evaluate(z,(float)((clock-z.ReleaseAt)/Mathf.Max(.001f,z.FlightSeconds)));
 }
}
