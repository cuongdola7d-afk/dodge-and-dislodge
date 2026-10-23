using System;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.M3 {
 public enum M3Phase:byte {Playing,Ragdoll,Falling,GettingUp,Eliminated,Stopped}
 public enum M3SafetyReason:byte {None,OutsideCourt,FallStuck,GetUpStuck,InvalidPhysics}
 [Serializable] public struct M3Bone:INetworkSerializable,IEquatable<M3Bone> {
  public Vector3 Position,Velocity,AngularVelocity;public Quaternion Rotation;
  public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter {s.SerializeValue(ref Position);s.SerializeValue(ref Rotation);s.SerializeValue(ref Velocity);s.SerializeValue(ref AngularVelocity);}
  public bool Equals(M3Bone b)=>Position.Equals(b.Position)&&Rotation.Equals(b.Rotation)&&Velocity.Equals(b.Velocity)&&AngularVelocity.Equals(b.AngularVelocity);
 }
 public struct M3Parameters:INetworkSerializable,IEquatable<M3Parameters> {
  public float RagdollSeconds,DropHeight,GetUpSeconds,FallingGuardSeconds,GetUpGuardSeconds,KnockbackPerSpeed,MaximumHorizontalKick,UpwardKick,UpwardPerSpeed,JumpUpwardBonus,Spin,MaximumLinearSpeed,MaximumAngularSpeed,PhysicsStep,PublishSeconds;
  public static M3Parameters From(M3Settings s)=>new M3Parameters {RagdollSeconds=s.RagdollSeconds,DropHeight=s.DropHeight,GetUpSeconds=s.GetUpSeconds,FallingGuardSeconds=s.FallingGuardSeconds,GetUpGuardSeconds=s.GetUpGuardSeconds,KnockbackPerSpeed=s.KnockbackPerSpeed,MaximumHorizontalKick=s.MaximumHorizontalKick,UpwardKick=s.UpwardKick,UpwardPerSpeed=s.UpwardPerSpeed,JumpUpwardBonus=s.JumpUpwardBonus,Spin=s.Spin,MaximumLinearSpeed=s.MaximumLinearSpeed,MaximumAngularSpeed=s.MaximumAngularSpeed,PhysicsStep=s.PhysicsStep,PublishSeconds=s.PublishSeconds};
  public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter {
   s.SerializeValue(ref RagdollSeconds);s.SerializeValue(ref DropHeight);s.SerializeValue(ref GetUpSeconds);s.SerializeValue(ref FallingGuardSeconds);s.SerializeValue(ref GetUpGuardSeconds);
   s.SerializeValue(ref KnockbackPerSpeed);s.SerializeValue(ref MaximumHorizontalKick);s.SerializeValue(ref UpwardKick);s.SerializeValue(ref UpwardPerSpeed);s.SerializeValue(ref JumpUpwardBonus);s.SerializeValue(ref Spin);
   s.SerializeValue(ref MaximumLinearSpeed);s.SerializeValue(ref MaximumAngularSpeed);s.SerializeValue(ref PhysicsStep);s.SerializeValue(ref PublishSeconds);
  }
  public bool Equals(M3Parameters b)=>RagdollSeconds==b.RagdollSeconds&&DropHeight==b.DropHeight&&GetUpSeconds==b.GetUpSeconds&&FallingGuardSeconds==b.FallingGuardSeconds&&GetUpGuardSeconds==b.GetUpGuardSeconds&&KnockbackPerSpeed==b.KnockbackPerSpeed&&MaximumHorizontalKick==b.MaximumHorizontalKick&&UpwardKick==b.UpwardKick&&UpwardPerSpeed==b.UpwardPerSpeed&&JumpUpwardBonus==b.JumpUpwardBonus&&Spin==b.Spin&&MaximumLinearSpeed==b.MaximumLinearSpeed&&MaximumAngularSpeed==b.MaximumAngularSpeed&&PhysicsStep==b.PhysicsStep&&PublishSeconds==b.PublishSeconds;
 }
 public struct M3Body:INetworkSerializable,IEquatable<M3Body> {
  public bool Enabled;public FixedString64Bytes AuthenticationId;public int Slot,Round;public ulong Generation,HitShot,HitEvent,InputGeneration;
  public M3Phase Phase;public M3SafetyReason SafetyReason;public uint SafetyCount;
  public double HitAt,PhaseAt,Deadline,SimulatedSeconds,LastGameplayClock;public Vector3 ImpactPosition,ImpactVelocity,Kick,SafeFeet;public M1MovementSnapshot Motion;
  public M3Bone Torso,Head,LeftArm,RightArm,LeftLeg,RightLeg,LeftForearm,RightForearm,LeftShin,RightShin;
  public bool Protected=>Enabled&&Phase!=M3Phase.Playing;
  public M3Bone Bone(int i)=>i==0?Torso:i==1?Head:i==2?LeftArm:i==3?RightArm:i==4?LeftLeg:i==5?RightLeg:i==6?LeftForearm:i==7?RightForearm:i==8?LeftShin:i==9?RightShin:throw new ArgumentOutOfRangeException(nameof(i));
  public void SetBone(int i,M3Bone b){switch(i){case 0:Torso=b;break;case 1:Head=b;break;case 2:LeftArm=b;break;case 3:RightArm=b;break;case 4:LeftLeg=b;break;case 5:RightLeg=b;break;case 6:LeftForearm=b;break;case 7:RightForearm=b;break;case 8:LeftShin=b;break;case 9:RightShin=b;break;default:throw new ArgumentOutOfRangeException(nameof(i));}}
  public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter {
   s.SerializeValue(ref Enabled);s.SerializeValue(ref AuthenticationId);s.SerializeValue(ref Slot);s.SerializeValue(ref Round);s.SerializeValue(ref Generation);s.SerializeValue(ref HitShot);s.SerializeValue(ref HitEvent);s.SerializeValue(ref InputGeneration);
   s.SerializeValue(ref Phase);s.SerializeValue(ref SafetyReason);s.SerializeValue(ref SafetyCount);
   s.SerializeValue(ref HitAt);s.SerializeValue(ref PhaseAt);s.SerializeValue(ref Deadline);s.SerializeValue(ref SimulatedSeconds);s.SerializeValue(ref LastGameplayClock);s.SerializeValue(ref ImpactPosition);s.SerializeValue(ref ImpactVelocity);s.SerializeValue(ref Kick);s.SerializeValue(ref SafeFeet);s.SerializeValue(ref Motion);
   s.SerializeValue(ref Torso);s.SerializeValue(ref Head);s.SerializeValue(ref LeftArm);s.SerializeValue(ref RightArm);s.SerializeValue(ref LeftLeg);s.SerializeValue(ref RightLeg);s.SerializeValue(ref LeftForearm);s.SerializeValue(ref RightForearm);s.SerializeValue(ref LeftShin);s.SerializeValue(ref RightShin);
  }
  public bool Equals(M3Body b)=>Enabled==b.Enabled&&AuthenticationId.Equals(b.AuthenticationId)&&Slot==b.Slot&&Round==b.Round&&Generation==b.Generation&&HitShot==b.HitShot&&HitEvent==b.HitEvent&&InputGeneration==b.InputGeneration&&Phase==b.Phase&&SafetyReason==b.SafetyReason&&SafetyCount==b.SafetyCount&&HitAt==b.HitAt&&PhaseAt==b.PhaseAt&&Deadline==b.Deadline&&SimulatedSeconds==b.SimulatedSeconds&&LastGameplayClock==b.LastGameplayClock&&ImpactPosition.Equals(b.ImpactPosition)&&ImpactVelocity.Equals(b.ImpactVelocity)&&Kick.Equals(b.Kick)&&SafeFeet.Equals(b.SafeFeet)&&Motion.Equals(b.Motion)&&Torso.Equals(b.Torso)&&Head.Equals(b.Head)&&LeftArm.Equals(b.LeftArm)&&RightArm.Equals(b.RightArm)&&LeftLeg.Equals(b.LeftLeg)&&RightLeg.Equals(b.RightLeg)&&LeftForearm.Equals(b.LeftForearm)&&RightForearm.Equals(b.RightForearm)&&LeftShin.Equals(b.LeftShin)&&RightShin.Equals(b.RightShin);
 }
 public struct M3Snapshot:INetworkSerializable,IEquatable<M3Snapshot> {
  public bool Enabled;public M3Parameters Parameters;public M3Body Left,Right;
  public M3Body Body(int i)=>i==0?Left:Right;
  public void Set(int i,M3Body b){if(i==0)Left=b;else Right=b;}
  public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter{s.SerializeValue(ref Enabled);s.SerializeValue(ref Parameters);s.SerializeValue(ref Left);s.SerializeValue(ref Right);}
  public bool Equals(M3Snapshot b)=>Enabled==b.Enabled&&Parameters.Equals(b.Parameters)&&Left.Equals(b.Left)&&Right.Equals(b.Right);
 }
}
