using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M4b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool ChargeAim=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="charge-aim";
  public static void RunChargeAimBatch(){Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);batch=true;SessionState.SetBool("dd.male.batch",true);try{EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  public static void RunChargeAimLifecycleBatch(){SessionState.SetBool("dd.aim.lifecycle",true);RunChargeAimBatch();}
  [Serializable]class AimRow {public string test,kind;public int frame;public double time;public float crouch,p,length,height,seconds,full,radius,width;public bool visible,remoteVisible,authority;public Vector3 start,end,feet,aim,ball;}
  static readonly List<AimRow> aimRows=new List<AimRow>();
  static void AimAudit(){var a=left.GetComponent<M2ChargeAimIndicator>();var c=M2Prototype.Instance.Charge;var line=a.Renderer;
   M0dArena.Instance.TryRenderedBall(out var ball);
   aimRows.Add(new AimRow{crouch=left.PresentationSnapshot.Crouch.Progress,test=capture.Case,kind=a.DisplayKind.ToString(),frame=Time.frameCount,time=Time.realtimeSinceStartupAsDouble,p=a.NormalizedCharge,length=a.DisplayLength,height=line?line.GetPosition(0).y:0,visible=a.Visible,remoteVisible=reader.GetComponent<M2ChargeAimIndicator>().Visible||right.GetComponent<M2ChargeAimIndicator>().Visible,authority=match.CanWrite,start=line?line.GetPosition(0):default,end=line?line.GetPosition(1):default,feet=left.PresentationFeet,aim=left.PresentationSnapshot.Aim,seconds=c.Seconds,full=M4bRules.ChargeSeconds(match.Snapshot,0),ball=ball,radius=M0dArena.Instance.Settings.Radius,width=line?line.widthMultiplier:0});
  }
  static void AimAdvance(bool high,float dt,bool valid=true){var s=match.Snapshot;M2Prototype.Instance.Charge.Update(!high,high,false,false,false,valid,left.Snapshot.CanThrow,recovery.GameplayPaused,true,s.Ball.ResetGeneration,dt,M4bRules.ChargeSeconds(s,0),out _,out _);}
  static async Task AimHold(bool high,float seconds){double end=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<end){AimAdvance(high,Time.deltaTime);await Task.Yield();}}
  static void AimStart(bool high){var c=M2Prototype.Instance.Charge;c.Cancel("fixture reset");var s=match.Snapshot;float full=M4bRules.ChargeSeconds(s,0);c.Update(false,false,false,false,false,true,true,false,true,s.Ball.ResetGeneration,0,full,out _,out _);c.Update(!high,high,!high,high,false,true,left.Snapshot.CanThrow,false,true,s.Ball.ResetGeneration,0,full,out _,out _);ChargeFlag(true);}
  static void AimStop(){M2Prototype.Instance.Charge.Cancel("fixture cancel");ChargeFlag(false);}
  static async Task ChargeAimSuite(){
   CrouchHighChecks.Run();
   var physics=M0dArena.Instance.Settings;
   Check(UnityEngine.Object.FindObjectsByType<M1CharacterVisual>().All(v=>!v.Movement.AimVisual.GetComponent<Renderer>().enabled),"legacy cyan aim marker disabled on owner and peers");
   foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High}) {
    float height=kind==M0dShotKind.High?physics.HighHeight:physics.LowHeight;
    Check(!M0dBallRules.SweepCapsule(new Vector3(0,height,0),Vector3.forward*6,new Vector3(.65f,.9f,3),.35f,1.8f,physics.Radius,out _,out _),"old offset ribbon can cover target center while actual shot misses "+kind);
    Check(M0dBallRules.SweepCapsule(new Vector3(0,height,0),Vector3.forward*6,new Vector3(.2f,.9f,3),.35f,1.8f,physics.Radius,out _,out _),"aligned corridor hits standing capsule "+kind);
   }
   Check(Mathf.Abs(physics.Diameter-.42f)<.0001f&&Mathf.Abs(physics.Radius-.21f)<.0001f,"configured ball diameter 0.42m / collision radius 0.21m");
   Check(M0dBallRules.SweepCapsule(new Vector3(.53f,.9f,0),Vector3.zero,new Vector3(0,.9f,0),.35f,1.8f,physics.Radius,out _,out _)
    &&!M0dBallRules.SweepCapsule(new Vector3(.53f,.9f,0),Vector3.zero,new Vector3(0,.9f,0),.35f,1.8f,.15f,out _,out _),"real sphere/capsule sweep includes enlarged shell that old radius missed");
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   capture.FrameAudit=AimAudit;capture.Side=false;drive.Input=default;drive.Input.Aim=Vector3.right;Mark("Aim_Idle_NoLine");await Delay(.3);Check(!left.GetComponent<M2ChargeAimIndicator>().Visible,"idle has no line");
   if(SessionState.GetBool("dd.aim.lifecycle",false)){
    SessionState.SetBool("dd.aim.lifecycle",false);await Pickup(0);await Delay(.2);AimStart(false);await AimHold(false,.2f);var indicator=left.GetComponent<M2ChargeAimIndicator>();Check(indicator.Visible,"lifecycle starts from a visible charge");
    Mark("Aim_DisableReenable_StaleCharge");indicator.enabled=false;await Delay(.1);Check(!indicator.Visible&&!indicator.Renderer,"disable destroys old renderer");indicator.enabled=true;await Delay(.1);Check(!indicator.Visible,"reenable does not restore a stale active charge");AimStop();await Delay(.1);AimStart(false);await AimHold(false,.2f);Check(indicator.Visible,"new charge after idle works");
    Mark("Aim_ActiveCharge_Hit_Respawn");ulong generation=left.Snapshot.BodyGeneration;match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);Check(left.Snapshot.BodyGeneration>generation&&!indicator.Visible,"real hit/respawn invalidates old indicator body");await Pickup(0);await Delay(.15);Check(!indicator.Visible,"old active charge cannot attach to new held ball/body");AimStop();await Delay(.15);AimStart(true);await AimHold(true,.2f);Check(indicator.Visible,"new body accepts a new charge");
    Mark("Aim_ActualOwnershipLoss");left.NetworkObject.ChangeOwnership(client.LocalClientId);await Delay(.15);Check(!left.IsOwner&&!indicator.Visible&&!indicator.Renderer,"actual NGO ownership change retires old local line");
    capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"aim_lifecycle_results.txt"),results);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"aim_frames.jsonl"),aimRows.Select(JsonUtility.ToJson));return;
   }
   foreach(bool glove in new[]{false,true})foreach(bool high in new[]{false,true}){
    Mark("Setup");AimStop();await Pickup(0);Seed(left,0,new Vector3(-7,0,-3));Seed(right,1,new Vector3(7,0,5));drive.Input=default;drive.Input.Aim=Vector3.right;await Delay(.15);ChargeFlag(false);var state=match.Snapshot;state.Utilities.Left.Glove=glove;Check(match.TryCommitLoop(state,match.Snapshot.Revision),"fixture glove "+glove);
    string key=(high?"HIGH":"LOW")+(glove?"_Glove":"_Normal");Mark("Aim_"+key+"_StartMidFull");AimStart(high);await Task.Yield();await Task.Yield();var indicator=left.GetComponent<M2ChargeAimIndicator>();Check(indicator.Visible,"accepted charge visible "+key);
    float full=M4bRules.ChargeSeconds(match.Snapshot,0);await AimHold(high,full*.45f);Check(Mathf.Abs(indicator.NormalizedCharge-Mathf.Clamp01(M2Prototype.Instance.Charge.Seconds/full))<.12f,"uses actual charge ratio "+key);
    drive.Input.Crouch=true;drive.Input.Direction=Vector3.forward;drive.Input.Aim=new Vector3(1,0,1).normalized;await AimHold(high,full*.6f+.2f);Check(indicator.NormalizedCharge==1&&Mathf.Abs(indicator.DisplayLength-indicator.Settings.MaximumLength)<.001f,"full length stable "+key);
    var ball=M2BallRules.HeldPosition(left.PresentationSnapshot,0,match.Snapshot.Ball.Loop,physics.Radius,physics);
    var start=indicator.Renderer.GetPosition(0);
    Check(Mathf.Abs(start.y-(high?M0dBallRules.LaunchPosition(physics,left.PresentationFeet,left.PresentationSnapshot.Aim,M0dShotKind.High,left.PresentationSnapshot.Crouch.Progress).y:.025f))<.0001f,"HIGH at launch height / LOW projected onto floor "+key);
    Check(indicator.Renderer.alignment==LineAlignment.TransformZ&&Vector3.Dot(indicator.Renderer.transform.forward,Vector3.up)>.999f&&Mathf.Abs(indicator.Renderer.widthMultiplier-.42f)<.0001f,"flat horizontal 0.42m ribbon "+key);
    Check(Vector3.Distance(M0dArena.Instance.RenderedBall.transform.localScale,Vector3.one*.42f)<.0001f,"actual rendered ball scales once to 0.42m "+key);
    Check(Mathf.Abs(left.Snapshot.Velocity.magnitude-left.Settings.CrouchSpeed)<.03f,"charge movement preserved "+key);await AimHold(high,.3f);drive.Input.Direction=default;drive.Input.Crouch=false;
    Mark("Aim_"+key+"_Release");var c=M2Prototype.Instance.Charge;ulong shot=match.Snapshot.Ball.ShotId;if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float value))match.GetComponent<M0dBallState>().RequestThrow(drive.Input.Aim,kind,value);ChargeFlag(false);await Delay(.12);Check(!indicator.Visible,"release hides immediately "+key);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"throw still accepted without indicator timing");await Delay(.2);
   }
   Mark("Setup");AimStop();await Pickup(0);Seed(left,0,new Vector3(-6,0,-3));drive.Input=default;drive.Input.Aim=Vector3.right;await Delay(.2);var a=left.GetComponent<M2ChargeAimIndicator>();AimStart(false);await AimHold(false,.25f);
   Mark("Aim_MenuCancel");session.ExternalUiBlocksInput=true;await Delay(.1);Check(!a.Visible,"menu gates visible charge even before input cancellation");AimAdvance(false,0,false);session.ExternalUiBlocksInput=false;await Delay(.1);Check(!a.Visible,"cancelled charge cannot reappear on resume");
   Mark("Aim_PauseResume");AimStart(true);await AimHold(true,.3f);float saved=M2Prototype.Instance.Charge.Seconds;peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"actual heartbeat pause");await Delay(.1);Check(!a.Visible,"recovery pause hides line");Check(M2Prototype.Instance.Charge.Seconds==saved,"no independent indicator charge timer");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume",8);await Delay(.15);Check(a.Visible&&Mathf.Abs(a.NormalizedCharge-saved/M4bRules.ChargeSeconds(match.Snapshot,0))<.001f,"resume samples current charge immediately");
   Mark("Aim_LostBall");await Receiver(1);await Delay(.1);Check(!a.Visible,"lost ball hides even stale active input state");AimStop();
   Mark("Aim_RejectedCharge");var charge=M2Prototype.Instance.Charge;charge.Update(false,false,false,false,false,true,true,false,false,match.Snapshot.Ball.ResetGeneration,0,1,out _,out _);charge.Update(true,false,true,false,false,true,true,false,false,match.Snapshot.Ball.ResetGeneration,0,1,out _,out _);await Delay(.15);Check(!a.Visible&&!charge.Active,"rejected charge has no line");
   Mark("Aim_Hit_Respawn");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);Check(!a.Visible,"respawn does not retain old line");
   Check(aimRows.All(r=>!r.remoteVisible),"foreign NetworkManager / remote player never creates a visible line");
   Check(aimRows.Where(r=>r.visible).All(r=>Vector3.Dot((r.end-r.start).normalized,r.aim)>.9999f),"indicator uses accepted gameplay aim");
   // Compare ball and ribbon from the same finished render, not an async continuation
   // before this frame's LateUpdate has updated either presentation transform.
   Check(aimRows.Where(r=>r.visible).All(r=>Vector3.Distance(Vector3.ProjectOnPlane(r.start-M0dBallRules.LaunchPosition(physics,r.feet,r.aim.normalized,r.kind=="High"?M0dShotKind.High:M0dShotKind.Low,r.crouch),Vector3.up),r.aim.normalized*a.Settings.StartOffset)<.001f),"all rendered frames follow actual launch corridor with 1cm offset");
   Check(aimRows.Where(r=>r.visible&&r.kind=="High").All(r=>Mathf.Abs(r.height-M0dBallRules.LaunchPosition(physics,r.feet,r.aim,M0dShotKind.High,r.crouch).y)<.001f),"all HIGH rendered frames remain at actual launch height");
   Check(a.Renderer&&a.Renderer.gameObject.layer==2&&!a.Renderer.GetComponent<Collider>()&&!a.Renderer.GetComponent<Rigidbody>()&&a.Renderer.numCapVertices==0&&a.Renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"simple renderer, no arrowhead/physics/shadows, ignore-raycast layer");
   capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"aim_frames.jsonl"),aimRows.Select(JsonUtility.ToJson));File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"aim_results.txt"),results);Mark("Complete");
  }
 }
}
