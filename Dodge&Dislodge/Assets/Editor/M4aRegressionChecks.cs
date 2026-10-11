using System;using UnityEngine;using Unity.Collections;using Unity.Netcode;
using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M3;using DodgeDislodge.M4a;
namespace DodgeDislodge.Editor {
 public static class M4aRegressionChecks {
 static M1MovementSettings move;static M2BallSettings ball;static M0dBallSettings physics;static M3Settings bodies;
 static void Check(bool value,string what){if(!value)throw new Exception("M4a: "+what);}
 static M0bMatchSnapshot New(){var m=M0bMatchRules.Create("room","A",0);m.Right=new M0bPlayerSlot{AuthenticationId=new FixedString64Bytes("B"),Present=true,Hp=3};M4aRules.Enable(ref m);return m;}
 static bool Start(ref M0bMatchSnapshot m,double at=0)=>M4aRules.StartMatch(ref m,true,0,at,move,ball,physics,bodies,1);
 static void Tick(ref M0bMatchSnapshot m,double at)=>M4aRules.Tick(ref m,at,move,ball,physics,bodies,1);
 static M0bMatchSnapshot Sequence(int[] winners){
 var m=New();m.Loop.LeftReady=m.Loop.RightReady=true;Check(Start(ref m),"two ready start");double now=3;Tick(ref m,now);
 for(int i=0;i<winners.Length;i++){
 Check(m.Round==i+1&&m.Ball.Loop.AssignedSide==i%2,"round/allocation alternates through draws");
 Check(m.Left.Hp==3&&m.Right.Hp==3&&m.Bodies.Left.Motion.Stamina==move.StaminaCapacity&&m.Bodies.Right.Motion.DashCooldown==0,"new round resets resources");
 Check(m.Bodies.Left.Motion.Feet==new Vector3(-6,0,0)&&m.Bodies.Right.Motion.Feet==new Vector3(6,0,0),"six metres spawn");
 ulong gen=m.Ball.ResetGeneration,body=m.Bodies.Left.Generation;
 m.Left.Hp=winners[i]==0?3:0;m.Right.Hp=winners[i]==1?3:0;
 Check(M4aRules.ResolveRound(ref m,now+.1),"resolve common elimination batch");
 int score=m.Left.Wins+m.Right.Wins;Check(!M4aRules.ResolveRound(ref m,now+.2)&&m.Left.Wins+m.Right.Wins==score,"no double score");
 Check(m.Loop.CompletedRounds==i+1,"draw counts as played");
 Check(m.Phase==M0bPhase.RoundEnd&&!m.Ball.CanDamage&&!m.Ball.Loop.ControlActive&&!m.Ball.Loop.PickupTimerRunning,"end round cancels ball/timers");
 Tick(ref m,now+2);Check(m.Phase==M0bPhase.RoundEnd,"full end wait");Tick(ref m,now+3.1);
 if(i<winners.Length-1){Check(m.Phase==M0bPhase.Preparing&&m.Ball.ResetGeneration>gen&&m.Bodies.Left.Generation>body,"new scoped generation");now+=6.1;Tick(ref m,now);}
 }
 Check(m.Phase==M0bPhase.MatchEnd&&m.Loop.Sealed,"final result");return m;
 }
 public static void Run(){
 move=ScriptableObject.CreateInstance<M1MovementSettings>();ball=ScriptableObject.CreateInstance<M2BallSettings>();physics=ScriptableObject.CreateInstance<M0dBallSettings>();bodies=ScriptableObject.CreateInstance<M3Settings>();
 try{
 var one=New();Check(M4aRules.Request(ref one,0,10,1,false,true),"ready A");Check(!Start(ref one),"one ready must not start");
 var solo=M0bMatchRules.Create("room","A",0);M4aRules.Enable(ref solo);solo.Loop.LeftReady=true;M0bMatchRules.Reconcile(ref solo,new[]{"A","B"},"A",true);Check(solo.Loop.LeftReady&&!solo.Loop.RightReady,"guest assignment preserves existing ready");
 Check(!M4aRules.Request(ref one,0,10,1,false,false)&&one.Loop.LeftReady,"duplicate seq ignored");
 Check(M4aRules.Request(ref one,1,11,1,false,true)&&Start(ref one),"both ready start");Check(!Start(ref one),"start once");
 Check(one.Phase==M0bPhase.Preparing&&!one.Ball.Loop.PickupWindowStarted,"no pickup budget during preparation");
 Tick(ref one,3);Check(one.Phase==M0bPhase.Playing,"auto preparing expiry");
 Check(one.PhaseDuration==0,"M4a has no round expiry display");
 Tick(ref one,1000);Check(one.Phase==M0bPhase.Playing,"no invented round timeout or HP tie-break");
 var a=Sequence(new[]{0,0,0});Check(a.Left.Wins==3&&a.Round==3&&a.Loop.ResultWinner==0,"3-0 after three");
 var b=Sequence(new[]{0,-1,1,-1,0});Check(b.Left.Wins==2&&b.Right.Wins==1&&b.Round==5&&b.Loop.ResultWinner==0,"2-1 after five");
 var draw=Sequence(new[]{0,1,-1,-1,-1});Check(draw.Left.Wins==1&&draw.Right.Wins==1&&draw.Loop.ResultWinner==-1,"draw 1-1");
 var zero=Sequence(new[]{-1,-1,-1,-1,-1});Check(zero.Loop.FinalLeftWins==0&&zero.Loop.FinalRightWins==0&&zero.Loop.ResultWinner==-1,"five draws 0-0");
 Check(a.Loop.FinalLeftId.ToString()=="A"&&a.Loop.FinalRightId.ToString()=="B","terminal identities retained");
 ulong match=a.Loop.MatchGeneration,lobby=a.Loop.LobbyGeneration;
 Check(!M4aRules.Seal(ref a,M4aEndReason.ReconnectTimeout,1)&&a.Loop.Reason==M4aEndReason.Score&&a.Loop.ResultWinner==0,"terminal immutable");
 Check(M4aRules.Request(ref a,0,10,2,true,false)&&!M4aRules.ReturnToLobby(ref a)&&a.Phase==M0bPhase.MatchEnd,"one replay preserves opponent result");
 Check(M4aRules.Request(ref a,1,11,2,true,false)&&M4aRules.ReturnToLobby(ref a),"both replay waiting");
 Check(a.Left.Wins==3&&a.Round==3&&a.Loop.ResultMatch==match&&a.Loop.ResultReason==M4aEndReason.Score&&!a.Loop.LeftReady&&!a.Loop.RightReady,"prior result kept before start");
 Check(!M4aRules.Scope(a,"room",match,lobby,3),"old lobby callback");
 Check(!Start(ref a),"rematch needs two new ready");
 a.Loop.LeftReady=a.Loop.RightReady=true;Check(Start(ref a,100)&&a.Loop.MatchGeneration==match+1&&a.Round==1&&a.Left.Wins==0,"rematch reset only on start");
 Check(!M4aRules.Scope(a,"room",match,a.Loop.LobbyGeneration,1),"old match callback");
 a.GameplayPaused=true;a.FrozenPhaseSeconds=1.2;double held=a.PhaseRemaining(10000);Tick(ref a,10000);
 Check(a.Phase==M0bPhase.Preparing&&Math.Abs(held-1.8)<1e-8,"paused preparation timer");
 var lease=new M0cRecoverySnapshot{RoomId=a.RoomId,Armed=true,Stage=M0cRecoveryStage.Reconnecting,Deadline=15,Epoch=2,Revision=2,WinnerSlot=-1};
 var before=a;Check(M0bMatchRules.TakeOver(ref a,"B",true)&&a.Loop.Equals(before.Loop)&&a.Bodies.Equals(before.Bodies)&&a.Ball.Equals(before.Ball)&&a.PhaseRemaining(20000)==held,"takeover complete snapshot/time");
 a.GameplayPaused=false;a.PhaseStartedAt=10000-1.2;Tick(ref a,10001);Check(a.Phase==M0bPhase.Preparing,"remaining prepare after resume");Tick(ref a,10001.8);Check(a.Phase==M0bPhase.Playing,"continue remaining only");
 a.Left.Hp=0;M4aRules.ResolveRound(ref a,10002);
 a.GameplayPaused=true;a.FrozenPhaseSeconds=.9;Tick(ref a,20000);Check(a.Phase==M0bPhase.RoundEnd&&Math.Abs(a.PhaseRemaining(30000)-2.1)<1e-8,"pause end timer");
 var preserved=a.Loop;M0bMatchRules.TakeOver(ref a,"A",true);Check(a.Loop.Equals(preserved),"takeover no rescore");
 using(var writer=new FastBufferWriter(8192,Allocator.Temp)){writer.WriteValueSafe(a);using(var reader=new FastBufferReader(writer,Allocator.Temp)){reader.ReadValueSafe(out M0bMatchSnapshot restored);Check(restored.Equals(a),"complete loop/ball/body/timer serialization");}}
 Check(!M4aRules.Active(zero)&&M4aRules.Active(a),"active versus sealed terminal");
 var terminal=New();terminal.Loop.LeftReady=terminal.Loop.RightReady=true;Start(ref terminal);Check(M4aRules.Seal(ref terminal,M4aEndReason.VoluntaryLeave,1),"forfeit result");Check(!M4aRules.Seal(ref terminal,M4aEndReason.ReconnectTimeout,0),"late timeout cannot override forfeit");terminal.Phase=M0bPhase.MatchEnd;terminal.GameplayPaused=true;Check(M4aRules.Request(ref terminal,0,10,2,true,false),"terminal paused result permits rematch choice");
 Debug.Log("[M4a] Regression PASS: ready/replay scope, four score sequences, draw batching, five-round cap, alternate allocation, resources/generation, preparing/end timer pause/takeover, terminal and snapshot serialization. Offline fixtures; NOT Cloud/GUI proof.");
 }finally{UnityEngine.Object.DestroyImmediate(move);UnityEngine.Object.DestroyImmediate(ball);UnityEngine.Object.DestroyImmediate(physics);UnityEngine.Object.DestroyImmediate(bodies);}
 }
 }
}