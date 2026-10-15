using System;using System.IO;using System.Reflection;using System.Threading.Tasks;
using UnityEngine;using Unity.Netcode;using Unity.Collections;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M3;using DodgeDislodge.M4a;
namespace DodgeDislodge.M4b {
 // Explicit opt-in development probe. Production lobby requests and ball RPCs over real MPS/DA.
 public sealed class M4bCloudProbe:MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 bool host;string evidence,scenario,disconnectRole;M0aSessionController c;M0bMatchState m;double end;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){
 var args=Environment.GetCommandLineArgs();string role=M0aLocalSettings.Argument(args,"-dd-m4b-probe","");
 if(role!="host"&&role!="guest")return;
 var p=new GameObject("Opt-in M4b Cloud scripted probe").AddComponent<M4bCloudProbe>();p.host=role=="host";
 p.evidence=M0aLocalSettings.Argument(args,"-dd-m4b-evidence",Path.Combine(Application.temporaryCachePath,"m4b-cloud"));
 p.scenario=M0aLocalSettings.Argument(args,"-dd-m4b-scenario","scores");p.disconnectRole=M0aLocalSettings.Argument(args,"-dd-m4b-disconnect-role","host");
#if UNITY_EDITOR
 UnityEditor.EditorApplication.update+=p.EditorHeartbeat;
#endif
 p.Run();
 }
#if UNITY_EDITOR
 double heartbeat;
 void EditorHeartbeat(){
 if(Time.realtimeSinceStartupAsDouble<heartbeat)return;heartbeat=Time.realtimeSinceStartupAsDouble+3;
 Directory.CreateDirectory(evidence);
 File.WriteAllText(PathFor("editor-status.txt"),$"editorPlaying={UnityEditor.EditorApplication.isPlaying} paused={UnityEditor.EditorApplication.isPaused} frame={Time.frameCount} netListening={c?.Netcode?.IsListening} connected={c?.Netcode?.IsConnectedClient} session={c?.Session?.State} gameReady={c?.GameReadyCount}");
 if(UnityEditor.EditorApplication.isPlaying&&UnityEditor.EditorApplication.isPaused){Record("TEST HARNESS resumed Editor Error Pause; raw error retained, not manual GUI");UnityEditor.EditorApplication.isPaused=false;}
 }
#endif
 string Role=>host?"host":"guest";string PathFor(string name)=>Path.Combine(evidence,name);
 void Record(string line){Directory.CreateDirectory(evidence);File.AppendAllText(PathFor(Role+".txt"),$"{Time.realtimeSinceStartupAsDouble:F3} utc={DateTime.UtcNow:O} {line}\n");Debug.Log("[M4b Cloud scripted] "+line);}
 void Publish(string name,string text){var temp=PathFor(Role+"-"+name+".writing");File.WriteAllText(temp,text);if(File.Exists(PathFor(name)))File.Replace(temp,PathFor(name),null);else File.Move(temp,PathFor(name));}
 void Check(bool condition,string why){if(!condition)throw new Exception(why);}
 async Task Wait(Func<bool> predicate,string why){while(!predicate()){if(File.Exists(PathFor("CANCEL")))throw new OperationCanceledException("probe cancellation requested");if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(why);await Task.Yield();}}
 bool Ready(){m=M0bMatchState.FindFor(c?.Netcode);return m?.Ready==true&&m.GetComponent<M0cRecoveryState>()?.Ready==true&&m.Snapshot.Loop.Enabled;}
 void Capture(string name){if(!Application.isBatchMode&&Array.IndexOf(Environment.GetCommandLineArgs(),"-dd-m4b-gui-evidence")>=0)StartCoroutine(Frame(name));}
 System.Collections.IEnumerator Frame(string name){yield return new WaitForEndOfFrame();if(scenario.StartsWith("m4c-"))yield return new WaitForEndOfFrame();if(!Ready())yield break;
 if(scenario.StartsWith("m4c-")){DodgeDislodge.M4c.M4cRenderEvidence.Save(Camera.main,PathFor(Role+"-"+name+".png"));Record("OFFSCREEN camera rendered "+name+" (actual URP scene, excludes HUD; scripted, not manual GUI)");}
 else {var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(PathFor(Role+"-"+name+".png"),texture.EncodeToPNG());Destroy(texture);Record("GUI RENDER captured "+name+" (scripted input, not manual)");}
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
 if(!host&&scenario=="network-lifecycle"){
 bool injected=false;
 M0cScopedNetworkHandler.TestBeforeSdkConfigure=configuration=>{
  if(injected)return;injected=true;
  var field=typeof(Unity.Services.Multiplayer.NetworkConfiguration).GetField("<RelayServerData>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic);
  var data=configuration.RelayServerData;
  data.Endpoint=Unity.Networking.Transport.NetworkEndpoint.LoopbackIpv4.WithPort(1);
  field.SetValue(configuration,data);
  Record("FIXTURE divert ONLY this Join Relay endpoint to loopback:1; actual UTP BIND/NGO failure expected, NOT home-WiFi evidence");
 };
 bool rejected=false;try{await Invoke(c,"ConnectAsync",false);}catch(Exception e){rejected=true;Record("EXPECTED JOIN failure "+e.GetType().Name);}
 finally{M0cScopedNetworkHandler.TestBeforeSdkConfigure=null;}
 Check(injected&&rejected&&!c.Netcode.IsListening&&!c.Netcode.ShutdownInProgress&&c.Session==null,"failed Join not fully cleaned");
 var room=File.ReadAllText(PathFor("room-id.txt")).Trim();
 // Cleanup has already queried service membership for this exact failed code and awaited removal ACK.
 // A second immediate GetJoined would exceed Lobby's endpoint limit and tests the fixture, not cleanup.
 Check(c.LastFailedJoinMembershipReconciled,"failed Join backend membership not reconciled");
 Record("JOIN failure local stopped, backend membership absent; retry same room without restart");
 }
 var connecting=Invoke(c,"ConnectAsync",host);await Wait(()=>connecting.IsCompleted,"MPS initial connect");await connecting;
 await Wait(()=>Ready()&&c.GameReadyCount>0,"snapshot/player ready");
 if(host){Check(c.GameReadyCount==1,"creator count");Loop.RequestReady(true);await Wait(()=>m.Snapshot.Loop.LeftReady,"solo ready");
 Check(m.Snapshot.Phase==M0bPhase.Waiting&&m.Snapshot.Round==0,"one ready started");Record("one ready remains Waiting");Publish("code.txt",c.Session.Code);Publish("room-id.txt",c.Session.Id);}
 string readiness="";
 await Wait(()=>{if(scenario.StartsWith("m4c-")&&Ready()){var snap=m.Snapshot;var r=Recovery.Snapshot;var motion=Local()?.Snapshot??default;
 string key=$"{c.GameReadyCount}/{snap.FindSlot(c.PlayerId)}/{snap.Left.Present}/{snap.Right.Present}/{r.Armed}/{r.Left.HasPose}/{r.Right.HasPose}/{motion.Enabled}/{motion.BodyGeneration}/{snap.Bodies.Left.Generation}/{snap.Bodies.Right.Generation}";
 if(readiness!=key){readiness=key;Record("M4c initial readiness ready/slot/present/armed/pose/local-motion/body-gen="+key);}}
 return Ready()&&c.GameReadyCount==2&&Recovery.Snapshot.Armed;},"both real clients ready");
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

 M4bState Utilities=>m.GetComponent<M4bState>();
 async Task OwnerAt(Vector3 point){var move=Local();var motion=move.Snapshot;point.y=0;motion.Feet=point;motion.Velocity=Vector3.zero;motion.Aim=c.LocalSide==0?Vector3.right:Vector3.left;
 Check(move.Restore(motion,m.Context.RoomId,c.PlayerId,c.LocalSide,Recovery.Snapshot.Epoch),"scripted owner placement");double at=Time.realtimeSinceStartupAsDouble+.3;
 await Wait(()=>Time.realtimeSinceStartupAsDouble>=at&&m.GetComponent<M0dBallState>().MotionFor(c.Netcode.LocalClientId).Enabled,"native owner pose publication");if(scenario.StartsWith("m4c-"))Record($"M4c OWNER POSE slot={c.LocalSide} requested={point} local={move.Snapshot.Feet} settings={move.Settings.CourtHalfWidth}/{move.Settings.CourtHalfDepth} body={move.Snapshot.BodyGeneration} epoch={move.Snapshot.Epoch}/{Recovery.Snapshot.Epoch}");}
 async Task UtilitySet(M4bKind first,M4bKind second){await Barrier("setup-"+first+"-"+second);
 if(m.CanWrite){for(int slot=0;slot<2;slot++){Check(Utilities.TestGrant(slot,first),"fixture grant Q");if(second!=M4bKind.None)Check(Utilities.TestGrant(slot,second),"fixture grant E");}}
 await Wait(()=>Ready()&&m.Snapshot.Utilities.Left.Q.Kind==first&&m.Snapshot.Utilities.Right.Q.Kind==first&&(second==M4bKind.None||m.Snapshot.Utilities.Left.E.Kind==second&&m.Snapshot.Utilities.Right.E.Kind==second),"fixture inventory replicated");
 // Confirm both peers observed fixture before either may consume Q; network variables can coalesce intermediate snapshots.
 await Barrier("inventory-observed-"+first+"-"+second);Record("fixture inventory acknowledged by both peers before use");
 }
 async Task InventoryGlove(){
 await UtilitySet(M4bKind.Glove,M4bKind.Glove);ulong e=m.Snapshot.Utilities.Peer(c.LocalSide).E.Id;
 Utilities.Request(0,M4bAction.Use);await Wait(()=>Ready()&&m.Snapshot.Utilities.Peer(c.LocalSide).Glove&&!m.Snapshot.Utilities.Peer(c.LocalSide).Q.Exists,"activate Q");
 Utilities.Request(1,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).LastReason.ToString()=="Glove already pending","stack rejected");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e,"stack consumed E");Record("Q consumed, fixed E kept, duplicate glove rejects stack");await Barrier("glove-both");
 await Wait(()=>Ready()&&m.Snapshot.Utilities.Wave>=1&&m.Snapshot.Utilities.Count(c.LocalSide)>0,"real20s spawn");
 var u=m.Snapshot.Utilities;Check(u.Count(0)==1&&u.Count(1)==1,"first actual wave one per side");Record($"REAL spawn wave={u.Wave} game={m.Snapshot.MatchElapsed(m.ClockNow):F3} ids={u.Drop(0).Item.Id}/{u.Drop(3).Item.Id} kinds={u.Drop(0).Item.Kind}/{u.Drop(3).Item.Kind}");Capture("real-wave20");
 var d=u.Drop(c.LocalSide*3);await OwnerAt(d.Position);double retry=0;
 await Wait(()=>{if(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==d.Item.Id)return true;if(Time.realtimeSinceStartupAsDouble>=retry){retry=Time.realtimeSinceStartupAsDouble+.25;m.GetComponent<M0dBallState>().RequestPickup();}return false;},"F utility picked");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e&&m.Snapshot.Utilities.Peer(c.LocalSide).Glove,"F preserves fixed E and pending glove");
 Record("REAL floor item F picked id="+d.Item.Id);await Barrier("picked");
 ulong q=m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id;
 for(int count=0;count<2;count++){
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing,"both bodies controllable");
 await Barrier("shot-ready-"+count);int receiver=m.Snapshot.Ball.Loop.ReceiverSlot;ulong hits=m.Snapshot.Ball.HitCount;int oldA=m.Snapshot.Left.Hp,oldB=m.Snapshot.Right.Hp;
 if(c.LocalSide==receiver){
 await Wait(()=>m.Snapshot.Ball.Mode==M0dBallMode.Free||m.Snapshot.Ball.Mode==M0dBallMode.Held,"pickup/held ball");var ball=m.GetComponent<M0dBallState>();
 if(m.Snapshot.Ball.Mode!=M0dBallMode.Held){await Wait(()=>!m.Snapshot.Ball.CanDamage&&!DodgeDislodge.M2.M2BallRules.WrongReceiverSide(m.Snapshot.Ball.Position,m.Snapshot.Ball.Loop),"Free receiver ball");await OwnerAt(m.Snapshot.Ball.Position);double fAt=0;
 await Wait(()=>{if(m.Snapshot.Ball.Mode==M0dBallMode.Held)return true;if(Time.realtimeSinceStartupAsDouble>=fAt){fAt=Time.realtimeSinceStartupAsDouble+.25;ball.RequestPickup();}return false;},"real F ball");
 }
 var origin=Local().Snapshot.Feet;var target=Recovery.Snapshot.Peer(1-receiver).Motion.Feet;var direction=target-origin;direction.y=0;direction.Normalize();ball.RequestThrow(direction,M0dShotKind.Low,.5f);
 }
 await Wait(()=>Ready()&&m.Snapshot.Ball.HitCount==hits+1,"boosted production swept hit");
 Check(m.Snapshot.Slot(1-receiver).Hp==(1-receiver==0?oldA:oldB)-1&&m.Snapshot.Ball.GloveApplied&&Mathf.Abs(m.Snapshot.Ball.LaunchSpeed-28.6f)<.001f&&!m.Snapshot.Utilities.Peer(receiver).Glove,"actual glove shot/HP/consumption");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==q&&m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e,"hit keeps inventory");
 Record($"REAL glove hit shot={m.Snapshot.Ball.ShotId} receiver={receiver} speed={m.Snapshot.Ball.LaunchSpeed:F2} HP={m.Snapshot.Left.Hp}/{m.Snapshot.Right.Hp} generations={m.Snapshot.Bodies.Left.Generation}/{m.Snapshot.Bodies.Right.Generation}");Capture("glove-hit-"+count);
 await Barrier("hit-"+count);
 }
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing,"body replacement after hit");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==q&&m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e,"respawn kept inventory");
 Record("body generation replaced, inventory preserved");await Barrier("reset-fixture");
 if(m.CanWrite)Loop.TestResult(0);await Wait(()=>Ready()&&m.Snapshot.Round==2,"round reset");
 Check(!m.Snapshot.Utilities.Left.Q.Exists&&!m.Snapshot.Utilities.Right.Q.Exists&&!m.Snapshot.Utilities.Left.Glove&&!m.Snapshot.Utilities.Right.Glove&&m.Snapshot.Utilities.Count(0)==0&&m.Snapshot.Utilities.Count(1)==0,"round cleared all utilities");
 Capture("round2-clean");Record("next round utility reset PASS");
 }
 async Task GlueHeal(){
 await UtilitySet(M4bKind.Glue,M4bKind.Heal);await Barrier("hp-fixture");if(m.CanWrite){Utilities.TestHp(0);Utilities.TestHp(1);}
 await Wait(()=>m.Snapshot.Left.Hp==2&&m.Snapshot.Right.Hp==2,"fixture HP2");
 Utilities.Request(1,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).Healing,"heal begun");double at=m.Snapshot.Utilities.Peer(c.LocalSide).HealDeadline;
 Capture("heal-progress");
 await Wait(()=>m.Snapshot.Slot(c.LocalSide).Hp==3&&!m.Snapshot.Utilities.Peer(c.LocalSide).E.Exists,"configured heal completion");
 Record($"HEAL complete deadline={at:F3} game={m.Snapshot.MatchElapsed(m.ClockNow):F3} HP={m.Snapshot.Slot(c.LocalSide).Hp}");
 ulong q=m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id;Utilities.Request(0,M4bAction.PlaceGlue,new Vector3(c.LocalSide==0?-2:2,0,0));
 await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).LastReason.ToString()=="Invalid opponent floor","reject glue wrong side");Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==q,"invalid consumed glue");
 Utilities.Request(0,M4bAction.PlaceGlue,new Vector3(c.LocalSide==0?.8f:-.8f,0,0));await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Q.Exists,"glue accepted");
 await Barrier("zones-ready");var s=m.Snapshot;
 Check(s.Utilities.Zone(0).Id!=0&&s.Utilities.Zone(1).Id!=0,"two public regions");
 await OwnerAt(new Vector3(c.LocalSide==0?-1:1,0,0));Check(M4bRules.InGlue(m.Snapshot.Utilities,Local().Snapshot.Feet,m.Snapshot.MatchElapsed(m.ClockNow)),"own/enemy glue union");
 Capture("public-glue");Record("GLUE wrong center kept item; valid consumed once; own/enemy in overlapping public zones");
 Utilities.RequestJump(Local());await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).LastReason.ToString()=="Jump rejected: glue/body/air","authority glue jump rejection");
 Record("JUMP authority rejected grounded in overlap (production request, scripted, not GUI)");
 await Wait(()=>Ready()&&m.Snapshot.Utilities.Zone(0).Id==0&&m.Snapshot.Utilities.Zone(1).Id==0,"5 gameplay seconds expiry");Record("GLUE expiry PASS");Utilities.RequestJump(Local());
 await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).LastReason.ToString()=="Jump approved","authority jump after glue expiry");
 Record("JUMP authority approved after expiry; local airborne observation="+Local().Snapshot.Jumping+" (not manual GUI)");
 }
 async Task GloveRange(){
 await UtilitySet(M4bKind.Glove,M4bKind.Glove);
 for(int count=0;count<4;count++){
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing,"range bodies ready");
 await OwnerAt(new Vector3(c.LocalSide==0?-1.5f:1.5f,0,0));await Barrier("range-ready-"+count);
 int receiver=m.Snapshot.Ball.Loop.ReceiverSlot;ulong hits=m.Snapshot.Ball.HitCount;int oldHp=m.Snapshot.Slot(1-receiver).Hp;
 if(c.LocalSide==receiver){
 int cell=m.Snapshot.Utilities.Peer(receiver).Q.Exists?0:1;Utilities.Request(cell,M4bAction.Use);
 await Wait(()=>m.Snapshot.Utilities.Peer(receiver).Glove,"range buff");
 Utilities.Request(cell,M4bAction.ChargeStart);await Wait(()=>m.Snapshot.Utilities.Peer(receiver).Charging,"range simulated charge start");
 Utilities.Request(cell,M4bAction.ChargeStop);await Wait(()=>!m.Snapshot.Utilities.Peer(receiver).Charging,"range charge cancel");Check(m.Snapshot.Utilities.Peer(receiver).Glove,"cancel retains range buff");
 var ball=m.GetComponent<M0dBallState>();double next=0;
 await Wait(()=>{if(m.Snapshot.Ball.Mode==M0dBallMode.Held)return true;if(m.Snapshot.Ball.Mode==M0dBallMode.Free&&!m.Snapshot.Ball.CanDamage&&!DodgeDislodge.M2.M2BallRules.WrongReceiverSide(m.Snapshot.Ball.Position,m.Snapshot.Ball.Loop)&&Time.realtimeSinceStartupAsDouble>=next){next=Time.realtimeSinceStartupAsDouble+.35;var mot=Local().Snapshot;mot.Feet=m.Snapshot.Ball.Position;mot.Feet.y=0;mot.Velocity=Vector3.zero;Local().Restore(mot,m.Context.RoomId,c.PlayerId,c.LocalSide,Recovery.Snapshot.Epoch);ball.RequestPickup();}return false;},"range ball pickup");
 var direction=ball.MotionFor(Recovery.Snapshot.Peer(1-receiver).ClientId).Feet-Local().Snapshot.Feet;direction.y=0;direction.Normalize();
 ball.RequestThrow(direction,(count%2==0?M0dShotKind.Low:M0dShotKind.High),count<2?0:.5f);
 }
 await Wait(()=>Ready()&&m.Snapshot.Ball.HitCount==hits+1,"range production hit");float expected=count<2?15.6f:28.6f;
 Check(Mathf.Abs(m.Snapshot.Ball.LaunchSpeed-expected)<.001f&&m.Snapshot.Ball.GloveApplied&&m.Snapshot.Ball.ShotSpeedMultiplier==1.3f&&m.Snapshot.Ball.AppliedChargeSeconds==.5f&&m.Snapshot.Ball.DamageCutoffSpeed==8&&m.Snapshot.Slot(1-receiver).Hp==oldHp-1&&!m.Snapshot.Utilities.Peer(receiver).Glove,"range snapshot/HP/cutoff/single buff");
 Record($"RANGE shot={m.Snapshot.Ball.ShotId} kind={m.Snapshot.Ball.Kind} receiver={receiver} speed={m.Snapshot.Ball.LaunchSpeed:F1} damage=1 cutoff={m.Snapshot.Ball.DamageCutoffSpeed:F1}");await Barrier("range-hit-"+count);
 }
 Record("GLOVE range PASS both minimum15.6/maximum28.6, both low/high, cancel/ragdoll keeps inventory, single consume");
 }
 async Task UtilityRecovery(){
 bool heal=scenario=="recovery-heal"||scenario=="recovery-heal-drop",world=scenario=="recovery-world";
 await UtilitySet(heal?M4bKind.Heal:world?M4bKind.Glue:M4bKind.Glove,world?M4bKind.Glove:scenario=="recovery-heal-drop"?M4bKind.Glue:M4bKind.None);
 if(world){
 Utilities.Request(0,M4bAction.PlaceGlue,new Vector3(c.LocalSide==0?.8f:-.8f,0,0));
 await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Q.Exists,"world glue placement");
 await Barrier("world-zones");
 if(m.CanWrite){
 Check(Utilities.TestSpawn(0,M4bKind.Glove,new Vector3(-7,0,-3)),"world glove fixture");
 Check(Utilities.TestSpawn(0,M4bKind.Heal,new Vector3(-7,0,3)),"world heal fixture");
 Check(Utilities.TestSpawn(1,M4bKind.Glue,new Vector3(7,0,-3)),"world glue fixture");
 Check(Utilities.TestSpawn(1,M4bKind.Heal,new Vector3(7,0,3)),"world heal fixture");
 }
 await Wait(()=>m.Snapshot.Utilities.Count(0)==2&&m.Snapshot.Utilities.Count(1)==2&&m.Snapshot.Utilities.Zone(0).Id!=0&&m.Snapshot.Utilities.Zone(1).Id!=0,"world items and regions replicated");
 await Barrier("world-observed");Record("WORLD fixture4 floor items/all3 glyphs and2 production glue zones; timers active");Capture("world-before-recovery");
 }

 if(scenario=="recovery-heal-drop"){
 Utilities.Request(1,M4bAction.Drop);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).E.Exists&&m.Snapshot.Utilities.Count(c.LocalSide)==1,"ground dropped budget15 before recovery");await Barrier("recovery-drops");
 }
 if(heal){await Barrier("recovery-hp");if(m.CanWrite){Utilities.TestHp(0);Utilities.TestHp(1);}await Wait(()=>m.Snapshot.Left.Hp==2&&m.Snapshot.Right.Hp==2,"HP2");}
 Utilities.Request(world?1:0,M4bAction.Use);
 await Wait(()=>Ready()&&(heal?m.Snapshot.Utilities.Peer(c.LocalSide).Healing:m.Snapshot.Utilities.Peer(c.LocalSide).Glove),"pending effect replicated");
 await Barrier("effect-ready");bool disconnecting=Role==disconnectRole,began=false,countdown=false;double deadline=0;M0bMatchSnapshot held=default;
 await Wait(()=>{
 bool ok=Ready();if(disconnecting&&!began&&ok){began=true;Record($"TEST NGO disconnect heal={heal} game={m.Snapshot.MatchElapsed(m.ClockNow):F3}");c.Recovery.BeginRecovery(6);return false;}if(!ok)return false;
 var state=m.Snapshot;var r=Recovery.Snapshot;
 if(r.Stage==M0cRecoveryStage.Reconnecting){
 if(deadline==0){deadline=r.Deadline;Record($"FROZEN deadline={deadline:F3} now={m.ClockNow:F3} game={state.MatchSeconds:F3} healLeft={state.Utilities.Left.HealDeadline-state.MatchSeconds:F3}/{state.Utilities.Right.HealDeadline-state.MatchSeconds:F3}");}
 Check(deadline==r.Deadline,"deadline reset");if(!disconnecting&&!File.Exists(PathFor("held.bin"))){held=state;Check(heal?held.Utilities.Left.Healing&&held.Utilities.Right.Healing:held.Utilities.Left.Glove&&held.Utilities.Right.Glove,"effect was lost before frozen checkpoint");
 using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(held);File.WriteAllBytes(PathFor("held.bin"),w.ToArray());}}
 }
 if(r.Stage==M0cRecoveryStage.ResumeCountdown){
 if(!countdown){Check(File.Exists(PathFor("held.bin")),"frozen checkpoint");using(var reader=new FastBufferReader(File.ReadAllBytes(PathFor("held.bin")),Allocator.Temp))reader.ReadValueSafe(out held);if(deadline==0)deadline=r.Deadline;Record($"ACK countdown deadline={deadline:F3} now={m.ClockNow:F3} resumeAt={r.ResumeAt:F3}");Capture("utility-recovery-countdown");}
 Check(deadline==r.Deadline&&state.Utilities.Equals(held.Utilities)&&state.Ball.Equals(held.Ball)&&state.Bodies.Equals(held.Bodies)&&state.Loop.Equals(held.Loop),"utility/body/ball/loop pause snapshot changed");Check(Players()==2,"duplicate player");countdown=true;
 }
 if(r.Stage==M0cRecoveryStage.Finished||c.Recovery.LocalStopped)throw new Exception("utility recovery terminal");return countdown&&r.Stage==M0cRecoveryStage.Running&&!c.Recovery.IsRecovering;
 },"utility restore/ACK/countdown");
 if(heal){await Wait(()=>m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3&&!m.Snapshot.Utilities.Left.Q.Exists&&!m.Snapshot.Utilities.Right.Q.Exists,"heal resumes remaining progress");}
 else Check(m.Snapshot.Utilities.Left.Glove&&m.Snapshot.Utilities.Right.Glove,"pending glove after resume");
 if(world){Check(m.Snapshot.Utilities.Count(0)==2&&m.Snapshot.Utilities.Count(1)==2&&m.Snapshot.Utilities.Zone(0).Id!=0&&m.Snapshot.Utilities.Zone(1).Id!=0,"world timers expired during pause");Record("WORLD resume retains4 item IDs,2 zone IDs, lifetimes and next spawn from frozen snapshot");var floor=m.Snapshot.Utilities.Drop(c.LocalSide*3);await OwnerAt(floor.Position);await SinglePickup(floor.Item.Id,"after-Cloud-recovery-takeover");}
 Record("UTILITY recovery PASS same snapshot/timers, two identities, correct effect after resume");Capture("utility-recovery-resumed");await Barrier("utility-recovered");
 }


 bool scriptedRun;
 void LateUpdate(){
 if(!scriptedRun||!Ready()||!Utilities.Playable||m.Snapshot.Utilities.Peer(c.LocalSide).Healing){scriptedRun=false;return;}
 var own=Local();var motion=own.Snapshot;
 M1MovementRules.Step(ref motion,own.Settings,new M1MovementInput{Direction=Vector3.forward,Sprint=true,Aim=motion.Aim},Time.deltaTime,c.LocalSide,false,m.Snapshot.Utilities,m.Snapshot.MatchElapsed(m.ClockNow));
 // Opt-in pose/input fixture only, never installed in a normal game.
 var variable=(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(own);variable.Value=motion;
 }
 M4bDrop ItemOnFloor(ulong id){for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=m.Snapshot.Utilities.Drop(i);if(d.Item.Id==id)return d;}return default;}
 async Task DropHeal(){
 await UtilitySet(M4bKind.Heal,M4bKind.Heal);
 if(m.CanWrite){Utilities.TestHp(0);Utilities.TestHp(1);}await Wait(()=>m.Snapshot.Left.Hp==2&&m.Snapshot.Right.Hp==2,"HP2 fixture");
 await OwnerAt(new Vector3(c.LocalSide==0?-6:6,0,0));scriptedRun=true;
 double running=Time.realtimeSinceStartupAsDouble+.4;await Wait(()=>Time.realtimeSinceStartupAsDouble>=running,"scripted owner moving");
 ulong id=m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id,e=m.Snapshot.Utilities.Peer(c.LocalSide).E.Id;
 Utilities.Request(0,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).Healing,"heal accepted from moving owner");
 var p=m.Snapshot.Utilities.Peer(c.LocalSide);
 await Wait(()=>Local().Snapshot.UtilityStopId==m.Snapshot.Utilities.Peer(c.LocalSide).HealStopId&&Local().Snapshot.Velocity==Vector3.zero,"owner acknowledged authority stop");
 Check(m.GetComponent<M0dBallState>().MotionFor(c.Netcode.LocalClientId).Velocity==Vector3.zero,"authority stationary");
 Record($"HEAL stop id={p.HealStopId} deadline={p.HealDeadline:F3} feet={p.HealStopMotion.Feet} preserved stamina={p.HealStopMotion.Stamina:F3}/cooldown={p.HealStopMotion.DashCooldown:F3}");
 Utilities.Request(0,M4bAction.CancelHeal);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Healing,"production heal cancel");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==id&&m.Snapshot.Utilities.Peer(c.LocalSide).HealDeadline==0,"cancel keeps item/reset0");await Barrier("heal-stop-cancelled");
 Utilities.Request(0,M4bAction.Drop);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Q.Exists&&ItemOnFloor(id).Item.Exists,"production drop");
 var first=ItemOnFloor(id);Check(first.Item.DropBudgetStarted&&first.Item.DropRemaining==15&&first.Side==c.LocalSide,"drop15/side/ID");Check(m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e,"fixed duplicate E remains");
 // Send an exact duplicate with the consumed sequence: it must not create another object.
 var snap=m.Snapshot;var b=snap.Bodies.Body(c.LocalSide);
 Utilities.UtilityRpc(snap.RoomId,snap.Slot(c.LocalSide).AuthenticationId,snap.Loop.MatchGeneration,snap.Round,Recovery.Snapshot.Epoch,b.Generation,b.InputGeneration,snap.Utilities.Peer(c.LocalSide).Sequence,0,id,M4bAction.Drop,default);
 double wait=Time.realtimeSinceStartupAsDouble+1.2;await Wait(()=>Time.realtimeSinceStartupAsDouble>=wait,"item on floor elapsed");
 await OwnerAt(first.Position);double retry=0;
 await Wait(()=>{if(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==id)return true;if(Time.realtimeSinceStartupAsDouble>=retry){retry=Time.realtimeSinceStartupAsDouble+.3;m.GetComponent<M0dBallState>().RequestPickup();}return false;},"F normal pickup same identity");
 var inventory=m.Snapshot.Utilities.Peer(c.LocalSide).Q;Check(inventory.DropRemaining<15&&inventory.DropRemaining>11,"ground lifetime reduced");
 double saved=inventory.DropRemaining;wait=Time.realtimeSinceStartupAsDouble+.7;await Wait(()=>Time.realtimeSinceStartupAsDouble>=wait,"inventory held interval");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.DropRemaining==saved,"inventory budget frozen");
 Utilities.Request(0,M4bAction.Drop);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Q.Exists&&ItemOnFloor(id).Item.Exists,"redrop");
 var second=ItemOnFloor(id);Check(second.Item.Id==id&&second.Item.DropRemaining==saved&&Math.Abs(second.ExpiresAt-m.Snapshot.MatchElapsed(m.ClockNow)-saved)<.5,"redrop remaining not15");
 Record($"DROP/REPICK/REDROP id={id} remaining={saved:F3} expires={second.ExpiresAt:F3} game={m.Snapshot.MatchElapsed(m.ClockNow):F3} duplicate E={e}");
 await Barrier("redrop-observed");
 if(m.CanWrite)for(int side=0;side<2;side++)for(int n=0;n<2;n++)Check(Utilities.TestSpawn(side,M4bKind.Glove,new Vector3(side==0?-3:3,0,n==0?-3:3)),"fill remaining shared slots fixture");
 await Wait(()=>m.Snapshot.Utilities.Count(0)==3&&m.Snapshot.Utilities.Count(1)==3,"cap3 replicated");
 Utilities.Request(1,M4bAction.Drop);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).LastReason.ToString().Contains("floor full"),"full drop rejects");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e&&m.Snapshot.Utilities.Count(c.LocalSide)==3,"full keeps E/count");
 await Wait(()=>!ItemOnFloor(id).Item.Exists,"redrop expires at remaining budget");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==e,"inventory not expired with floor item");
 await Barrier("drop-expired");
 if(m.CanWrite)Check(Loop.TestResult(0),"round end fixture");await Wait(()=>m.Snapshot.Phase==M0bPhase.RoundEnd,"round terminal");
 Check(m.Snapshot.Utilities.Count(0)==0&&m.Snapshot.Utilities.Count(1)==0&&!m.Snapshot.Utilities.Left.Q.Exists&&!m.Snapshot.Utilities.Right.E.Exists,"round clears all items");
 Utilities.Request(1,M4bAction.Drop);await Wait(()=>m.Snapshot.Round==2&&m.Snapshot.Phase==M0bPhase.Preparing,"new round");
 Check(m.Snapshot.Utilities.NextSpawnAt==m.Snapshot.MatchSeconds+20,"new round spawn20 schedule");
 Record("DROP/HEAL Cloud PASS authority stop/cancel, fixed cells, duplicate, normal F, remaining15/redrop/inventory, cap3 and round reset; scripted fixture NOT GUI");
 }

 async Task SinglePickup(ulong expected,string label){
 var ball=m.GetComponent<M0dBallState>();double limit=Time.realtimeSinceStartupAsDouble+3;
 ball.RequestPickup();ulong ticket=M4bPickupTrace.LatestRequest;
 await Wait(()=>{if(M4bPickupTrace.LatestResult.Contains("snapshot confirmed"))return true;if(M4bPickupTrace.LatestResult.StartsWith("Authority rejected")||Time.realtimeSinceStartupAsDouble>limit)throw new Exception("single F "+label+" ticket="+ticket+" "+M4bPickupTrace.LatestResult);return false;},"single F reply");
 if(expected!=0){var p=m.Snapshot.Utilities.Peer(c.LocalSide);Check(p.Q.Id==expected||p.E.Id==expected,"single F wrong item");Check(!ItemOnFloor(expected).Item.Exists,"single F item still on floor");}
 Record($"SINGLE F PASS label={label} id={ticket} result={M4bPickupTrace.LatestResult} item={expected} writer={m.CanWrite}");
 }
 async Task AuditDropPick(string label){
 await OwnerAt(new Vector3(c.LocalSide==0?-7:7,0,-4));
 var p=m.Snapshot.Utilities.Peer(c.LocalSide);int cell=p.Q.Kind==M4bKind.Heal?0:1;ulong id=p.Item(cell).Id;Check(id!=0,"audit heal token");
 Utilities.Request(cell,M4bAction.Drop);await Wait(()=>ItemOnFloor(id).Item.Exists&&!m.Snapshot.Utilities.Peer(c.LocalSide).Item(cell).Exists,"audit drop");
 await OwnerAt(ItemOnFloor(id).Position);await SinglePickup(id,label);await Barrier("audit-"+label);
 }
 async Task PickupAudit(){
 await UtilitySet(M4bKind.Glove,M4bKind.Heal);
 await AuditDropPick("dormant-glove");
 Utilities.Request(0,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).Glove,"audit glove active");
 await AuditDropPick("active-glove");
 if(m.CanWrite){Utilities.TestHp(0);Utilities.TestHp(1);}await Wait(()=>m.Snapshot.Left.Hp==2&&m.Snapshot.Right.Hp==2,"audit HP");
 var p=m.Snapshot.Utilities.Peer(c.LocalSide);int cell=p.Q.Kind==M4bKind.Heal?0:1;
 Utilities.Request(cell,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).Healing,"audit heal start");
 await Wait(()=>Local().Snapshot.UtilityStopId==m.Snapshot.Utilities.Peer(c.LocalSide).HealStopId,"audit heal stop ACK");
 Utilities.Request(cell,M4bAction.CancelHeal);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).Healing,"audit cancel heal");
 await AuditDropPick("after-heal-cancel");
 for(int count=0;count<2;count++){
 await OwnerAt(new Vector3(c.LocalSide==0?-6:6,0,0));await Barrier("audit-before-shot-"+count);
 if(m.CanWrite)m.GetComponent<M0dBallState>().TestRecall();
 await Barrier("audit-recall-"+count);await Wait(()=>m.Snapshot.Ball.Mode==M0dBallMode.Free,"audit Free");
 double synced=Time.realtimeSinceStartupAsDouble+.3;await Wait(()=>Time.realtimeSinceStartupAsDouble>=synced,"audit recall publication");
 int shooter=m.Snapshot.Ball.Loop.ReceiverSlot,victim=1-shooter;ulong hits=m.Snapshot.Ball.HitCount;
 if(c.LocalSide==shooter){
 await OwnerAt(m.Snapshot.Ball.Position);await SinglePickup(0,"ball-priority-"+count);
 var direction=Recovery.Snapshot.Peer(victim).Motion.Feet-Local().Snapshot.Feet;direction.y=0;direction.Normalize();
 m.GetComponent<M0dBallState>().RequestThrow(direction,M0dShotKind.Low,.5f);
 }
 await Wait(()=>m.Snapshot.Ball.HitCount==hits+1,"audit swept hit");
 Record($"HIT audit shot={m.Snapshot.Ball.ShotId} victim={victim} body={m.Snapshot.Bodies.Body(victim).Generation} phase={m.Snapshot.Bodies.Body(victim).Phase}");
 if(c.LocalSide==victim){
 m.GetComponent<M0dBallState>().RequestPickup();double limit=Time.realtimeSinceStartupAsDouble+3;
 await Wait(()=>{if(M4bPickupTrace.LatestResult.Contains("Authority rejected"))return true;if(Time.realtimeSinceStartupAsDouble>limit)throw new Exception("protected F no rejection");return false;},"protected pickup rejection");
 Check(M4bPickupTrace.LatestResult.Contains("BodyProtected"),"protected F reason");Record("PROTECTED F rejected "+M4bPickupTrace.LatestResult);
 }
 await Wait(()=>m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing,"audit respawn");
 await AuditDropPick("after-respawn-"+count);await Barrier("audit-bodies-"+count);
 }
 // Fresh utility request with an intentionally stale ball token: real remote RPC, same body/round.
 var peer=m.Snapshot.Utilities.Peer(c.LocalSide);cell=peer.Q.Exists?0:1;ulong dropped=peer.Item(cell).Id;
 Utilities.Request(cell,M4bAction.Drop);await Wait(()=>ItemOnFloor(dropped).Item.Exists,"audit stale-token drop");await OwnerAt(ItemOnFloor(dropped).Position);
 var s=m.Snapshot;var b=s.Bodies.Body(c.LocalSide);var engine=m.GetComponent<M0dBallState>();
 ulong trace=M4bPickupTrace.Press(s,c.LocalSide,Recovery.Snapshot.Epoch,null,"scripted stale-ball fixture");
 engine.PickupRpc(s.RoomId,s.Slot(c.LocalSide).AuthenticationId,c.LocalSide,Recovery.Snapshot.Epoch,s.Ball.ShotId+99,s.Ball.ResetGeneration+99,engine.NextSequence(),b.Generation,b.InputGeneration,trace,s.Loop.MatchGeneration,s.Round);
 await Wait(()=>M4bPickupTrace.LatestResult.Contains("snapshot confirmed"),"audit stale ball fallback");
 Check(m.Snapshot.Utilities.Peer(c.LocalSide).Q.Id==dropped||m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==dropped,"stale ball utility ID");Record("STALE BALL TOKEN single request recovered correct utility "+dropped);await Barrier("audit-stale");
 if(m.CanWrite)Check(Loop.TestResult(0),"audit round fixture");await Wait(()=>m.Snapshot.Phase==M0bPhase.RoundEnd,"audit round end");
 await Wait(()=>m.Snapshot.Round==2&&m.Snapshot.Phase==M0bPhase.Playing,"audit new round");
 Check(M4bPickupTrace.LatestRequest==0,"old F result not carried to new round");
 await UtilitySet(M4bKind.Heal,M4bKind.None);await AuditDropPick("new-round");
 Record("PICKUP AUDIT Cloud single requests both peers PASS. Scripted poses/keys/RPC, NOT physical F GUI.");
 }

 void FloorCheck(int stage){
 var snap=m.Snapshot;var a=snap.Arena;var view=DodgeDislodge.M4c.M4cPrototype.Instance;
 Check(a.Stage==stage&&view.RestoreBeforeAck(snap)&&view.VisualsMatch(snap),"retained physical floor snapshot/renderer");
 Check(M4bState.FloorExists(new Vector3(-11,0,7))&&M4bState.FloorExists(new Vector3(11,0,-7))&&M4bState.FloorExists(new Vector3(-3,0,3)),"safe AND dangerous physical floor rays");
 float area=4*a.HalfWidth*a.HalfDepth;Check(Mathf.Abs(area-384*a.Area(stage))<.002f&&Players()==2,"safe initial area / two identities");
 Record($"M4c DANGER FLOOR stage={stage} physical=24x16 safeArea={area:F3} clock={a.Clock:F3} next={a.NextAt}");Capture("m4c-danger-stage-"+stage);
 }
 async Task NearShrink(int milestone,string tag){
 await Barrier("near-"+tag);if(m.CanWrite)Check(m.GetComponent<DodgeDislodge.M4c.M4cState>().TestNear(milestone),"TEST milestone -4");
 await Wait(()=>Ready()&&m.Snapshot.Arena.Warning&&m.Snapshot.Arena.Stage==milestone,"warning "+tag);
 Check(m.Snapshot.Arena.NextAt-m.Snapshot.Arena.Clock<=3.02,"production warning3");
 Record($"M4c DANGER warning stage={milestone} next={m.Snapshot.Arena.NextAt} remaining={m.Snapshot.Arena.NextAt-m.Snapshot.Arena.Clock:F3} TEST started -4s");
 Capture("m4c-danger-warning-"+milestone);await Barrier("warning-"+tag);
 }
 ulong ZoneCount(int slot)=>slot==0?m.Snapshot.Arena.LeftDamageCount:m.Snapshot.Arena.RightDamageCount;
 void DangerBallFixture(){
 var n=m.Snapshot;double now=n.MatchElapsed(m.ClockNow);var b=n.Ball;b.Mode=M0dBallMode.Free;b.Kind=M0dShotKind.None;b.CanDamage=false;b.Grounded=true;b.HasTouchedFloor=true;b.Position=new Vector3(-11,b.Loop.BallRadius,3);b.Velocity=Vector3.zero;b.SimulatedSeconds=now;
 b.Loop.DangerActive=false;b.Loop.OutsideActive=false;b.Loop.ControlActive=false;b.Loop.HolderSlot=-1;b.Loop.HolderId=default;b.Loop.FreeSince=now;DodgeDislodge.M2.M2BallRules.DisturbRetrieval(ref b);n.Ball=b;Check(m.TryCommitBall(n,n.Revision),"Free danger fixture");
 }
 async Task DangerRecovery(int pass){
 await Barrier("zone-recovery-"+pass);ulong recalls=m.Snapshot.Ball.Loop.Recalls;int receiver=m.Snapshot.Ball.Loop.ReceiverSlot;
 await OwnerAt(new Vector3(c.LocalSide==0?-11:11,0,0));await Barrier("zone-enter-"+pass);
 await Wait(()=>Ready()&&m.Snapshot.Arena.LeftDamageAt>m.Snapshot.Arena.Clock&&m.Snapshot.Arena.RightDamageAt>m.Snapshot.Arena.Clock,"independent zone cooldowns");
 if(m.CanWrite)DangerBallFixture();await Wait(()=>Ready()&&m.Snapshot.Ball.Loop.DangerActive,"Free timer started before disconnect");
 await Barrier("zone-free-confirmed-"+pass);
 bool disconnecting=Role==disconnectRole,began=false,countdown=false;double deadline=0;M0bMatchSnapshot held=default;
 await Wait(()=>{
 if(disconnecting&&!began&&Ready()){began=true;Record($"M4c DANGER TEST shutdown6 pass={pass} writer={m.CanWrite} clock={m.Snapshot.Arena.Clock:F3} hp={m.Snapshot.Left.Hp}/{m.Snapshot.Right.Hp} ballRemaining={m.Snapshot.Ball.Loop.DangerRemaining(m.Snapshot.Ball.SimulatedSeconds):F3}");c.Recovery.BeginRecovery(6);return false;}
 if(!Ready())return false;var snap=m.Snapshot;var r=Recovery.Snapshot;
 if(r.Stage==M0cRecoveryStage.Reconnecting){
 if(deadline==0){deadline=r.Deadline;Record($"M4c DANGER PAUSE pass={pass} deadline={deadline:F3} clock={snap.Arena.Clock:F3}");}
 Check(deadline==r.Deadline,"15 deadline restarted");
 if(!disconnecting&&!File.Exists(PathFor("danger-held-"+pass+".bin"))){using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(snap);File.WriteAllBytes(PathFor("danger-held-"+pass+".bin"),w.ToArray());}}
 }
 if(r.Stage==M0cRecoveryStage.ResumeCountdown){
 if(!countdown){using(var reader=new FastBufferReader(File.ReadAllBytes(PathFor("danger-held-"+pass+".bin")),Allocator.Temp))reader.ReadValueSafe(out held);if(deadline==0)deadline=r.Deadline;Record($"M4c DANGER ACK countdown3 pass={pass} deadline={r.Deadline:F3} clock={snap.Arena.Clock:F3}");}
 Check(deadline==r.Deadline&&snap.Arena.Equals(held.Arena)&&snap.Ball.Equals(held.Ball)&&snap.Bodies.Equals(held.Bodies)&&snap.Utilities.Equals(held.Utilities)&&snap.Left.Hp==held.Left.Hp&&snap.Right.Hp==held.Right.Hp,"zone cooldown/Free timer/HP/body changed during pause/countdown");
 Check(DodgeDislodge.M4c.M4cPrototype.Instance.RestoreBeforeAck(snap),"floor/overlay before ACK");countdown=true;
 }
 Check(r.Stage!=M0cRecoveryStage.Finished&&!c.Recovery.LocalStopped,"real Cloud recovery expired");
 return countdown&&r.Stage==M0cRecoveryStage.Running&&!c.Recovery.IsRecovering;
 },"zone recovery resume");
 Check(Players()==2&&m.Snapshot.Arena.LeftDamageCount==held.Arena.LeftDamageCount&&m.Snapshot.Arena.RightDamageCount==held.Arena.RightDamageCount,"duplicate zone hit/body on resume");
 Record($"M4c DANGER RESUME pass={pass} clock={m.Snapshot.Arena.Clock:F3} hp={m.Snapshot.Left.Hp}/{m.Snapshot.Right.Hp} ballRemaining={m.Snapshot.Ball.Loop.DangerRemaining(m.Snapshot.Ball.SimulatedSeconds):F3}");
 await OwnerAt(new Vector3(c.LocalSide==0?-6:6,0,0));await Barrier("zone-safe-"+pass);
 await Wait(()=>Ready()&&m.Snapshot.Ball.Loop.Recalls==recalls+1,"resume remaining Free1 recall");Check(m.Snapshot.Ball.Loop.ReceiverSlot==receiver&&m.Snapshot.Ball.Loop.RecallReason==DodgeDislodge.M2.M2RecallReason.DangerZone&&DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,m.Snapshot.Ball.Position),"one zone recall same receiver safe");
 Record("M4c DANGER Cloud recovery PASS pass="+pass+" internet active TEST, NOT outage/GUI");
 await Barrier("zone-recovery-complete-"+pass);
 }

 async Task NetworkLifecycle(){
 await Barrier("network-first-join");Record("failed Join -> fresh Join same room both ready2 PASS");
 string original=c.Session.Id;
 // Recovery each direction, keeping the original 15s window and three-second ACK countdown.
 if(m.CanWrite)Check(m.GetComponent<DodgeDislodge.M4c.M4cState>().TestNear(0),"near60");
 await Wait(()=>Ready()&&m.Snapshot.Arena.Stage==1,"danger stage for recovery");
 disconnectRole="guest";await DangerRecovery(0);disconnectRole="host";await DangerRecovery(1);
 disconnectRole="guest";await Terminal();await Barrier("network-timeout-terminal");
 await c.Recovery.WaitForRetirementAsync();await Invoke(c,"LeaveRoomAsync");
 Check(c.Session==null&&!c.Netcode.IsListening&&!c.Netcode.ShutdownInProgress&&!c.Recovery.IsRetiring,"timeout cleanup not quiescent");
 await Barrier("network-old-room-left");
 if(!host){await Wait(()=>File.Exists(PathFor("network-code2.txt")),"new room code");typeof(M0aSessionController).GetField("_code",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,File.ReadAllText(PathFor("network-code2.txt")).Trim());}
 await Invoke(c,"ConnectAsync",host);
 if(host)Publish("network-code2.txt",c.Session.Code);
 await Wait(()=>Ready()&&c.GameReadyCount==2,"new room both NGO/snapshot ready");
 Check(c.Session.Id!=original&&m.Snapshot.Round==0&&m.Snapshot.Phase==M0bPhase.Waiting&&!c.Recovery.LocalCancelled&&Players()==2,"old-room callback/state polluted new room");
 await Barrier("network-new-room");Record("NETWORK LIFECYCLE Cloud scripted PASS failed real BIND fixture -> Join retry; recovery two directions; timeout15 -> cleanup -> new room2/2. NOT two-machine/outage/GUI.");
 }
 async Task DangerBodies(){
 for(int pass=0;pass<2;pass++){
 await Barrier("danger-body-setup-"+pass);if(m.CanWrite){var n=m.Snapshot;n.Left.Hp=n.Right.Hp=3;Check(m.TryCommitBall(n,n.Revision),"body HP fixture");}
 await Wait(()=>m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3,"body HP3 observed");await Barrier("danger-body-hp3-"+pass);
 await Wait(()=>Ready()&&m.Snapshot.Ball.Mode==M0dBallMode.Free&&DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,m.Snapshot.Ball.Position),"Free ready for body shot");
 int shooter=m.Snapshot.Ball.Loop.ReceiverSlot,victim=1-shooter;ulong hits=m.Snapshot.Ball.HitCount;
 if(c.LocalSide==victim)await OwnerAt(new Vector3(victim==0?-10.5f:10.5f,0,0));else await OwnerAt(new Vector3(shooter==0?-6:6,0,0));
 await Barrier("danger-body-poses-"+pass);
 await Wait(()=>Mathf.Abs(m.Snapshot.Bodies.Body(victim).Motion.Feet.x-(victim==0?-10.5f:10.5f))<.01f,"authoritative hit root");
 ulong zones=ZoneCount(victim);
 if(c.LocalSide==shooter){await OwnerAt(m.Snapshot.Ball.Position);m.GetComponent<M0dBallState>().RequestPickup();await Wait(()=>m.Snapshot.Ball.Mode==M0dBallMode.Held,"single body pickup");m.GetComponent<M0dBallState>().RequestThrow(shooter==0?Vector3.right:Vector3.left,M0dShotKind.Low,1);}
 await Wait(()=>Ready()&&m.Snapshot.Ball.HitCount==hits+1&&m.Snapshot.Bodies.Body(victim).Phase==M3Phase.Ragdoll,"real body hit");
 await Wait(()=>!DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,m.Snapshot.Bodies.Body(victim).Torso.Position),"native ragdoll enters danger");
 Check(m.Snapshot.Slot(victim).Hp==2&&ZoneCount(victim)==zones,"ragdoll dangerous floor protection");Capture("m4c-danger-ragdoll-"+victim);
 Record($"M4c DANGER real swept hit protected victim={victim} root={m.Snapshot.Bodies.Body(victim).Motion.Feet} torso={m.Snapshot.Bodies.Body(victim).Torso.Position} HP2");
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Body(victim).Phase==M3Phase.Falling,"body Falling");Capture("m4c-danger-falling-"+victim);
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Body(victim).Phase==M3Phase.GettingUp,"body GettingUp");Capture("m4c-danger-getup-"+victim);
 await Wait(()=>Ready()&&m.Snapshot.Bodies.Body(victim).Phase==M3Phase.Playing,"body control");Check(m.Snapshot.Slot(victim).Hp==2&&ZoneCount(victim)==zones&&DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,m.Snapshot.Bodies.Body(victim).Motion.Feet),"protected respawn safe with no extra zone damage");await Barrier("danger-body-safe-"+pass);
 }
 Record("M4c DANGER both real shot directions protected ragdoll/Falling/GettingUp safe landing PASS");
 }
 async Task ShrinkProbe(){
 await Wait(()=>Ready()&&m.Snapshot.Arena.Enabled,"danger state initialized");FloorCheck(0);
 await UtilitySet(M4bKind.Glove,M4bKind.Heal);Utilities.Request(0,M4bAction.Use);await Wait(()=>m.Snapshot.Utilities.Peer(c.LocalSide).Glove,"glove");
 await Barrier("danger-items");if(m.CanWrite){Check(Utilities.TestSpawn(0,M4bKind.Heal,new Vector3(-11,0,3)),"outer item");Check(Utilities.TestSpawn(1,M4bKind.Glue,new Vector3(3,0,3)),"inner item");}
 await Wait(()=>m.Snapshot.Utilities.Drop(0).Item.Exists&&m.Snapshot.Utilities.Drop(3).Item.Exists,"items");ulong inner=m.Snapshot.Utilities.Drop(3).Item.Id;double expiry=m.Snapshot.Utilities.Drop(3).ExpiresAt;ulong inventory=m.Snapshot.Utilities.Peer(c.LocalSide).E.Id;
 await NearShrink(0,"danger-first");await Wait(()=>Ready()&&m.Snapshot.Arena.Stage==1,"80%");FloorCheck(1);
 Check(!m.Snapshot.Utilities.Drop(0).Item.Exists&&m.Snapshot.Utilities.Drop(3).Item.Id==inner&&m.Snapshot.Utilities.Drop(3).ExpiresAt==expiry&&m.Snapshot.Utilities.Peer(c.LocalSide).Glove&&m.Snapshot.Utilities.Peer(c.LocalSide).E.Id==inventory,"shrink kept inventory/buff/lifetime and removed only dangerous item");
 disconnectRole="host";await DangerRecovery(0);disconnectRole="guest";await DangerRecovery(1);
 await Barrier("danger-heal-fixture");if(m.CanWrite){var n=m.Snapshot;n.Left.Hp=n.Right.Hp=3;Check(m.TryCommitBall(n,n.Revision),"TEST HP3 fixture");}await Wait(()=>m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3,"restore HP via TEST for independent case");await Barrier("danger-hp3-observed");
 // Keep a full cooldown through quick safe re-entry. Local owner pose is scripted, not keyboard input.
 ulong count=ZoneCount(c.LocalSide);await OwnerAt(new Vector3(c.LocalSide==0?-11:11,0,0));await Wait(()=>ZoneCount(c.LocalSide)==count+1,"instant damage on entry");double next=m.Snapshot.Arena.DamageAt(c.LocalSide);
 await OwnerAt(new Vector3(c.LocalSide==0?-6:6,0,0));await OwnerAt(new Vector3(c.LocalSide==0?-11:11,0,0));
 Check(ZoneCount(c.LocalSide)==count+1&&m.Snapshot.Arena.DamageAt(c.LocalSide)==next,"safe re-entry reset/bypassed cooldown");
 await Wait(()=>ZoneCount(c.LocalSide)==count+2,"one second next zone tick");Check(m.Snapshot.Arena.DamageAt(c.LocalSide)>=next+1-1e-6&&m.Snapshot.Bodies.Body(c.LocalSide).Phase==M3Phase.Playing,"zone tick1/control");await OwnerAt(new Vector3(c.LocalSide==0?-6:6,0,0));await Barrier("danger-reentry-pass");Record("M4c DANGER rapid re-entry cooldown PASS; owner placements scripted");
 await DangerBodies();
 // Attack still sweeps and bounces on the full physical floor while outside safe bounds.
 if(m.CanWrite){var n=m.Snapshot;var b=n.Ball;b.Mode=M0dBallMode.Attack;b.CanDamage=true;b.HasTouchedFloor=false;b.Grounded=false;b.Position=new Vector3(-11,.45f,3);b.Velocity=Vector3.forward*12;b.SimulatedSeconds=n.MatchElapsed(m.ClockNow);b.Loop.FreeSince=0;b.Loop.DangerActive=false;b.ShotId++;n.Ball=b;Check(m.TryCommitBall(n,n.Revision),"Attack fixture");}
 await Wait(()=>Ready()&&m.Snapshot.Ball.Mode==M0dBallMode.Attack&&m.Snapshot.Ball.HasTouchedFloor&&m.Snapshot.Ball.CanDamage,"Attack actual dangerous floor contact still damaging");Check(!m.Snapshot.Ball.Loop.OutsideActive&&!m.Snapshot.Ball.Loop.DangerActive,"Attack recalled just for danger");Record("M4c DANGER Attack physics floor/damage PASS (fixture shot)");await Barrier("attack-contact");
 await Wait(()=>Ready()&&m.Snapshot.Ball.Mode==M0dBallMode.Free&&DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,m.Snapshot.Ball.Position),"spent fixture returned");
 for(int stage=2;stage<=4;stage++){if(stage==4)await OwnerAt(new Vector3(c.LocalSide==0?-3:3,0,0));await NearShrink(stage-1,"danger-stage-"+stage);await Wait(()=>Ready()&&m.Snapshot.Arena.Stage==stage,"safe stage"+stage);FloorCheck(stage);}
 await Barrier("danger-drop");var peer=m.Snapshot.Utilities.Peer(c.LocalSide);Utilities.Request(1,M4bAction.Drop);await Wait(()=>!m.Snapshot.Utilities.Peer(c.LocalSide).E.Exists,"real safe drop RPC");foreach(var d in new[]{m.Snapshot.Utilities.Drop(0),m.Snapshot.Utilities.Drop(1),m.Snapshot.Utilities.Drop(2),m.Snapshot.Utilities.Drop(3),m.Snapshot.Utilities.Drop(4),m.Snapshot.Utilities.Drop(5)})if(d.Item.Exists)Check(DodgeDislodge.M4c.M4cFloor.Contains(m.Snapshot.Arena,d.Position),"drop native safe point");Record("M4c DANGER drop RPC safe, inventory atomic");
 await NearShrink(4,"danger-final");await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.RoundEnd,"180 final batch");FloorCheck(5);Check(m.Snapshot.Loop.RoundWinner==-1&&m.Snapshot.Loop.CompletedRounds==1&&m.Snapshot.Bodies.Left.Deadline==0&&m.Snapshot.Bodies.Right.Deadline==0,"one final draw/respawn cancelled");
 for(int round=2;round<=5;round++){await Wait(()=>Ready()&&m.Snapshot.Round==round&&m.Snapshot.Phase==M0bPhase.Playing,"round reset"+round);Check(m.Snapshot.Arena.Stage==0&&m.Snapshot.Arena.LeftDamageAt==0&&m.Snapshot.Arena.RightDamageAt==0&&!m.Snapshot.Ball.Loop.DangerActive,"new round cooldown/state reset");await NearShrink(4,"danger-final-round"+round);await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.RoundEnd,"draw"+round);}
 await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.MatchEnd,"five draws end");Check(m.Snapshot.Loop.ResultWinner==-1,"draw match");await Replay(0);await BeginProbeMatch(1);FloorCheck(0);Check(m.Snapshot.Loop.MatchGeneration==2&&m.Snapshot.Arena.LeftDamageAt==0&&m.Snapshot.Arena.RightDamageAt==0,"rematch reset");Record("M4c DANGER Cloud stages/cooldowns/recall/recovery/drop/final5/rematch PASS. Scripted fixtures/RPC/actual transport/renderer, NOT manual GUI.");
 }
 async void Run(){
 end=Time.realtimeSinceStartupAsDouble+(scenario.StartsWith("m4c-")?300:scenario=="scores"?300:scenario=="inventory-glove"?180:130);
 try{await Wait(()=>M0aSessionController.Instance!=null,"scene");c=M0aSessionController.Instance;Record("BEGIN real MPS/Auth/DA scripted; scenario="+scenario+"; NOT manual GUI or real outage");await Connect();await BeginProbeMatch(0);
 if(scenario=="network-lifecycle")await NetworkLifecycle();else if(scenario.StartsWith("m4c-"))await ShrinkProbe();else if(scenario=="pickup-audit")await PickupAudit();else if(scenario=="drop-heal")await DropHeal();else if(scenario=="inventory-glove")await InventoryGlove();else if(scenario=="glue-heal")await GlueHeal();else if(scenario=="glove-range")await GloveRange();else if(scenario.StartsWith("recovery-"))await UtilityRecovery();else if(scenario=="scores")await Scores();else if(scenario=="real-hits")await RealHits();else if(scenario=="forfeit"||scenario=="timeout")await Terminal();else await RecoverPhase();
 await Barrier("finished");
 await Invoke(c,"LeaveRoomAsync");Record("cleanup");File.WriteAllText(PathFor(Role+".PASS"),"real Cloud scripted "+scenario);
 Quit(0);
 }catch(Exception e){Record("FAIL "+e);File.WriteAllText(PathFor(Role+".FAIL"),e.ToString());File.WriteAllText(PathFor("CANCEL"),"Owned test failed; preserve logs and stop the other probe.");try{if(c!=null)await Invoke(c,"LeaveRoomAsync");}catch{}Quit(1);}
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