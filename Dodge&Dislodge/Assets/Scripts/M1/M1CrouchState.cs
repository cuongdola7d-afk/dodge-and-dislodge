using System;
using Unity.Netcode;

namespace DodgeDislodge.M1
{
    public enum M1CrouchPhase : byte { Standing, EnteringCrouch, Crouched, ExitingCrouch }

    // One movement-owner progress value drives phase, capsule and presentation.
    public struct M1CrouchState : INetworkSerializable, IEquatable<M1CrouchState>
    {
        public M1CrouchPhase Phase;
        public bool Held;
        public float Progress, EnterSeconds, ExitSeconds;
        public double SampleSeconds, AcceptedAt, CompletedAt, ReleasedAt;
        public bool FullyCrouched => Phase == M1CrouchPhase.Crouched && Progress == 1;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Phase); serializer.SerializeValue(ref Held);
            serializer.SerializeValue(ref Progress); serializer.SerializeValue(ref EnterSeconds); serializer.SerializeValue(ref ExitSeconds);
            serializer.SerializeValue(ref SampleSeconds); serializer.SerializeValue(ref AcceptedAt);
            serializer.SerializeValue(ref CompletedAt); serializer.SerializeValue(ref ReleasedAt);
        }
        public bool Equals(M1CrouchState other) => Phase == other.Phase && Held == other.Held && Progress == other.Progress
            && EnterSeconds == other.EnterSeconds && ExitSeconds == other.ExitSeconds && SampleSeconds == other.SampleSeconds
            && AcceptedAt == other.AcceptedAt && CompletedAt == other.CompletedAt && ReleasedAt == other.ReleasedAt;
    }
}
