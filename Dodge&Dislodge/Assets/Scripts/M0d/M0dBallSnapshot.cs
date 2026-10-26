using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DodgeDislodge.M0d
{
    public enum M0dBallMode : byte { Absent, Attack, Free, Held }
    public enum M0dShotKind : byte { Low, High, None }
    // Embedded in MatchState: damage consumption and HP always travel in the SAME revision.
    public struct M0dBallSnapshot : INetworkSerializable, IEquatable<M0dBallSnapshot>
    {
        public DodgeDislodge.M2.M2LoopSnapshot Loop;
        public ulong ShotId, ResetGeneration, HitCount, LastHitShotId;
        public ulong LeftSequence, RightSequence, LeftClient, RightClient;
        public M0dBallMode Mode;
        public M0dShotKind Kind;
        public FixedString64Bytes ThrowerId;
        public int ThrowerSlot, LastHitSlot;
        public Vector3 Position, Velocity;
        public float LaunchSpeed;
        public bool FireActive;public double FireStillSince;
        public bool GloveApplied;public float AppliedChargeSeconds,ShotSpeedMultiplier;
        // Capture Inspector parameters per shot so a different owner uses the SAME rules.
        public float DamageCutoffSpeed, PostFloorDrag, Gravity, FloorRestitution, WallRestitution;
        public double SimulatedSeconds;
        public bool CanDamage, HasTouchedFloor, Grounded;
        public uint WallBounces;
        // Derived only from replicated lifecycle/contact state, never a replica timer.
        // A consumed attack is Free and retains its existing physical player-impact response.
        public bool HoldsHighHeight => Mode == M0dBallMode.Attack && Kind == M0dShotKind.High
            && WallBounces == 0 && !HasTouchedFloor;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Loop);
            s.SerializeValue(ref ShotId); s.SerializeValue(ref ResetGeneration);
            s.SerializeValue(ref HitCount); s.SerializeValue(ref LastHitShotId);
            s.SerializeValue(ref LeftSequence); s.SerializeValue(ref RightSequence);
            s.SerializeValue(ref LeftClient); s.SerializeValue(ref RightClient);
            s.SerializeValue(ref Mode); s.SerializeValue(ref Kind); s.SerializeValue(ref ThrowerId);
            s.SerializeValue(ref ThrowerSlot); s.SerializeValue(ref LastHitSlot);
            s.SerializeValue(ref Position); s.SerializeValue(ref Velocity); s.SerializeValue(ref LaunchSpeed);
            s.SerializeValue(ref FireStillSince);s.SerializeValue(ref FireActive);s.SerializeValue(ref GloveApplied);s.SerializeValue(ref AppliedChargeSeconds);s.SerializeValue(ref ShotSpeedMultiplier);
            s.SerializeValue(ref SimulatedSeconds); s.SerializeValue(ref CanDamage);
            s.SerializeValue(ref DamageCutoffSpeed); s.SerializeValue(ref PostFloorDrag); s.SerializeValue(ref Gravity);
            s.SerializeValue(ref FloorRestitution); s.SerializeValue(ref WallRestitution);
            s.SerializeValue(ref HasTouchedFloor); s.SerializeValue(ref Grounded); s.SerializeValue(ref WallBounces);
        }
        public bool Equals(M0dBallSnapshot b) => Loop.Equals(b.Loop) && ShotId == b.ShotId && ResetGeneration == b.ResetGeneration
            && HitCount == b.HitCount && LastHitShotId == b.LastHitShotId
            && LeftSequence == b.LeftSequence && RightSequence == b.RightSequence
            && LeftClient == b.LeftClient && RightClient == b.RightClient
            && Mode == b.Mode && Kind == b.Kind && ThrowerId.Equals(b.ThrowerId)
            && ThrowerSlot == b.ThrowerSlot && LastHitSlot == b.LastHitSlot
            && Position.Equals(b.Position) && Velocity.Equals(b.Velocity) && LaunchSpeed.Equals(b.LaunchSpeed) && FireStillSince==b.FireStillSince&& FireActive==b.FireActive&& GloveApplied==b.GloveApplied && AppliedChargeSeconds==b.AppliedChargeSeconds && ShotSpeedMultiplier==b.ShotSpeedMultiplier
            && SimulatedSeconds.Equals(b.SimulatedSeconds) && CanDamage == b.CanDamage
            && DamageCutoffSpeed.Equals(b.DamageCutoffSpeed) && PostFloorDrag.Equals(b.PostFloorDrag)
            && Gravity.Equals(b.Gravity) && FloorRestitution.Equals(b.FloorRestitution) && WallRestitution.Equals(b.WallRestitution)
            && HasTouchedFloor == b.HasTouchedFloor && Grounded == b.Grounded && WallBounces == b.WallBounces;
    }
}
