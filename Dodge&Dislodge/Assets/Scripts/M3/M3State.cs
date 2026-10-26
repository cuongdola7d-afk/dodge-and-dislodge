using System;
using UnityEngine;
using Unity.Netcode;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M1;
namespace DodgeDislodge.M3 {
 [DefaultExecutionOrder(150)]
 [RequireComponent(typeof(M0bMatchState))]
 public sealed class M3State:MonoBehaviour,IM0cPausable {
  private readonly M3PhysicsRig[] _rigs=new M3PhysicsRig[2];
  private readonly M3ModelVisual[] _models=new M3ModelVisual[2];
  public bool ShowPhysicsBlocks;
  M3ModelSettings modelSettings;
  private M0bMatchState _match;private string _room="";private double _next;private bool _authority;private int _round=-1;private ulong _generation;
  public static M3State Find(NetworkManager manager)=>M0bMatchState.FindFor(manager)?.GetComponent<M3State>();
  private void Awake(){_match=GetComponent<M0bMatchState>();modelSettings=Resources.Load<M3ModelSettings>("MaleRagdollVisualSettings");}
  public void SetGameplayPaused(bool paused){if(paused&&_match?.Ready==true)Present(_match.Snapshot,true);}
  private void OnDestroy(){Clear();}
  private void Clear(){for(int i=0;i<2;i++){_rigs[i]?.Dispose();_rigs[i]=null;_models[i]?.Dispose();_models[i]=null;}_room="";_authority=false;_round=-1;_generation=0;}
  public M3PhysicsRig Rig(int slot)=>_rigs[slot];
  public M3ModelVisual Model(int slot)=>_models[slot];
  M1CharacterVisual PlayerVisual(int slot){
   if(_match?.NetworkManager?.SpawnManager==null)return null;
   string id=_match.Snapshot.Slot(slot).AuthenticationId.ToString();
   foreach(var obj in _match.NetworkManager.SpawnManager.SpawnedObjects.Values)if(obj.IsPlayerObject&&obj.TryGetComponent<M1Movement>(out var movement)&&movement.Snapshot.AuthenticationId.ToString()==id)return obj.GetComponent<M1CharacterVisual>();
   return null;
  }
  void LateUpdate(){
   if(LocalStopped||_match==null)return;
   var held=M0aSessionController.Instance?.Recovery;
   var m=_match.Ready?_match.Snapshot:held?.IsRecovering==true&&held.RoomId==_room&&held.CachedMatch.RoomId.ToString()==_room?held.CachedMatch:default;
   if(!m.Bodies.Enabled||m.Phase==M0bPhase.MatchEnd){for(int i=0;i<2;i++){_models[i]?.Dispose();_models[i]=null;}return;}
   for(int slot=0;slot<2;slot++){
    var b=m.Bodies.Body(slot);var source=PlayerVisual(slot);
    var appearance=source?source.RagdollAppearance:modelSettings;
    bool playing=b.Phase==M3Phase.Playing,stopped=b.Phase==M3Phase.Stopped;
    if(playing||stopped||!b.Enabled||appearance==null||!appearance.Enabled||!appearance.Prefab){
     if(_models[slot]!=null){if(playing&&source&&_models[slot].Generation==b.Generation&&_models[slot].AuthenticationId==b.AuthenticationId.ToString())source.ReceiveBodyReturn(_models[slot].Capture(),m.RoomId.ToString(),b.Generation,_models[slot].Settings.ReturnBlendSeconds);_models[slot].Dispose();_models[slot]=null;}
     _rigs[slot]?.SetVisible(true);continue;
    }
    if(_models[slot]==null||_models[slot].Settings!=appearance||_models[slot].Generation!=b.Generation||_models[slot].AuthenticationId!=b.AuthenticationId.ToString()){
     _models[slot]?.Dispose();_models[slot]=new M3ModelVisual(appearance,b,source);
     // Match the player's presentation layer for local multi-manager preview tools; no physics added.
     if(source)foreach(var t in _models[slot].Root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=source.gameObject.layer;
    }
    float width=m.Arena.Enabled?m.Arena.InitialWidth:m.Ball.Loop.Enabled?m.Ball.Loop.HalfWidth:10;
    float depth=m.Arena.Enabled?m.Arena.InitialDepth:m.Ball.Loop.Enabled?m.Ball.Loop.HalfDepth:6;
    _models[slot].SetGlove(m.Utilities.Enabled&&m.Utilities.Peer(slot).Glove);_models[slot].Present(b,width,depth,source,!ShowPhysicsBlocks);_rigs[slot]?.SetVisible(ShowPhysicsBlocks);
   }
  }
  public bool RestoreBeforeAck(int slot) {
   if(_match?.Ready!=true||!_match.Snapshot.Bodies.Enabled||_match.Snapshot.Phase==M0bPhase.MatchEnd||_match.GetComponent<M0cRecoveryState>()?.Finished==true||LocalStopped)return false;
   var b=_match.Snapshot.Bodies.Body(slot);
   if(!b.Enabled||!b.AuthenticationId.Equals(_match.Snapshot.Slot(slot).AuthenticationId))return false;
   Present(_match.Snapshot,true);
   foreach(var obj in _match.NetworkManager.SpawnManager.SpawnedObjects.Values)
    if(obj.IsPlayerObject&&obj.TryGetComponent<M1Movement>(out var motion)&&obj.TryGetComponent<M0aCapsule>(out var identity))
     motion.SyncM3Body(_match,_match.GetComponent<M0cRecoveryState>(),_match.FindSlot(identity.AuthenticationId));
   return b.Phase==M3Phase.Playing||b.Phase==M3Phase.Stopped||(_rigs[slot]!=null&&_rigs[slot].Generation==b.Generation&&_rigs[slot].PoseMatches(b));
  }
  private bool LocalStopped=>M0aSessionController.Instance?.Netcode==_match?.NetworkManager && M0aSessionController.Instance?.Recovery?.LocalStopped==true;
  private void Update() {
   if(LocalStopped){Clear();return;}
   var marker=M3Prototype.Instance;var r=_match?.GetComponent<M0cRecoveryState>();
   if(marker==null){if(_room!="")Clear();return;}
   if(_match?.Ready!=true||r?.Ready!=true||_match.NetworkManager.ShutdownInProgress||!_match.NetworkManager.IsListening){
    var held=M0aSessionController.Instance?.Recovery;
    if(held?.IsRecovering==true && held.CachedMatch.Bodies.Enabled && held.RoomId==held.CachedMatch.RoomId.ToString()){_room=held.RoomId;Present(held.CachedMatch,true);}
    else if(_room!="")Clear();return;
   }
   var old=_match.Snapshot;if(_room!=old.RoomId.ToString()){Clear();_room=old.RoomId.ToString();_next=0;}
   // RoundEnd has its own presentation age. It must not delay new-round poses/physics
   // when gameplay time resumes below the previous publication cursor.
   if(_round!=old.Round||_generation!=old.Loop.MatchGeneration){_round=old.Round;_generation=old.Loop.MatchGeneration;_next=0;}
   bool authority=_match.CanWrite;bool changedAuthority=_authority!=authority;_authority=authority;if(changedAuthority)_next=0;
   bool paused=r.GameplayPaused||old.GameplayPaused||M0aSessionController.Instance?.Recovery?.IsRecovering==true;
   if((old.Phase!=M0bPhase.Playing && !(old.Loop.Enabled && old.Phase==M0bPhase.RoundEnd))||paused||!authority) {Present(old,paused||changedAuthority);return;}
   double now=old.PresentationElapsed(_match.ClockNow);
   if(now<_next)return;_next=now+(old.Bodies.Enabled?old.Bodies.Parameters.PublishSeconds:marker.Settings.PublishSeconds);
   var next=old;M3Rules.Ensure(ref next,marker.Settings,now);
   for(int slot=0;slot<2;slot++) {
    var b=next.Bodies.Body(slot);var p=next.Bodies.Parameters;
    if(b.Phase==M3Phase.Playing) {
     var live=_match.GetComponent<M0d.M0dBallState>().MotionFor(r.Snapshot.Peer(slot).ClientId);
     if(M3Rules.LiveMotion(b,live,_room,b.AuthenticationId.ToString(),r.Snapshot.Epoch)){b.Motion=live;b.SimulatedSeconds=b.LastGameplayClock=now;}
    }else if(b.Phase!=M3Phase.Stopped) {
     EnsureRig(b,p,authority,changedAuthority);
     float remaining=(float)Math.Min(.25,Math.Max(0,now-b.LastGameplayClock));
     M3Simulation.Advance(ref b,p,M1Prototype.Instance.Settings,ref _rigs[slot],remaining,next.Arena.Enabled?next.Arena.InitialWidth:next.Ball.Loop.Enabled?next.Ball.Loop.HalfWidth:10,next.Arena.Enabled?next.Arena.InitialDepth:next.Ball.Loop.Enabled?next.Ball.Loop.HalfDepth:6,slot==0?marker.LeftMaterial:marker.RightMaterial,false,next.Arena);
    }
    next.Bodies.Set(slot,b);
   }
   if(!next.Bodies.Equals(old.Bodies)&&!_match.TryCommitBall(next,old.Revision)){Present(_match.Snapshot,true);return;}
   Present(_match.Snapshot,false);
  }
  private static bool Finite(M3Body b){for(int i=0;i<M3RigDefinition.Count;i++)if(!M0d.M0dBallRules.Finite(b.Bone(i).Position)||!M0d.M0dBallRules.Finite(b.Bone(i).Velocity))return false;return true;}
  private static bool Outside(M3Body b,int slot,M0bMatchSnapshot m) {
   var feet=b.Torso.Position;float w=m.Ball.Loop.Enabled?m.Ball.Loop.HalfWidth:10,d=m.Ball.Loop.Enabled?m.Ball.Loop.HalfDepth:6;
   return feet.y<-.3f || feet.y>20 || feet.z<-d||feet.z>d||feet.x<(slot==0?-w:0)||feet.x>(slot==0?0:w);
  }
  private static void Trace(M3Body b,string why)=>Debug.Log($"[M3] slot={b.Slot} auth={b.AuthenticationId} gen={b.Generation} shot={b.HitShot} phase={b.Phase} game={b.SimulatedSeconds:F3} {why}");
  private void EnsureRig(M3Body b,M3Parameters p,bool authority,bool forceLoad) {
   int slot=b.Slot;
   if(_rigs[slot]==null||_rigs[slot].Generation!=b.Generation){_rigs[slot]?.Dispose();_rigs[slot]=new M3PhysicsRig(b,p,_match.Snapshot.Arena.Enabled?_match.Snapshot.Arena.InitialWidth:_match.Snapshot.Ball.Loop.Enabled?_match.Snapshot.Ball.Loop.HalfWidth:10,_match.Snapshot.Arena.Enabled?_match.Snapshot.Arena.InitialDepth:_match.Snapshot.Ball.Loop.Enabled?_match.Snapshot.Ball.Loop.HalfDepth:6,slot==0?M3Prototype.Instance.LeftMaterial:M3Prototype.Instance.RightMaterial,authority);}
   else if(forceLoad)_rigs[slot].Load(b);
   if(_match.Snapshot.Arena.Enabled)_rigs[slot].SetFloor(_match.Snapshot.Arena.InitialWidth,_match.Snapshot.Arena.InitialDepth);
   _rigs[slot].SetDynamic(authority&&(b.Phase==M3Phase.Ragdoll||b.Phase==M3Phase.Falling||b.Phase==M3Phase.Eliminated),b);
  }
  private void Present(M0bMatchSnapshot m,bool frozen) {
   if(!m.Bodies.Enabled)return;
   if(m.Phase==M0bPhase.MatchEnd||LocalStopped){Clear();return;}
   bool writer=_match?.IsSpawned==true&&_match.Ready&&_match.CanWrite;
   for(int i=0;i<2;i++){
    var b=m.Bodies.Body(i);
    if(b.Phase==M3Phase.Playing||b.Phase==M3Phase.Stopped){_rigs[i]?.Dispose();_rigs[i]=null;continue;}
    EnsureRig(b,m.Bodies.Parameters,writer&&!frozen,frozen);
    if(!writer||frozen)_rigs[i].Load(b);
   }
  }
 }
}
