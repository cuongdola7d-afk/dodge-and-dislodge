using UnityEngine;
namespace DodgeDislodge.M4b {
 [CreateAssetMenu(menuName="Dodge & Dislodge/M4b utility settings")]
 public sealed class M4bSettings:ScriptableObject {
 [Min(.1f)]public float SpawnSeconds=20,Lifetime=30,DroppedLifetime=15,PickupRange=1.2f,ItemRadius=.25f,SpawnInset=.8f;
 [Range(1,64)]public int SpawnAttempts=24;
 [Min(1)]public float GloveMultiplier=1.3f;[Min(.05f)]public float GloveChargeSeconds=.5f;
 [Min(.1f)]public float GlueRadius=2,GlueSeconds=5,HealSeconds=2.5f;
 [Range(.1f,1)]public float GlueSpeedMultiplier=.5f;
 public M4bParameters Capture(float width,float depth)=>new M4bParameters{SpawnSeconds=Mathf.Max(.1f,SpawnSeconds),Lifetime=Mathf.Max(.1f,Lifetime),DroppedLifetime=Mathf.Max(.1f,DroppedLifetime),PickupRange=PickupRange,ItemRadius=ItemRadius,Inset=SpawnInset,Attempts=Mathf.Clamp(SpawnAttempts,1,64),GloveMultiplier=GloveMultiplier,GloveCharge=GloveChargeSeconds,GlueRadius=GlueRadius,GlueSeconds=GlueSeconds,GlueSlow=GlueSpeedMultiplier,HealSeconds=HealSeconds,HalfWidth=width,HalfDepth=depth};
 }
}
