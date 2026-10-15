using System;
using Unity.Netcode;
namespace DodgeDislodge.M2 {
 public enum M2RecallReason:byte {None,ControlExpired,OutsideExpired,WrongReceiverSide,TestReset,PickupExpired,DangerZone}
 // ReceiverSlot is explicit and independent of position, holder, thrower and DA owner.
 // ControlDeadline is on the frozen MatchElapsed clock; remaining time is derived identically by each peer.
 public struct M2LoopSnapshot:INetworkSerializable,IEquatable<M2LoopSnapshot> {
  public bool Enabled,ControlActive,OutsideActive,RetrievalWaiting,PickupWindowStarted,PickupTimerRunning;
  public int HolderSlot,LastControllerSlot,ControlSlot,FirstSide,AssignedSide,ReceiverSlot,Round;
  public Unity.Collections.FixedString64Bytes HolderId;
  public ulong Possession,Turn,Recalls,Transfers;
  public double ControlDeadline,FreeSince,OutsideSince,LastRecallAt,RetrievalDeadline,PickupDeadline,PickupRemainingSeconds;
  public UnityEngine.Vector3 RetrievalRestPosition;
  public M2RecallReason RecallReason;
  public float PickupRange,ChargeSeconds,MinimumSpeed,MaximumSpeed,ControlSeconds,OutsideSeconds,SpawnDistance,WarningSeconds,HalfWidth,HalfDepth,BallRadius,RetrievalStopSpeed,RetrievalWaitSeconds,PickupSeconds;
  public bool DangerEnabled,DangerActive;public float SafeHalfWidth,SafeHalfDepth,DangerSeconds;public double DangerSince;
  public double DangerRemaining(double game)=>DangerActive?Math.Max(0,DangerSince+DangerSeconds-game):0;
  public double PreparationRemaining(double gameplaySeconds)=>ControlActive?Math.Max(0,ControlDeadline-gameplaySeconds):0;
  // Use the published simulation cursor, never local wall time or an RPC's newer gameplay clock.
  public double RetrievalRemaining(double simulatedSeconds)=>RetrievalWaiting?Math.Max(0,RetrievalDeadline-simulatedSeconds):0;
  public double PickupRemaining(double gameplaySeconds)=>!PickupWindowStarted?0:
   PickupTimerRunning?Math.Max(0,PickupDeadline-gameplaySeconds):Math.Max(0,PickupRemainingSeconds);
  public void NetworkSerialize<T>(BufferSerializer<T> s) where T:IReaderWriter {
   s.SerializeValue(ref DangerEnabled);s.SerializeValue(ref DangerActive);s.SerializeValue(ref SafeHalfWidth);s.SerializeValue(ref SafeHalfDepth);s.SerializeValue(ref DangerSeconds);s.SerializeValue(ref DangerSince);
   s.SerializeValue(ref Enabled);
   s.SerializeValue(ref ControlActive);
   s.SerializeValue(ref OutsideActive);
   s.SerializeValue(ref PickupWindowStarted);
   s.SerializeValue(ref PickupTimerRunning);
   s.SerializeValue(ref PickupDeadline);
   s.SerializeValue(ref PickupRemainingSeconds);
   s.SerializeValue(ref PickupSeconds);
   s.SerializeValue(ref RetrievalWaiting);
   s.SerializeValue(ref RetrievalDeadline);
   s.SerializeValue(ref RetrievalRestPosition);
   s.SerializeValue(ref HolderSlot);
   s.SerializeValue(ref LastControllerSlot);
   s.SerializeValue(ref ControlSlot);
   s.SerializeValue(ref FirstSide);
   s.SerializeValue(ref AssignedSide);
   s.SerializeValue(ref ReceiverSlot);
   s.SerializeValue(ref Round);
   s.SerializeValue(ref HolderId);
   s.SerializeValue(ref Possession);
   s.SerializeValue(ref Turn);
   s.SerializeValue(ref Recalls);
   s.SerializeValue(ref Transfers);
   s.SerializeValue(ref ControlDeadline);
   s.SerializeValue(ref FreeSince);
   s.SerializeValue(ref OutsideSince);
   s.SerializeValue(ref LastRecallAt);
   s.SerializeValue(ref RecallReason);
   s.SerializeValue(ref PickupRange);
   s.SerializeValue(ref ChargeSeconds);
   s.SerializeValue(ref MinimumSpeed);
   s.SerializeValue(ref MaximumSpeed);
   s.SerializeValue(ref ControlSeconds);
   s.SerializeValue(ref OutsideSeconds);
   s.SerializeValue(ref SpawnDistance);
   s.SerializeValue(ref WarningSeconds);
   s.SerializeValue(ref HalfWidth);
   s.SerializeValue(ref HalfDepth);
   s.SerializeValue(ref BallRadius);
   s.SerializeValue(ref RetrievalStopSpeed);
   s.SerializeValue(ref RetrievalWaitSeconds);
  }
  public bool Equals(M2LoopSnapshot b)=>DangerEnabled==b.DangerEnabled&&DangerActive==b.DangerActive&&SafeHalfWidth==b.SafeHalfWidth&&SafeHalfDepth==b.SafeHalfDepth&&DangerSeconds==b.DangerSeconds&&DangerSince==b.DangerSince&&Enabled.Equals(b.Enabled) && ControlActive.Equals(b.ControlActive) && OutsideActive.Equals(b.OutsideActive) && HolderSlot.Equals(b.HolderSlot) && LastControllerSlot.Equals(b.LastControllerSlot) && ControlSlot.Equals(b.ControlSlot) && FirstSide.Equals(b.FirstSide) && AssignedSide.Equals(b.AssignedSide) && ReceiverSlot.Equals(b.ReceiverSlot) && Round.Equals(b.Round) && HolderId.Equals(b.HolderId) && Possession.Equals(b.Possession) && Turn.Equals(b.Turn) && Recalls.Equals(b.Recalls) && Transfers.Equals(b.Transfers) && ControlDeadline.Equals(b.ControlDeadline) && FreeSince.Equals(b.FreeSince) && OutsideSince.Equals(b.OutsideSince) && LastRecallAt.Equals(b.LastRecallAt) && RecallReason.Equals(b.RecallReason) && PickupRange.Equals(b.PickupRange) && ChargeSeconds.Equals(b.ChargeSeconds) && MinimumSpeed.Equals(b.MinimumSpeed) && MaximumSpeed.Equals(b.MaximumSpeed) && ControlSeconds.Equals(b.ControlSeconds) && OutsideSeconds.Equals(b.OutsideSeconds) && SpawnDistance.Equals(b.SpawnDistance) && WarningSeconds.Equals(b.WarningSeconds) && HalfWidth.Equals(b.HalfWidth) && HalfDepth.Equals(b.HalfDepth) && BallRadius.Equals(b.BallRadius) && RetrievalWaiting.Equals(b.RetrievalWaiting) && RetrievalDeadline.Equals(b.RetrievalDeadline) && RetrievalRestPosition.Equals(b.RetrievalRestPosition) && RetrievalStopSpeed.Equals(b.RetrievalStopSpeed) && RetrievalWaitSeconds.Equals(b.RetrievalWaitSeconds) && PickupWindowStarted.Equals(b.PickupWindowStarted) && PickupTimerRunning.Equals(b.PickupTimerRunning) && PickupDeadline.Equals(b.PickupDeadline) && PickupRemainingSeconds.Equals(b.PickupRemainingSeconds) && PickupSeconds.Equals(b.PickupSeconds);
 }
}
