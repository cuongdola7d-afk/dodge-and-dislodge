using UnityEngine;
namespace DodgeDislodge.M3 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/M3 body settings")]
 public sealed class M3Settings:ScriptableObject {
  [Min(.1f)] public float RagdollSeconds=2.5f,DropHeight=4.5f,GetUpSeconds=1.05f;
  [Min(.1f)] public float FallingGuardSeconds=1.8f,GetUpGuardSeconds=1.5f;
  [Min(0)] public float KnockbackPerSpeed=.3f,MaximumHorizontalKick=8,UpwardKick=2,UpwardPerSpeed=.06f,JumpUpwardBonus=2.5f,Spin=3;
  [Min(.1f)] public float MaximumLinearSpeed=12,MaximumAngularSpeed=8;
  [Min(.001f)] public float PhysicsStep=1f/120,PublishSeconds=.05f;
 }
}
