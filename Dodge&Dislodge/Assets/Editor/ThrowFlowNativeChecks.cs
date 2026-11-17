using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M4b;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool ThrowFlow=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="throw-flow";
  public static void RunThrowFlowBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{ChargeMoveJumpChecks.Run();CameraControlsChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  public static void RunThrowCompletionBatch(){SessionState.SetBool("dd.throw.completion",true);RunThrowFlowBatch();}
  [Serializable]class GripMeasurement {public string kind,state,view;public float charge,before,after,reach,gameplayGap,upperLength,foreLength;}
  static readonly List<GripMeasurement> gripMeasurements=new List<GripMeasurement>();
  static void ChargeFlag(bool on){var s=match.Snapshot;
   if(!s.Utilities.Enabled)M4bRules.Reset(ref s.Utilities,s.Round,s.Loop.MatchGeneration,s.MatchElapsed(match.ClockNow),M4bPrototype.Instance.Settings.Capture(left.Settings.CourtHalfWidth,left.Settings.CourtHalfDepth));
   s.Utilities.Left.Charging=on;Check(match.TryCommitLoop(s,match.Snapshot.Revision),"fixture replicated charge flag "+on);}
  static Transform Bone(M1CharacterVisual v,string name)=>v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
  static async Task ThrowCase(M0dShotKind kind,float fraction,string state,bool side,bool remote=false){
   capture.Side=side;capture.RemoteView=remote;capture.TestCharge=fraction;drive.Input=default;drive.Input.Aim=Vector3.right;
   var charge=M2Prototype.Instance.Charge;charge.Cancel("fixture reset");ChargeFlag(false);await Pickup(0);
   Seed(left,0,new Vector3(-7,0,-3));Seed(right,1,new Vector3(6,0,6));drive.Input.Crouch=state=="Crouch";await Delay(.22);
   drive.Input.Direction=state=="Forward"?Vector3.right:state=="Backward"?Vector3.left:state=="Strafe"?Vector3.forward:Vector3.zero;drive.Input.Sprint=true;
   Mark(kind+"_"+state+"_Charge"+fraction.ToString("F1",System.Globalization.CultureInfo.InvariantCulture));
   ulong gen=match.Snapshot.Ball.ResetGeneration;bool low=kind==M0dShotKind.Low;
   charge.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out _,out _);
   charge.Update(low,!low,low,!low,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out _,out _);Check(charge.Active,"charge starts "+kind+"/"+state);
   ChargeFlag(true);double end=Time.realtimeSinceStartupAsDouble+fraction;
   while(Time.realtimeSinceStartupAsDouble<end){charge.Update(low,!low,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,Time.deltaTime,1,out _,out _);await Task.Yield();}
   var v=left.GetComponent<M1CharacterVisual>();var r=reader.GetComponent<M1CharacterVisual>();v.GripEnabled=r.GripEnabled=false;await Delay(.08);
   float before=v.GripSurfaceGapAfter,remoteBefore=r.GripSurfaceGapAfter;v.GripEnabled=r.GripEnabled=true;await Delay(.08);
   foreach(var item in new[]{(v,"Owner",before),(r,"Reader",remoteBefore)}){
    var x=item.Item1;float a=Vector3.Distance(Bone(x,"UpperArm.R").position,Bone(x,"ForeArm.R").position),b=Vector3.Distance(Bone(x,"ForeArm.R").position,Bone(x,"Hand.R").position);
    gripMeasurements.Add(new GripMeasurement{kind=kind.ToString(),state=state,view=item.Item2,charge=fraction,before=item.Item3,after=x.GripSurfaceGapAfter,reach=x.GripReachError,gameplayGap=x.GripGameplaySurfaceGap,upperLength=a,foreLength=b});
    Check(x.GripActive&&Mathf.Abs(x.GripSurfaceGapAfter)<.025f&&x.GripReachError<.025f,"grip surface/reach "+item.Item2+" "+kind+"/"+fraction+"/"+state+" gap="+x.GripSurfaceGapAfter+" reach="+x.GripReachError+" shoulderToHand="+Vector3.Distance(Bone(x,"UpperArm.R").position,Bone(x,"Hand.R").position).ToString("F4")+" armLength="+(a+b).ToString("F4")+" shoulderToBall="+Vector3.Distance(Bone(x,"UpperArm.R").position,M0dArena.Instance.RenderedBall.transform.position).ToString("F4"));
    Check(Mathf.Abs(a-.271158f)<.001f&&Mathf.Abs(b-.255705f)<.001f,"arm lengths unchanged "+item.Item2);
   }
   if(drive.Input.Direction.sqrMagnitude>0)Check(Mathf.Abs(left.Snapshot.Velocity.magnitude-left.Settings.CrouchSpeed)<.03f&&!left.Snapshot.Sprinting,"charge movement crouch speed without Shift sprint");
   if(fraction==1&&drive.Input.Direction.sqrMagnitude>0){var q=Bone(v,"Shin.L").localRotation;await Delay(.12);Check(Quaternion.Angle(q,Bone(v,"Shin.L").localRotation)>1,"full charge legs animate");}
   int ownerStarts=v.ReleaseStarts,readerStarts=r.ReleaseStarts;ulong shot=match.Snapshot.Ball.ShotId;
   bool fire=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out var actual,out float seconds);Check(fire,"release accepted by input gate");
   left.SetAcceptedChargeFacing(Vector3.right);match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,actual,seconds);ChargeFlag(false);drive.Input.Sprint=false;
   await Wait(()=>match.Snapshot.Ball.ShotId>shot&&v.ReleaseStarts==ownerStarts+1&&r.ReleaseStarts==readerStarts+1,"one accepted release on owner+reader",3);
   var engine=match.GetComponent<M0dBallState>();Check(engine.TryAcceptedThrowVisual(0,out var evt)&&evt.Kind==kind&&Vector3.Dot(evt.Aim,Vector3.right)>.999f,"accepted kind and immutable aim metadata");
   Check(Vector3.Dot(new Vector3(match.Snapshot.Ball.Velocity.x,0,match.Snapshot.Ball.Velocity.z).normalized,Vector3.right)>.999f,"flight aim unchanged");
   engine.ThrowAcceptedVisualRpc(evt.Room,evt.MatchGeneration,evt.Round,evt.Slot,evt.BodyGeneration,evt.ShotId,evt.Kind,evt.Aim,evt.At,evt.Charge01);
   await Delay(.04);Check(v.ReleaseStarts==ownerStarts+1&&r.ReleaseStarts==readerStarts+1,"duplicate event does not replay");
   if(state=="Strafe"){drive.Input.Aim=Vector3.forward;left.SetAcceptedChargeFacing(Vector3.forward);Check(v.PresentedReleaseAim==Vector3.right,"movement facing cannot overwrite accepted aim");}
   if(fraction==1){await Delay(.18);Check(v.PresentedReleaseProgress>0&&v.PresentedReleaseProgress<1&&v.PresentedReleaseWeight>0,"accepted follow-through continues independently of later ball impact/free phase");await Delay(.37);}else await Delay(.55);
   Check(v.PresentedReleaseWeight==0&&r.PresentedReleaseWeight==0,"follow-through returns to live locomotion");
   shot=match.Snapshot.Ball.ShotId;engine.RequestThrow(Vector3.right,kind,seconds);await Delay(.06);
   Check(match.Snapshot.Ball.ShotId==shot&&v.ReleaseStarts==ownerStarts+1&&r.ReleaseStarts==readerStarts+1,"rejected unheld request has no release animation");
   Check(UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t=>t.name=="M0d ball - LOCAL SNAPSHOT VISUAL")==1,"one gameplay ball renderer, no fake grip ball");
   drive.Input.Direction=default;drive.Input.Crouch=false;await Receiver(0);
  }
  static async Task ThrowPauseLateJoin(){
   capture.Side=true;capture.RemoteView=false;Mark("Accepted_HIGH_Pause_Resume_LateJoin");drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-7,0,-3));await Pickup(0);await Delay(.15);
   var v=left.GetComponent<M1CharacterVisual>();peerRecovery.TestMuteHeartbeat=true;
   await Wait(()=>recovery.Snapshot.Right.SeenAt+M0cRecoveryRules.LeaseSeconds-match.ClockNow<.08,"release shortly before lease pause");
   match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,M0dShotKind.High,1);
   await Wait(()=>recovery.GameplayPaused&&peerRecovery.GameplayPaused,"real heartbeat pause during release");await Delay(.05);
   float progress=v.PresentedReleaseProgress;int starts=v.ReleaseStarts;var ball=match.Snapshot.Ball;Check(progress>0&&progress<1,"release paused before completion");
   await Delay(.2);Check(v.PresentedReleaseProgress==progress&&match.Snapshot.Ball.Equals(ball),"release and ball both freeze under pause");
   var observer=new GameObject("ThrowFlow late-join observer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();
   try{var t=observer.GetComponent<UnityTransport>();observer.NetworkConfig=Config(t);t.SetConnectionData("127.0.0.1",host.GetComponent<UnityTransport>().GetLocalEndpoint().Port);
    Check(observer.StartClient(),"late observer starts");await Wait(()=>observer.IsConnectedClient&&M0bMatchState.FindFor(observer)?.Ready==true,"late observer sync");
    var late=M0bMatchState.FindFor(observer);await Wait(()=>late.Snapshot.Ball.ShotId==ball.ShotId,"late observer receives shot snapshot");
    Check(!late.GetComponent<M0dBallState>().TryAcceptedThrowVisual(0,out _),"late join does not receive historical release event");
   }finally{await M0aNetworkShutdown.StopAsync(observer,null);UnityEngine.Object.Destroy(observer.gameObject);}
   peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"ACK countdown resumes",8);await Delay(.6);
   Check(v.ReleaseStarts==starts&&v.PresentedReleaseWeight==0,"resume finishes existing release without replay");await Receiver(0);
  }
  static async Task ThrowQuickAndRemote(){
   capture.Side=true;capture.RemoteView=false;drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,-3));Seed(right,1,new Vector3(6,0,5));await Pickup(0);await Delay(.1);
   Mark("Quick_Click_Release_Under50ms");var charge=M2Prototype.Instance.Charge;var gen=match.Snapshot.Ball.ResetGeneration;
   charge.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out _,out _);
   double down=Time.realtimeSinceStartupAsDouble;charge.Update(true,false,true,false,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out _,out _);await Task.Yield();
   bool fire=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out var kind,out float seconds);
   Check(fire&&Time.realtimeSinceStartupAsDouble-down<.05,"real fixture press/release occurs within 50ms");
   var v=left.GetComponent<M1CharacterVisual>();int starts=v.ReleaseStarts;match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);
   await Wait(()=>v.ReleaseStarts==starts+1,"quick click gets immediate accepted release");await Delay(.08);
   Check(v.PresentedReleaseProgress>0&&M1CharacterVisual.ReleaseDuration(seconds)<=.261f,"quick release uses short follow-through");
   drive.Input.JumpPressed=true;await Delay(.08);Check(left.Snapshot.Jumping&&v.PresentedReleaseWeight==0,"legal jump cancels current release visual without changing jump gate");await Delay(.8);drive.Input.Direction=default;await Receiver(0);
   foreach(var k in new[]{M0dShotKind.Low,M0dShotKind.High}){
    await Pickup(1);Seed(right,1,new Vector3(6,0,5));opponent.Input=default;opponent.Input.Aim=Vector3.left;await Delay(.15);Mark("PeerOwned_Accepted_"+k);
    var ownerVisual=right.GetComponent<M1CharacterVisual>();var mirror=host.SpawnManager.SpawnedObjects[right.NetworkObjectId].GetComponent<M1CharacterVisual>();int a=ownerVisual.ReleaseStarts,b=mirror.ReleaseStarts;
    peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,k,.5f);await Wait(()=>ownerVisual.ReleaseStarts==a+1&&mirror.ReleaseStarts==b+1,"peer-owned request starts owner and authority-reader release "+k);
    Check(peer.GetComponent<M0dBallState>().TryAcceptedThrowVisual(1,out var evt)&&evt.Aim==Vector3.left&&evt.Kind==k,"authority confirms remote owner's aim and kind");
    await Delay(.45);await Receiver(1);
   }
  }
  static async Task ThrowFlowSuite(){
   if(SessionState.GetBool("dd.throw.completion",false)){
    SessionState.SetBool("dd.throw.completion",false);capture.Side=true;Mark("Accepted_Release_Then_Explicit_TestRecall");drive.Input=default;drive.Input.Aim=Vector3.right;
    await Pickup(0);Seed(left,0,new Vector3(-7,0,-3));Seed(right,1,new Vector3(6,0,6));await Delay(.12);
    var v=left.GetComponent<M1CharacterVisual>();int starts=v.ReleaseStarts;var engine=match.GetComponent<M0dBallState>();engine.RequestThrow(Vector3.right,M0dShotKind.High,1);
    await Wait(()=>v.ReleaseStarts==starts+1,"accepted release before early recall");await Delay(.08);ulong shot=match.Snapshot.Ball.ShotId;engine.TestRecall();await Delay(.05);
    Check(match.Snapshot.Ball.Mode==M0dBallMode.Free&&match.Snapshot.Ball.Kind==M0dShotKind.None&&match.Snapshot.Ball.ShotId==shot,"explicit test recall changes subsequent ball phase, not accepted shot");
    Check(v.PresentedReleaseProgress>0&&v.PresentedReleaseProgress<1&&v.PresentedReleaseWeight>0,"actual graph continues accepted follow-through after early Free/None");
    await Delay(.5);Check(v.PresentedReleaseWeight==0&&v.ReleaseStarts==starts+1,"early recall completes and returns once without replay");
    File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"completion_results.txt"),results);return;
   }
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=false;
   foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High})foreach(float charge in new[]{0f,.5f,1f})foreach(string state in new[]{"Stand","Forward","Backward","Strafe","Crouch"})await ThrowCase(kind,charge,state,false);
   foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High}){await ThrowCase(kind,1,"Stand",true);await ThrowCase(kind,.5f,"Strafe",true);await ThrowCase(kind,0,"Crouch",true);await ThrowCase(kind,.5f,"Strafe",true,true);}
   await ThrowQuickAndRemote();await ThrowPauseLateJoin();Mark("LOW_Hit_Ragdoll_Respawn_Regression");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);
   Mark("FallenHIGH_Damage_Regression");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.High,true);
   var visual=left.GetComponent<M1CharacterVisual>();Check(visual.PresentedReleaseWeight==0&&!visual.GripActive,"respawn has no old release/grip");
   drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-7,0,-3));Mark("Move_And_Jump_Regression");drive.Input.Direction=Vector3.right;drive.Input.JumpPressed=true;await Delay(.12);Check(left.Snapshot.Jumping&&left.Snapshot.Feet.x>-7,"WASD+Space movement seam still jumps");await Delay(.8);
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"grip_measurements.jsonl"),gripMeasurements.Select(JsonUtility.ToJson));
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"throw_native_results.txt"),results);Mark("Complete");
  }
 }
}
