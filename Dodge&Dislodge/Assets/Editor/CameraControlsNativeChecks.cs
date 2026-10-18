using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool CameraControls=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="camera-controls";
  public static void RunCameraControlsBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{CameraControlsChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  static async Task CameraControlsSuite(){
   capture.Side=false;var camera=M1Prototype.Instance.CourtCamera;
   // Offscreen recorder is 16:9; Editor batch GameView may have another aspect.
   // Use the production framing function at the recorded viewport size.
   var framing=M1Prototype.Instance;framing.enabled=false;
   M1CameraControls.FrameBroadcast(camera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=false;
   Check(!camera.orthographic,"broadcast perspective active");var cameraPosition=camera.transform.position;
   Mark("Broadcast_Neutral_IdleFacing");drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-5,0,0));await Delay(.7);
   foreach(var key in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right,Vector2.one}){
    Mark("CameraRelative_Move_"+key);drive.Input.Direction=M1CameraControls.WorldMove(key,camera.transform.rotation);drive.Input.Aim=M1CameraControls.Facing(left.Snapshot.Aim,drive.Input.Direction,false,false);await Delay(.7);
    Check(Vector3.Dot(left.Snapshot.Aim,drive.Input.Direction.normalized)>.999f,"world movement facing "+key);
   }
   drive.Input.Direction=Vector3.zero;await Delay(.3);await ExpectPose();Check(Vector3.Distance(cameraPosition,camera.transform.position)<.001f,"camera never follows player");
   foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High}){
    Mark("Charge_"+kind+"_MouseAim_Strafe_Release");await Pickup(0);Seed(left,0,new Vector3(-6,0,-3));Seed(right,1,new Vector3(6,0,5));
    var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;ulong gen=match.Snapshot.Ball.ResetGeneration;
    charge.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out _,out _);
    charge.Update(kind==M0dShotKind.Low,kind==M0dShotKind.High,kind==M0dShotKind.Low,kind==M0dShotKind.High,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out _,out _);
    Check(charge.Active,"accepted charge "+kind);M4bState.Find(host)?.Request(0,M4bAction.ChargeStart);
    drive.Input.Direction=M1CameraControls.WorldMove(Vector2.up,camera.transform.rotation);double end=Time.realtimeSinceStartupAsDouble+.9;
    Vector3 throwAim=Vector3.right;
    while(Time.realtimeSinceStartupAsDouble<end){
     var pixel=camera.WorldToScreenPoint(new Vector3(8,0,-3));Check(M1CameraControls.FloorAim(camera,pixel,left.Snapshot.Feet,12,8,out throwAim),"scripted pointer floor projection");
     drive.Input.Aim=throwAim;left.SetAcceptedChargeFacing(throwAim);charge.Update(kind==M0dShotKind.Low,kind==M0dShotKind.High,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,Time.deltaTime,1,out _,out _);await Task.Yield();
    }
    Check(Vector3.Dot(reader.Snapshot.Aim,throwAim)>.98f,"peer follows owner facing during charge");
    bool fire=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out var actualKind,out float seconds);Check(fire,"valid release");
    left.SetAcceptedChargeFacing(throwAim);ulong shot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(throwAim,actualKind,seconds);
    drive.Input.Aim=drive.Input.Direction;left.SetAcceptedChargeFacing(drive.Input.Direction);M4bState.Find(host)?.Request(0,M4bAction.ChargeStop);
    await Wait(()=>match.Snapshot.Ball.ShotId>shot,"throw accepted");
    Vector3 horizontal=match.Snapshot.Ball.Velocity;horizontal.y=0;Check(Vector3.Dot(horizontal.normalized,throwAim)>.999f,"release direction survives movement-facing change "+kind);
    await Delay(.4);drive.Input.Direction=Vector3.zero;await Receiver(0);
   }
   Mark("Jump_Dash_In_Broadcast");drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-9,0,-5));drive.Input.JumpPressed=true;await Delay(.9);drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;await Delay(.4);drive.Input.Direction=Vector3.zero;
   Mark("LOW_Hit_Ragdoll_Recovery");await HitShot(M0dShotKind.Low,false);
   Mark("Pause_Resume_Facing");drive.Input=default;drive.Input.Aim=Vector3.right;peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"heartbeat pause");var aim=left.Snapshot.Aim;await Delay(.3);Check(left.Snapshot.Aim==aim,"pause preserves facing");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused,"resume",8);await Delay(.3);await ExpectPose();
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"camera_native_results.txt"),results);
  }
 }
}
