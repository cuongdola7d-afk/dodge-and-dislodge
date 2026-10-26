using System;using UnityEngine;
using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M3;
namespace DodgeDislodge.M4a {
 // Pure authority transitions. Caller publishes the complete match/ball/body revision atomically.
 public static class M4aRules {
 public const int MaximumRounds=5,WinningScore=3;
 public static bool Active(M0bMatchSnapshot m)=>m.Loop.Enabled&&!m.Loop.Sealed&&m.Round>0&&(m.Phase==M0bPhase.Preparing||m.Phase==M0bPhase.Playing||m.Phase==M0bPhase.RoundEnd);
 public static void Enable(ref M0bMatchSnapshot m){if(m.Loop.Enabled)return;m.Loop=new M4aSnapshot{Enabled=true,LobbyGeneration=1,RoundWinner=-1,ResultWinner=-1};}
 public static bool Scope(M0bMatchSnapshot m,string room,ulong match,ulong lobby,int round)=>m.Loop.Enabled&&m.RoomId.ToString()==room&&m.Loop.MatchGeneration==match&&m.Loop.LobbyGeneration==lobby&&m.Round==round;
 public static bool Request(ref M0bMatchSnapshot m,int slot,ulong client,ulong seq,bool rematch,bool ready) {
 if(slot<0||slot>1||seq==0||m.GameplayPaused&&!rematch)return false;
 var l=m.Loop;
 ulong oldClient=slot==0?l.LeftRequestClient:l.RightRequestClient,oldSeq=slot==0?l.LeftSequence:l.RightSequence;
 if(oldClient==client&&seq<=oldSeq)return false;
 if(rematch){if(m.Phase!=M0bPhase.MatchEnd||!l.Sealed)return false;l.RematchMask|=1<<slot;}
 else {if(m.Phase!=M0bPhase.Waiting)return false;if(slot==0)l.LeftReady=ready;else l.RightReady=ready;}
 if(slot==0){l.LeftRequestClient=client;l.LeftSequence=seq;}else{l.RightRequestClient=client;l.RightSequence=seq;}
 m.Loop=l;return true;
 }
 public static bool ReturnToLobby(ref M0bMatchSnapshot m) {
 var l=m.Loop;if(m.Phase!=M0bPhase.MatchEnd||!l.Sealed)return false;
 int present=(m.Left.Present?1:0)|(m.Right.Present?2:0);
 if(l.RematchMask==0||(l.RematchMask&present)!=present)return false;
 l.LobbyGeneration++;l.LeftReady=l.RightReady=false;l.RematchMask=0;m.Loop=l;m.Phase=M0bPhase.Waiting;
 m.GameplayPaused=false;m.FrozenPhaseSeconds=0;DodgeDislodge.M4c.M4cRules.Reset(ref m);return true; // final result and score stay available until StartMatch
 }
 public static bool StartMatch(ref M0bMatchSnapshot m,bool bothConnected,int first,double now,M1MovementSettings move,M2BallSettings loop,M0dBallSettings physics,M3Settings bodies,ulong epoch) {
 var l=m.Loop;if(m.Phase!=M0bPhase.Waiting||m.GameplayPaused||!bothConnected||!l.LeftReady||!l.RightReady||!m.Left.Present||!m.Right.Present)return false;
 l.MatchGeneration++;l.CompletedRounds=l.ResolvedRound=0;l.RoundWinner=-1;l.FirstSide=first==0?0:1;l.Reason=M4aEndReason.None;l.RematchMask=0;l.LeftReady=l.RightReady=false;
 m.Loop=l;m.Left.Wins=m.Right.Wins=0;m.Round=0;m.MatchSeconds=m.RoundSeconds=0;
 ResetRound(ref m,now,move,loop,physics,bodies,epoch);return true;
 }
 // Hooks here will clean utilities/buffs/glue and restore the full court later.
 public static void ResetRound(ref M0bMatchSnapshot m,double now,M1MovementSettings move,M2BallSettings loop,M0dBallSettings physics,M3Settings settings,ulong epoch) {
 m.Round++;DodgeDislodge.M4c.M4cRules.Reset(ref m);if(m.Utilities.Enabled)DodgeDislodge.M4b.M4bRules.Reset(ref m.Utilities,m.Round,m.Loop.MatchGeneration,m.MatchSeconds,m.Utilities.Parameters);m.Left.Hp=m.Right.Hp=M0bMatchRules.MaximumHp;m.RoundSeconds=0;m.Phase=M0bPhase.Preparing;m.PhaseStartedAt=now;m.FrozenPhaseSeconds=0;m.GameplayPaused=false;
 var oldBall=m.Ball;
 m.Ball=new M0dBallSnapshot{ShotId=oldBall.ShotId,ResetGeneration=oldBall.ResetGeneration,LeftClient=oldBall.LeftClient,RightClient=oldBall.RightClient,LeftSequence=oldBall.LeftSequence,RightSequence=oldBall.RightSequence,ThrowerSlot=-1,LastHitSlot=-1};
 M2BallRules.Initialize(ref m,loop,physics,m.Loop.FirstSide,m.MatchSeconds);
 var old=m.Bodies;m.Bodies.Enabled=true;m.Bodies.Parameters=M3Parameters.From(settings);
 for(int i=0;i<2;i++){
 var prev=old.Body(i);ulong gen=prev.Generation+1;
 var motion=M1MovementRules.Create(move,m.RoomId.ToString(),m.Slot(i).AuthenticationId.ToString(),i,epoch);
 motion.Feet=M1MovementRules.Clamp(new Vector3(i==0?-move.RoundSpawnX:move.RoundSpawnX,0,0),i,move);motion.Aim=i==0?Vector3.right:Vector3.left;
 motion.BodyGeneration=gen;motion.Revision=prev.Motion.Revision+1;
 var b=new M3Body{Enabled=true,AuthenticationId=m.Slot(i).AuthenticationId,Slot=i,Round=m.Round,Generation=gen,InputGeneration=prev.InputGeneration+1,Phase=M3Phase.Playing,Motion=motion,SafeFeet=motion.Feet,SimulatedSeconds=m.MatchSeconds,LastGameplayClock=m.MatchSeconds};
 M3Rules.Layout(ref b,motion.Feet,Quaternion.LookRotation(motion.Aim),Vector3.zero,Vector3.zero);m.Bodies.Set(i,b);
 }
 }
 // Called once AFTER this step's hit stage; future shrink then healing plug in before ResolveRound.
 // Collect both eliminations first; never decide a winner while iterating individual slots.
 public static bool ResolveRound(ref M0bMatchSnapshot m,double now) {
 if(m.Phase!=M0bPhase.Playing||m.GameplayPaused||m.Loop.Sealed||m.Loop.ResolvedRound>=m.Round)return false;
 bool a=m.Left.Hp<=0||m.Arena.Enabled&&m.Arena.Out(0),b=m.Right.Hp<=0||m.Arena.Enabled&&m.Arena.Out(1);if(!a&&!b)return false;
 m.MatchSeconds=m.MatchElapsed(now);m.RoundSeconds=m.RoundElapsed(now);
 var l=m.Loop;l.ResolvedRound=m.Round;l.CompletedRounds++;l.RoundWinner=a&&b?-1:a?1:0;
 if(l.RoundWinner==0)m.Left.Wins++;if(l.RoundWinner==1)m.Right.Wins++;m.Loop=l;
 M2BallRules.Stop(ref m.Ball);m.Ball.Velocity=Vector3.zero;DodgeDislodge.M4b.M4bRules.End(ref m.Utilities);
 for(int i=0;i<2;i++){var body=m.Bodies.Body(i);body.InputGeneration++;M3Rules.CancelActions(ref body.Motion);
 if(body.Phase!=M3Phase.Playing&&body.Phase!=M3Phase.Stopped){body.Phase=M3Phase.Eliminated;body.Deadline=0;}
 body.LastGameplayClock=m.MatchSeconds;m.Bodies.Set(i,body);}
 m.Phase=M0bPhase.RoundEnd;m.PhaseStartedAt=now;m.FrozenPhaseSeconds=0;
 if(m.Left.Wins>=WinningScore||m.Right.Wins>=WinningScore||l.CompletedRounds>=MaximumRounds)
 Seal(ref m,M4aEndReason.Score,m.Left.Wins==m.Right.Wins?-1:m.Left.Wins>m.Right.Wins?0:1);
 return true;
 }
 public static bool Seal(ref M0bMatchSnapshot m,M4aEndReason reason,int winner) {
 if(!m.Loop.Enabled||m.Loop.Sealed||reason==M4aEndReason.None)return false;
 var l=m.Loop;l.Reason=l.ResultReason=reason;l.ResultMatch=l.MatchGeneration;l.ResultWinner=winner;l.FinalLeftWins=m.Left.Wins;l.FinalRightWins=m.Right.Wins;l.FinalRounds=l.CompletedRounds;l.FinalLeftId=m.Left.AuthenticationId;l.FinalRightId=m.Right.AuthenticationId;l.LeftReady=l.RightReady=false;l.RematchMask=0;m.Loop=l;return true;
 }
 public static bool Tick(ref M0bMatchSnapshot m,double now,M1MovementSettings move,M2BallSettings loop,M0dBallSettings physics,M3Settings bodies,ulong epoch) {
 if(m.GameplayPaused || m.Loop.Sealed && m.Phase!=M0bPhase.RoundEnd)return false;
 if(m.Phase==M0bPhase.Preparing&&m.PhaseRemaining(now)<=1e-7){m.Phase=M0bPhase.Playing;m.PhaseStartedAt=now;m.FrozenPhaseSeconds=0;m.Ball.SimulatedSeconds=m.MatchSeconds;M3Rules.FreezeClock(ref m.Bodies,m.MatchSeconds);return true;}
 if(m.Phase==M0bPhase.RoundEnd&&m.PhaseRemaining(now)<=1e-7){
 if(m.Loop.Sealed){m.Phase=M0bPhase.MatchEnd;M3Rules.Stop(ref m.Bodies);m.PhaseStartedAt=now;}
 else ResetRound(ref m,now,move,loop,physics,bodies,epoch);
 return true;}
 return false;
 }
 }
}
