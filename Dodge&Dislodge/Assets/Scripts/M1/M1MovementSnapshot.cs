using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
namespace DodgeDislodge.M1
{
    // Root position is the FEET. Collider center is Feet + Height/2, never a floor-height guess.
    public struct M1MovementSnapshot : INetworkSerializable, IEquatable<M1MovementSnapshot>
    {
        public bool Enabled, Grounded, Jumping, Dashing, Sprinting, SprintExhausted;
        public M1CrouchState Crouch;
        public bool Crouched
        {
            get => Crouch.FullyCrouched;
            // Used by legacy fixture/setup code. Gameplay transitions always use M1CrouchRules.
            set
            {
                Crouch = default;
                if (value)
                {
                    Crouch.Phase=M1CrouchPhase.Crouched;Crouch.Progress=1;Crouch.Held=true;
                }
            }
        }
        public FixedString64Bytes RoomId, AuthenticationId;
        public ulong Epoch, Revision, BodyGeneration, UtilityStopId;
        public Vector3 Feet, Velocity, Aim, DashDirection;
        public float Height, Radius, Stamina, StaminaWait, JumpElapsed, DashElapsed, DashCooldown;
        public float JumpHeight, JumpSeconds, DashDistance, DashSeconds; // captured at action start
        public bool CanThrow => Enabled && Grounded && !Jumping && !Dashing && !Sprinting;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T:IReaderWriter
        {
            s.SerializeValue(ref Enabled);s.SerializeValue(ref Grounded);Crouch.NetworkSerialize(s);
            s.SerializeValue(ref Jumping);s.SerializeValue(ref Dashing);s.SerializeValue(ref Sprinting);s.SerializeValue(ref SprintExhausted);
            s.SerializeValue(ref RoomId);s.SerializeValue(ref AuthenticationId);s.SerializeValue(ref Epoch);s.SerializeValue(ref Revision);s.SerializeValue(ref BodyGeneration);s.SerializeValue(ref UtilityStopId);
            s.SerializeValue(ref Feet);s.SerializeValue(ref Velocity);s.SerializeValue(ref Aim);s.SerializeValue(ref DashDirection);
            s.SerializeValue(ref Height);s.SerializeValue(ref Radius);s.SerializeValue(ref Stamina);s.SerializeValue(ref StaminaWait);
            s.SerializeValue(ref JumpElapsed);s.SerializeValue(ref DashElapsed);s.SerializeValue(ref DashCooldown);
            s.SerializeValue(ref JumpHeight);s.SerializeValue(ref JumpSeconds);s.SerializeValue(ref DashDistance);s.SerializeValue(ref DashSeconds);
        }
        public bool Equals(M1MovementSnapshot b) => Enabled==b.Enabled && Grounded==b.Grounded && Crouch.Equals(b.Crouch)
            && Jumping==b.Jumping && Dashing==b.Dashing && Sprinting==b.Sprinting && SprintExhausted==b.SprintExhausted
            && RoomId.Equals(b.RoomId) && AuthenticationId.Equals(b.AuthenticationId) && Epoch==b.Epoch && Revision==b.Revision && BodyGeneration==b.BodyGeneration && UtilityStopId==b.UtilityStopId
            && Feet.Equals(b.Feet) && Velocity.Equals(b.Velocity) && Aim.Equals(b.Aim) && DashDirection.Equals(b.DashDirection)
            && Height==b.Height && Radius==b.Radius && Stamina==b.Stamina && StaminaWait==b.StaminaWait
            && JumpElapsed==b.JumpElapsed && DashElapsed==b.DashElapsed && DashCooldown==b.DashCooldown
            && JumpHeight==b.JumpHeight && JumpSeconds==b.JumpSeconds && DashDistance==b.DashDistance && DashSeconds==b.DashSeconds;
    }
    public struct M1MovementInput
    {
        public Vector3 Direction, Aim;
        public bool Sprint, Crouch, JumpPressed, DashPressed, Charging, ImmediateAim;
    }
}
