using System;using Unity.Netcode;
namespace DodgeDislodge.M4a {
 public enum M4aEndReason:byte {None,Score,VoluntaryLeave,ReconnectTimeout,BothDisconnectedCancelled}
 public struct M4aSnapshot:INetworkSerializable,IEquatable<M4aSnapshot> {
 public Unity.Collections.FixedString64Bytes FinalLeftId,FinalRightId;
 public bool Enabled;
public ulong MatchGeneration;
public ulong LobbyGeneration;
public bool LeftReady;
public bool RightReady;
public int RematchMask;
public int CompletedRounds;
public int ResolvedRound;
public int RoundWinner;
public int FirstSide;
public ulong ResultMatch;
public int ResultWinner;
public int FinalLeftWins;
public int FinalRightWins;
public int FinalRounds;
public M4aEndReason Reason,ResultReason;
public ulong LeftRequestClient;
public ulong RightRequestClient;
public ulong LeftSequence;
public ulong RightSequence;
 public bool Sealed=>Reason!=M4aEndReason.None && ResultMatch==MatchGeneration;
 public bool Ready(int slot)=>slot==0?LeftReady:RightReady;
 public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter {
 s.SerializeValue(ref FinalLeftId);s.SerializeValue(ref FinalRightId);s.SerializeValue(ref Enabled);
s.SerializeValue(ref MatchGeneration);
s.SerializeValue(ref LobbyGeneration);
s.SerializeValue(ref LeftReady);
s.SerializeValue(ref RightReady);
s.SerializeValue(ref RematchMask);
s.SerializeValue(ref CompletedRounds);
s.SerializeValue(ref ResolvedRound);
s.SerializeValue(ref RoundWinner);
s.SerializeValue(ref FirstSide);
s.SerializeValue(ref ResultMatch);
s.SerializeValue(ref ResultWinner);
s.SerializeValue(ref FinalLeftWins);
s.SerializeValue(ref FinalRightWins);
s.SerializeValue(ref FinalRounds);
s.SerializeValue(ref Reason);s.SerializeValue(ref ResultReason);
s.SerializeValue(ref LeftRequestClient);
s.SerializeValue(ref RightRequestClient);
s.SerializeValue(ref LeftSequence);
s.SerializeValue(ref RightSequence);
 }
 public bool Equals(M4aSnapshot b)=>FinalLeftId.Equals(b.FinalLeftId)&&FinalRightId.Equals(b.FinalRightId)&&Enabled==b.Enabled&&MatchGeneration==b.MatchGeneration&&LobbyGeneration==b.LobbyGeneration&&LeftReady==b.LeftReady&&RightReady==b.RightReady&&RematchMask==b.RematchMask&&CompletedRounds==b.CompletedRounds&&ResolvedRound==b.ResolvedRound&&RoundWinner==b.RoundWinner&&FirstSide==b.FirstSide&&ResultMatch==b.ResultMatch&&ResultWinner==b.ResultWinner&&FinalLeftWins==b.FinalLeftWins&&FinalRightWins==b.FinalRightWins&&FinalRounds==b.FinalRounds&&Reason==b.Reason&&ResultReason==b.ResultReason&&LeftRequestClient==b.LeftRequestClient&&RightRequestClient==b.RightRequestClient&&LeftSequence==b.LeftSequence&&RightSequence==b.RightSequence;
 }
}