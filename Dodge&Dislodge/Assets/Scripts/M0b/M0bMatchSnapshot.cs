using System;
using Unity.Collections;
using Unity.Netcode;

namespace DodgeDislodge.M0b
{
    public enum M0bPhase : byte { Waiting, Preparing, Playing, RoundEnd, MatchEnd }

    public struct M0bPlayerSlot : INetworkSerializable, IEquatable<M0bPlayerSlot>
    {
        public FixedString64Bytes AuthenticationId;
        public bool Present;
        public int Hp;
        public int Wins;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref AuthenticationId);
            serializer.SerializeValue(ref Present);
            serializer.SerializeValue(ref Hp);
            serializer.SerializeValue(ref Wins);
        }
        public bool Equals(M0bPlayerSlot other) => AuthenticationId.Equals(other.AuthenticationId)
            && Present == other.Present && Hp == other.Hp && Wins == other.Wins;
    }

    // One NetworkVariable carries a complete revision, including both slots and the clock anchors.
    public struct M0bMatchSnapshot : INetworkSerializable, IEquatable<M0bMatchSnapshot>
    {
        public FixedString64Bytes RoomId;
        public FixedString64Bytes WriterAuthenticationId;
        public M0bPlayerSlot Left;
        public M0bPlayerSlot Right;
        public int Round;
        public M0bPhase Phase;
        public double PhaseStartedAt;
        public double RoundSeconds;
        public double MatchSeconds;
        public ulong Revision;
        public DodgeDislodge.M0d.M0dBallSnapshot Ball;
        public DodgeDislodge.M3.M3Snapshot Bodies;
        public DodgeDislodge.M4a.M4aSnapshot Loop;
        public DodgeDislodge.M4b.M4bSnapshot Utilities;
        public DodgeDislodge.M4c.M4cSnapshot Arena;
        public double PresentationElapsed(double now) => MatchSeconds + (Phase == M0bPhase.RoundEnd ? PhaseAge(now) : RunningSeconds(now));
        public double PhaseAge(double now) => GameplayPaused ? FrozenPhaseSeconds : Math.Max(0, now - PhaseStartedAt);
        public bool GameplayPaused;
        public double FrozenPhaseSeconds;
        public bool Initialized => Revision != 0 && RoomId.Length != 0;
        public int FindSlot(string authenticationId) => string.IsNullOrEmpty(authenticationId) ? -1
            : Left.AuthenticationId.ToString() == authenticationId ? 0
            : Right.AuthenticationId.ToString() == authenticationId ? 1 : -1;
        public M0bPlayerSlot Slot(int index) => index == 0 ? Left : Right;
        public double RoundElapsed(double now) => RoundSeconds + RunningSeconds(now);
        public double MatchElapsed(double now) => MatchSeconds + RunningSeconds(now);
        private double RunningSeconds(double now) => Phase == M0bPhase.Playing && !GameplayPaused ? Math.Max(0, now - PhaseStartedAt) : 0;
        public double PhaseDuration => Phase == M0bPhase.Preparing || Phase == M0bPhase.RoundEnd ? 3
            : Phase == M0bPhase.Playing && !Loop.Enabled ? 140 : 0;
        public double PhaseRemaining(double now) => PhaseDuration == 0 ? 0
            : Math.Max(0, PhaseDuration - (Phase == M0bPhase.Playing ? RoundElapsed(now) : (GameplayPaused ? FrozenPhaseSeconds : Math.Max(0, now - PhaseStartedAt))));
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref RoomId);
            serializer.SerializeValue(ref WriterAuthenticationId);
            serializer.SerializeValue(ref Left);
            serializer.SerializeValue(ref Right);
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Phase);
            serializer.SerializeValue(ref PhaseStartedAt);
            serializer.SerializeValue(ref RoundSeconds);
            serializer.SerializeValue(ref MatchSeconds);
            serializer.SerializeValue(ref Revision);
            serializer.SerializeValue(ref GameplayPaused);
            serializer.SerializeValue(ref FrozenPhaseSeconds);
            serializer.SerializeValue(ref Ball);
            serializer.SerializeValue(ref Bodies);
            serializer.SerializeValue(ref Loop);
            serializer.SerializeValue(ref Utilities);serializer.SerializeValue(ref Arena);
        }
        public bool Equals(M0bMatchSnapshot other) => RoomId.Equals(other.RoomId)
            && WriterAuthenticationId.Equals(other.WriterAuthenticationId) && Left.Equals(other.Left)
            && Right.Equals(other.Right) && Round == other.Round && Phase == other.Phase
            && PhaseStartedAt.Equals(other.PhaseStartedAt) && RoundSeconds.Equals(other.RoundSeconds)
            && MatchSeconds.Equals(other.MatchSeconds) && Revision == other.Revision
            && GameplayPaused == other.GameplayPaused && FrozenPhaseSeconds.Equals(other.FrozenPhaseSeconds) && Ball.Equals(other.Ball) && Bodies.Equals(other.Bodies) && Loop.Equals(other.Loop) && Utilities.Equals(other.Utilities) && Arena.Equals(other.Arena);
    }

    // Revision comparison is also useful to consumers beyond the current NetworkVariable transport.
    public sealed class M0bSnapshotView
    {
        public M0bMatchSnapshot Current { get; private set; }
        public bool Accept(M0bMatchSnapshot incoming, string roomId)
        {
            if (!incoming.Initialized || incoming.RoomId.ToString() != roomId) return false;
            if (Current.RoomId.Equals(incoming.RoomId) && incoming.Revision <= Current.Revision) return false;
            Current = incoming;
            return true;
        }
        public void Clear() => Current = default;
    }
}
