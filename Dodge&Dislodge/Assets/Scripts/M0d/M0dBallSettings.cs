using UnityEngine;

namespace DodgeDislodge.M0d
{
    [CreateAssetMenu(menuName = "Dodge & Dislodge/M0d Ball parameters")]
    public sealed class M0dBallSettings : ScriptableObject
    {
        [Header("Meters / seconds. Capsule geometry matches the M0a primitive.")]
        [Min(0.01f)] public float Diameter = 0.3f;
        [Tooltip("World-space launch center height. HIGH stays level until first wall; LOW uses gravity immediately.")]
        public float LowHeight = 0.45f, HighHeight = 1.6f;
        public float SlowSpeed = 12, FastSpeed = 22;
        public float CapsuleRadius = 0.5f, CapsuleHeight = 2;
        public float CourtHalfWidth = 10, CourtHalfDepth = 6;
        [Header("Authority integration / contacts and damage")]
        [Range(0.002f, 0.02f)] public float MaxStep = 1f / 120;
        [Range(0.01f, 0.1f)] public float PublishSeconds = 0.02f;
        public float Gravity = 9.81f;
        [Tooltip("Floor and capsule bounce only. Walls use WallRestitution.")]
        [Range(0, 1)] public float Restitution = 0.45f;
        [Range(0, 1)] public float WallRestitution = 1;
        [Tooltip("Damage is consumed at or below this speed, ONLY after a real floor contact.")]
        [Min(0)] public float DamageCutoffSpeed = 8;
        [Tooltip("Exponential velocity damping per second after first floor contact, including later hops.")]
        [Min(0)] public float FloorDrag = 0.8f;
        [Header("Replica display only: no prediction / no hit decisions")]
        [Range(0, 0.2f)] public float InterpolationSeconds = 0.08f;
        public Material BallMaterial, ShadowMaterial;
        public float Radius => Diameter * 0.5f;
    }
}
