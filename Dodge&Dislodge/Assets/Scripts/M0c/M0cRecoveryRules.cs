using System;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;

namespace DodgeDislodge.M0c
{
    public enum M0cRecoveryStage : byte { Running, Reconnecting, ResumeCountdown, Finished }
    public enum M0cEndReason : byte { None, ReconnectTimeout, VoluntaryLeave, BothDisconnectedCancelled }
    public struct M0cPeerLease : INetworkSerializable, IEquatable<M0cPeerLease>
    {
        public double SeenAt;
        public ulong ClientId, AckEpoch;
        public Vector3 Position;
        public Quaternion Rotation;
        public bool HasPose;
        public DodgeDislodge.M1.M1MovementSnapshot Motion;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref SeenAt); s.SerializeValue(ref ClientId); s.SerializeValue(ref AckEpoch);
            s.SerializeValue(ref Position); s.SerializeValue(ref Rotation); s.SerializeValue(ref HasPose); s.SerializeValue(ref Motion);
        }
        public bool Equals(M0cPeerLease o) => SeenAt == o.SeenAt && ClientId == o.ClientId
            && AckEpoch == o.AckEpoch && Position.Equals(o.Position) && Rotation.Equals(o.Rotation) && HasPose == o.HasPose && Motion.Equals(o.Motion);
    }
    public struct M0cRecoverySnapshot : INetworkSerializable, IEquatable<M0cRecoverySnapshot>
    {
        public FixedString64Bytes RoomId;
        public M0cRecoveryStage Stage;
        public M0cEndReason EndReason;
        public M0cPeerLease Left, Right;
        public ulong Epoch, Revision, FrozenMatchRevision;
        public double Deadline, ResumeAt, PulseAt;
        public int MissingMask, WinnerSlot; // winner -1 for cancellation; identity is in M0b slots.
        public bool Armed;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref RoomId); s.SerializeValue(ref Stage); s.SerializeValue(ref EndReason); s.SerializeValue(ref Left); s.SerializeValue(ref Right);
            s.SerializeValue(ref Epoch); s.SerializeValue(ref Revision); s.SerializeValue(ref FrozenMatchRevision);
            s.SerializeValue(ref Deadline); s.SerializeValue(ref ResumeAt); s.SerializeValue(ref PulseAt);
            s.SerializeValue(ref MissingMask); s.SerializeValue(ref WinnerSlot); s.SerializeValue(ref Armed);
        }
        public bool Equals(M0cRecoverySnapshot o) => RoomId.Equals(o.RoomId) && Stage == o.Stage && EndReason == o.EndReason && Left.Equals(o.Left)
            && Right.Equals(o.Right) && Epoch == o.Epoch && Revision == o.Revision && FrozenMatchRevision == o.FrozenMatchRevision
            && Deadline == o.Deadline && ResumeAt == o.ResumeAt && PulseAt == o.PulseAt && MissingMask == o.MissingMask
            && WinnerSlot == o.WinnerSlot && Armed == o.Armed;
        public M0cPeerLease Peer(int slot) => slot == 0 ? Left : Right;
    }

    // Pure transition rules. Deadlines are absolute on the shared network timeline, never owner-local uptimes.
    public static class M0cRecoveryRules
    {
        public static double AdvanceClock(double anchor,double lastRealtime,double realtime,double networkSample,bool adoptNetwork) {
            double current=anchor+Math.Max(0,realtime-lastRealtime);
            return adoptNetwork?Math.Max(current,networkSample):current;
        }
        public const double ReconnectSeconds = 15, ResumeSeconds = 3, LeaseSeconds = 2;
        public static bool MatchesHeldIdentity(DodgeDislodge.M0b.M0bMatchSnapshot held, DodgeDislodge.M0b.M0bMatchSnapshot candidate) =>
            held.Initialized && candidate.RoomId.Equals(held.RoomId) && candidate.Revision >= held.Revision
            && (!held.Loop.Enabled || candidate.Loop.MatchGeneration==held.Loop.MatchGeneration && candidate.Round==held.Round)
            && candidate.Left.AuthenticationId.Equals(held.Left.AuthenticationId)
            && candidate.Right.AuthenticationId.Equals(held.Right.AuthenticationId);
        // A departing writer can hold a revision never flushed on an NGO network tick.
        // Only a bound NEW writer and NEW recovery epoch may supersede that provisional minimum.
        public static bool MatchesTakeoverCheckpoint(DodgeDislodge.M0b.M0bMatchSnapshot held,
            DodgeDislodge.M0b.M0bMatchSnapshot candidate, ulong heldEpoch, M0cRecoverySnapshot lease, bool boundWriter) =>
            boundWriter && held.Initialized && candidate.Initialized && lease.Armed
            && lease.RoomId.Equals(held.RoomId) && candidate.RoomId.Equals(held.RoomId)
            && (!held.Loop.Enabled || candidate.Loop.MatchGeneration==held.Loop.MatchGeneration && candidate.Round==held.Round)
            && candidate.Left.AuthenticationId.Equals(held.Left.AuthenticationId)
            && candidate.Right.AuthenticationId.Equals(held.Right.AuthenticationId)
            && !candidate.WriterAuthenticationId.Equals(held.WriterAuthenticationId)
            && candidate.FindSlot(candidate.WriterAuthenticationId.ToString())>=0
            && lease.Epoch>heldEpoch && lease.FrozenMatchRevision>0 && candidate.Revision>=lease.FrozenMatchRevision;
        // SDK/Lobby membership is not a recovery handshake. Require the current NGO client,
        // a restored pose and the authority's ACK for the current frozen snapshot/epoch.
        public static bool Restored(M0cRecoverySnapshot s, int slot, ulong client, ulong revision, double now)
        {
            if (slot < 0 || slot > 1 || s.Epoch == 0 || s.FrozenMatchRevision == 0
                || revision < s.FrozenMatchRevision || s.Stage == M0cRecoveryStage.Finished) return false;
            var peer = s.Peer(slot);
            return peer.ClientId == client && peer.HasPose && peer.AckEpoch == s.Epoch
                && now - peer.SeenAt < LeaseSeconds
                && (s.Stage != M0cRecoveryStage.Reconnecting || now < s.Deadline);
        }
        public static int Missing(M0cRecoverySnapshot s, double now) =>
            (now - s.Left.SeenAt >= LeaseSeconds ? 1 : 0) | (now - s.Right.SeenAt >= LeaseSeconds ? 2 : 0);
        public static bool Tick(ref M0cRecoverySnapshot s, double now, bool active)
        {
            var old = s;
            if (!s.Armed || !active || s.Stage == M0cRecoveryStage.Finished) return false;
            int missing = Missing(s, now);
            if (s.Stage == M0cRecoveryStage.Running && missing != 0)
            {
                double detected = now;
                if ((missing & 1) != 0) detected = Math.Min(detected, s.Left.SeenAt + LeaseSeconds);
                if ((missing & 2) != 0) detected = Math.Min(detected, s.Right.SeenAt + LeaseSeconds);
                Pause(ref s, detected + ReconnectSeconds, missing);
            }
            if (s.Stage == M0cRecoveryStage.ResumeCountdown)
            {
                if (missing != 0) Pause(ref s, now + ReconnectSeconds, missing); // A new interruption, a new epoch.
                else if (now >= s.ResumeAt) { s.Stage = M0cRecoveryStage.Running; s.MissingMask = 0; }
            }
            if (s.Stage == M0cRecoveryStage.Reconnecting)
            {
                s.MissingMask |= missing;
                if (now >= s.Deadline)
                {
                    // Both absent in the authoritative snapshot at expiry means cancel, never guess a winner.
                    int unready = missing | (s.Left.AckEpoch != s.Epoch ? 1 : 0) | (s.Right.AckEpoch != s.Epoch ? 2 : 0);
                    End(ref s, unready == 3 ? M0cEndReason.BothDisconnectedCancelled : M0cEndReason.ReconnectTimeout,
                        unready == 1 ? 1 : unready == 2 ? 0 : -1);
                }
                else if (missing == 0 && s.Left.AckEpoch == s.Epoch && s.Right.AckEpoch == s.Epoch)
                {
                    s.Stage = M0cRecoveryStage.ResumeCountdown;
                    s.ResumeAt = now + ResumeSeconds;
                }
            }
            if (s.Equals(old)) return false;
            s.Revision++;
            return true;
        }
        private static void Pause(ref M0cRecoverySnapshot s, double deadline, int missing)
        {
            s.Stage = M0cRecoveryStage.Reconnecting;
            s.Epoch++;
            s.Deadline = deadline;
            s.ResumeAt = 0;
            s.MissingMask = missing;
            s.Left.AckEpoch = s.Right.AckEpoch = 0;
        }
        public static void End(ref M0cRecoverySnapshot s, M0cEndReason reason, int winner)
        {
            s.Stage = M0cRecoveryStage.Finished; s.EndReason = reason; s.WinnerSlot = winner; s.Revision++;
        }
        public static bool Pulse(ref M0cRecoverySnapshot s, int slot, ulong client, ulong ack, double now,
            Vector3 position, Quaternion rotation)
        {
            if (slot < 0 || slot > 1 || s.Stage == M0cRecoveryStage.Finished) return false;
            var peer = s.Peer(slot);
            peer.ClientId = client; peer.SeenAt = now;
            if (s.Stage == M0cRecoveryStage.Reconnecting || s.Stage == M0cRecoveryStage.ResumeCountdown)
            {
                // Old callbacks/heartbeats cannot acknowledge a newer pause.
                if (ack == s.Epoch && now < s.Deadline) peer.AckEpoch = ack;
            }
            else { peer.Position = position; peer.Rotation = rotation; peer.HasPose = true; }
            if (slot == 0) s.Left = peer; else s.Right = peer;
            return true;
        }
    }

    // Common pause contract: network/realtime continue; gameplay modules use this gate and gameplay delta.
    public interface IM0cPausable { void SetGameplayPaused(bool paused); }
    public static class M0cGameplayGate
    {
        public static bool Allows(bool connected, bool snapshotReady, bool snapshotPaused, bool recovering, bool finished) =>
            connected && snapshotReady && !snapshotPaused && !recovering && !finished;
    }
}
