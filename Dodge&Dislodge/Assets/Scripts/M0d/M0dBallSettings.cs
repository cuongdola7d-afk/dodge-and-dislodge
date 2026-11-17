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
        [Tooltip("HIGH launch height reduction at full crouch. Sampled once at release; independent of held grip.")]
        [Min(0)] public float HighCrouchDrop = .57f;
        public float SlowSpeed = 12, FastSpeed = 22;
        [Header("Presentation decision only; no physics changes")]
        [Min(0)] public float FireLaunchSpeed=27f;
        [Min(0)] public float FireStopSpeed=.01f,FireStopSeconds=.12f;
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
        [Tooltip("Presentation only. One unit-diameter mesh, scaled once by Diameter. No physics components.")]
        public GameObject BallVisualPrefab;
        [Tooltip("Presentation only (lần sửa 015). When set, replaces every material of the instantiated ball visual. Leave empty for the prefab's own material.")]
        public Material BallVisualMaterialOverride;
        [Header("Held pose only; does not change launch points or collision geometry")]
        public bool UseCharacterGrip;
        [Tooltip("Right / up / forward from feet, in aim space. Same for LOW and HIGH.")]
        public Vector3 CharacterGripOffset = new Vector3(.48f, 1.1f, .54f);
        public float CharacterGripCrouchDrop = .57f;
        public float Radius => Diameter * 0.5f;
    }
}
