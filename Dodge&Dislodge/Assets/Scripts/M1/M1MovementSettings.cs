using UnityEngine;
namespace DodgeDislodge.M1
{
    [CreateAssetMenu(menuName="Dodge & Dislodge/M1 Movement settings")]
    public sealed class M1MovementSettings : ScriptableObject
    {
        [Min(0)] public float WalkSpeed=4.5f, SprintSpeed=7, CrouchSpeed=2.2f;
        [Min(0.01f)] public float StaminaCapacity=3, StaminaRefillSeconds=6, StaminaDelay=1;
        [Min(0.01f)] public float StandingHeight=1.8f, CrouchingHeight=0.8f, Radius=0.35f;
        [Min(0.01f)] public float JumpHeight=1.4f, JumpSeconds=1;
        [Min(0.01f)] public float DashDistance=2.5f, DashSeconds=0.15f, DashCooldown=3;
        public float CourtHalfWidth=10, CourtHalfDepth=6;
        [Range(0.002f,0.02f)] public float MaxStep=1f/120;
    }
}
