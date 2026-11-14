using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DodgeDislodge.M1;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
namespace DodgeDislodge.Editor {
 [InitializeOnLoad] public static class AccessoryRefinementChecks {
  const string Pending="dd.accessory.refine.pending";static bool running;
  static AccessoryRefinementChecks(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/AccessoryRefine.request")){
    SessionState.SetString(Pending,File.ReadAllText("Temp/AccessoryRefine.request").Trim());File.Delete("Temp/AccessoryRefine.request");if(File.Exists("Temp/AccessoryRefine.import")){File.Delete("Temp/AccessoryRefine.import");TracksuitWaistChecks.ImportMale();}EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetString(Pending,"")!=""){running=true;Run();}
  }
  static async void Run(){
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);string stage=SessionState.GetString(Pending,"");
   try{await Task.Delay(1200);await M1MaleGameplayChecks.AccessoryRefinementGameplay(stage);File.AppendAllText("Temp/AccessoryRefine.result","COMPLETE "+stage+" scripted actual player / localhost\n");}
   catch(Exception e){File.AppendAllText("Temp/AccessoryRefine.result","FAIL "+e);Debug.LogException(e);}
   finally{if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();SessionState.SetString(Pending,"");running=false;EditorApplication.ExitPlaymode();}
  }
 }
 public static partial class M1MaleGameplayChecks {
  [Serializable] sealed class WaistReplayPose {public string[] names;public Vector3[] positions;public Quaternion[] rotations;public Vector3 rootPosition;public Quaternion rootRotation;}
  static void ReplayWaist(DodgeDislodge.M3.M3ModelVisual model,Camera camera,string folder){
   if(!File.Exists("Temp/OutfitPoses/paired_PairSecondHit_0027.json")||!AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Editor/AccessoryValidation/TracksuitBefore.asset")){Debug.Log("[Accessory evidence] Saved-pose comparison skipped: capture the before pose/mesh first.");return;}
   var pose=JsonUtility.FromJson<WaistReplayPose>(File.ReadAllText("Temp/OutfitPoses/paired_PairSecondHit_0027.json"));var saved=model.Capture();var cp=camera.transform.position;var cr=camera.transform.rotation;
   var shirt=model.Root.GetComponent<M1OutfitPresentation>().Shirt;var current=shirt.sharedMesh;
   try{
    camera.transform.position+=pose.rootPosition-model.Root.transform.position;
    model.Root.transform.SetPositionAndRotation(pose.rootPosition,pose.rootRotation);
    for(int i=0;i<pose.names.Length;i++){var bone=model.Bones.First(b=>b.name==pose.names[i]);bone.SetPositionAndRotation(model.Root.transform.TransformPoint(pose.positions[i]),model.Root.transform.rotation*pose.rotations[i]);}
    var accessory=model.Root.GetComponent<M1AccessoryPresentation>();string id=accessory.ActiveId;accessory.Apply(M1AccessoryCatalog.None);
    try{foreach(bool before in new[]{true,false}){
     shirt.sharedMesh=before?AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Editor/AccessoryValidation/TracksuitBefore.asset"):current;
     var target=RenderTexture.GetTemporary(1280,720,24);try{RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});LookdevFrameChecks.Save(target,folder+"/Replay_"+(before?"Before":"After")+"_None.png");}finally{RenderTexture.ReleaseTemporary(target);}
    }}finally{accessory.Apply(id);}
   }finally{shirt.sharedMesh=current;saved.Apply(model.Root.transform,model.Bones,0);camera.transform.SetPositionAndRotation(cp,cr);}
  }
  public static async Task AccessoryRefinementGameplay(string stage){
   string folder=Path.GetFullPath("Temp/AccessoryRefinement/"+stage);Directory.CreateDirectory(folder);File.WriteAllText(folder+"/pairs.txt","");M1MaleIntegrationTools.EvidenceOverride=folder;results.Clear();File.WriteAllText("Temp/AccessoryRefine.result","RUNNING "+stage+"\n");
   try{
    Warmup();await Setup(true);var own=left.GetComponent<M1CharacterVisual>();
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=true;capture.RemoteView=false;capture.RecordFrames=false;capture.CaptureEveryFrame=true;
    int pair=0;bool replayed=false;
    capture.FrameAudit=()=>{
     if(!capture.Case.Contains("Tracksuit_Ragdoll"))return;
     var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);if(model==null||!model.Root.activeInHierarchy)return;
     if(stage=="PairSecondHitFixed"&&!replayed){ReplayWaist(model,capture.SideCamera,folder);replayed=true;}
     string label="paired_"+stage+"_"+(pair++).ToString("D4");OutfitPoseAudit.Save(model.Root,label);
     var accessory=model.Root.GetComponent<M1AccessoryPresentation>();string selected=accessory.ActiveId;
     try{accessory.Apply(M1AccessoryCatalog.None);if(accessory.VisibleCount!=0)throw new Exception("None still visible");var target=RenderTexture.GetTemporary(1280,720,24);try{RenderPipeline.SubmitRenderRequest(capture.SideCamera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});LookdevFrameChecks.Save(target,folder+"/"+label+"_None.png");}finally{RenderTexture.ReleaseTemporary(target);}}
     finally{accessory.Apply(selected);}
     var cam=capture.SideCamera;var cameraPosition=cam.transform.position;var cameraRotation=cam.transform.rotation;
     try{
      var focus=cameraPosition+cam.transform.forward*5;var offset=cameraPosition-focus;offset.x=-offset.x;offset.z=-offset.z;cam.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));
      var target=RenderTexture.GetTemporary(1280,720,24);try{
       RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});LookdevFrameChecks.Save(target,folder+"/"+label+"_Opposite_Belt.png");
       accessory.Apply(M1AccessoryCatalog.None);RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});LookdevFrameChecks.Save(target,folder+"/"+label+"_Opposite_None.png");
      }finally{RenderTexture.ReleaseTemporary(target);}
     }finally{cam.transform.SetPositionAndRotation(cameraPosition,cameraRotation);accessory.Apply(selected);}
     File.AppendAllText(folder+"/pairs.txt",label+" "+Time.frameCount+"\n");
    };
    bool pairOnly=stage.StartsWith("Before")||stage.StartsWith("Pair");
    foreach(byte sex in (pairOnly?new byte[]{0}:new byte[]{0,1})){
     foreach(string style in (pairOnly?new[]{"champion_belt"}:new[]{"gold_chain","champion_belt","short_cape"})){
      string gender=sex==0?"male":"female";var data=M1AppearanceStore.Load();data.Character=sex;data.SetAccessory(sex,"accessory."+style+".v1");data.SetOutfit(sex,"outfit."+(pairOnly?"navy_tracksuit":"coral_hoodie")+"."+gender+".v1");data.SetHair(sex,sex==0?"hair.soft_mullet.brown.v1":"hair.double_bubble_braids.brown.v1");M1AppearanceStore.Save(data,out _);
      left.GetComponent<M0aCapsule>().SetCharacterChoice(sex);await Wait(()=>own.PresentedCharacter==sex,"refine sex applied");
      if(stage.StartsWith("PairSecondHit")){match.TryDebug(DodgeDislodge.M0b.M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.35);}
      Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,4));drive.Input=default;opponent.Input=default;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.3);
      capture.Side=true;capture.EvidenceSideYaw=0;capture.RecordFrames=true;
      if(!pairOnly){
       foreach(float angle in new[]{-90f,0f,90f,180f}){capture.EvidenceSideYaw=angle;Mark(stage+"_"+style+"_"+sex+"_View"+angle);await Delay(.45);}
       capture.EvidenceSideYaw=style=="short_cape"?0:45;Mark(stage+"_"+style+"_"+sex+"_Run_Crouch");drive.Input.Direction=Vector3.forward;drive.Input.Sprint=true;await Delay(.8);drive.Input=default;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);drive.Input.Crouch=true;await Delay(.7);drive.Input.Crouch=false;await Delay(.4);
      }
      capture.EvidenceSideYaw=0;Mark(stage+"_"+style+"_"+sex+"_Hold_Throw");await Pickup(0);drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.2);AimStart(false);await AimHold(false,.45f);Check(own.GripActive,"refit grip "+style+" / "+sex);
      var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);bool fired=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds);Check(fired,"refit release accepted");ulong shot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);ChargeFlag(false);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"refit actual throw");await Delay(.8);
      if(style=="champion_belt"&&sex==0){
       data.SetOutfit(0,"outfit.navy_tracksuit.male.v1");M1AppearanceStore.Save(data,out _);await Delay(.3);capture.EvidenceSideYaw=0;Mark(stage+"_Tracksuit_Ragdoll_Belt_None");match.TryDebug(DodgeDislodge.M0b.M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.3);
      }
      capture.RecordFrames=false;
     }
    }
    File.WriteAllLines(folder+"/results.txt",results);File.AppendAllLines("Temp/AccessoryRefine.result",results);
   }finally{if(capture){capture.FrameAudit=null;capture.StopCapture();}session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;}
  }
 }
}

