using UnityEngine;using Unity.Netcode;using Unity.Collections;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M0d;using DodgeDislodge.M3;
namespace DodgeDislodge.M4a {
 [DefaultExecutionOrder(400),RequireComponent(typeof(M0bMatchState))]
 public sealed class M4aMatchLoop:NetworkBehaviour {
 M0bMatchState m;M0cRecoveryState r;ulong sequence;string oldScope="";bool debug;public int RoundResetCount{get;private set;}
 public static M4aMatchLoop Find(NetworkManager manager)=>M0bMatchState.FindFor(manager)?.GetComponent<M4aMatchLoop>();
 public override void OnNetworkSpawn(){m=GetComponent<M0bMatchState>();r=GetComponent<M0cRecoveryState>();sequence=0;oldScope="";RoundResetCount=0;}
 public override void OnNetworkDespawn(){oldScope="";sequence=0;}
 // LateUpdate collects the complete current frame after authority hit simulation (Update 200).
 void LateUpdate(){
 if(m?.Ready!=true||r?.Ready!=true)return;
 var current=m.Snapshot;
 if(m.CanWrite){
 var next=current;M4aRules.Enable(ref next);
 if(next.Phase==M0bPhase.Waiting||next.Phase==M0bPhase.MatchEnd){
 // Readiness belongs to current identities and current Lobby presence, not old slots.
 if(!next.Left.Present)next.Loop.LeftReady=false;if(!next.Right.Present)next.Loop.RightReady=false;
 if(M4aRules.ReturnToLobby(ref next))r.ResetForLobby();
 }
 if(!r.GameplayPaused&&!next.GameplayPaused){
 if(!DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch&&next.Phase==M0bPhase.Waiting&&next.Loop.LeftReady&&next.Loop.RightReady&&M0aSessionController.Instance.GameReadyCount==2)
 M4aRules.StartMatch(ref next,true,Random.Range(0,2),m.ClockNow,M1Prototype.Instance.Settings,M2Prototype.Instance.Settings,M0dArena.Instance.Settings,M3Prototype.Instance.Settings,r.Snapshot.Epoch);
 if(next.Phase==M0bPhase.Playing){ShrinkStage?.Invoke(ref next,m.ClockNow);M4aRules.ResolveRound(ref next,m.ClockNow);if(next.Phase==M0bPhase.Playing){UtilityStage?.Invoke(ref next,m.ClockNow);if(next.Left.Hp>0&&next.Right.Hp>0)HealingStage?.Invoke(ref next,m.ClockNow);}}
 M4aRules.ResolveRound(ref next,m.ClockNow);
 M4aRules.Tick(ref next,m.ClockNow,M1Prototype.Instance.Settings,M2Prototype.Instance.Settings,M0dArena.Instance.Settings,M3Prototype.Instance.Settings,r.Snapshot.Epoch);
 }
 if(!next.Equals(current)&&m.TryCommitLoop(next,current.Revision)&&next.Round!=current.Round){RoundResetCount++;RoundReset?.Invoke(next.Loop.MatchGeneration,next.Round);}
 }
 var s=m.Snapshot;string scope=$"{s.RoomId}/{s.Loop.MatchGeneration}/{s.Round}/{s.Phase}/{s.Loop.RematchMask}/{s.Loop.LeftReady}/{s.Loop.RightReady}";
 if(scope!=oldScope){oldScope=scope;Debug.Log($"[M4a] room={s.RoomId} match={s.Loop.MatchGeneration} round={s.Round} phase={s.Phase} score={s.Left.Wins}-{s.Right.Wins} completed={s.Loop.CompletedRounds} roundWinner={s.Loop.RoundWinner} result={s.Loop.Reason}/{s.Loop.ResultWinner} generation={s.Bodies.Left.Generation}/{s.Bodies.Right.Generation} ready={s.Loop.LeftReady}/{s.Loop.RightReady} rematch={s.Loop.RematchMask}");}
 }
 // Future module reset hooks subscribe once and unsubscribe on destruction; generation scopes their work.
 public event System.Action<ulong,int> RoundReset;
 public delegate void StepStage(ref M0bMatchSnapshot state,double now);
 // Hit simulation has completed; future subscribers only mutate the current step snapshot.
 public event StepStage UtilityStage,ShrinkStage,HealingStage;
 public void RequestReady(bool value)=>Send(false,value);
 public void RequestRematch()=>Send(true,false);
 void Send(bool replay,bool ready){
 if(DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch)return;
 if(m?.Ready!=true||!IsSpawned||!NetworkManager.IsConnectedClient||M0aSessionController.Instance?.Recovery.LocalStopped==true)return;
 var s=m.Snapshot;int slot=s.FindSlot(m.Context.AuthenticationId);if(slot<0)return;
 sequence=System.Math.Max(sequence,slot==0?s.Loop.LeftSequence:s.Loop.RightSequence);
 LobbyRequestRpc(s.RoomId,new FixedString64Bytes(m.Context.AuthenticationId),s.Loop.MatchGeneration,s.Loop.LobbyGeneration,s.Round,r.Snapshot.Epoch,++sequence,replay,ready);
 }
 [Rpc(SendTo.Owner,InvokePermission=RpcInvokePermission.Everyone)]
 public void LobbyRequestRpc(FixedString64Bytes room,FixedString64Bytes auth,ulong match,ulong lobby,int round,ulong epoch,ulong seq,bool rematch,bool ready,RpcParams rpc=default){
 if(DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch)return;
 if(m?.CanWrite!=true||!m.Ready||!r.Ready||epoch!=r.Snapshot.Epoch||!M4aRules.Scope(m.Snapshot,room.ToString(),match,lobby,round)
 ||!r.Context.TryResolvePeer(rpc.Receive.SenderClientId,out var bound,out _,out _)||bound!=auth.ToString())return;
 int slot=m.FindSlot(bound);if(slot<0||r.Snapshot.Peer(slot).ClientId!=rpc.Receive.SenderClientId)return;
 var next=m.Snapshot;
 if(!rematch&&(M0aSessionController.Instance.GameReadyCount<1||r.GameplayPaused))return;
 if(M4aRules.Request(ref next,slot,rpc.Receive.SenderClientId,seq,rematch,ready))m.TryCommitLoop(next,m.Snapshot.Revision);
 }
 public bool TestResult(int winner){
 if(winner < -1 || winner > 1 || m?.CanWrite!=true||!m.Ready||r?.GameplayPaused!=false||m.Snapshot.Phase!=M0bPhase.Playing)return false;
 var next=m.Snapshot;next.Left.Hp=winner==0?next.Left.Hp:0;next.Right.Hp=winner==1?next.Right.Hp:0;
 // Fixture elimination uses the same common resolver, never directly changes score.
 if(!M4aRules.ResolveRound(ref next,m.ClockNow))return false;
 Debug.Log($"[M4a TEST fixture] winner={winner} match={next.Loop.MatchGeneration} round={next.Round}");
 return m.TryCommitLoop(next,m.Snapshot.Revision);
 }
 public static float ColumnWidth(float preferred)=>(M0aSessionController.Instance?.PrototypeLabel.StartsWith("M4")==true||M0aSessionController.Instance?.PrototypeLabel.StartsWith("M6a")==true)?Mathf.Min(preferred,Mathf.Max(160,(Screen.width-48)/3f)):preferred;
 public Rect Panel=>new Rect((Screen.width-ColumnWidth(380))*.5f,12,ColumnWidth(380),debug?266:160);
 void OnGUI(){
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
 var c=M0aSessionController.Instance;var match=M0bMatchState.FindFor(c?.Netcode);
 var s=c?.Recovery?.LocalStopped==true?c.Recovery.CachedMatch:match?.Ready==true?match.Snapshot:c?.Recovery?.CachedMatch??default;
 if(c?.Session==null||!s.Loop.Enabled||s.RoomId.ToString()!=c.Recovery.RoomId)return;
 int slot=s.FindSlot(c.PlayerId);if(slot<0)return;
 var recovery=match?.GetComponent<M0cRecoveryState>();bool stopped=c.Recovery.LocalStopped,paused=stopped||c.Recovery.IsRecovering||recovery?.GameplayPaused!=false;
 GUILayout.BeginArea(Panel,GUI.skin.box);
 if(GUILayout.Button(debug?"M4a MATCH / TEST [-]":"M4a MATCH [+]"))debug=!debug;
 GUILayout.Label($"Score {s.Left.Wins} - {s.Right.Wins} | round {s.Round}/5");GUILayout.Label($"HP A {s.Left.Hp}/3 | B {s.Right.Hp}/3");
 if(s.Phase==M0bPhase.Waiting){
 GUILayout.Label($"Ready A: {s.Loop.LeftReady} | B: {s.Loop.RightReady}");
 GUI.enabled=!DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch&&!paused&&c.GameReadyCount>=1;
 if(GUILayout.Button(s.Loop.Ready(slot)?"Cancel ready":"Ready"))match.GetComponent<M4aMatchLoop>().RequestReady(!s.Loop.Ready(slot));GUI.enabled=true;
 }else if(s.Phase==M0bPhase.MatchEnd){
 string result=stopped&&!s.Loop.Sealed?"LOCAL STOP / authoritative result unavailable":s.Loop.ResultWinner<0?"DRAW":s.Loop.ResultWinner==slot?"YOU WIN":"YOU LOSE";
 GUILayout.Label($"{result} | {s.Loop.FinalLeftWins}-{s.Loop.FinalRightWins}");GUILayout.Label(s.Loop.Reason.ToString());
 GUI.enabled=!stopped&&(s.Loop.RematchMask&(1<<slot))==0;
 if(GUILayout.Button((s.Loop.RematchMask&(1<<slot))!=0?"Waiting in room for opponent":"Play again (return to waiting room)"))match.GetComponent<M4aMatchLoop>().RequestRematch();GUI.enabled=true;
 }else if(paused){GUILayout.Label(recovery?.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown?"RECOVERY countdown (round timer frozen)":"RECONNECT PAUSE (round timer frozen)");}
 else if(s.Phase==M0bPhase.Preparing)GUILayout.Label($"Round preparation: {s.PhaseRemaining(match.ClockNow):F1}s");
 else if(s.Phase==M0bPhase.RoundEnd)GUILayout.Label($"Round {(s.Loop.RoundWinner<0?"DRAW":s.Loop.RoundWinner==slot?"WIN":"LOSS")} | next in {s.PhaseRemaining(match.ClockNow):F1}s");
 else GUILayout.Label("Playing | F pickup / mouse hold-release throw");
 if(debug){
 GUILayout.Label($"Match {s.Loop.MatchGeneration} | revision {s.Revision} | completed {s.Loop.CompletedRounds}\nAuthority {s.WriterAuthenticationId}");
 GUI.enabled=match?.CanWrite==true&&!paused&&s.Phase==M0bPhase.Playing;GUILayout.BeginHorizontal();
 if(GUILayout.Button("TEST A"))match.GetComponent<M4aMatchLoop>().TestResult(0);
 if(GUILayout.Button("TEST B"))match.GetComponent<M4aMatchLoop>().TestResult(1);
 if(GUILayout.Button("TEST draw"))match.GetComponent<M4aMatchLoop>().TestResult(-1);
 GUILayout.EndHorizontal();GUI.enabled=true;GUILayout.Label("Fixtures use common resolver; not proof of real ball hits.");
 }GUILayout.EndArea();
 }
 }
}