using System;using System.IO;using System.Reflection;using System.Threading.Tasks;
using UnityEngine;using Unity.Netcode;using Unity.Collections;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M3;
namespace DodgeDislodge.M4a {
 // Explicit opt-in development probe. Production lobby requests and ball RPCs over real MPS/DA.
 public sealed class M4aCloudProbe:MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 bool host;string evidence,scenario,disconnectRole;M0aSessionController c;M0bMatchState m;double end;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){
 var args=Environment.GetCommandLineArgs();string role=M0aLocalSettings.Argument(args,"-dd-m4a-probe","");
 if(role!="host"&&role!="guest")return;
 var p=new GameObject("Opt-in M4a Cloud scripted probe").AddComponent<M4aCloudProbe>();p.host=role=="host";
 p.evidence=M0aLocalSettings.Argument(args,"-dd-m4a-evidence",Path.Combine(Application.temporaryCachePath,"m4a-cloud"));
 p.scenario=M0aLocalSettings.Argument(args,"-dd-m4a-scenario","scores");p.disconnectRole=M0aLocalSettings.Argument(args,"-dd-m4a-disconnect-role","host");p.Run();
 }
 string Role=>host?"host":"guest";string PathFor(string name)=>Path.Combine(evidence,name);
 void Record(string line){Directory.CreateDirectory(evidence);File.AppendAllText(PathFor(Role+".txt"),$"{Time.realtimeSinceStartupAsDouble:F3} utc={DateTime.UtcNow:O} {line}\n");Debug.Log("[M4a Cloud scripted] "+line);}
 void Publish(string name,string text){var temp=PathFor(Role+"-"+name+".writing");File.WriteAllText(temp,text);if(File.Exists(PathFor(name)))File.Replace(temp,PathFor(name),null);else File.Move(temp,PathFor(name));}
 void Check(bool condition,string why){if(!condition)throw new Exception(why);}
 async Task Wait(Func<bool> predicate,string why){while(!predicate()){if(File.Exists(PathFor("CANCEL")))throw new OperationCanceledException("probe cancellation requested");if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(why);await Task.Yield();}}
 bool Ready(){m=M0bMatchState.FindFor(c?.Netcode);return m?.Ready==true&&m.GetComponent<M0cRecoveryState>()?.Ready==true&&m.Snapshot.Loop.Enabled;}
 void Capture(string name){if(!Application.isBatchMode&&Array.IndexOf(Environment.GetCommandLineArgs(),"-dd-m4a-gui-evidence")>=0)StartCoroutine(Frame(name));}
 System.Collections.IEnumerator Frame(string name){yield return new WaitForEndOfFrame();if(!Ready())yield break;
 var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(PathFor(Role+"-"+name+".png"),texture.EncodeToPNG());Destroy(texture);Record("GUI RENDER captured "+name+" (scripted input, not manual)");
 }
 async void CaptureEndMid(){string room=m.Snapshot.RoomId.ToString();ulong generation=m.Snapshot.Loop.MatchGeneration;int round=m.Snapshot.Round;double at=Time.realtimeSinceStartupAsDouble+.6;
 await Wait(()=>Time.realtimeSinceStartupAsDouble>=at,"final ragdoll mid render");
 if(Ready()&&m.Snapshot.RoomId.ToString()==room&&m.Snapshot.Loop.MatchGeneration==generation&&m.Snapshot.Round==round&&m.Snapshot.Phase==M0bPhase.RoundEnd)Capture("real-final-ragdoll-mid");
 }
 M4aMatchLoop Loop=>m.GetComponent<M4aMatchLoop>();M0cRecoveryState Recovery=>m.GetComponent<M0cRecoveryState>();
 static Task Invoke(M0aSessionController target,string method,params object[] args)=>(Task)typeof(M0aSessionController).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,args);
 async Task Barrier(string id){Publish(id+"-"+Role+".txt","ok");await Wait(()=>File.Exists(PathFor(id+"-"+(host?"guest":"host")+".txt")),"peer barrier "+id);}
 async Task Connect(){
 if(!host){await Wait(()=>File.Exists(PathFor("code.txt")),"code");typeof(M0aSessionController).GetField("_code",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,File.ReadAllText(PathFor("code.txt")).Trim());}
 await Invoke(c,"ConnectAsync",host);
 await Wait(()=>Ready()&&c.GameReadyCount>0,"snapshot/player ready");
 if(host){Check(c.GameReadyCount==1,"creator count");Loop.RequestReady(true);await Wait(()=>m.Snapshot.Loop.LeftReady,"solo ready");
 Check(m.Snapshot.Phase==M0bPhase.Waiting&&m.Snapshot.Round==0,"one ready started");Record("one ready remains Waiting");Publish("code.txt",c.Session.Code);}
 await Wait(()=>Ready()&&c.GameReadyCount==2&&Recovery.Snapshot.Armed,"both real clients ready");
 Record($"CONNECTED auth={c.PlayerId} slot={c.LocalSide} lobby={c.Session.PlayerCount} ready={c.GameReadyCount} room={m.Snapshot.RoomId}");
 }
 async Task BeginProbeMatch(int game){
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Waiting&&c.GameReadyCount==2,"waiting for both reset players");
 if(game>0){
 if(host){Loop.RequestReady(true);await Wait(()=>m.Snapshot.Loop.LeftReady,"first ready");Publish("one-ready-"+game+".txt","ok");}
 else {await Wait(()=>File.Exists(PathFor("one-ready-"+game+".txt")),"one ready");double stop=Time.realtimeSinceStartupAsDouble+1;await Wait(()=>Time.realtimeSinceStartupAsDouble>=stop,"one ready observation");Check(m.Snapshot.Phase==M0bPhase.Waiting&&!m.Snapshot.Loop.RightReady,"one ready restarted");}
 }
 if(!host)Loop.RequestReady(true);
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Preparing,"Preparing");
 Check(m.Snapshot.Round==1&&m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3,"new match reset");
 Check(!m.Snapshot.Ball.Loop.PickupWindowStarted,"pickup budget during preparation");
 Record($"PREPARING match={m.Snapshot.Loop.MatchGeneration} phaseLeft={m.Snapshot.PhaseRemaining(m.ClockNow):F3} first={m.Snapshot.Ball.Loop.FirstSide}");
 Capture("preparing-"+game);if(scenario=="Preparing")return;
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Playing,"Playing");Record("PLAYING");Capture("playing-"+game);
 }
 int Players(){int n=0;foreach(var o in c.Netcode.SpawnManager.SpawnedObjects.Values)if(o.IsPlayerObject)n++;return n;}
 async Task Replay(int game){
 await Barrier("result-"+game);
 ulong generation=m.Snapshot.Loop.MatchGeneration;
 if(host){Loop.RequestRematch();await Wait(()=>(m.Snapshot.Loop.RematchMask&1)!=0,"one replay");Publish("replay-one-"+game+".txt","ok");}
 else {await Wait(()=>File.Exists(PathFor("replay-one-"+game+".txt")),"one replay");double until=Time.realtimeSinceStartupAsDouble+1;
 await Wait(()=>Time.realtimeSinceStartupAsDouble>=until,"result observation");Check(m.Snapshot.Phase==M0bPhase.MatchEnd&&m.Snapshot.Loop.Sealed,"one replay erased opponent result");Loop.RequestRematch();}
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Waiting,"both replay to lobby");
 Check(m.Snapshot.Loop.MatchGeneration==generation&&!m.Snapshot.Loop.LeftReady&&!m.Snapshot.Loop.RightReady,"replay auto started/reset generation");
 Record($"REPLAY Waiting preserved score={m.Snapshot.Left.Wins}-{m.Snapshot.Right.Wins} resultMatch={m.Snapshot.Loop.ResultMatch}");await Barrier("lobby-observed-"+game);
 }
 async Task Scores(){
 int[][] games={new[]{0,0,0},new[]{0,-1,1,-1,0},new[]{0,1,-1,-1,-1},new[]{-1,-1,-1,-1,-1}};
 for(int game=0;game<games.Length;game++){
 if(game>0){await Replay(game-1);await BeginProbeMatch(game);}
 int winsA=0,winsB=0;int first=m.Snapshot.Ball.Loop.FirstSide;
 for(int i=0;i<games[game].Length;i++){
 int round=i+1,winner=games[game][i];await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Playing&&m.Snapshot.Round==round,"round playing "+round);
 Check(m.Snapshot.Ball.Loop.AssignedSide==(first+i)%2,"allocation alternation");Check(Players()==2,"duplicate identity");Check(m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3,"HP reset");
 Check(m.Snapshot.Bodies.Left.Motion.Feet==new Vector3(-6,0,0)&&m.Snapshot.Bodies.Right.Motion.Feet==new Vector3(6,0,0),"spawn six metres");
 await Barrier("before-"+game+"-"+round);
 if(m.CanWrite)Check(Loop.TestResult(winner),"fixture elimination");
 if(winner==0)winsA++;if(winner==1)winsB++;
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.RoundEnd&&m.Snapshot.Loop.ResolvedRound==round,"end round snapshot");
 Check(m.Snapshot.Left.Wins==winsA&&m.Snapshot.Right.Wins==winsB&&m.Snapshot.Loop.CompletedRounds==round&&m.Snapshot.Loop.RoundWinner==winner,"shared score");
 Record($"ROUND result game={game} round={round} winner={winner} score={winsA}-{winsB} assigned={m.Snapshot.Ball.Loop.AssignedSide} generations={m.Snapshot.Bodies.Left.Generation}/{m.Snapshot.Bodies.Right.Generation}");
 Capture("round-result-"+game+"-"+round);await Barrier("after-"+game+"-"+round);
 }
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.MatchEnd,"MatchEnd");Check(m.Snapshot.Loop.Sealed&&m.Snapshot.Loop.FinalLeftWins==winsA&&m.Snapshot.Loop.FinalRightWins==winsB,"sealed score");
 Check(m.Snapshot.Loop.ResultWinner==(winsA==winsB?-1:winsA>winsB?0:1),"winner");Record($"MATCH game={game} sealed {winsA}-{winsB} rounds={m.Snapshot.Loop.CompletedRounds}");
 }
 }
 async Task RecoverPhase(){
 M0bPhase phase=(M0bPhase)Enum.Parse(typeof(M0bPhase),scenario);
 if(phase==M0bPhase.RoundEnd){await Barrier("end-fixture");if(m.CanWrite)Loop.TestResult(0);await Wait(()=>Ready()&&m.Snapshot.Phase==phase,"RoundEnd");}
 double stageAt=m.Snapshot.PhaseStartedAt;
 await Wait(()=>Ready()&&m.Snapshot.Phase==phase&&m.ClockNow-stageAt>=.7,"mid-phase");
 await Barrier("phase-ready");
 bool disconnecting=Role==disconnectRole;bool began=false,countdown=false;double deadline=0;M0bMatchSnapshot held=default;
 await Wait(()=>{
 bool ready=Ready();var state=ready?m.Snapshot:c.Recovery.CachedMatch;
 if(disconnecting&&!began&&ready){began=true;Record($"TEST DISCONNECT phase={state.Phase} left={state.PhaseRemaining(m.ClockNow):F3} match={state.Loop.MatchGeneration} round={state.Round}");c.Recovery.BeginRecovery(6);return false;}
 if(!ready)return false;
 var r=Recovery.Snapshot;
 if(r.Stage==M0cRecoveryStage.Reconnecting){
 if(deadline==0){deadline=r.Deadline;Record($"PAUSE deadline={deadline:F3} now={m.ClockNow:F3} left={state.PhaseRemaining(m.ClockNow):F3}");}
 Check(deadline==r.Deadline,"deadline restarted");
 if(!disconnecting&&!File.Exists(PathFor("held.bin"))){held=state;using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(held);File.WriteAllBytes(PathFor("held.bin"),w.ToArray());}Record("takeover published frozen snapshot");}
 }
 if(r.Stage==M0cRecoveryStage.ResumeCountdown){
 if(!countdown){Check(File.Exists(PathFor("held.bin")),"missing frozen snapshot");using(var reader=new FastBufferReader(File.ReadAllBytes(PathFor("held.bin")),Allocator.Temp))reader.ReadValueSafe(out held);
 if(deadline==0)deadline=r.Deadline;Record($"ACK COUNTDOWN deadline={r.Deadline:F3} now={m.ClockNow:F3} resumeAt={r.ResumeAt:F3} left={state.PhaseRemaining(m.ClockNow):F3}");}
 Check(r.Deadline==deadline&&state.Loop.Equals(held.Loop)&&state.Round==held.Round&&state.Phase==held.Phase&&state.Ball.Equals(held.Ball)&&state.Bodies.Equals(held.Bodies)&&state.FrozenPhaseSeconds==held.FrozenPhaseSeconds,"pause snapshot/progress changed");
 Check(Players()==2,"duplicate restored player");countdown=true;
 }
 if(r.Stage==M0cRecoveryStage.Finished||c.Recovery.LocalStopped)throw new Exception("recovery terminal "+r.EndReason);
 return countdown&&r.Stage==M0cRecoveryStage.Running&&!c.Recovery.IsRecovering;
 },"restored/countdown/resumed");
 Check(m.Snapshot.Phase==phase&&m.Snapshot.Round==held.Round&&m.Snapshot.Left.Wins==held.Left.Wins&&m.Snapshot.Right.Wins==held.Right.Wins,"resumed phase/score changed");
 Capture("recovery-resumed");Record($"RESUMED remaining={m.Snapshot.PhaseRemaining(m.ClockNow):F3} writer={m.Snapshot.WriterAuthenticationId}");await Barrier("recovered");
 }
 async Task Terminal(){
 if(scenario=="forfeit"){
  await Barrier("forfeit-ready");
  if(host)Recovery.ScopedForfeitRpc(new FixedString64Bytes(c.PlayerId),m.Snapshot.RoomId,m.Snapshot.Loop.MatchGeneration,m.Snapshot.Round,Recovery.Snapshot.Epoch);
  await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.MatchEnd&&m.Snapshot.Loop.Sealed,"forfeit terminal");
  Check(m.Snapshot.Loop.Reason==M4aEndReason.VoluntaryLeave&&m.Snapshot.Loop.ResultWinner==1&&m.Snapshot.Loop.CompletedRounds==0,"forfeit whole match, no round score");
  var result=m.Snapshot.Loop;Recovery.ScopedForfeitRpc(new FixedString64Bytes(c.PlayerId),m.Snapshot.RoomId,m.Snapshot.Loop.MatchGeneration,m.Snapshot.Round,Recovery.Snapshot.Epoch);
  Check(m.Snapshot.Loop.ResultWinner==result.ResultWinner,"late forfeit flipped result");
  Record("FORFEIT sealed whole match 0-0 winner1; late request rejected");
  await Replay(0);Check(Recovery.Snapshot.Stage==M0cRecoveryStage.Running,"finished recovery reset on lobby");
  await BeginProbeMatch(1);Check(m.Snapshot.Loop.MatchGeneration==2&&m.Snapshot.Left.Wins==0&&m.Snapshot.Right.Wins==0,"after forfeit replay clean");
  Record("FORFEIT replay/reset PASS");return;
 }
 await Barrier("timeout-ready");bool disconnecting=Role==disconnectRole;
 if(disconnecting)c.Recovery.BeginRecovery(20);
 await Wait(()=>{
  if(!Ready())return disconnecting&&c.Recovery.LocalStopped;
  if(Recovery.Snapshot.Stage!=M0cRecoveryStage.Finished)return false;
  Check(m.Snapshot.Loop.Sealed&&m.Snapshot.Loop.Reason==M4aEndReason.ReconnectTimeout&&m.Snapshot.Phase==M0bPhase.MatchEnd&&m.Snapshot.Loop.CompletedRounds==0,"timeout whole match");
  Check(m.Snapshot.Loop.ResultWinner==(disconnectRole=="host"?1:0),"timeout winner");
  Record("TIMEOUT authoritative seal, no next round");return true;
 },"timeout/terminal");
 if(disconnecting){Check(!c.Recovery.IsRecovering&&c.Recovery.CachedMatch.Phase==M0bPhase.MatchEnd,"local retry still alive");Record("TIMEOUT local stopped; no invented authoritative result");}
 }
 M1Movement Local(){foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values)if(obj.IsPlayerObject&&obj.OwnerClientId==c.Netcode.LocalClientId&&obj.TryGetComponent<M1Movement>(out var move))return move;return null;}
 async Task RealHits(){
 for(int count=0;count<5;count++){
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Playing&&m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing,"bodies playing");
 int receiver=m.Snapshot.Ball.Loop.ReceiverSlot;ulong hits=m.Snapshot.Ball.HitCount;int hpA=m.Snapshot.Left.Hp,hpB=m.Snapshot.Right.Hp;
 if(c.LocalSide==receiver){
 await Wait(()=>m.Snapshot.Ball.Mode==M0dBallMode.Free&&!m.Snapshot.Ball.CanDamage&&!DodgeDislodge.M2.M2BallRules.WrongReceiverSide(m.Snapshot.Ball.Position,m.Snapshot.Ball.Loop),"Free receiver ball");
 var movement=Local();var motion=movement.Snapshot;motion.Feet=new Vector3(m.Snapshot.Ball.Position.x,0,m.Snapshot.Ball.Position.z);motion.Aim=receiver==0?Vector3.right:Vector3.left;
 Check(movement.Restore(motion,m.Context.RoomId,c.PlayerId,receiver,Recovery.Snapshot.Epoch),"scripted move to real pickup");
 var ball=m.GetComponent<M0dBallState>();
 await Wait(()=>ball.MotionFor(c.Netcode.LocalClientId).Enabled,"published native movement");
 double nextPickup=0;
 await Wait(()=>{if(m.Snapshot.Ball.Mode==M0dBallMode.Held)return true;if(Time.realtimeSinceStartupAsDouble>=nextPickup){nextPickup=Time.realtimeSinceStartupAsDouble+.25;ball.RequestPickup();}return false;},"real pickup after native pose publication");
 var target=Recovery.Snapshot.Peer(1-receiver).Motion.Feet;
 var aim=target-motion.Feet;aim.y=0;aim.Normalize();
 ball.RequestThrow(aim,M0dShotKind.Low,1);
 }
 await Wait(()=>Ready()&&m.Snapshot.Ball.HitCount==hits+1,"real swept ball hit");
 Check(m.Snapshot.Slot(1-receiver).Hp==(1-receiver==0?hpA:hpB)-1,"one HP per hit");
 Record($"REAL HIT shot={m.Snapshot.Ball.ShotId} victim={1-receiver} HP={m.Snapshot.Left.Hp}/{m.Snapshot.Right.Hp} phase={m.Snapshot.Phase} gen={m.Snapshot.Bodies.Body(1-receiver).Generation}");
 await Barrier("real-hit-"+count);
 }
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.RoundEnd,"real HP0 ends round");
 Check(m.Snapshot.Left.Wins+m.Snapshot.Right.Wins==1&&m.Snapshot.Loop.CompletedRounds==1,"real elimination one score");
 Check(m.Snapshot.Bodies.Body(m.Snapshot.Left.Hp==0?0:1).Phase==M3Phase.Eliminated,"final ragdoll retained");
 Record("REAL HP0 -> common round resolver, final ragdoll");Capture("real-final-ragdoll");CaptureEndMid();
 await Wait(()=>Ready()&&m.Snapshot.Round==2&&m.Snapshot.Phase==M0bPhase.Preparing,"next round reset");
 Check(m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3&&Players()==2&&!m.Snapshot.Ball.CanDamage,"real next round clean");Record("REAL round2 reset PASS");Capture("real-round2-reset");
 }
 async void Run(){
 end=Time.realtimeSinceStartupAsDouble+(scenario=="scores"?300:scenario=="real-hits"?180:110);
 try{await Wait(()=>M0aSessionController.Instance!=null,"scene");c=M0aSessionController.Instance;Record("BEGIN real MPS/Auth/DA scripted; scenario="+scenario+"; NOT manual GUI or real outage");await Connect();await BeginProbeMatch(0);
 if(scenario=="scores")await Scores();else if(scenario=="real-hits")await RealHits();else if(scenario=="forfeit"||scenario=="timeout")await Terminal();else await RecoverPhase();
 await Barrier("finished");
 await Invoke(c,"LeaveRoomAsync");Record("cleanup");File.WriteAllText(PathFor(Role+".PASS"),"real Cloud scripted "+scenario);
 Quit(0);
 }catch(Exception e){Record("FAIL "+e);File.WriteAllText(PathFor(Role+".FAIL"),e.ToString());try{if(c!=null)await Invoke(c,"LeaveRoomAsync");}catch{}Quit(1);}
 }
 void Quit(int code){
#if UNITY_EDITOR
 UnityEditor.EditorApplication.Exit(code);
#else
 Application.Quit(code);
#endif
 }
#endif
 }
}