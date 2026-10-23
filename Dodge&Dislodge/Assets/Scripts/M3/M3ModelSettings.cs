using UnityEngine;
namespace DodgeDislodge.M3 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Male ragdoll presentation")]
 public sealed class M3ModelSettings:ScriptableObject {
  public bool Enabled=true;
  public GameObject Prefab;
  [Min(0)]public float HitBlendSeconds=.10f,PhaseBlendSeconds=.12f,ReturnBlendSeconds=.12f;
  [Range(0,15)]public float HeadTiltDegrees=6;
  [Range(0,90)]public float ArmSwingDegrees=75,LegSwingDegrees=55;
  [Range(0,60)]public float ElbowBendDegrees=25,KneeBendDegrees=28;
  [Range(0,80)]public float RecoverKneeDegrees=65;
  [Range(0,.2f)]public float RecoverHipDrop=.10f;
  [Min(0)]public float GroundClearance=.015f;
  [Min(.05f)]public float StunHaloLift=.18f;
  [Min(0)]public float StunOrbitDegreesPerSecond=95;
 }
}
