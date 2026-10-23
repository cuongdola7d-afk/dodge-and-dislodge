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
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool Penetration=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="penetration";
  public static void RunPenetrationBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{CherryBallTools.Validate();CameraControlsChecks.Run();ChargeMoveJumpChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  public static void RunPenetrationDBatch(){SessionState.SetBool("dd.pen.d",true);RunPenetrationBatch();}
  [Serializable]class PenMesh {public Vector3[] vertices;public int[] triangles;public BoneWeight[] weights;public string[] bones;public Vector3 ball,feet;public float radius,height;public string test,mode;public Joint[] joints;}
  [Serializable]class Joint {public string name;public Vector3 position;public Quaternion rotation;}
  static string penLast="";static int penCounter;
  static void PenAudit(){
   if(capture.Case.StartsWith("Setup")||capture.Case=="startup")return;
   // Avoid serializing megabytes before the fast flight crosses the victim.
   // On a contact frame the audit runs after the camera's triangle test, in that same frame.
   if(capture.Case.StartsWith("HIGH_FullCrouch")&&!capture.FrameVisualOverlap)return;
   // A baked mesh from the exact instance just rendered, without posing/sampling the graph.
   var v=(capture.RemoteView?reader:left).GetComponent<M1CharacterVisual>();if(!v.ModelVisible)return;
   var skin=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));
   if(penLast==capture.Case&&++penCounter%2!=0&&!capture.Case.StartsWith("HIGH_FullCrouch"))return;penLast=capture.Case;
   var mesh=new Mesh();skin.BakeMesh(mesh);var b=(capture.BallArena?capture.BallArena:M0dArena.Instance).RenderedBall.transform.position;
   var data=new PenMesh{test=capture.Case,mode=match.Snapshot.Ball.Mode.ToString(),vertices=mesh.vertices.Select(skin.transform.TransformPoint).ToArray(),triangles=mesh.triangles,weights=skin.sharedMesh.boneWeights,bones=skin.bones.Select(t=>t.name).ToArray(),ball=b,feet=v.Character.transform.position,radius=M0dArena.Instance.Settings.Radius,height=(capture.RemoteView?reader:left).PresentationSnapshot.Height,joints=skin.bones.Select(t=>new Joint{name=t.name,position=t.position,rotation=t.rotation}).ToArray()};
   // Keep one complete topology/weights file; subsequent samples only carry positions.
   string directory=Path.Combine(M1MaleIntegrationTools.Evidence,"Geometry");Directory.CreateDirectory(directory);
   if(!File.Exists(Path.Combine(directory,"topology.json")))File.WriteAllText(Path.Combine(directory,"topology.json"),JsonUtility.ToJson(data));
   data.triangles=null;data.weights=null;data.bones=null;
   File.WriteAllText(Path.Combine(directory,Time.frameCount.ToString("D7")+".json"),JsonUtility.ToJson(data));UnityEngine.Object.Destroy(mesh);
  }
  static async Task PenCharge(bool high,float duration){
   var c=M2Prototype.Instance.Charge;var gen=match.Snapshot.Ball.ResetGeneration;c.Cancel("fixture");
   c.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out _,out _);
   c.Update(!high,high,!high,high,false,true,left.Snapshot.CanThrow,false,true,gen,0,1,out _,out _);ChargeFlag(true);
   double end=Time.realtimeSinceStartupAsDouble+duration;
   while(Time.realtimeSinceStartupAsDouble<end){c.Update(!high,high,false,false,false,true,left.Snapshot.CanThrow,false,true,gen,Time.deltaTime,1,out _,out _);await Task.Yield();}
  }
  static async Task PenetrationSuite(){
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=false;
   capture.FrameAudit=PenAudit;
   if(SessionState.GetBool("dd.pen.d",false)){
    SessionState.SetBool("dd.pen.d",false);capture.TraceBall=true;
    foreach(var visual in new[]{left.GetComponent<M1CharacterVisual>(),reader.GetComponent<M1CharacterVisual>()})visual.ShowCapsuleWire=true;
    int oldHp=match.Snapshot.Left.Hp;
    for(int view=0;view<2;view++)for(int repeat=0;repeat<2;repeat++){
     capture.Side=view==1;Mark("SetupD");drive.Input=default;drive.Input.Crouch=true;drive.Input.Aim=Vector3.right;await Pickup(1);Seed(left,0,new Vector3(-.85f,0,4.2f+repeat*.12f));Seed(right,1,new Vector3(1.1f,0,7));opponent.Input.Aim=new Vector3(-.4f,0,.916515f);await Delay(.25);
     Mark("HIGH_FullCrouch_D_Reflected_"+view+"_"+repeat);peer.GetComponent<M0dBallState>().RequestThrow(opponent.Input.Aim,M0dShotKind.High,0);await Delay(.8);
     Check(match.Snapshot.Left.Hp==oldHp,"D keeps existing capsule damage rules");
    }
    Check(capture.SawVisualOverlap,"actual rendered mesh intersected ball while rendered capsule was clear");capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"D_results.txt"),results);return;
   }
   for(int view=0;view<2;view++){
    capture.Side=view==1;capture.RemoteView=false;drive.Input=default;drive.Input.Aim=Vector3.right;
    Mark("Setup"+view);await Pickup(0);Seed(left,0,new Vector3(-5,0,-2));Seed(right,1,new Vector3(7,0,6));await Delay(.2);
    Mark("A_Held_Stand_"+view);await Delay(.5);
    Mark("C_Crouch_Enter_Hold_Exit_"+view);drive.Input.Crouch=true;await Delay(.5);drive.Input.Crouch=false;await Delay(.35);
    foreach(bool high in new[]{false,true}){
     Mark("C_Charge_"+(high?"HIGH":"LOW")+"_"+view);await PenCharge(high,1.15f);await Delay(.1);
     Mark("C_Charge_Move_Turn_"+high+"_"+view);drive.Input.Direction=Vector3.forward;await Delay(.4);drive.Input.Aim=Vector3.forward;await Delay(.3);drive.Input.Aim=Vector3.right;drive.Input.Direction=default;await Delay(.2);
     Mark("B_Release_"+(high?"HIGH":"LOW")+"_"+view);var c=M2Prototype.Instance.Charge;ulong shot=match.Snapshot.Ball.ShotId;
     if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,1,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);
     ChargeFlag(false);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"accepted release");await Delay(.65);
     Mark("Setup"+view);await Pickup(0);Seed(left,0,new Vector3(-5,0,-2));await Delay(.15);
    }
    Mark("C_Held_CrouchCharge_Move_"+view);drive.Input.Crouch=true;await PenCharge(false,1.1f);drive.Input.Direction=Vector3.forward;await Delay(.4);drive.Input.Direction=default;M2Prototype.Instance.Charge.Cancel("fixture no throw");ChargeFlag(false);drive.Input.Crouch=false;await Delay(.3);
    Mark("B_Unheld_Locomotion_"+view);await Receiver(0);drive.Input.Direction=Vector3.forward;await Delay(.5);drive.Input.Sprint=true;await Delay(.5);drive.Input.Direction=Vector3.back;await Delay(.35);drive.Input.Sprint=false;drive.Input.Direction=default;
    Mark("C_Jump_Dash_"+view);drive.Input.JumpPressed=true;await Delay(.8);drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;await Delay(.3);drive.Input.Direction=default;
   }
   // Actual owner/reader presentation under strafe, reversals and the court boundary.
   var ownerArena=M0dArena.Instance;ownerArena.gameObject.layer=30;Layers(ownerArena.RenderedBall,30);((GameObject)typeof(M0dArena).GetField("_shadow",F).GetValue(ownerArena)).layer=30;((LineRenderer)typeof(M0dArena).GetField("_trail",F).GetValue(ownerArena)).gameObject.layer=30;
   var peerObject=new GameObject("TEST peer held-ball presentation");peerObject.SetActive(false);peerObject.layer=31;var peerArena=peerObject.AddComponent<M0dArena>();peerArena.Settings=ownerArena.Settings;peerArena.EditorViewManager=client;peerObject.SetActive(true);await Wait(()=>peerArena.RenderedBall!=null,"peer renderer created from peer snapshots");
   capture.BallArena=peerArena;capture.Side=true;capture.RemoteView=true;drive.Input=default;drive.Input.Aim=Vector3.right;Mark("SetupPeer");await Pickup(0);Seed(left,0,new Vector3(-5,0,0));await Delay(.2);
   Mark("C_Peer_Held_EightDirections");await PenCharge(false,1.1f);
   foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left,new Vector3(1,0,1).normalized,new Vector3(-1,0,-1).normalized,new Vector3(1,0,-1).normalized,new Vector3(-1,0,1).normalized}){drive.Input.Direction=direction;drive.Input.Aim=Quaternion.AngleAxis(55,Vector3.up)*drive.Input.Aim;await Delay(.22);}
   Check(Mathf.Abs(left.Snapshot.Velocity.magnitude-left.Settings.CrouchSpeed)<.02f,"charge move stays at crouch speed");
   drive.Input.Direction=default;M2Prototype.Instance.Charge.Cancel("fixture");ChargeFlag(false);
   Mark("C_Held_LegalJumpDash");drive.Input.JumpPressed=true;await Delay(.8);drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;await Delay(.3);drive.Input.Direction=default;
   Mark("C_Held_Boundary_AimOut");Seed(left,0,new Vector3(-11.6f,0,7.6f));drive.Input.Aim=Vector3.left;await Delay(.35);
   capture.RemoteView=false;capture.BallArena=ownerArena;Mark("C_Held_PauseResume");peerRecovery.TestMuteHeartbeat=true;
   await Wait(()=>recovery.GameplayPaused,"actual heartbeat pause");await Delay(.2);peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"actual pause resume",8);await Delay(.2);
   Mark("C_LostBall_Reset");await Receiver(0);await Delay(.25);
   drive.Input=default;drive.Input.Aim=Vector3.right;
   foreach(bool sprint in new[]{false,true}){
    Mark("B_AllDirections_"+(sprint?"Run":"Walk"));Seed(left,0,new Vector3(-6,0,0));drive.Input.Sprint=sprint;
    foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back,new Vector3(1,0,1).normalized,new Vector3(-1,0,-1).normalized,new Vector3(1,0,-1).normalized,new Vector3(-1,0,1).normalized}){drive.Input.Direction=d;await Delay(.35);}
   }
   drive.Input.Sprint=false;drive.Input.Crouch=true;Mark("B_CrouchMove_AllDirections");
   foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){drive.Input.Direction=d;await Delay(.35);}drive.Input.Direction=default;drive.Input.Crouch=false;
   foreach(bool crouch in new[]{false,true})foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High}){
    Mark("SetupQuick");await Pickup(0);Seed(left,0,new Vector3(-5,0,-2));drive.Input.Crouch=crouch;await Delay(.22);
    Mark("C_QuickRelease_"+kind+"_"+(crouch?"Crouch":"Stand"));ulong shot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,0);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"zero charge accepted without delayed animation event");await Delay(.55);
   }
   // D: a real reflected HIGH crossing the upper egg while clearing the low capsule.
   capture.TraceBall=true;foreach(var v in new[]{left.GetComponent<M1CharacterVisual>(),reader.GetComponent<M1CharacterVisual>()})v.ShowCapsuleWire=true;
   Mark("SetupD");drive.Input=default;drive.Input.Crouch=true;drive.Input.Aim=Vector3.right;await Pickup(1);Seed(left,0,new Vector3(-.75f,0,4.45f));Seed(right,1,new Vector3(1.1f,0,7));opponent.Input.Aim=new Vector3(-.4f,0,.916515f);await Delay(.25);
   Mark("HIGH_FullCrouch_D_Reflected_MeshVsCapsule");int hp=match.Snapshot.Left.Hp;peer.GetComponent<M0dBallState>().RequestThrow(opponent.Input.Aim,M0dShotKind.High,0);await Delay(.9);
   Check(match.Snapshot.Left.Hp==hp,"D reference does not add immunity or cosmetic damage");capture.TraceBall=false;
   Mark("LOW_Hit_Respawn_Regression");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);
   Mark("FallenHIGH_Hit_Respawn_Regression");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.High,true);
   capture.FrameAudit=null;UnityEngine.Object.Destroy(peerObject);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"penetration_results.txt"),results);Mark("Complete");
  }
 }
}
