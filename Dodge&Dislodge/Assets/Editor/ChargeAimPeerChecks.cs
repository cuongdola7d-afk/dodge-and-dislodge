using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using DodgeDislodge.M4b;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 // Two independent Editor processes, each with its own session singleton and real
 // NGO world. File commands are TEST input only, not an indicator networking path.
 [InitializeOnLoad]public static class ChargeAimPeerChecks {
  const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
  const string Room="male-gameplay-loopback";
  public static string Root=>Path.GetFullPath(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-aim-peer-root","_art_staging/ChargeAim_v001/Peers"));
  public static int Role=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-aim-peer-role","0")=="1"?1:0;
  static bool GraphicsMode=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-graphics-peer","0")=="1";
  const string GraphicsMatchPath="Assets/Editor/GraphicsPeerFixture.prefab";
  static bool graphicsSwapped;static double graphicsAuditAt;
  static M0aSessionController session;static NetworkManager net;static M0bMatchState match;static M0cRecoveryState recovery;static M1Movement local;
  static M1GameplayTrialCapture capture;static ChargeAimPeerDriver driver;
  static ChargeAimPeerChecks(){EditorApplication.playModeStateChanged+=Entered;}
  public static void Run(){try{Directory.CreateDirectory(Root);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);if(GraphicsMode&&!AssetDatabase.LoadAssetAtPath<GameObject>(GraphicsMatchPath))throw new Exception("Prepare one shared GraphicsPeerFixture and copy with its meta to both test projects first.");UnityEditor.SessionState.SetBool("dd.aim.peer.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  static void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
  static async Task Delay(double seconds){double t=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<t)await Task.Yield();}
  static async Task Wait(Func<bool> f,string why,double seconds=20){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>end)throw new Exception(why);await Task.Yield();}}
  sealed class Handle:IM0aRoomSession {
   public ISession Session{get;set;}public bool IsMember=>true;public bool IsHost=>Role==0;public Unity.Services.Multiplayer.SessionState State=>Unity.Services.Multiplayer.SessionState.Connected;
   public event Action Deleted,Removed,NetworkDisconnected;public event Action<Unity.Services.Multiplayer.SessionState> StateChanged;public event Action<string> HostChanged;
   public Task LeaveAsync()=>Task.CompletedTask;public Task DeleteAsync()=>Task.CompletedTask;public Task StopNetworkAsync()=>Task.CompletedTask;
  }
  sealed class Context:IM0bSessionContext,IM0cRecoveryContext {
   public string RoomId=>Room;public string AuthenticationId=>Role==0?"male-A":"male-B";public bool Connected=>true;public bool Enabled=>true;public IReadOnlyList<string> MemberIds=>new[]{"male-A","male-B"};
   public bool TryResolvePeer(ulong c,out string id,out Vector3 p,out Quaternion q){id=c==0?"male-A":"male-B";p=default;q=Quaternion.identity;foreach(var o in net.SpawnManager.SpawnedObjects.Values)if(o.IsPlayerObject&&o.OwnerClientId==c){p=o.transform.position;q=o.transform.rotation;return true;}return false;}
   public bool RestoreLocalPose(Vector3 p,Quaternion q)=>false;
  }
  static async void Entered(PlayModeStateChange state){
   if(state==PlayModeStateChange.EnteredEditMode&&UnityEditor.SessionState.GetBool("dd.aim.peer.exit",false)){UnityEditor.SessionState.SetBool("dd.aim.peer.exit",false);EditorApplication.Exit(0);return;}
   if(state!=PlayModeStateChange.EnteredPlayMode||!UnityEditor.SessionState.GetBool("dd.aim.peer.pending",false))return;UnityEditor.SessionState.SetBool("dd.aim.peer.pending",false);
   try{await Delay(.25);await Setup();if(Role==0)await HostSequence();else await Wait(()=>File.Exists(Path.Combine(Root,"finish")),"host completion",180);
    await Delay(.25);ValidateEvidence();capture.StopCapture();File.WriteAllText(Path.Combine(Root,Role==0?"host.done":"peer.done"),"done");if(Role==0)await Wait(()=>File.Exists(Path.Combine(Root,"peer.done")),"peer evidence saved");
    session.Recovery.Cancel();await M0aNetworkShutdown.StopAsync(net,null);UnityEditor.SessionState.SetBool("dd.aim.peer.exit",true);EditorApplication.ExitPlaymode();
   }catch(Exception e){Fail(e);}
  }
  static void Fail(Exception e){Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,"failure_"+Role+".txt"),e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
  static async Task Setup(){
   Application.runInBackground=true;session=M0aSessionController.Instance;session.enabled=false;session.Recovery.enabled=false;
   foreach(var ui in UnityEngine.Object.FindObjectsByType<DodgeDislodge.M6a.M6aFrontend>())ui.enabled=false;
   foreach(var ui in UnityEngine.Object.FindObjectsByType<DodgeDislodge.M6b.M6bMatchUi>())ui.enabled=false;
   foreach(var ui in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>())ui.enabled=false;
   foreach(var x in UnityEngine.Object.FindObjectsByType<M0bMatchState>())if(!x.IsSpawned)x.gameObject.SetActive(false);
   var preview=GameObject.Find("Offline preview - hidden while connected");if(preview)preview.SetActive(false);
   typeof(M1MaleGameplayChecks).GetMethod("Warmup",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
   var players=new List<IReadOnlyPlayer>();foreach(string id in new[]{"male-A","male-B"}){var p=DispatchProxy.Create<IReadOnlyPlayer,M1MaleGameplayChecks.PlayerProxy>();((M1MaleGameplayChecks.PlayerProxy)(object)p).Id=id;players.Add(p);}
   var room=DispatchProxy.Create<ISession,M1MaleGameplayChecks.SessionProxy>();((M1MaleGameplayChecks.SessionProxy)(object)room).Players=players;
   ((M0aRoomLifetime)typeof(M0aSessionController).GetField("_rooms",F).GetValue(session)).Attach(new Handle{Session=room},false);
   Set(session,"<PlayerId>k__BackingField",Role==0?"male-A":"male-B");Set(session,"<DisplayName>k__BackingField","Aim peer "+Role);Set(session.Recovery,"<RoomId>k__BackingField",Room);session.MatchUiOwnsOverlay=true;session.ExternalUiBlocksInput=false;session.FrontendVisible=false;
   net=session.Netcode;var transport=net.GetComponent<UnityTransport>();net.NetworkConfig=new NetworkConfig{NetworkTransport=transport,NetworkTopology=NetworkTopologyTypes.DistributedAuthority,AutoSpawnPlayerPrefabClientSide=false,EnableSceneManagement=false};net.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset"));
   File.WriteAllText(Path.Combine(Root,Role==0?"host.boot":"peer.boot"),"ready");
   if(GraphicsMode){var list=ScriptableObject.CreateInstance<NetworkPrefabsList>();foreach(var p in net.NetworkConfig.Prefabs.NetworkPrefabsLists[0].PrefabList)list.Add(p.Prefab.GetComponent<M0bMatchState>()?new NetworkPrefab{Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(GraphicsMatchPath)}:p);net.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();net.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);}
   if(Role==0){await Wait(()=>File.Exists(Path.Combine(Root,"peer.boot")),"peer project warmed",300);transport.SetConnectionData("127.0.0.1",49187,"127.0.0.1");if(!net.StartHost())throw new Exception("StartHost failed");
    var o=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GraphicsMode?GraphicsMatchPath:M0bProjectTools.PrefabPath)).GetComponent<NetworkObject>();Set(o,"NetworkManagerOwner",net);o.Spawn();File.WriteAllText(Path.Combine(Root,"listening"),"49187");
   }else{await Wait(()=>File.Exists(Path.Combine(Root,"listening")),"host listening",300);transport.SetConnectionData("127.0.0.1",49187);if(!net.StartClient())throw new Exception("StartClient failed");}
   await Wait(()=>net.IsConnectedClient&&M0bMatchState.FindFor(net)!=null,"NGO match");match=M0bMatchState.FindFor(net);recovery=match.GetComponent<M0cRecoveryState>();match.Context=new Context();recovery.Context=new Context();await Wait(()=>match.Ready,"match ready");
   var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath));var obj=root.GetComponent<NetworkObject>();Set(obj,"NetworkManagerOwner",net);obj.SpawnAsPlayerObject(net.LocalClientId);
   var cap=root.GetComponent<M0aCapsule>();((NetworkVariable<FixedString64Bytes>)typeof(M0aCapsule).GetField("_authenticationId",F).GetValue(cap)).Value=new FixedString64Bytes(Role==0?"male-A":"male-B");((NetworkVariable<int>)typeof(M0aCapsule).GetField("_side",F).GetValue(cap)).Value=Role;
   local=root.GetComponent<M1Movement>();SetMotion(M1MovementRules.Create(local.Settings,Room,session.PlayerId,Role,0));
   await Wait(()=>recovery.Ready&&recovery.Snapshot.Armed,"recovery armed");var motion=local.Snapshot;motion.Epoch=recovery.Snapshot.Epoch;SetMotion(motion);await Wait(()=>recovery.Snapshot.Left.HasPose&&recovery.Snapshot.Right.HasPose,"both replicated poses ready");
   File.WriteAllText(Path.Combine(Root,Role==0?"host.pre":"peer.pre"),"ready");await Wait(()=>File.Exists(Path.Combine(Root,"host.pre"))&&File.Exists(Path.Combine(Root,"peer.pre")),"both process setup barrier");
   if(Role==0){if(GraphicsMode){var next=match.Snapshot;M4a.M4aRules.Enable(ref next);next.Loop.LeftReady=next.Loop.RightReady=true;if(!M4a.M4aRules.StartMatch(ref next,true,0,match.ClockNow,local.Settings,M2Prototype.Instance.Settings,M0dArena.Instance.Settings,M3Prototype.Instance.Settings,recovery.Snapshot.Epoch)||!match.TryCommitLoop(next,match.Snapshot.Revision))throw new Exception("Graphics match start rejected");}else if(!match.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing))throw new Exception("Playing rejected");}await Wait(()=>match.Snapshot.Phase==M0bPhase.Playing,"playing replicated");
   if(!match.GetComponent<M3State>())match.gameObject.AddComponent<M3State>();await Wait(()=>match.Snapshot.Bodies.Enabled&&local.Snapshot.BodyGeneration==match.Snapshot.Bodies.Body(Role).Generation,"body generation");
   local.enabled=false;M2Prototype.Instance.enabled=false;var input=new GameObject("TEST local scripted input").AddComponent<M1GameplayTrialInput>();input.Movement=local;input.Match=match;input.Recovery=recovery;input.Slot=Role;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   var side=new GameObject("TEST unused side camera").AddComponent<Camera>();side.enabled=false;
   capture=new GameObject("TEST actual peer camera recorder").AddComponent<M1GameplayTrialCapture>();capture.Owner=local;capture.RemoteReader=local;capture.Match=capture.RemoteMatch=match;capture.GameplayCamera=framing.CourtCamera;capture.SideCamera=side;capture.Folder=Path.Combine(Root,Role==0?"A":"B");capture.FrameAudit=Audit;
   if(GraphicsMode){capture.RecordFrames=false;if(M6b.M6bGraphics.Instance.High!=(Role==1))throw new Exception("Per-process quality CLI did not apply");}
   driver=new GameObject("TEST file input coordinator").AddComponent<ChargeAimPeerDriver>();driver.Tick=()=>Drive(input);File.WriteAllText(Path.Combine(Root,Role==0?"host.ready":"peer.ready"),"ready");
  }
  static void SetMotion(M1MovementSnapshot s)=>((NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",F).GetValue(local)).Value=s;
  [Serializable]public class Command {public int sequence,holder;public string label;public bool charge,high,crouch,move,setup;public Vector3 aim;}
  static Command command=new Command{holder=-1,label="Setup"};static int sequence;static bool picking;
  static void Publish(int holder,string label,bool charge=false,bool high=false,bool crouch=false,bool move=false,bool setup=false){
   command=new Command{sequence=++sequence,holder=holder,label=label,charge=charge,high=high,crouch=crouch,move=move,setup=setup,aim=holder==0?Vector3.right:Vector3.left};
   var p=Path.Combine(Root,"command.json");File.WriteAllText(p+".tmp",JsonUtility.ToJson(command));File.Copy(p+".tmp",p,true);
  }
  static void Drive(M1GameplayTrialInput input){
   try{if(Role==1&&File.Exists(Path.Combine(Root,"command.json")))command=JsonUtility.FromJson<Command>(File.ReadAllText(Path.Combine(Root,"command.json")));}catch(IOException){return;}catch(ArgumentException){return;}
   if(!session.CanControl)File.WriteAllText(Path.Combine(Root,"control_"+Role+".txt"),"id="+session.PlayerId+" state="+session.Session?.State+" connected="+net.IsConnectedClient+" allows="+session.Recovery.AllowsGameplay+" stopped="+session.Recovery.LocalStopped+" retry="+session.Recovery.IsRecovering+" cancelled="+session.Recovery.LocalCancelled+" ready="+match.Ready+" slot="+match.FindSlot(session.PlayerId)+" recReady="+recovery.Ready+" recPaused="+recovery.GameplayPaused+" paused="+match.Snapshot.GameplayPaused+" finished="+recovery.Finished+" busy="+typeof(M0aSessionController).GetField("_busy",F).GetValue(session)+" controller="+(typeof(M0cSessionRecovery).GetField("_controller",F).GetValue(session.Recovery)==session));
   if(GraphicsMode){if(command.label=="SwapQuality"&&!graphicsSwapped){M6b.M6bGraphics.Instance.SetQuality(Role==0,false);graphicsSwapped=true;}if(Time.realtimeSinceStartupAsDouble>=graphicsAuditAt){graphicsAuditAt=Time.realtimeSinceStartupAsDouble+.1;GraphicsAudit();}}
   capture.Case=(Role==0?"WINDOW_A":"WINDOW_B")+"_"+command.label;input.Input.Aim=Role==0?Vector3.right:Vector3.left;
   bool mine=command.holder==Role;input.Input.Crouch=mine&&command.crouch;input.Input.Direction=mine&&command.move?Vector3.forward:Vector3.zero;
   if(mine&&command.setup&&!picking&&match.Snapshot.Ball.Mode==M0dBallMode.Free&&match.Snapshot.Ball.Loop.ReceiverSlot==Role){picking=true;_ = Pick();}
   var c=M2Prototype.Instance.Charge;var s=match.Snapshot;float full=M4bRules.ChargeSeconds(s,Role);bool held=s.Ball.Mode==M0dBallMode.Held&&s.Ball.Loop.HolderSlot==Role;
   if(mine&&command.charge&&held){bool press=!c.Active;c.Update(!command.high,command.high,press&&!command.high,press&&command.high,false,true,local.Snapshot.CanThrow,recovery.GameplayPaused,held,s.Ball.ResetGeneration,Time.deltaTime,full,out _,out _);local.SetAcceptedChargeFacing(command.aim);}
   else{c.Cancel("fixture phase");c.Update(false,false,false,false,false,true,true,false,held,s.Ball.ResetGeneration,0,full,out _,out _);}
  }
  static async Task Pick(){try{var p=match.Snapshot.Ball.Position;p.y=0;var s=M1MovementRules.Create(local.Settings,Room,session.PlayerId,Role,recovery.Snapshot.Epoch);s.Feet=p;s.BodyGeneration=match.Snapshot.Bodies.Body(Role).Generation;s.Aim=Role==0?Vector3.right:Vector3.left;s.Revision=local.Snapshot.Revision+1;SetMotion(s);await Delay(.15);match.GetComponent<M0dBallState>().RequestPickup();}finally{picking=false;}}
  static async Task HostSequence(){
   await Wait(()=>File.Exists(Path.Combine(Root,"peer.ready")),"peer capture ready");
   await Wait(()=>!recovery.GameplayPaused&&!match.Snapshot.GameplayPaused&&session.CanControl,"both processes settle after shader/capture warmup",30);
   for(int holder=0;holder<2;holder++)foreach(bool high in new[]{false,true}){
    Publish(-1,"Idle_NoIndicator");await Delay(.4);await Wait(()=>!recovery.GameplayPaused&&!match.Snapshot.GameplayPaused,"unpaused before fixture recall",30);var next=match.Snapshot;next.Ball.Loop.ReceiverSlot=holder;M2BallRules.Recall(ref next,M0dArena.Instance.Settings,next.MatchElapsed(match.ClockNow),M2RecallReason.TestReset);if(!match.TryCommitBall(next,match.Snapshot.Revision))throw new Exception("Recall rejected");
    Publish(holder,"Pickup_"+holder,setup:true);await Wait(()=>match.Snapshot.Ball.Mode==M0dBallMode.Held&&match.Snapshot.Ball.Loop.HolderSlot==holder,"actual owner pickup");
    var state=match.Snapshot;if(!state.Utilities.Enabled)M4bRules.Reset(ref state.Utilities,state.Round,state.Loop.MatchGeneration,state.MatchElapsed(match.ClockNow),M4bPrototype.Instance.Settings.Capture(local.Settings.CourtHalfWidth,local.Settings.CourtHalfDepth));var p=state.Utilities.Peer(holder);p.Charging=true;state.Utilities.SetPeer(holder,p);match.TryCommitLoop(state,match.Snapshot.Revision);
    Publish(holder,"Owner"+holder+"_"+(high?"HIGH":"LOW")+"_Charge",true,high);await Delay(1.4);
    Publish(holder,"Owner"+holder+"_"+(high?"HIGH":"LOW")+"_CrouchMove",true,high,true,true);await Delay(.65);
    Publish(-1,"Cancel_NoIndicator");await Delay(.35);state=match.Snapshot;state.Utilities.Left.Charging=state.Utilities.Right.Charging=false;match.TryCommitLoop(state,match.Snapshot.Revision);
   }
   if(GraphicsMode){Publish(-1,"SwapQuality");await Delay(1);}
   Publish(-1,"Finished_NoIndicator");await Delay(.3);File.WriteAllText(Path.Combine(Root,"finish"),"done");
  }
  [Serializable]class Row {public string phase;public double utc;public int role,frame;public bool visible,foreignVisible,authority;public float p,length;}
  static void ValidateEvidence(){
   if(GraphicsMode){var qualityRows=File.ReadAllLines(Path.Combine(Root,"graphics_"+Role+".jsonl")).Select(JsonUtility.FromJson<GraphicsRow>).ToArray();if(!qualityRows.Any(r=>r.high)||!qualityRows.Any(r=>!r.high)||qualityRows.Any(r=>!r.materialsMatch||r.foreignIndicator))throw new Exception("Graphics peer quality/material/isolation failure");if(!qualityRows.Any(r=>r.bodies==2&&r.localIndicator))throw new Exception("Two visible players/own charge evidence missing");File.WriteAllText(Path.Combine(Root,"PASS_"+Role+".txt"),"Two independent Unity Editor processes, NGO/UTP localhost, opposite local qualities and swapped qualities; matching visible material variants; own charge positive / foreign negative. Auth/Lobby/input fixtures; not online two machines.");return;}
   var rows=File.ReadAllLines(Path.Combine(Root,Role==0?"A_indicator.jsonl":"B_indicator.jsonl")).Select(JsonUtility.FromJson<Row>).ToArray();
   if(rows.Any(r=>r.foreignVisible)||!rows.Any(r=>r.visible&&r.phase.Contains("Owner"+Role+"_LOW"))||!rows.Any(r=>r.visible&&r.phase.Contains("Owner"+Role+"_HIGH")))throw new Exception("Both own kinds must be visible; foreign line must remain absent");
   if(rows.Any(r=>r.visible&&r.phase.Contains("Owner"+(1-Role)+"_")))throw new Exception("Other holder leaked into this view");
   File.WriteAllText(Path.Combine(Root,"PASS_"+Role+".txt"),"Real two-process NGO/UTP; own LOW/HIGH positive and foreign negative verified. Scripted input, fake Auth/Lobby metadata.");
  }
  static void Audit(){var indicators=UnityEngine.Object.FindObjectsByType<M2ChargeAimIndicator>();var own=local.GetComponent<M2ChargeAimIndicator>();var row=new Row{phase=command.label,utc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()/1000.0,role=Role,frame=Time.frameCount,visible=own.Visible,foreignVisible=indicators.Any(i=>i!=own&&i.Visible),authority=match.CanWrite,p=own.NormalizedCharge,length=own.DisplayLength};
   File.AppendAllText(Path.Combine(Root,Role==0?"A_indicator.jsonl":"B_indicator.jsonl"),JsonUtility.ToJson(row)+"\n");if(row.foreignVisible)throw new Exception("Foreign player indicator visible");}
  [Serializable]class GraphicsRow{public int role,bodies;public string phase;public bool high,materialsMatch,localIndicator,foreignIndicator;}
  static void GraphicsAudit(){var g=M6b.M6bGraphics.Instance;var bodies=UnityEngine.Object.FindObjectsByType<M1CharacterVisual>().Where(v=>v.ModelVisible).ToArray();var row=new GraphicsRow{role=Role,phase=command.label,high=g.High,bodies=bodies.Length,materialsMatch=true};foreach(var body in bodies){bool hasHigh=body.Character.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Any(m=>g.Profile.Materials.Any(p=>p.High==m));if(hasHigh!=g.High)row.materialsMatch=false;}var own=local.GetComponent<M2ChargeAimIndicator>();row.localIndicator=own&&own.Visible;row.foreignIndicator=UnityEngine.Object.FindObjectsByType<M2ChargeAimIndicator>().Any(i=>i!=own&&i.Visible);File.AppendAllText(Path.Combine(Root,"graphics_"+Role+".jsonl"),JsonUtility.ToJson(row)+"\n");}
 }
 public sealed class ChargeAimPeerDriver:MonoBehaviour {public Action Tick;void Update(){Tick?.Invoke();}}
}
