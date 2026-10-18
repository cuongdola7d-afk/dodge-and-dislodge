using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool Locomotion=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="locomotion";
  public static void RunLocomotionBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{MaleLocomotionChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  static async Task LocomotionSuite(){
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=false;
   for(int view=0;view<2;view++){
    capture.Side=view==1;
    foreach(string gait in new[]{"Walk","Run","Crouch"})foreach(var dir in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){
     drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(dir.x>0?-10:dir.x<0?-1.5f:-6,0,dir.z>0?-5:dir.z<0?5:0));await Delay(.18);
     Mark(gait+"_"+dir.ToString());drive.Input.Direction=dir;drive.Input.Crouch=gait=="Crouch";drive.Input.Sprint=gait=="Run";
     await Delay(gait=="Run"?1.2:1.5);
     Check(left.GetComponent<M1CharacterVisual>().GraphValid,"single graph "+gait);
     if(gait=="Crouch")Check(!left.Snapshot.Sprinting&&!left.Snapshot.Dashing,"moving crouch gate");
     drive.Input.Direction=default;drive.Input.Crouch=false;drive.Input.Sprint=false;await Delay(.2);
    }
    foreach(var dir in new[]{Vector3.zero,Vector3.right,Vector3.forward}){
     drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));await Delay(.12);
     Mark("Jump_"+dir);drive.Input.Direction=dir;drive.Input.JumpPressed=true;await Delay(.35);Check(left.Snapshot.Jumping,"jump active at apex");await Delay(.55);Check(left.Snapshot.Grounded,"jump landing");
    }
    foreach(var dir in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){
     drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));await Delay(.12);Mark("Dash_"+dir);drive.Input.Direction=dir;drive.Input.DashPressed=true;await Delay(.08);Check(left.Snapshot.Dashing,"dash active");await Delay(.3);drive.Input.Direction=default;
    }
    drive.Input=default;drive.Input.Aim=Vector3.right;Mark("Moving_Crouch_Reversal");Seed(left,0,new Vector3(-6,0,0));drive.Input.Direction=Vector3.right;
    for(int i=0;i<3;i++){drive.Input.Crouch=true;await Delay(.09);drive.Input.Crouch=false;await Delay(.08);}drive.Input.Crouch=true;await Delay(.4);drive.Input.Direction=default;await Delay(.3);await ExpectPose();
   }
   Mark("LOW_Ragdoll_Recovery");await HitShot(M0dShotKind.Low,false);
   Mark("Pause_Resume");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"pause actual heartbeat");var before=left.Snapshot;await Delay(.2);Check(left.Snapshot.Crouch.Equals(before.Crouch),"presentation clock freezes");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused,"resume",8);
   capture.RemoteView=true;capture.Side=true;Mark("Reader_Locomotion");drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));drive.Input.Direction=Vector3.right;await Delay(1);drive.Input.Crouch=true;await Delay(1);drive.Input.Direction=default;await Delay(.3);await ExpectPose();
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"locomotion_native_results.txt"),results);
  }
 }
}
