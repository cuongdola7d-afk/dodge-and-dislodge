using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;
using UnityEngine;using UnityEditor;using Unity.Netcode;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static class M3NetworkChecks {
  static void Check(bool v,string s){if(!v)throw new Exception("[M3 NGO] "+s);}
  static async Task Wait(Func<bool> f,string s,double seconds=8){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("[M3 NGO] "+s);await Task.Yield();}}
  static async Task Delay(double t){double end=Time.realtimeSinceStartupAsDouble+t;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Seed(M1Movement body,M0bMatchState m,M0cRecoveryState r,int slot,Vector3 feet){
   var s=M1MovementRules.Create(body.Settings,m.Context.RoomId,m.Snapshot.Slot(slot).AuthenticationId.ToString(),slot,r.Snapshot.Epoch);
   s.BodyGeneration=m.Snapshot.Bodies.Body(slot).Generation;s.Feet=feet;s.Aim=slot==0?Vector3.right:Vector3.left;s.Stamina=.8f;s.StaminaWait=.7f;s.DashCooldown=1.3f;
   ((NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(body)).Value=s;
  }
  static async Task Handoff(NetworkManager host,M0bMatchState a,M0bMatchState b,M0cRecoveryState ar,M0cRecoveryState br,int slot,M3Phase phase){
   var writer=a.CanWrite?a:b;var reader=writer==a?b:a;var wr=writer==a?ar:br;var rr=writer==a?br:ar;
   Check(writer.Snapshot.Bodies.Body(slot).Phase==phase,"phase before pause");
   wr.TestMuteHeartbeat=true;
   typeof(M0cRecoveryState).GetMethod("OnPeerDisconnected",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(wr,new object[]{writer.NetworkManager.LocalClientId});
   await Wait(()=>wr.Snapshot.Stage==M0cRecoveryStage.Reconnecting&&reader.Snapshot.Bodies.Equals(writer.Snapshot.Bodies),"frozen "+phase);
   var privateRig=writer.GetComponent<M3State>().Rig(slot);
   Check(privateRig.Scene.path==""&&privateRig.Scene.buildIndex<0&&privateRig.Parts.All(x=>x.GetComponent<NetworkObject>()==null),"runtime PhysX scene has no network identity/asset path");
   Check(!writer.NetworkManager.SceneManager.VerifySceneBeforeLoading(privateRig.Scene.buildIndex,privateRig.Scene.name,UnityEngine.SceneManagement.LoadSceneMode.Additive),"exclude actual private scene before NGO scene hash");
   var frozen=writer.Snapshot.Bodies;var lease=wr.Snapshot;double remaining=frozen.Body(slot).Deadline-frozen.Body(slot).SimulatedSeconds;
   await Delay(.15);Check(writer.Snapshot.Bodies.Equals(frozen),"body physics/resources/timer paused");
   typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(host,new object[]{reader.NetworkManager.LocalClientId});
   wr.TestMuteHeartbeat=false;
   await Wait(()=>reader.CanWrite&&rr.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown,"body restored before ACK "+phase);
   Check(reader.Snapshot.Bodies.Equals(frozen)&&rr.Snapshot.Deadline==lease.Deadline&&reader.Snapshot.Bodies.Body(slot).Deadline-reader.Snapshot.Bodies.Body(slot).SimulatedSeconds==remaining,"handoff preserves body generation, all velocities/deadline");
   foreach(var m in new[]{a,b}){
    var rig=m.GetComponent<M3State>().Rig(slot);
    Check(rig!=null&&rig.Generation==frozen.Body(slot).Generation,"snapshot rig generation before ACK");
    var native=m.NetworkManager.SpawnManager.SpawnedObjects.Values.First(x=>x.IsPlayerObject&&x.GetComponent<M1Movement>()?.Snapshot.AuthenticationId.Equals(m.Snapshot.Slot(slot).AuthenticationId)==true);
    Check(!native.GetComponent<CapsuleCollider>().enabled&&!native.GetComponent<M1Movement>().BodyVisual.gameObject.activeSelf,"no ghost M1 collider or mesh in protected phase");
   }
   await Delay(.15);Check(reader.Snapshot.Bodies.Equals(frozen),"countdown freezes joints/root/resources");
   await Wait(()=>ar.Snapshot.Stage==M0cRecoveryStage.Running&&br.Snapshot.Stage==M0cRecoveryStage.Running&&!ar.GameplayPaused&&!br.GameplayPaused,"resume "+phase,6);
   Debug.Log("[M3 NGO] PASS injected authority/ACK/countdown during "+phase+"; all body bones/generation/deadline held. NOT Cloud reconnect.");
  }
  public static async Task RunAsync(M0bMatchState a,M0bMatchState b,M1Movement left,M1Movement right,M0cRecoveryState ar,M0cRecoveryState br) {
   GameObject marker=null;M3State ast=null,bst=null;
   try{
    marker=new GameObject("M3 offline fixture");var p=marker.AddComponent<M3Prototype>();p.Settings=AssetDatabase.LoadAssetAtPath<M3Settings>(M3ProjectTools.SettingsPath);
    p.LeftMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/LeftBlue.mat");p.RightMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/RightOrange.mat");
    marker.AddComponent<M2Prototype>().Settings=AssetDatabase.LoadAssetAtPath<M2BallSettings>(M2ProjectTools.SettingsPath);marker.AddComponent<M0dArena>().Settings=AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M1/BallSettings.asset");
    if(a.NetworkManager.GetComponent<M3NetworkScenes>()==null)a.NetworkManager.gameObject.AddComponent<M3NetworkScenes>();if(b.NetworkManager.GetComponent<M3NetworkScenes>()==null)b.NetworkManager.gameObject.AddComponent<M3NetworkScenes>();
    ast=a.gameObject.AddComponent<M3State>();bst=b.gameObject.AddComponent<M3State>();
    var writer=a.CanWrite?a:b;var next=writer.Snapshot;M3Rules.Ensure(ref next,p.Settings,next.MatchElapsed(writer.ClockNow));Check(writer.TryCommitBall(next,next.Revision),"seed body snapshot");
    await Wait(()=>a.Snapshot.Bodies.Enabled&&b.Snapshot.Bodies.Enabled&&left.Snapshot.BodyGeneration==a.Snapshot.Bodies.Left.Generation&&right.Snapshot.BodyGeneration==b.Snapshot.Bodies.Right.Generation,"initial body generation");
    writer.TryDebug(M0bDebugOperation.Hp,0,3);writer.TryDebug(M0bDebugOperation.Hp,1,3);writer.GetComponent<M0dBallState>().TestRecall();
    await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Free&&b.Snapshot.Ball.Mode==M0dBallMode.Free,"fresh Free before pickup");
    int thrower=writer.Snapshot.Ball.Loop.ReceiverSlot,victim=1-thrower;
    Seed(left,a,ar,0,new Vector3(-5,0,0));Seed(right,b,br,1,new Vector3(5,0,0));await Delay(.2);
    var throwEngine=(thrower==0?a:b).GetComponent<M0dBallState>();throwEngine.RequestPickup();
    await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Held&&b.Snapshot.Ball.Mode==M0dBallMode.Held,"M3 real pickup RPC");
    var untouched=writer.Snapshot.Bodies.Body(victim).Motion;
    throwEngine.RequestThrow(thrower==0?Vector3.right:Vector3.left,M0dShotKind.Low,1);
    await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Ragdoll&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Ragdoll,"swept real throw hit");
    Check(a.Snapshot.Slot(victim).Hp==2&&b.Snapshot.Slot(victim).Hp==2&&a.Snapshot.Ball.HitCount==b.Snapshot.Ball.HitCount&&a.Snapshot.Bodies.Body(victim).HitEvent==1,"same one hit HP/phase");
    var locked=(victim==0?a:b).GetComponent<M0dBallState>();locked.RequestPickup();await Delay(.03);
    Check(a.Snapshot.Ball.Mode!=M0dBallMode.Held&&b.Snapshot.Ball.Mode!=M0dBallMode.Held,"protected receiver cannot pick up");
    double gameBefore=a.Snapshot.MatchElapsed(a.ClockNow);await Delay(.1);Check(a.Snapshot.MatchElapsed(a.ClockNow)>gameBefore&&!ar.GameplayPaused,"ragdoll does not pause opponent or gameplay clocks");
    await Handoff(a.NetworkManager,a,b,ar,br,victim,M3Phase.Ragdoll);
    await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Falling&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Falling,"new body physical fall",5);
    var generation=a.Snapshot.Bodies.Body(victim).Generation;
    await Handoff(a.NetworkManager,a,b,ar,br,victim,M3Phase.Falling);
    await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.GettingUp&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.GettingUp,"land/get up",4);
    await Handoff(a.NetworkManager,a,b,ar,br,victim,M3Phase.GettingUp);
    await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Playing&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Playing,"return control",4);
    var body=victim==0?left:right;
    await Wait(()=>body.Snapshot.BodyGeneration==generation&&body.GetComponent<CapsuleCollider>().enabled&&body.BodyVisual.gameObject.activeSelf,"owner native collider restored");
    Check(body.Snapshot.Feet==M3Rules.CourtCenter(victim,10,6)&&body.Snapshot.Stamina>untouched.Stamina&&body.Snapshot.DashCooldown==0&&a.Snapshot.Slot(victim).Hp==2,"resources preserved/progressed at safe root, no HP reset");
    foreach(var m in new[]{a,b})Check(m.NetworkManager.SpawnManager.SpawnedObjects.Values.Count(x=>x.IsPlayerObject&&x.GetComponent<M1Movement>()!=null)==2,"only two persistent player identities");
    writer=a.CanWrite?a:b;
    writer.GetComponent<M0dBallState>().TestRecall();await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Free&&b.Snapshot.Ball.Mode==M0dBallMode.Free,"Free for stale input generation");
    var restored=writer.Snapshot;var lease=(victim==0?ar:br).Snapshot;ulong possession=restored.Ball.Loop.Possession;
    locked.PickupRpc(restored.RoomId,restored.Slot(victim).AuthenticationId,victim,lease.Epoch,restored.Ball.ShotId,restored.Ball.ResetGeneration,locked.NextSequence(),generation,restored.Bodies.Body(victim).InputGeneration-1);
    await Delay(.15);Check(writer.Snapshot.Ball.Loop.Possession==possession&&writer.Snapshot.Ball.Mode==M0dBallMode.Free,"late protected F cannot revive after control return despite current ball/room/epoch/body");
    locked.RequestPickup();await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Held&&b.Snapshot.Ball.Mode==M0dBallMode.Held,"fresh F after return allowed");
    var terminal=writer.Snapshot;terminal.Ball.Mode=M0dBallMode.Attack;terminal.Ball.CanDamage=true;terminal.Ball.ShotId++;terminal.Ball.ThrowerSlot=thrower;terminal.Ball.Velocity=(thrower==0?Vector3.right:Vector3.left)*12;terminal.Ball.SimulatedSeconds=terminal.MatchElapsed(writer.ClockNow);
    if(victim==0)terminal.Left.Hp=1;else terminal.Right.Hp=1;
    Check(M0dBallRules.Hit(ref terminal,victim)&&writer.TryCommitBall(terminal,writer.Snapshot.Revision),"final HP hit fixture");
    await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Eliminated&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Eliminated,"zero HP eliminated replicated");
    ulong elimgen=writer.Snapshot.Bodies.Body(victim).Generation;await Delay(5);
    Check(writer.Snapshot.Bodies.Body(victim).Phase==M3Phase.Eliminated&&writer.Snapshot.Bodies.Body(victim).Generation==elimgen&&writer.Snapshot.Slot(victim).Hp==0,"no same-round replacement");
    writer.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.RoundEnd);await Delay(.15);
    Check(a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Stopped&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Stopped&&ast.Rig(victim)==null&&bst.Rig(victim)==null,"round end clears rigs/pending generation");
    // Model the genuine RoundEnd presentation cursor three seconds ahead of gameplay.
    foreach(var physical in new[]{ast,bst})typeof(M3State).GetField("_next",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(physical,writer.Snapshot.MatchElapsed(writer.ClockNow)+3);
    writer.TryDebug(M0bDebugOperation.NextRound,0,0);await Wait(()=>a.Snapshot.Bodies.Body(victim).Phase==M3Phase.Playing&&b.Snapshot.Bodies.Body(victim).Phase==M3Phase.Playing,"explicit new round only");
    Check(writer.Snapshot.Slot(victim).Hp==3&&writer.Snapshot.Bodies.Body(victim).Generation>elimgen,"round boundary explicit reset");
    writer.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing);
    await Wait(()=>left.Snapshot.BodyGeneration==a.Snapshot.Bodies.Left.Generation&&right.Snapshot.BodyGeneration==b.Snapshot.Bodies.Right.Generation,"new body owner publication");
    Seed(left,a,ar,0,new Vector3(-7,0,3));Seed(right,b,br,1,new Vector3(7,0,3));
    await Wait(()=>writer.Snapshot.Bodies.Left.Motion.Feet==new Vector3(-7,0,3)&&writer.Snapshot.Bodies.Right.Motion.Feet==new Vector3(7,0,3),"early new-round authoritative body pose",.8);
    Debug.Log("[M3] NATIVE NGO PASS early new-round live body pose despite previous RoundEnd publication cursor +3s; injected cursor, NOT Cloud/GUI.");
    Debug.Log("[M3] NGO/UTP two-peer PASS: real pickup/throw/swept hit RPC, one HP/event, replicated protected phases, native collider disabled/restored, single player identities, resource/ball timers continue, three injected handoffs with body-aware ACK/root/joint velocity freeze, HP0 elimination and explicit next-round only. Auth/Lobby and final-HP fixture; NOT Cloud or GUI.");
   }finally{
    if(ast!=null)UnityEngine.Object.Destroy(ast);if(bst!=null)UnityEngine.Object.Destroy(bst);if(marker!=null)UnityEngine.Object.Destroy(marker);await Delay(.1);
   }
  }
 }
}
