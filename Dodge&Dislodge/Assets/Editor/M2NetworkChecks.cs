using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Netcode;using UnityEditor;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2NetworkChecks {
  static void Check(bool b,string s){if(!b)throw new Exception("[M2 NGO] "+s);}
  static async Task Wait(Func<bool> f,string why,double seconds=8){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("[M2 NGO] "+why);await Task.Yield();}}
  static async Task Delay(double t){double end=Time.realtimeSinceStartupAsDouble+t;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Seed(M1Movement body,M0bMatchState match,M0cRecoveryState r,int slot,Vector3 feet) {
   var s=M1MovementRules.Create(body.Settings,match.Context.RoomId,match.Snapshot.Slot(slot).AuthenticationId.ToString(),slot,r.Snapshot.Epoch);
   s.Feet=feet;s.Aim=slot==0?Vector3.right:Vector3.left;
   ((NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(body)).Value=s;
  }
  static async Task Handoff(NetworkManager host,M0bMatchState a,M0bMatchState b,M0cRecoveryState ar,M0cRecoveryState br,string label) {
   var writer=a.CanWrite?a:b;var reader=writer==a?b:a;
   var wr=writer==a?ar:br;var rr=writer==a?br:ar;
   wr.TestMuteHeartbeat=true;
   // Inject the existing disconnect callback; transport/Auth/Lobby remain fixtures.
   typeof(M0cRecoveryState).GetMethod("OnPeerDisconnected",BindingFlags.Instance|BindingFlags.NonPublic)
     .Invoke(wr,new object[]{writer.NetworkManager.LocalClientId});
   await Wait(()=>wr.Snapshot.Stage==M0cRecoveryStage.Reconnecting&&rr.GameplayPaused
     &&reader.Snapshot.Ball.Equals(writer.Snapshot.Ball),"frozen "+label);
   var frozen=writer.Snapshot.Ball;var lease=wr.Snapshot;
   double remaining=frozen.Loop.PreparationRemaining(writer.Snapshot.MatchElapsed(writer.ClockNow));
   double restRemaining=frozen.Loop.RetrievalRemaining(frozen.SimulatedSeconds);
   double pickupRemaining=frozen.Loop.PickupRemaining(writer.Snapshot.MatchElapsed(writer.ClockNow));
   await Delay(.15);Check(writer.Snapshot.Ball.Equals(frozen),"physics/timer progressed while paused "+label);
   typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
     .Invoke(host,new object[]{reader.NetworkManager.LocalClientId});
   wr.TestMuteHeartbeat=false;
   await Wait(()=>reader.CanWrite&&rr.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown,"restore ACK/countdown "+label);
   Check(reader.Snapshot.Ball.Equals(frozen)&&rr.Snapshot.Deadline==lease.Deadline
     &&Math.Abs(reader.Snapshot.Ball.Loop.PreparationRemaining(reader.Snapshot.MatchElapsed(reader.ClockNow))-remaining)<.002
     &&reader.Snapshot.Ball.Loop.RetrievalRemaining(reader.Snapshot.Ball.SimulatedSeconds)==restRemaining
     &&Math.Abs(reader.Snapshot.Ball.Loop.PickupRemaining(reader.Snapshot.MatchElapsed(reader.ClockNow))-pickupRemaining)<.002,
     "takeover altered receiver/deadline/shot "+label);
   reader.GetComponent<M0dBallState>().RequestThrow(Vector3.right,M0dShotKind.Low,1);
   await Delay(.1);Check(reader.Snapshot.Ball.Equals(frozen),"countdown request changed ball "+label);
   await Wait(()=>ar.Snapshot.Stage==M0cRecoveryStage.Running&&br.Snapshot.Stage==M0cRecoveryStage.Running
     &&!ar.GameplayPaused&&!br.GameplayPaused,"resume "+label,6);
   Check(reader.Snapshot.Ball.Loop.ReceiverSlot==frozen.Loop.ReceiverSlot
     &&reader.Snapshot.Ball.Loop.Turn==frozen.Loop.Turn&&reader.Snapshot.Ball.Loop.Transfers==frozen.Loop.Transfers
     &&reader.Snapshot.Ball.ShotId==frozen.ShotId&&reader.Snapshot.Ball.Loop.ControlDeadline==frozen.Loop.ControlDeadline
     &&reader.Snapshot.Ball.Loop.RetrievalDeadline==frozen.Loop.RetrievalDeadline
     &&reader.Snapshot.Ball.Loop.PickupDeadline==frozen.Loop.PickupDeadline,
     "resume granted old thrower another turn "+label);
   Debug.Log("[M2 turn] NGO pause/takeover/restore ACK/resume PASS "+label+"; injected disconnect/election, NOT Cloud reconnect.");
  }
  static async Task NativeFreePassThrough(M0bMatchState a,M0bMatchState b,M1Movement left,M1Movement right,M0cRecoveryState ar,M0cRecoveryState br) {
   var writer=a.CanWrite?a:b;var m=writer.Snapshot;int receiver=m.Ball.Loop.ReceiverSlot;
   var body=receiver==0?left:right;var peer=receiver==0?a:b;var recovery=receiver==0?ar:br;
   m.Ball.Velocity=Vector3.forward*2;m.Ball.HasTouchedFloor=m.Ball.Grounded=true;
   m.Ball.SimulatedSeconds=m.MatchElapsed(writer.ClockNow);
   Check(writer.TryCommitBall(m,writer.Snapshot.Revision),"seed moving Free");
   var start=writer.Snapshot.Ball;
   Seed(body,peer,recovery,receiver,new Vector3(start.Position.x,0,start.Position.z));await Delay(.03);
   Physics.SyncTransforms();
   var collider=body.GetComponent<CapsuleCollider>();
   Check(Vector3.Distance(body.transform.position,body.Snapshot.Feet)<.001f
     &&Physics.OverlapSphere(writer.Snapshot.Ball.Position,M0dArena.Instance.Settings.Radius+.01f).Contains(collider),
     "real M1 transform/collider overlaps Free model");
   for(int i=0;i<4;i++){Seed(body,peer,recovery,receiver,new Vector3(start.Position.x,0,start.Position.z+(i-1)*.3f));await Delay(.06);}
   var current=(a.CanWrite?a:b).Snapshot.Ball;double t=current.SimulatedSeconds-start.SimulatedSeconds;
   Vector3 expected=start.Position+start.Velocity*(float)((1-Math.Exp(-start.PostFloorDrag*t))/start.PostFloorDrag);
   Check(Vector3.Distance(current.Position,expected)<.003f
     &&Vector3.Distance(current.Velocity,start.Velocity*(float)Math.Exp(-start.PostFloorDrag*t))<.003f
     &&current.HitCount==start.HitCount&&current.ResetGeneration==start.ResetGeneration,"native collider movement did not push/deflect Free rolling");
   Debug.Log("[M2 Free] NGO/native collider PASS: real M1 owner transform/Collider overlaps and moves through Free; position/velocity follow floor drag without force/deflection. Scripted local fixture, NOT GUI/Cloud.");
  }
  public static async Task RunAsync(M0bMatchState a,M0bMatchState b,M1Movement left,M1Movement right,M0cRecoveryState ar,M0cRecoveryState br) {
   var marker=new GameObject("M2 NGO fixture");var arenaObject=new GameObject("M2 fixture presentation");
   try {
    marker.AddComponent<M2Prototype>().Settings=AssetDatabase.LoadAssetAtPath<M2BallSettings>(M2ProjectTools.SettingsPath);
    arenaObject.AddComponent<M0dArena>().Settings=AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M1/BallSettings.asset");
    // Rendering sphere/shadow never briefly contribute native physics colliders.
    typeof(M0dArena).GetMethod("EnsureVisual",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(M0dArena.Instance,null);
    var visual=(GameObject)typeof(M0dArena).GetField("_ball",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(M0dArena.Instance);
    Check(visual.GetComponent<Rigidbody>()==null&&visual.GetComponents<Collider>().All(x=>!x.enabled),"visual cannot collide even in spawn frame");
    var panel=marker.GetComponent<M2Prototype>();
    var expanded=typeof(M2Prototype).GetField("_expanded",BindingFlags.Instance|BindingFlags.NonPublic);
    var courtGui=new Vector2(panel.Panel.center.x,panel.Panel.y+panel.CompactHeight+25);
    expanded.SetValue(panel,true);Check(panel.Panel.Contains(courtGui),"expanded panel covers its visible body");
    expanded.SetValue(panel,false);
    Check(!panel.Panel.Contains(courtGui)&&!M0dArena.Instance.MouseOverUi(new Vector2(courtGui.x,Screen.height-courtGui.y)),
      "collapsed panel releases court region immediately; no expanded invisible mouse blocker");
    Debug.Log("[M2 input] UI rect regression PASS: collapse releases former panel body. Offline fixture; NOT GUI mouse evidence.");
    var authority=b.CanWrite?b:a;var reader=b.CanWrite?a:b;var recovery=authority.GetComponent<M0cRecoveryState>();
    Seed(left,a,ar,0,new Vector3(-.35f,0,.8f));Seed(right,b,br,1,new Vector3(.35f,0,.8f));
    authority.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Preparing);
    await Wait(()=>a.Snapshot.Phase==M0bPhase.Playing&&b.Snapshot.Phase==M0bPhase.Playing,"prepare playing",6);
    var ab=a.GetComponent<M0dBallState>();var bb=b.GetComponent<M0dBallState>();var writer=authority.GetComponent<M0dBallState>();
    writer.TestRecall(center:true);await Wait(()=>a.Snapshot.Ball.Position.x==0&&b.Snapshot.Ball.Position.x==0,"center reset");
    int expectedReceiver=authority.Snapshot.Ball.Loop.ReceiverSlot;
    ab.RequestPickup();bb.RequestPickup();await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Held&&b.Snapshot.Ball.Mode==M0dBallMode.Held,"race held");
    Check(a.Snapshot.Ball.Loop.HolderSlot==b.Snapshot.Ball.Loop.HolderSlot&&a.Snapshot.Ball.Loop.Possession==1&&a.Snapshot.Ball.Loop.HolderSlot==expectedReceiver,"center only assigned receiver, sole holder");
    int slot=authority.Snapshot.Ball.Loop.HolderSlot;var holder=slot==0?ab:bb;var victim=slot==0?right:left;
    Seed(victim,slot==0?b:a,slot==0?br:ar,1-slot,new Vector3(slot==0?7:-7,0,.8f));
    await Delay(.2);
    var old=authority.Snapshot;var attacker=slot==0?a:b;
    holder.ThrowRpc(old.RoomId,old.Slot(1-slot).AuthenticationId,1-slot,recovery.Snapshot.Epoch,old.Ball.ShotId,old.Ball.ResetGeneration,
      holder.NextSequence(),slot==0?Vector3.right:Vector3.left,M0dShotKind.Low,0,slot==0?left.Snapshot:right.Snapshot);
    await Delay(.15);Check(authority.Snapshot.Ball.Mode==M0dBallMode.Held,"spoof throw");
    await Handoff(a.NetworkManager,a,b,ar,br,"preparation");
    holder.RequestThrow(slot==0?Vector3.right:Vector3.left,M0dShotKind.Low,0);
    await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Attack&&b.Snapshot.Ball.Mode==M0dBallMode.Attack,"attack replicated");
    Check(a.Snapshot.Ball.Loop.ReceiverSlot==1-slot&&b.Snapshot.Ball.Loop.ReceiverSlot==1-slot
      &&a.Snapshot.Ball.Loop.Transfers==1&&!a.Snapshot.Ball.Loop.ControlActive,"throw transfers immediately on both peers");
    await Handoff(a.NetworkManager,a,b,ar,br,"flying after transfer");
    await Wait(()=>authority.Snapshot.Ball.HitCount==old.Ball.HitCount+1,"one real RPC hit");
    await Wait(()=>reader.Snapshot.Ball.HitCount==authority.Snapshot.Ball.HitCount,"HP snapshot replication");
    Check(reader.Snapshot.Slot(1-slot).Hp==2&&!reader.Snapshot.Ball.CanDamage,"same HP and spent state");
    await Handoff(a.NetworkManager,a,b,ar,br,"spent Free after transfer");
    writer=(a.CanWrite?a:b).GetComponent<M0dBallState>();
    writer.TestRecall();await Wait(()=>reader.Snapshot.Ball.Mode==M0dBallMode.Free&&reader.Snapshot.Ball.ResetGeneration==authority.Snapshot.Ball.ResetGeneration,"recall snapshot");
    ulong generation=authority.Snapshot.Ball.ResetGeneration;
    holder.ThrowRpc(old.RoomId,old.Slot(slot).AuthenticationId,slot,recovery.Snapshot.Epoch,old.Ball.ShotId,old.Ball.ResetGeneration,
      holder.NextSequence(),slot==0?Vector3.right:Vector3.left,M0dShotKind.Low,1,slot==0?left.Snapshot:right.Snapshot);
    await Delay(.15);Check(authority.Snapshot.Ball.ResetGeneration==generation&&authority.Snapshot.Ball.Mode==M0dBallMode.Free,"stale throw after recall");
    var free=authority.Snapshot.Ball;await Delay(8.15);
    Check(a.Snapshot.Ball.Loop.ReceiverSlot==1-slot&&b.Snapshot.Ball.Loop.ReceiverSlot==1-slot
      &&a.Snapshot.Ball.ResetGeneration==free.ResetGeneration&&a.Snapshot.Ball.Loop.Transfers==1
      &&Vector3.Distance(a.Snapshot.Ball.Position,free.Position)<.001f,"valid Free past eight seconds keeps position/right");
    await NativeFreePassThrough(a,b,left,right,ar,br);
    Seed(slot==0?left:right,slot==0?a:b,slot==0?ar:br,slot,new Vector3(slot==0?-4:4,0,0));
    holder.RequestPickup();await Delay(.15);Check(authority.Snapshot.Ball.Mode==M0dBallMode.Free,"old thrower pickup rejected even in range on own court");
    // Authoritative fixture seed: wrong-side spent ball reaches floor sleep, then real NGO replicates the wait.
    Seed(left,a,ar,0,new Vector3(-7,0,-3));Seed(right,b,br,1,new Vector3(7,0,-3));await Delay(.2);
    var active=a.CanWrite?a:b;var pending=active.Snapshot;
    pending.Ball.Position=new Vector3(slot==0?-3:3,M0dArena.Instance.Settings.Radius,2);
    pending.Ball.Mode=M0dBallMode.Free;pending.Ball.CanDamage=false;
    pending.Ball.Grounded=pending.Ball.HasTouchedFloor=true;pending.Ball.Velocity=Vector3.forward*.05f;
    pending.Ball.SimulatedSeconds=pending.MatchElapsed(active.ClockNow);
    M2BallRules.DisturbRetrieval(ref pending.Ball);
    M2BallRules.Tick(ref pending,M0dArena.Instance.Settings,pending.Ball.SimulatedSeconds);
    Check(active.TryCommitBall(pending,active.Snapshot.Revision),"commit pending rest fixture");
    await Wait(()=>a.Snapshot.Ball.Loop.RetrievalWaiting&&b.Snapshot.Ball.Loop.RetrievalWaiting,"wait replicated");
    await Delay(.55);var waiting=(a.CanWrite?a:b).Snapshot.Ball;
    Check(waiting.Loop.RetrievalRemaining(waiting.SimulatedSeconds)<1.5&&waiting.Loop.RetrievalRemaining(waiting.SimulatedSeconds)>1,"partial wait progress");
    await Handoff(a.NetworkManager,a,b,ar,br,"stopped Free partway through 2s retrieval wait");
    Check((a.CanWrite?a:b).Snapshot.Ball.Loop.Recalls==waiting.Loop.Recalls,"no transfer early at countdown end");
    await Wait(()=>a.Snapshot.Ball.Loop.Recalls==waiting.Loop.Recalls+1&&b.Snapshot.Ball.Loop.Recalls==waiting.Loop.Recalls+1,"one retrieval after remaining wait");
    Check(a.Snapshot.Ball.Position.x==(slot==0?4:-4)&&b.Snapshot.Ball.Position.x==a.Snapshot.Ball.Position.x
      &&a.Snapshot.Ball.ResetGeneration==waiting.ResetGeneration+1&&!a.Snapshot.Ball.Loop.RetrievalWaiting
      &&a.Snapshot.Ball.Loop.Transfers==1&&a.Snapshot.Ball.Loop.ReceiverSlot==1-slot,"one rest retrieval keeps receiver/turn/generation");
    await Delay(.2);Check(a.Snapshot.Ball.Loop.Recalls==waiting.Loop.Recalls+1,"no duplicate retrieval after handoff");
    Debug.Log("[M2 rest] NGO PASS: partial 2s rest wait replicated, pause/countdown exact, elected writer keeps deadline/remaining, one placement with same receiver/turn/HP. Injected callback/election, NOT Cloud reconnect.");
    var recipient=slot==0?bb:ab;var recipientBody=slot==0?right:left;
    Seed(recipientBody,slot==0?b:a,slot==0?br:ar,1-slot,new Vector3(slot==0?4:-4,0,0));
    await Delay(.3);recipient.RequestPickup();await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Held&&b.Snapshot.Ball.Mode==M0dBallMode.Held,"recipient fresh pickup");
    Check(authority.Snapshot.Ball.Loop.HolderSlot==1-slot&&authority.Snapshot.Ball.Loop.Turn==2
      &&authority.Snapshot.Ball.Loop.PreparationRemaining(authority.Snapshot.MatchElapsed(authority.ClockNow))>29,"recipient pickup starts fresh 30, same receiving turn");
    // Short remaining-time seed exercises the real authority timer near expiry, without changing Inspector15.
    writer=(a.CanWrite?a:b).GetComponent<M0dBallState>();writer.TestRecall();
    await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Free&&b.Snapshot.Ball.Mode==M0dBallMode.Free,"ready pickup expiry fixture");
    active=a.CanWrite?a:b;var near=active.Snapshot;double game=near.MatchElapsed(active.ClockNow);
    near.Ball.Loop.PickupWindowStarted=near.Ball.Loop.PickupTimerRunning=true;
    near.Ball.Loop.PickupRemainingSeconds=.7;near.Ball.Loop.PickupDeadline=game+.7;
    Check(active.TryCommitBall(near,active.Snapshot.Revision),"commit remaining .7s pickup fixture");
    await Delay(.15);
    var nearFrozen=(a.CanWrite?a:b).Snapshot.Ball;int expiredReceiver=nearFrozen.Loop.ReceiverSlot;
    Check(nearFrozen.Loop.PickupRemaining((a.CanWrite?a:b).Snapshot.MatchElapsed((a.CanWrite?a:b).ClockNow))<.65,"near pickup expiry");
    await Handoff(a.NetworkManager,a,b,ar,br,"pickup window near expiry");
    await Wait(()=>a.Snapshot.Ball.Loop.Transfers==nearFrozen.Loop.Transfers+1
      &&b.Snapshot.Ball.Loop.Transfers==nearFrozen.Loop.Transfers+1,"pickup timeout replicated after remaining");
    var expired=(a.CanWrite?a:b).Snapshot.Ball;
    Check(expired.Loop.RecallReason==M2RecallReason.PickupExpired&&expired.Loop.ReceiverSlot==1-expiredReceiver
      &&expired.Loop.PickupRemaining(expired.SimulatedSeconds)>14.7&&expired.ResetGeneration==nearFrozen.ResetGeneration+1,
      "pickup timeout once, fresh15 in opponent safe point");
    ulong staleSequence=recipient.NextSequence();ulong currentEpoch=(a.CanWrite?ar:br).Snapshot.Epoch;
    recipient.PickupRpc(a.Snapshot.RoomId,a.Snapshot.Slot(expiredReceiver).AuthenticationId,expiredReceiver,currentEpoch,
      nearFrozen.ShotId,nearFrozen.ResetGeneration,staleSequence);
    recipient.PickupRpc(a.Snapshot.RoomId,a.Snapshot.Slot(expiredReceiver).AuthenticationId,expiredReceiver,currentEpoch,
      nearFrozen.ShotId,nearFrozen.ResetGeneration,staleSequence);
    await Delay(.15);
    Check(a.Snapshot.Ball.ResetGeneration==expired.ResetGeneration&&a.Snapshot.Ball.Loop.Transfers==expired.Loop.Transfers
      &&b.Snapshot.Ball.Loop.ReceiverSlot==expired.Loop.ReceiverSlot,"late/duplicate pickup cannot recover lost right or repeat timeout");
    var newReceiver=expired.Loop.ReceiverSlot;var newBody=newReceiver==0?left:right;
    Seed(newBody,newReceiver==0?a:b,newReceiver==0?ar:br,newReceiver,new Vector3(newReceiver==0?-4:4,0,0));
    await Delay(.2);(newReceiver==0?ab:bb).RequestPickup();
    await Wait(()=>a.Snapshot.Ball.Mode==M0dBallMode.Held&&b.Snapshot.Ball.Mode==M0dBallMode.Held,"fresh receiver pickup");
    Check(!a.Snapshot.Ball.Loop.PickupWindowStarted&&a.Snapshot.Ball.Loop.PreparationRemaining(a.Snapshot.MatchElapsed(a.ClockNow))>29,
      "pickup deadline ended, preparation30 began");
    Debug.Log("[M2 pickup] NGO PASS pickup deadline/remaining preserved through pause/election/countdown near expiry, timeout replicated once, fresh15, late duplicate F rejected, valid new F starts30. .7s remaining fixture seed; NOT15s Cloud/GUI evidence.");
    Debug.Log("[M2] Real UTP/NGO two-peer PASS: receiver-only center pickup, authenticated RPC spoof reject, accepted throw one transfer, one HP/spent same revision, no Free8 recall, stale throw/old thrower pickup, new recipient preparation and five pause/takeover/restore ACK/countdown cases, including partial retrieval wait and pickup near expiry; native collider Free pass-through. Auth/Lobby fixtures; NOT Cloud or GUI.");
   }finally{UnityEngine.Object.Destroy(marker);UnityEngine.Object.Destroy(arenaObject);await Task.Yield();}
  }
 }
}