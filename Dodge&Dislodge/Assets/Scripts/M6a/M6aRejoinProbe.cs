using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using UnityEngine;
using UnityEngine.UIElements;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
namespace DodgeDislodge.M6a {
 // Opt-in same-PC real Cloud lifecycle probe. UI events/legacy calls are SCRIPTED, never physical GUI evidence.
 public sealed class M6aRejoinProbe : MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 bool actorA, frontend; string evidence; int rooms, repeats; double until;
 M0aSessionController c; M6aFrontend ui;
 const BindingFlags Private = BindingFlags.Instance|BindingFlags.NonPublic;
 string Role=>actorA?"a":"b"; string Peer=>actorA?"b":"a";
 M0bMatchState Match=>M0bMatchState.FindFor(c.Netcode);
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){
 var args=Environment.GetCommandLineArgs();var role=M0aLocalSettings.Argument(args,"-dd-rejoin-probe","");if(role!="a"&&role!="b")return;
 var p=new GameObject("Opt-in Cloud Leave/rejoin lifecycle probe").AddComponent<M6aRejoinProbe>();p.actorA=role=="a";
 p.frontend=M0aLocalSettings.Argument(args,"-dd-rejoin-route","frontend")=="frontend";
 p.evidence=M0aLocalSettings.Argument(args,"-dd-rejoin-evidence",Application.temporaryCachePath+"/rejoin");
 p.rooms=int.Parse(M0aLocalSettings.Argument(args,"-dd-rejoin-rooms","4"));p.repeats=int.Parse(M0aLocalSettings.Argument(args,"-dd-rejoin-repeats","3"));p.Run();}
 string FileFor(string name)=>Path.Combine(evidence,name);
 void Record(string text){Directory.CreateDirectory(evidence);File.AppendAllText(FileFor(Role+".txt"),DateTime.UtcNow.ToString("O")+" "+text+"\n");Debug.Log("[Rejoin Cloud scripted] "+Role+" "+text);}
 void Signal(string name,string value="ok"){Directory.CreateDirectory(evidence);File.WriteAllText(FileFor(name),value);}
 void Check(bool valid,string reason){if(!valid)throw new Exception(reason);}
 async Task Wait(Func<bool> condition,string reason){while(!condition()){
 if(Time.realtimeSinceStartupAsDouble>until||File.Exists(FileFor("CANCEL"))||File.Exists(FileFor(Peer+"-FAIL")))throw new TimeoutException(reason);
 await Task.Yield();}}
 void Press(string name){var b=ui.B(name);Check(b.enabledInHierarchy,"UI button disabled: "+name);b.Focus();using(var ev=NavigationSubmitEvent.GetPooled())b.SendEvent(ev);}
 Task Legacy(Func<Task> action)=>(Task)typeof(M0aSessionController).GetMethod("RunAsync",Private).Invoke(c,new object[]{action});
 Task Invoke(string method,params object[] args)=>(Task)typeof(M0aSessionController).GetMethod(method,Private).Invoke(c,args);
 async Task Connect(bool creator,string code="",bool expectFailure=false){
 Record("PRESS "+(creator?"Create":"Join")+" source="+(frontend?"M6a real UI event":"M4c RunAsync/ConnectAsync path"));
 if(frontend){ui.Show(M6aFrontend.View.Play);ui.Root.Q<TextField>("player-name").value=actorA?"PlayerA":"PlayerB";ui.Root.Q<TextField>("room-code").value=code;
 await Wait(()=>ui.B(creator?"create-action":"join-action").enabledInHierarchy,"connect button ready");Press(creator?"create-action":"join-action");}
 else {typeof(M0aSessionController).GetField("_name",Private).SetValue(c,actorA?"PlayerA":"PlayerB");typeof(M0aSessionController).GetField("_code",Private).SetValue(c,code);await Legacy(()=>Invoke("ConnectAsync",creator));}
 await Wait(()=>!c.UiBusy&&!c.UiConnectPending,"SDK operation/cleanup");
 if(expectFailure){Check(c.Session==null&&!c.Netcode.IsListening&&!c.Netcode.ShutdownInProgress&&c.LastFailedJoinMembershipReconciled,"failed Join cleanup/membership not confirmed");
 Record("EXPECTED failed Join -> service reconciliation + stopped driver; explicit Retry next");return;}
 Check(c.Session!=null,"Join/Create failed: "+c.UiStatus);
 await Wait(()=>Match?.Ready==true&&c.GameReadyCount>0&&(!frontend||ui.Current==M6aFrontend.View.Lobby),"NGO + snapshot + Lobby readiness");
 var driver=((UnityTransport)c.Netcode.NetworkConfig.NetworkTransport).GetNetworkDriver();
 var settings=driver.CurrentSettings;var config=settings.GetNetworkConfigParameters();
 Check(config.disconnectTimeoutMS==M6aJoinDiagnostic.DisconnectMs&&config.maxConnectAttempts==4&&config.connectTimeoutMS==1000,"native driver A/B policy mismatch");
 Record($"NATIVE policy disconnectMS={config.disconnectTimeoutMS} attempts={config.maxConnectAttempts} connectMS={config.connectTimeoutMS}");
 Check(Match.FindSlot(c.PlayerId)==c.LocalSide,"identity/slot changed");Record("NGO + snapshot ready; session="+c.Session.Id+" slot="+c.LocalSide+" ready="+c.GameReadyCount);
 }
 async Task Leave(){
 string room=c.Session?.Id;Record("PRESS Leave session="+room);
 if(frontend){await Wait(()=>ui.Current==M6aFrontend.View.Lobby&&ui.B("leave").enabledInHierarchy,"Leave button ready");Press("leave");Press("modal-confirm");}
 else await Legacy(()=>Invoke("LeaveRoomAsync"));
 await Wait(()=>!c.UiBusy&&c.Session==null&&!c.Netcode.IsListening&&!c.Netcode.ShutdownInProgress&&(!frontend||ui.Current==M6aFrontend.View.Play),"Leave stopped + cleanup + menu");
 Record("LEAVE completed session="+room+"; immediate next operation allowed");}
 void InjectOneFailure(){bool injected=false;M0cScopedNetworkHandler.TestBeforeSdkConfigure=configuration=>{
 if(injected)return;injected=true;var data=configuration.RelayServerData;data.Endpoint=Unity.Networking.Transport.NetworkEndpoint.LoopbackIpv4.WithPort(1);
 typeof(Unity.Services.Multiplayer.NetworkConfiguration).GetField("<RelayServerData>k__BackingField",Private).SetValue(configuration,data);
 Record("FIXTURE one Join endpoint loopback:1; actual startup failure, NOT an internet-loss/BIND-route test");};}
 async Task CancelJoin(string code){
 // Cancel after SDK configured/start invoked; old continuation must drain before Retry.
 InjectOneFailure();bool requested=false;var trace=c.Netcode.GetComponent<M0aNetworkTrace>();int before=trace.Attempt;
 var pending=c.RequestUiConnectAsync(actorA?"PlayerA":"PlayerB",code,false);
 try {
 await Wait(()=>trace.Attempt>before&&c.Netcode.IsListening||!c.UiConnectPending,"Join transport start before cancel");
 Check(c.UiConnectPending,"Join ended before Cancel fixture");
 requested=true;
 M0aSessionController.TestBeforeCancelledConnectCleanup=()=>Task.FromException(new InvalidOperationException("fixture cleanup failure"));
 await c.CancelUiConnectAsync();
 await pending;
 Check(c.UiConnectCleanupFailed,"Injected cleanup failure did not lock lifecycle");
 int retiredAttempt=trace.Attempt;await c.RequestUiConnectAsync("Blocked retry",code,false);
 Check(trace.Attempt==retiredAttempt,"New Join started before cleanup was safe");
 M0aSessionController.TestBeforeCancelledConnectCleanup=null;
 await c.CancelUiConnectAsync(); // Explicit Retry cleanup drains this attempt only.
 Check(!c.UiConnectCleanupFailed,"Explicit cleanup retry did not clear gate");
 Record("PASS injected cleanup failure locks new Join; explicit cleanup Retry reconciles original attempt");
 Check(!c.UiBusy&&!c.UiConnectPending&&c.Session==null&&!c.Netcode.IsListening&&!c.Netcode.ShutdownInProgress&&c.LastFailedJoinMembershipReconciled,"Cancel Join not fully cleaned");
 Record("PASS Cancel Join after driver start; retired callback drained; membership reconciled; no room attached; explicit Retry next");
 }finally{M0aSessionController.TestBeforeCancelledConnectCleanup=null;M0cScopedNetworkHandler.TestBeforeSdkConfigure=null;if(!requested)await pending;}
 }
 async void Run(){int exit=1;try{
 until=Time.realtimeSinceStartupAsDouble+420;
 await Wait(()=>(c=M0aSessionController.Instance)!=null&&(!frontend||(ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>())?.Root!=null),"startup");
 string identity="";
 for(int room=0;room<rooms;room++){
 bool creator=((room%2)==0)==actorA;
 if(creator){await Connect(true);Signal("code-"+room,c.Session.Code);}
 else{
 await Wait(()=>File.Exists(FileFor("code-"+room)),"new room code");
 if(c.Session!=null)await Leave(); // Other peer creates its new room before old creator closes previous room.
 string code=File.ReadAllText(FileFor("code-"+room)).Trim();
 if(M6aJoinDiagnostic.Enabled)await CancelJoin(code);
 if(room>0||M6aJoinDiagnostic.Enabled){InjectOneFailure();try{await Connect(false,code,true);}finally{M0cScopedNetworkHandler.TestBeforeSdkConfigure=null;}}
 await Connect(false,code);
 }
 await Wait(()=>c.GameReadyCount==2,"both peers NGO/snapshot");
 if(identity.Length==0)identity=c.PlayerId;Check(identity==c.PlayerId,"Authentication identity changed");
 Check(Match.Snapshot.Round==0&&Match.Snapshot.Phase==M0bPhase.Waiting,"waiting match reset unexpectedly");
 if(M6aJoinDiagnostic.BlocksMatch){
 Check(!new M6aRoomPresenter(c).CanReady,"diagnostic Ready exposed");
 Match.GetComponent<DodgeDislodge.M4a.M4aMatchLoop>().RequestReady(true);
 await Task.Yield();Check(!Match.Snapshot.Loop.Ready(Match.FindSlot(c.PlayerId)),"diagnostic Ready request accepted");
 Record("PASS diagnostic Ready disabled; request blocked; phase Waiting");
 }
 Signal(Role+"-joined-"+room);await Wait(()=>File.Exists(FileFor(Peer+"-joined-"+room)),"both joined barrier");
 for(int repeat=0;repeat<repeats;repeat++){
 string stage=room+"-"+repeat;
 if(!creator){await Leave();Signal("left-"+stage);await Connect(false,File.ReadAllText(FileFor("code-"+room)).Trim());}
 else{await Wait(()=>File.Exists(FileFor("left-"+stage)),"guest Leave observed");Check(c.Session!=null&&c.Netcode.IsConnectedClient,"guest closed creator room");}
 await Wait(()=>c.GameReadyCount==2,"rejoin snapshot");Signal(Role+"-rejoined-"+stage);
 await Wait(()=>File.Exists(FileFor(Peer+"-rejoined-"+stage)),"both rejoin barrier");Record("PASS immediate same-room rejoin "+stage+"; correct ID/slot/snapshot and creator retained");
 }
 if(!creator){await Leave();Signal("switch-"+room);}
 else await Wait(()=>File.Exists(FileFor("switch-"+room)),"next creator left old room");
 if(room==rooms-1&&creator)await Leave();
 }
 Record("PASS all cycles; both creator/guest directions, immediate old-room rejoin, new-room handoff, failed Join -> Retry. SCRIPTED Cloud on one PC; NOT GUI/two-PC.");exit=0;
 }catch(Exception error){Record("FAIL "+error);Signal(Role+"-FAIL");}
 finally{M0cScopedNetworkHandler.TestBeforeSdkConfigure=null;if(c?.Session!=null)await c.RequestUiLeaveAsync();
#if UNITY_EDITOR
 UnityEditor.EditorApplication.Exit(exit);
#else
 Application.Quit(exit);
#endif
 }}
#endif
 }
}
