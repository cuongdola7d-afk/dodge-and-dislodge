using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool ChargeMoveJump=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="charge-move-jump";
  public static void RunChargeMoveJumpBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{ChargeMoveJumpChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  static async Task ChargeMoveJumpSuite(){
   // Existing native camera suite covers valid LOW/HIGH release while moving, replication and recovery.
   await CameraControlsSuite();
   capture.Side=true;Mark("Charge_Full_Held_Strafe_At_CrouchSpeed");await Pickup(0);Seed(left,0,new Vector3(-6,0,-3));
   var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;ulong gen=match.Snapshot.Ball.ResetGeneration;
   charge.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out _,out _);
   charge.Update(true,false,true,false,false,true,true,false,true,gen,0,1,out _,out _);
   charge.Update(true,false,false,false,false,true,true,false,true,gen,1,1,out _,out _);
   Check(charge.Active,"full charge accepted");drive.Input=default;drive.Input.Aim=Vector3.right;drive.Input.Direction=Vector3.forward;drive.Input.Sprint=true;
   await Delay(.2);var v=left.GetComponent<M1CharacterVisual>();var shin=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Shin.L");var rotation=shin.localRotation;var before=left.Snapshot.Feet;
   await Delay(.12);Check(Vector3.Distance(before,left.Snapshot.Feet)>.1f,"full held charge keeps world movement");
   Check(Mathf.Abs(new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude-left.Settings.CrouchSpeed)<.03f&&!left.Snapshot.Sprinting,"charge Shift is limited to crouch speed");
   Check(Quaternion.Angle(rotation,shin.localRotation)>1,"full charge does not freeze locomotion legs");
   Check(v.PresentedThrowProgress>.99f,"upper-body charge preparation stays at approved endpoint");
   var reference=UnityEngine.Object.Instantiate(v.Character.gameObject);var animator=reference.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.applyRootMotion=false;
   foreach(var renderer in reference.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=true;
   var graph=PlayableGraph.Create("TEST approved charge reference");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
   var clip=AnimationClipPlayable.Create(graph,v.NeutralToThrowReady);clip.SetSpeed(0);clip.SetTime(v.NeutralToThrowReady.length);AnimationPlayableOutput.Create(graph,"reference",animator).SetSourcePlayable(clip);graph.Play();graph.Evaluate(0);
   try{
    foreach(string name in new[]{"Clavicle.L","Clavicle.R","UpperArm.L","UpperArm.R","ForeArm.L","ForeArm.R","Hand.L","Hand.R"}){
     if(v.GripEnabled&&name.EndsWith(".R"))continue; // ThrowFlow grip intentionally replaces the right-arm pose.
     var a=v.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);var b=reference.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
     Check(Quaternion.Angle(a.localRotation,b.localRotation)<.1f,"moving charge matches approved upper-body bone "+name);
    }
   }finally{graph.Destroy();UnityEngine.Object.Destroy(reference);}
   await Delay(.8);charge.Cancel("fixture end");drive.Input.Sprint=false;drive.Input.Direction=default;await Delay(.2);
   Seed(left,0,new Vector3(-7,0,0));Mark("Move_And_Jump_Same_Frame");drive.Input.Direction=Vector3.right;drive.Input.Aim=Vector3.right;drive.Input.JumpPressed=true;await Delay(.12);
   Check(left.Snapshot.Jumping&&left.Snapshot.Feet.y>.1f&&left.Snapshot.Feet.x>-7,"movement and jump execute together on native owner");await Delay(.8);drive.Input.Direction=default;
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"charge_move_jump_native.txt"),results);
  }
 }
}
