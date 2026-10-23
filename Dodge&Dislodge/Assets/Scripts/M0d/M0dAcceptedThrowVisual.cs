using Unity.Collections;
using UnityEngine;
namespace DodgeDislodge.M0d {
    // Local cache of a reliable, non-buffered cosmetic notification. Never a physics authority.
    public struct M0dAcceptedThrowVisual {
        public FixedString64Bytes Room;
        public ulong MatchGeneration,BodyGeneration,ShotId;
        public int Round,Slot;
        public M0dShotKind Kind;
        public Vector3 Aim;
        public double At;
        public float Charge01;
        public bool Valid=>ShotId>0&&Aim.sqrMagnitude>.99f;
    }
}
