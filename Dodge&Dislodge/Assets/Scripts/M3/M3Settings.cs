using UnityEngine;
namespace DodgeDislodge.M3 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/M3 body settings")]
 public sealed class M3Settings:ScriptableObject {
  [Min(.1f)] public float RagdollSeconds=2.5f,DropHeight=4.5f,GetUpSeconds=1.05f;
  [Min(.1f)] public float FallingGuardSeconds=1.8f,GetUpGuardSeconds=1.5f;
  [Min(0)] public float KnockbackPerSpeed=.34f,MaximumHorizontalKick=8,UpwardKick=1.4f,UpwardPerSpeed=.035f,JumpUpwardBonus=.35f,Spin=1.8f;
  [Min(.1f)] public float MaximumLinearSpeed=12,MaximumAngularSpeed=8;
  [Min(.001f)] public float PhysicsStep=1f/120,PublishSeconds=.05f;
 }
}
