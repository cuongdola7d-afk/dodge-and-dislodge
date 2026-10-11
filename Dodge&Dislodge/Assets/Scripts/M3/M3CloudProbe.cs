#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;using System.IO;using System.Reflection;using System.Threading.Tasks;
using UnityEngine;using Unity.Netcode;using Unity.Collections;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;
namespace DodgeDislodge.M3 {
 // Opt-in development evidence; normal GUI never creates a room or scripts gameplay.
 public sealed class M3CloudProbe:MonoBehaviour {
  bool host;string evidence,disconnectRole,scenario;M3Phase requested;double end;float minimumPhaseAge;M0aSessionController c;M0bMatchState m;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void StartProbe(){
   var args=Environment.GetCommandLineArgs();string role=M0aLocalSettings.Argument(args,"-dd-m3-probe","");
   if(role!="host"&&role!="guest")return;
   var p=new GameObject("Opt-in M3 scripted Cloud check").AddComponent<M3CloudProbe>();
   p.host=role=="host";p.evidence=M0aLocalSettings.Argument(args,"-dd-m3-evidence",Path.Combine(Application.temporaryCachePath,"m3-cloud"));
   p.disconnectRole=M0aLocalSettings.Argument(args,"-dd-m3-disconnect-role","host");
   p.scenario=M0aLocalSettings.Argument(args,"-dd-m3-scenario","basic");
   Enum.TryParse(M0aLocalSettings.Argument(args,"-dd-m3-phase","Ragdoll"),out p.requested);float.TryParse(M0aLocalSettings.Argument(args,"-dd-m3-phase-age","0"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out p.minimumPhaseAge);p.Run();
  }
  bool AtRequestedPhase(M3Body b)=>b.Phase==requested && b.SimulatedSeconds-b.PhaseAt>=minimumPhaseAge;
  string FileFor(string name)=>Path.Combine(evidence,name);
  string Role=>host?"host":"guest";bool Disconnecting=>disconnectRole==Role;
  void Record(string line){Directory.CreateDirectory(evidence);File.AppendAllText(FileFor(Role+".txt"),$"{Time.realtimeSinceStartupAsDouble:F3} utc={DateTime.UtcNow:O} {line}\n");Debug.Log("[M3 Cloud scripted] "+line);}
  void Publish(string name,string data){string temp=FileFor(Role+"-"+name+".writing");File.WriteAllText(temp,data);if(File.Exists(FileFor(name)))File.Replace(temp,FileFor(name),null);else File.Move(temp,FileFor(name));}
  void Check(bool yes,string message){if(!yes)throw new Exception(message);}
  async Task Wait(Func<bool> predicate,string step){
   while(!predicate()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(step);await Task.Yield();}
  }
  static Task Invoke(M0aSessionController controller,string method,params object[] args)=>(Task)typeof(M0aSessionController).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(controller,args);
  bool Ready(){m=M0bMatchState.FindFor(c.Netcode);return m?.Ready==true&&m.GetComponent<M0cRecoveryState>()?.Ready==true;}
  void StartRound(int receiver){
   if(!m.CanWrite)return;
   // Choose the initial allocation's random seed only. All actual pickups/throws/hits use production RPC.
   var previous=UnityEngine.Random.state;int seed=0;
   for(;seed<100;seed++){UnityEngine.Random.InitState(seed);if(UnityEngine.Random.Range(0,2)==receiver)break;}
   UnityEngine.Random.InitState(seed);Check(m.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Preparing),"start round");UnityEngine.Random.state=previous;
  }
  async Task Connect(string codeFile){
   if(!host){await Wait(()=>File.Exists(FileFor(codeFile)),"room code");typeof(M0aSessionController).GetField("_code",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,File.ReadAllText(FileFor(codeFile)).Trim());}
   var task=Invoke(c,"ConnectAsync",host);await Wait(()=>task.IsCompleted,"MPS create/join");await task;
   Record("MPS/NGO connected auth="+c.PlayerId+" client="+c.Netcode.LocalClientId);
   if(host){
    await Wait(()=>Ready()&&c.GameReadyCount==1,"creator only ready before code publication");
    Check(c.Session.PlayerCount==1&&c.GameConnectedCount==1,"creator only membership/NGO/readiness counts");
    Record($"ROOM creator only lobby={c.Session.PlayerCount} NGO={c.GameConnectedCount} ready={c.GameReadyCount}");
    Check(!m.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Preparing),"one ready peer must not start round");
    Publish(codeFile,c.Session.Code);
   }
   await Wait(()=>Ready()&&m.GetComponent<M0cRecoveryState>().Snapshot.Armed&&m.Snapshot.Left.Present&&m.Snapshot.Right.Present&&c.GameReadyCount==2,"two leases and actual game readiness");
   Check(c.GameConnectedCount==2&&c.Session.PlayerCount==2,"both joined membership/NGO/readiness");
   Record($"ROOM both ready lobby={c.Session.PlayerCount} NGO={c.GameConnectedCount} ready={c.GameReadyCount}");
  }
  async Task Leave(){
   var task=Invoke(c,"LeaveRoomAsync");await Wait(()=>task.IsCompleted,"Leave cleanup");await task;Record("room cleanup completed");
  }
  void SaveFrozen(M0bMatchSnapshot s){
   using(var w=new FastBufferWriter(8192,Allocator.Temp)){w.WriteValueSafe(s);File.WriteAllBytes(FileFor("frozen.writing"),w.ToArray());File.Move(FileFor("frozen.writing"),FileFor("frozen.bin"));}
  }
  M0bMatchSnapshot Frozen(){
   using(var r=new FastBufferReader(File.ReadAllBytes(FileFor("frozen.bin")),Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot s);return s;}
  }
  int PlayerCount(){int count=0;foreach(var o in c.Netcode.SpawnManager.SpawnedObjects.Values)if(o.IsPlayerObject)count++;return count;}
  void CheckRestored(int victim,M0bMatchSnapshot frozen){
   Check(m.Snapshot.Bodies.Equals(frozen.Bodies),"body/config/root/joint velocity/resources/progress changed during pause/countdown");
   var body=m.Snapshot.Bodies.Body(victim);Check(body.Protected,"early control/protection loss");
   var rig=m.GetComponent<M3State>().Rig(victim);Check(rig!=null&&rig.Generation==body.Generation,"rig generation before countdown");
   foreach(var o in c.Netcode.SpawnManager.SpawnedObjects.Values)
    if(o.IsPlayerObject&&o.GetComponent<M1.M1Movement>()?.Snapshot.AuthenticationId.Equals(m.Snapshot.Slot(victim).AuthenticationId)==true)
     Check(!o.GetComponent<CapsuleCollider>().enabled,"ghost native collider before ACK/countdown");
   Check(PlayerCount()==2,"duplicate NGO player identities");
  }
  async void Run(){
   end=Time.realtimeSinceStartupAsDouble+140;
   try{
    await Wait(()=>M0aSessionController.Instance!=null,"scene");c=M0aSessionController.Instance;
    Record($"BEGIN real MPS/Auth/DA; scripted scenario={scenario}, phase={requested}, minimumAge={minimumPhaseAge:F2}, disconnect={disconnectRole}; NOT GUI/network outage");
    await Connect("code.txt");
    int victim=disconnectRole=="host"?0:1,thrower=1-victim;
    StartRound(thrower);
    await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Playing&&m.Snapshot.Bodies.Enabled,"Playing");
    Check(m.Snapshot.Ball.Loop.FirstSide==thrower,"controlled initial allocation (immutable; receiver already changes after accepted throw)");
    string room=m.Snapshot.RoomId.ToString(),auth0=m.Snapshot.Left.AuthenticationId.ToString(),auth1=m.Snapshot.Right.AuthenticationId.ToString();
    if(c.LocalSide==thrower){
     var ball=m.GetComponent<M0dBallState>();await Wait(()=>ball.Playable,"ball ready");ball.RequestPickup();
     await Wait(()=>m.Snapshot.Ball.Mode==M0dBallMode.Held,"real pickup RPC");ball.RequestThrow(thrower==0?Vector3.right:Vector3.left,M0dShotKind.Low,1);
    }
    bool started=false,countdown=false,runningAgain=false,savedFrozen=false;double sharedDeadline=0;ulong epoch=0;M3Phase last=M3Phase.Playing;M0cRecoveryStage lastStage=M0cRecoveryStage.Running;
    await Wait(()=>{
     bool ready=Ready();var snapshot=ready?m.Snapshot:c.Recovery.CachedMatch;
     if(!snapshot.Bodies.Enabled)return false;
     var b=snapshot.Bodies.Body(victim);
     if(b.Phase!=last){Record($"slot={victim} phase={b.Phase} HP={snapshot.Slot(victim).Hp} gen={b.Generation} input={b.InputGeneration} hit={b.HitEvent} shot={b.HitShot} cursor={b.SimulatedSeconds:F3} phaseDeadline={b.Deadline:F3}");last=b.Phase;}
     if(scenario!="basic"&&!Disconnecting&&ready&&AtRequestedPhase(b)&&b.HitEvent==1&&snapshot.Slot(victim).Hp==2&&!File.Exists(FileFor("peer-phase-ready-"+b.Generation+".txt")))Publish("peer-phase-ready-"+b.Generation+".txt",b.Generation.ToString());
     if(scenario!="basic"&&Disconnecting&&!started&&ready&&AtRequestedPhase(b)&&File.Exists(FileFor("peer-phase-ready-"+b.Generation+".txt"))){
      started=true;Record($"TEST disconnect begins phase={b.Phase} gen={b.Generation} room={room}");Publish("disconnect.txt","started");
      c.Recovery.BeginRecovery(scenario=="timeout-newroom"?20:6);return false;
     }
     if(scenario=="basic")return b.HitEvent==1&&b.Generation>=3&&b.Phase==M3Phase.Playing;
     if(ready){
      var r=m.GetComponent<M0cRecoveryState>();var s=r.Snapshot;
      if(s.Stage!=lastStage){Record($"recovery={s.Stage} epoch={s.Epoch} sharedDeadline={s.Deadline:F3} now={m.ClockNow:F3} resumeAt={s.ResumeAt:F3} writer={m.Snapshot.WriterAuthenticationId} objects={PlayerCount()}");lastStage=s.Stage;}
      if(s.Stage==M0cRecoveryStage.Reconnecting){
       if(sharedDeadline==0){sharedDeadline=s.Deadline;epoch=s.Epoch;}
       Check(s.Deadline==sharedDeadline&&s.Epoch==epoch,"deadline/epoch restarted");
       if(!Disconnecting&&!savedFrozen){savedFrozen=true;SaveFrozen(m.Snapshot);Publish("shared-deadline.txt",s.Deadline.ToString("R",System.Globalization.CultureInfo.InvariantCulture));Record($"authoritative frozen phase={b.Phase} gen={b.Generation} remaining={b.Deadline-b.SimulatedSeconds:F3}");}
      }
      if(s.Stage==M0cRecoveryStage.ResumeCountdown){
       if(sharedDeadline==0){sharedDeadline=double.Parse(File.ReadAllText(FileFor("shared-deadline.txt")),System.Globalization.CultureInfo.InvariantCulture);epoch=s.Epoch;}
       Check(scenario!="timeout-newroom","timeout callback revived countdown");
       Check(s.Deadline==sharedDeadline&&s.Epoch==epoch,"deadline changed at countdown");
       Check(File.Exists(FileFor("frozen.bin")),"missing writer checkpoint");CheckRestored(victim,Frozen());countdown=true;
       Check(s.ResumeAt-s.PulseAt<=3.1,"countdown >3s");
      }
      if(s.Stage==M0cRecoveryStage.Running&&countdown&&!runningAgain&&!c.Recovery.IsRecovering){runningAgain=true;Record("resumed from authoritative body checkpoint");}
      if(s.Stage==M0cRecoveryStage.Finished&&scenario!="timeout-newroom")throw new Exception("match ended before recovery result: "+s.EndReason);
      if(scenario=="timeout-newroom"&&s.Stage==M0cRecoveryStage.Finished){
       Check(s.EndReason==M0cEndReason.ReconnectTimeout&&s.WinnerSlot==1-victim,"wrong terminal result");
       Check(m.Snapshot.Phase==M0bPhase.MatchEnd&&m.GetComponent<M3State>().Rig(victim)==null,"terminal body callbacks/rig remain");return true;
      }
     }
     if(c.Recovery.LocalCancelled){
      if(scenario!="timeout-newroom")throw new Exception("recovery stopped before ACK/countdown; stage="+c.Recovery.CachedRecovery.Stage+" reason="+c.Recovery.CachedRecovery.EndReason);
      Check(!c.Recovery.IsRecovering&&c.Recovery.CachedMatch.Phase==M0bPhase.MatchEnd&&c.Recovery.CachedMatch.Bodies.Body(victim).Phase==M3Phase.Stopped,"local terminal stale gameplay");
      return !c.Netcode.IsListening;
     }
     return scenario!="timeout-newroom"&&runningAgain&&b.Phase==M3Phase.Playing;
    },"reconnect/scene/player/body/snapshot/ACK/countdown/return");
    if(scenario!="timeout-newroom"){
     Check(Ready()&&m.Snapshot.RoomId.ToString()==room&&m.Snapshot.Left.AuthenticationId.ToString()==auth0&&m.Snapshot.Right.AuthenticationId.ToString()==auth1,"Auth/slot/room changed");
     Check(m.Snapshot.Slot(victim).Hp==2&&m.Snapshot.Bodies.Body(victim).HitEvent==1&&m.Snapshot.Bodies.Body(victim).Generation==3&&!m.Snapshot.Bodies.Body(victim).Protected&&PlayerCount()==2,"duplicate hit/body or lost HP/generation");
    }
    Record("PASS "+scenario+" "+requested+" "+disconnectRole);Publish(Role+"-done.txt","PASS");
    await Wait(()=>File.Exists(FileFor(host?"guest-done.txt":"host-done.txt")),"other peer completion");
    if(scenario=="timeout-newroom"){
     await Leave();Publish(Role+"-left.txt","left");
     await Wait(()=>File.Exists(FileFor(host?"guest-left.txt":"host-left.txt")),"both old room exits");
     await Connect("new-code.txt");Check(m.Snapshot.RoomId.ToString()!=room,"new room ID");
     StartRound(1);await Wait(()=>Ready()&&m.Snapshot.Phase==M0bPhase.Playing&&m.Snapshot.Bodies.Enabled,"new room Playing");
     double observe=Time.realtimeSinceStartupAsDouble+8;
     await Wait(()=>{
      Check(Ready()&&!c.Recovery.LocalStopped&&m.Snapshot.Phase==M0bPhase.Playing&&m.Snapshot.Left.Hp==3&&m.Snapshot.Right.Hp==3&&m.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Right.Phase==M3Phase.Playing&&m.Snapshot.Bodies.Left.HitEvent==0&&m.Snapshot.Bodies.Right.HitEvent==0&&PlayerCount()==2,"late old room callback/body/result");
      return Time.realtimeSinceStartupAsDouble>=observe;
     },"new room stale callback observation");
     Record("PASS timeout -> old room cleanup -> fresh room 8s; no old body/callback/result");
     Publish(Role+"-newroom.txt","PASS");await Wait(()=>File.Exists(FileFor(host?"guest-newroom.txt":"host-newroom.txt")),"other new room observation");
    }
   }catch(Exception ex){Record("FAIL "+ex.GetBaseException().GetType().Name+": "+ex.GetBaseException().Message);Publish(Role+"-done.txt","FAIL");}
   finally{
    try{if(c?.Session!=null)await Leave();}catch(Exception ex){Record("cleanup "+ex.GetBaseException().Message);}
#if UNITY_EDITOR
    UnityEditor.EditorApplication.Exit(0);
#else
    Application.Quit();
#endif
   }
  }
 }
}
#endif
