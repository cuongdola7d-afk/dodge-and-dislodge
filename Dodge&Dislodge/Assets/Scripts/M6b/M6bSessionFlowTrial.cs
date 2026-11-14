using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
namespace DodgeDislodge.M6b {
 // Explicit opt-in, real MPS/DA rooms through the real frontend. No transport fixture.
 public sealed partial class M6bSessionFlowTrial:MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
  string role,folder,mode;M0aSessionController c;M6aFrontend ui;M6bMatchUi hud;double until,nextStats;bool capture;int image;
  StreamWriter events,stats,timeline;SessionFlowCapture recorder;string last,lastAccessories;float maxFrame;Vector3 inputOrigin;bool watchInput,inputObserved;
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  bool HairMode=>mode.Contains("hair");
  byte ExpectedSex(string name)=>HairMode&&name=="WindowsAthlete"?(byte)1:(byte)0;
  string ExpectedHair(byte sex)=>sex==1?"hair.double_bubble_braids.brown.v1":"hair.mohawk.brown.v1";
  string ExpectedOutfit(string name)=>name=="EditorAthlete"?"outfit.navy_tracksuit.male.v1":HairMode?"outfit.coral_hoodie.female.v1":"outfit.coral_hoodie.male.v1";
  [Serializable] sealed class Row {
   public string utc,role,room,auth,profile,view,phase,stage,readiness,missing,outfits,hairs,overlay,revision;
   public double rt,server,clock,matchClock,phaseAt,remaining,leaseAge,matchLeaseAge,resumeAt,reconnectDeadline;public int slot,players,width,height,frame;
   public ulong localClient,leaseClient,epoch,motionEpoch,localObject,bodyGeneration;public bool canWrite,leaseClientMatches;
   public bool connected,busy,matchReady,recoveryReady,hasPose,motionValid,readyButton,canReady,canControl,inputBlocked,gameplayAllowed,paused,focused;public float frameMs;
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){
   var args=Environment.GetCommandLineArgs();string role=M0aLocalSettings.Argument(args,"-dd-session-trial","");if(role!="guest")return;
   StartTrial(role,M0aLocalSettings.Argument(args,"-dd-session-evidence",Application.temporaryCachePath+"/session-flow"),M0aLocalSettings.Argument(args,"-dd-session-mode","baseline"));
  }
  public static void StartTrial(string role,string folder,string mode){var p=new GameObject("Opt-in real Session Flow trial").AddComponent<M6bSessionFlowTrial>();p.role=role;p.folder=Path.GetFullPath(folder);p.mode=mode;p.Run();}
  string PathFor(string file)=>Path.Combine(folder,file);
  void Signal(string file,string text="ok")=>File.WriteAllText(PathFor(file),text);
  void Log(string text){events?.WriteLine(DateTime.UtcNow.ToString("O")+" rt="+Time.realtimeSinceStartupAsDouble.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" "+text);}
  void ReceiveLog(string message,string stack,LogType type){if(message.StartsWith("[M0")||message.StartsWith("[DD NET]")||message.StartsWith("[M6a")||message.StartsWith("[M4a")||type==LogType.Exception||type==LogType.Error)Log(type+" "+message);}
  async Task Wait(Func<bool> condition,string reason,double seconds=60){double end=Math.Min(until,Time.realtimeSinceStartupAsDouble+seconds);while(!condition()){if(Time.realtimeSinceStartupAsDouble>end||File.Exists(PathFor("CANCEL")))throw new TimeoutException(reason);await Task.Yield();}}
  async Task Delay(double seconds){double end=Time.realtimeSinceStartupAsDouble+seconds;await Wait(()=>Time.realtimeSinceStartupAsDouble>=end,"delay",seconds+2);}
  void Press(string id){var b=ui.B(id);if(!b.enabledInHierarchy)throw new Exception("Disabled "+id);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);Log("UI PRESS "+id);}
  async Task Connect(bool create){
   ui.Show(M6aFrontend.View.Play);await Delay(.15);ui.Root.Q<TextField>("player-name").value=role=="host"?"EditorAthlete":"WindowsAthlete";
   ui.Root.Q<TextField>("room-code").value=create?"":File.ReadAllText(PathFor("code.txt")).Trim();Log("CONNECT REQUEST create="+create);await Wait(()=>ui.B(create?"create-action":"join-action").enabledInHierarchy,"connect button refreshed",4);Press(create?"create-action":"join-action");
   await Wait(()=>!c.UiConnectPending&&!c.UiBusy,"connect operation",90);if(c.Session==null)throw new Exception("Connect failed: "+c.UiStatus);Log("LOBBY ATTACHED code="+c.Session.Code);
  }
  void AppliedOutfit(){
   ui.Show(M6aFrontend.View.Character);var draft=(M1AppearanceStore.Data)ui.GetType().GetField("characterDraft",Flags).GetValue(ui);draft.Character=0;
   if(HairMode){
    draft.Character=ExpectedSex(role=="host"?"EditorAthlete":"WindowsAthlete");draft.SetHair(draft.Character,draft.Character==1?"hair.hime_cut.brown.v1":M1HairPresentation.IvyId);draft.SetOutfit(draft.Character,ExpectedOutfit(role=="host"?"EditorAthlete":"WindowsAthlete"));draft.SetAccessory(draft.Character,M1AccessoryCatalog.None);
    ui.GetType().GetMethod("RefreshCharacter",Flags).Invoke(ui,null);if(ui.B("character-apply").enabledInHierarchy)Press("character-apply");
    draft=(M1AppearanceStore.Data)ui.GetType().GetField("characterDraft",Flags).GetValue(ui);draft.SetHair(draft.Character,ExpectedHair(draft.Character));ui.GetType().GetMethod("RefreshCharacter",Flags).Invoke(ui,null);Press("character-apply");
    Log("APPLIED HAIR "+M1AppearanceStore.SavedHair(draft.Character)+" sex="+draft.Character+" outfit="+M1AppearanceStore.SavedOutfit(draft.Character));
    draft=(M1AppearanceStore.Data)ui.GetType().GetField("characterDraft",Flags).GetValue(ui);draft.SetHair(draft.Character,draft.Character==1?"hair.short_wolf_cut.brown.v1":"hair.curls.brown.v1");ui.GetType().GetMethod("RefreshCharacter",Flags).Invoke(ui,null);Press("character-back");Press("character-discard");
    if(M1AppearanceStore.SavedHair(draft.Character)!=ExpectedHair(draft.Character))throw new Exception("Discard changed applied hair");Log("HAIR DISCARD preserved applied selection");return;
   }
   draft.SetOutfit(0,role=="host"?"outfit.navy_tracksuit.male.v1":"outfit.coral_hoodie.male.v1");if(role=="guest")draft.SetAccessory(0,"accessory.headphones.v1");ui.GetType().GetMethod("RefreshCharacter",Flags).Invoke(ui,null);if(ui.B("character-apply").enabledInHierarchy)Press("character-apply");else Log("Saved requested outfit already applied");
   Log("APPLIED OUTFIT "+M1AppearanceStore.SavedOutfit(0));
   string applied=M1AppearanceStore.SavedOutfit(0);draft=(M1AppearanceStore.Data)ui.GetType().GetField("characterDraft",Flags).GetValue(ui);draft.SetOutfit(0,role=="host"?"outfit.varsity_orange.male.v1":"outfit.cream_raglan.male.v1");ui.GetType().GetMethod("RefreshCharacter",Flags).Invoke(ui,null);Press("character-back");Press("character-discard");if(M1AppearanceStore.SavedOutfit(0)!=applied)throw new Exception("Discard changed applied outfit");Log("DISCARD preserves applied outfit "+applied);
  }
  M0bMatchState Match=>M0bMatchState.FindFor(c?.Netcode);
  M1Movement LocalMove=>c?.Netcode?.SpawnManager?.SpawnedObjects.Values.Where(o=>o.IsPlayerObject&&o.IsOwner&&o.GetComponent<M0aCapsule>()?.AuthenticationId==c.PlayerId).Select(o=>o.GetComponent<M1Movement>()).FirstOrDefault();
  async Task SyntheticMovement(){
   // Isolated opt-in Input System device. Does not steal desktop focus, bypass
   // gameplay gates, write transforms, or feed the other process's input.
   await Wait(()=>!c.InputBlocked&&Application.isFocused&&LocalMove&&LocalMove.GameplayAllowed,"unblocked input gates",8);
   var keyboard=InputSystem.AddDevice<Keyboard>("SessionFlow scripted keyboard");
   try{Log("SYNTHETIC INPUT SYSTEM W down; not native/manual input");InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Delay(.85);}
   finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Delay(.1);InputSystem.RemoveDevice(keyboard);Log("SYNTHETIC INPUT SYSTEM W up; device removed");}
   await Wait(()=>inputObserved,"Input System W reached actual gameplay movement",4);
  }
  bool OutfitsCorrect(){
   int found=0;foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values){var identity=obj.GetComponent<M0aCapsule>();var v=obj.GetComponent<M1CharacterVisual>();if(!identity||!v)continue;
    string expected=ExpectedOutfit(identity.NetworkDisplayName);var outfit=v.Character?v.Character.GetComponent<M1OutfitPresentation>():null;var item=Resources.Load<M1OutfitCatalog>("OutfitCatalog").Resolve(expected,identity.CharacterChoice);
    if(identity.OutfitId!=expected||!outfit||outfit.ActiveId!=expected||!outfit.Shirt||outfit.Shirt.sharedMesh!=item.Mesh||outfit.Shirt.GetComponent<Collider>())return false;found++;
   }return found==2;
  }
  bool HairCorrect(){
   int found=0;foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values){var cap=obj.GetComponent<M0aCapsule>();var visual=obj.GetComponent<M1CharacterVisual>();if(!cap||!visual)continue;
    byte sex=ExpectedSex(cap.NetworkDisplayName);string expected=ExpectedHair(sex);var hair=visual.Character?visual.Character.GetComponent<M1HairPresentation>():null;var item=Resources.Load<M1HairCatalog>("HairCosmeticCatalog").Selectable(expected,sex);
    var mesh=hair&&hair.ActiveRenderer?hair.ActiveRenderer.GetComponent<MeshFilter>():null;
    if(cap.CharacterChoice!=sex||visual.PresentedCharacter!=sex||visual.HairId!=expected||visual.VisibleHairCount!=1||!mesh||mesh.sharedMesh!=item.HeadLocalMesh||mesh.transform.parent!=hair.Head)return false;found++;
   }return found==2;
  }
  void Update(){
   if(c==null||stats==null)return;maxFrame=Mathf.Max(maxFrame,Time.unscaledDeltaTime);var match=Match;var recovery=match?match.GetComponent<M0cRecoveryState>():null;
   int slot=match?.FindSlot(c.PlayerId)??-1;var lease=recovery&&slot>=0?recovery.Snapshot.Peer(slot):default;double now=c.Recovery.RoomId.Length>0?c.Recovery.Now:c.Netcode.IsListening?c.Netcode.ServerTime.Time:0;var rooms=new M6aRoomPresenter(c);var move=LocalMove;
   if(watchInput&&!inputObserved&&move&&move.GameplayAllowed&&Application.isFocused&&!c.InputBlocked&&move.WorldInputDirection.sqrMagnitude>.05f&&Vector3.Distance(move.Snapshot.Feet,inputOrigin)>.10f){inputObserved=true;Log("GAMEPLAY WASD OBSERVED feet="+move.Snapshot.Feet+" origin="+inputOrigin);Signal(role+"-input-ok");}
   bool valid=slot>=0&&match&&recovery&&M1MovementRules.Valid(lease.Motion,c.Session?.Id??"",c.PlayerId,recovery.Snapshot.Epoch);
   double matchClock=match?.Ready==true?match.ClockNow:0;
   string missing=!c.Netcode.IsConnectedClient?"transport":match?.Ready!=true?"match":recovery?.Ready!=true?"recovery":slot<0?"slot":!lease.HasPose?"lease-pose":lease.ClientId!=c.Netcode.LocalClientId?"lease-client":!valid?"lease-motion":matchClock-lease.SeenAt>=M0cRecoveryRules.LeaseSeconds?"lease-stale-match-clock":!c.Recovery.AllowsGameplay?"gameplay-gate":c.UiBusy?"busy":"none";
   string outfits="";if(c.Netcode.SpawnManager!=null)foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values){var cap=obj.GetComponent<M0aCapsule>();var v=obj.GetComponent<M1CharacterVisual>();if(cap&&v)outfits+=cap.AuthenticationId+":"+v.PresentedCharacter+":"+v.RequestedOutfitId+":"+(v.Character?v.Character.GetComponent<M1OutfitPresentation>()?.ActiveId:"")+";";}
   string hairs="";if(HairMode&&c.Netcode.SpawnManager!=null)foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values){var cap=obj.GetComponent<M0aCapsule>();var visual=obj.GetComponent<M1CharacterVisual>();if(cap&&visual)hairs+=cap.NetworkDisplayName+":"+cap.CharacterChoice+":savedLocal="+M1AppearanceStore.SavedHair(cap.CharacterChoice)+":network="+(cap.GetType().GetProperty("HairId")?.GetValue(cap)??"absent")+":requested="+visual.RequestedHairId+":active="+visual.HairId+":visible="+visual.VisibleHairCount+";";}
   // Log only (no pass/fail): network AccessoryId vs. the accessory actually shown on each player model.
   string accessories="";if(c.Netcode.SpawnManager!=null)foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values){var cap=obj.GetComponent<M0aCapsule>();var v=obj.GetComponent<M1CharacterVisual>();if(cap&&v){var shown=v.Character?v.Character.GetComponent<M1AccessoryPresentation>():null;accessories+=cap.NetworkDisplayName+":"+cap.CharacterChoice+":network="+cap.AccessoryId+":requested="+v.RequestedAccessoryId+":active="+(shown?shown.ActiveId:"")+":visible="+(shown?shown.VisibleCount:0)+";";}}
   if(accessories!=lastAccessories){lastAccessories=accessories;Log("ACCESSORIES "+accessories);}
   var row=new Row{hairs=hairs,utc=DateTime.UtcNow.ToString("O"),role=role,rt=Time.realtimeSinceStartupAsDouble,server=c.Netcode.IsListening?c.Netcode.ServerTime.Time:0,clock=now,matchClock=matchClock,matchLeaseAge=matchClock-lease.SeenAt,localClient=c.Netcode.LocalClientId,leaseClient=lease.ClientId,epoch=recovery?.Snapshot.Epoch??0,motionEpoch=lease.Motion.Epoch,canWrite=match?.CanWrite==true,leaseClientMatches=lease.ClientId==c.Netcode.LocalClientId,resumeAt=recovery?.Snapshot.ResumeAt??0,reconnectDeadline=c.Recovery.IsRecovering?c.Recovery.ReconnectDeadline:recovery?.Snapshot.Deadline??0,localObject=move?move.NetworkObjectId:0,bodyGeneration=move?move.Snapshot.BodyGeneration:0,
    room=c.Session?.Id??"",auth=c.PlayerId,profile=role=="host"?"sessionflow_editor":"sessionflow_windows",view=ui?ui.Current.ToString():"",phase=match?.Ready==true?match.Snapshot.Phase.ToString():"none",stage=recovery?.Ready==true?recovery.Snapshot.Stage.ToString():"none",readiness=c.MemberReadiness(c.PlayerId).ToString(),missing=missing,outfits=outfits,
    overlay=hud?.Root?.Q<Label>("overlay-timer")?.text??"",revision=Resources.Load<TextAsset>("SessionFlowRevision")?.text.Trim()??"missing",slot=slot,players=c.Netcode.ConnectedClients.Count,connected=c.Netcode.IsConnectedClient,busy=c.UiBusy,matchReady=match?.Ready==true,recoveryReady=recovery?.Ready==true,hasPose=lease.HasPose,motionValid=valid,leaseAge=now-lease.SeenAt,
    phaseAt=match?.Snapshot.PhaseStartedAt??0,remaining=match?.Ready==true?match.Snapshot.PhaseRemaining(now):0,readyButton=ui?.B("ready-action")?.enabledInHierarchy==true,canReady=rooms.CanReady,canControl=c.CanControl,inputBlocked=c.InputBlocked,gameplayAllowed=move&&move.GameplayAllowed,paused=recovery?.GameplayPaused??true,focused=Application.isFocused,width=Screen.width,height=Screen.height,frame=Time.frameCount,frameMs=Time.unscaledDeltaTime*1000};
   string key=$"{row.view}/{row.phase}/{row.stage}/{row.missing}/{row.slot}/{row.canReady}/{row.canControl}/{row.inputBlocked}/{row.overlay}/{outfits}/{hairs}";
   if(key!=last||row.rt>=nextStats){nextStats=row.rt+.2;last=key;stats.WriteLine(JsonUtility.ToJson(row));}
   if(HairMode)ObserveHairHud();
  }
  async void Run(){
   Directory.CreateDirectory(PathFor(role+"/Frames"));events=new StreamWriter(PathFor(role+".log")){AutoFlush=true};stats=new StreamWriter(PathFor(role+".jsonl")){AutoFlush=true};timeline=new StreamWriter(PathFor(role+"/timeline.txt")){AutoFlush=true};Application.logMessageReceived+=ReceiveLog;
   string appearance=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   var physicalInputs=HairMode&&!Application.isEditor?InputSystem.devices.Where(d=>d.enabled&&(d is Keyboard||d is Mouse)).ToArray():Array.Empty<InputDevice>();
   foreach(var device in physicalInputs)InputSystem.DisableDevice(device);
   try{
    until=Time.realtimeSinceStartupAsDouble+400;
    await Wait(()=>(c=M0aSessionController.Instance)!=null&&(ui=FindAnyObjectByType<M6aFrontend>())?.Root!=null&&(hud=M6bMatchUi.Instance)?.Ready==true,"startup",25);
    c.GetType().GetField("_profile",Flags).SetValue(c,role=="host"?"sessionflow_editor":"sessionflow_windows");
    Log("START editor="+Application.isEditor+" revision="+(Resources.Load<TextAsset>("SessionFlowRevision")?.text.Trim()??"missing")+" mode="+mode+" build="+Application.buildGUID);
    recorder=gameObject.AddComponent<SessionFlowCapture>();recorder.Begin(ui.GetComponent<UIDocument>().panelSettings,Camera.main,PathFor(role),timeline);AppliedOutfit();if(HairMode){ui.Show(M6aFrontend.View.Character);await Delay(1.5);Log("CAPTURE APPLIED CHARACTER BEFORE JOIN");if(!mode.Contains("baseline")){for(int i=0;i<6;i++){Press("character-right");await Delay(.08);}await Delay(1);for(int i=0;i<6;i++){Press("character-left");await Delay(.08);}await Delay(.5);}}await Delay(.4);
    if(role=="guest")await Wait(()=>File.Exists(PathFor("code.txt")),"editor room code",180);
    await Connect(role=="host");if(role=="host")Signal("code.txt",c.Session.Code);
    bool first=true;try{await Wait(()=>ui.Current==M6aFrontend.View.Lobby&&new M6aRoomPresenter(c).CanReady&&ui.B("ready-action").enabledInHierarchy,"FIRST JOIN ready",22);}catch(TimeoutException){first=false;Log("FIRST JOIN STUCK; see readiness predicate in jsonl");Signal(role+"-first-stuck");if(mode!="baseline")throw;
     if(role=="guest"){Press("leave");await Delay(.1);Press("modal-confirm");await Wait(()=>ui.Current==M6aFrontend.View.Play&&c.Session==null&&!c.UiBusy&&!c.Netcode.IsListening,"leave stuck room through UI");await Connect(false);await Wait(()=>new M6aRoomPresenter(c).CanReady,"REJOIN ready",22);Log("REJOIN READY");}
     else await Wait(()=>new M6aRoomPresenter(c).CanReady,"host Ready after peer rejoin",35);
    }
    Log("READY ENABLED firstAttempt="+first);Signal(role+"-ready");await Wait(()=>File.Exists(PathFor((role=="host"?"guest":"host")+"-ready")),"peer ready",70);
    Press("ready-action");Log("READY REQUEST SENT");
    await Wait(()=>Match?.Ready==true&&Match.Snapshot.Phase==M0bPhase.Playing,"PLAYING after countdown",85);Log("PLAYING RECEIVED");
    await Wait(()=>LocalMove&&LocalMove.GameplayAllowed,"gameplay authority gate",10);await Wait(OutfitsCorrect,"both applied network outfits and real mesh",5);Log("BOTH NETWORK OUTFITS/MESH VALIDATED; no cosmetic collider");Log("GAMEPLAY AUTHORITY GATE ENABLED maxFrameMs="+(maxFrame*1000).ToString("F1"));inputOrigin=LocalMove.Snapshot.Feet;watchInput=true;Signal(role+"-playing");await Wait(()=>File.Exists(PathFor((role=="host"?"guest":"host")+"-playing")),"both playing");
    if(HairMode){Log("HAIR ACTUAL MATCH="+HairCorrect());if(!mode.Contains("baseline")){await Wait(HairCorrect,"both peers applied hair actual mesh",5);Log("BOTH HAIR ASSET/HEAD BINDINGS VERIFIED");await RunHairHudStates();}}
    if(mode.StartsWith("scripted")){await SyntheticMovement();await Wait(()=>File.Exists(PathFor((role=="host"?"guest":"host")+"-input-ok")),"peer Input System movement observed",12);}
    if(mode.StartsWith("verify")){await Wait(()=>inputObserved,"focused WASD movement on this peer",120);await Wait(()=>File.Exists(PathFor((role=="host"?"guest":"host")+"-input-ok")),"peer WASD input observed",120);}await Delay(4);
    if(mode.EndsWith("recovery")){
     if(role=="guest"){Log("TEST NGO reconnect BeginRecovery; no physical cable loss");c.Recovery.BeginRecovery(1);}
     await Wait(()=>c.Recovery.IsRecovering||Match?.Snapshot.GameplayPaused==true,"recovery pause",12);
     await Wait(()=>Match?.Ready==true&&!Match.Snapshot.GameplayPaused&&!c.Recovery.IsRecovering&&LocalMove&&LocalMove.GameplayAllowed,"recovery restored",24);await Wait(OutfitsCorrect,"reconstructed player keeps network outfit",5);if(HairMode){await Wait(HairCorrect,"reconstructed player keeps network hair",5);Log("RECONNECT BOTH HAIR BINDINGS VERIFIED");}Log("RECOVERY INPUT ENABLED; BOTH NETWORK OUTFITS/MESH VALIDATED");await Delay(4);
    }
    if(HairMode&&!mode.Contains("baseline"))VerifyHudFonts();
    Log("PASS firstAttempt="+first+" maxFrameMs="+(maxFrame*1000).ToString("F1"));Signal(role+"-PASS",first.ToString());
   }catch(Exception e){Log("FAIL "+e);Signal(role+"-FAIL",e.ToString());}
   finally{
    foreach(var device in physicalInputs)if(device.added)InputSystem.EnableDevice(device);
    if(c?.Session!=null)try{await c.RequestUiLeaveAsync();}catch(Exception e){Log("CLEANUP "+e.GetType().Name);}
    recorder?.Stop();Application.logMessageReceived-=ReceiveLog;events?.Dispose();stats?.Dispose();timeline?.Dispose();
    if(role=="host"||HairMode){if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,appearance);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();}
#if UNITY_EDITOR
    UnityEditor.EditorApplication.ExitPlaymode();
#else
    Application.Quit();
#endif
   }
  }
  void OnDestroy(){recorder?.Stop();Application.logMessageReceived-=ReceiveLog;}
#endif
 }
}
