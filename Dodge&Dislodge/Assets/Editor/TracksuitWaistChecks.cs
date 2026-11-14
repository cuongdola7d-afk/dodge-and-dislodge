using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 // Opt-in evidence on the actual gameplay player. No animation sampling or gameplay changes.
 [InitializeOnLoad] public static class TracksuitWaistChecks {
  const string Pending="dd.tracksuit.waist.pending";static bool running;
  static TracksuitWaistChecks(){EditorApplication.update+=Tick;}
  public static void Batch(){EditorSceneManager.OpenScene("Assets/Scenes/M6bFrontend.unity");SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/TracksuitWaist.request")){
    File.Delete("Temp/TracksuitWaist.request");if(File.Exists("Temp/TracksuitWaist.import")){File.Delete("Temp/TracksuitWaist.import");ImportMale();}SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(Pending,false)){running=true;Run();}
  }
  static async void Run(){
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   try{await Task.Delay(1500);await M1MaleGameplayChecks.TracksuitWaistGameplay();File.AppendAllText("Temp/TracksuitWaist.result","COMPLETE scripted Play Mode / actual player / localhost\n");}
   catch(Exception e){File.AppendAllText("Temp/TracksuitWaist.result","FAIL "+e);Debug.LogException(e);}
   finally{if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();running=false;SessionState.SetBool(Pending,false);EditorApplication.ExitPlaymode();}
  }
  // Rebuild only the mesh actually referenced by the male Tracksuit catalog entry.
  public static void ImportMale(){
   const string folder="Assets/Art/Characters/Outfits/NavyTracksuit_v001";
   string path=folder+"/DD_NavyTracksuit_Male_v001.fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
   var source=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
   var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HairCosmeticTools.Male));
   try{
    var skin=source.GetComponentInChildren<SkinnedMeshRenderer>();var body=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));
    var mesh=UnityEngine.Object.Instantiate(skin.sharedMesh);var matrix=body.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;var normal=matrix.inverse.transpose;
    mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();
    var names=skin.bones.Select(b=>b.name).ToArray();mesh.bindposes=names.Select(n=>body.sharedMesh.bindposes[Array.FindIndex(body.bones,b=>b.name==n)]).ToArray();
    var item=Resources.Load<M1OutfitCatalog>("OutfitCatalog").Items.Single(i=>i.Id=="outfit.navy_tracksuit.male.v1");
    if(!names.SequenceEqual(item.Bones))throw new Exception("Bone order changed");
    if(mesh.boneWeights.Any(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f))throw new Exception("Missing weights");
    var target=item.Mesh;target.Clear();target.vertices=mesh.vertices;target.normals=mesh.normals;target.uv=mesh.uv;target.boneWeights=mesh.boneWeights;target.bindposes=mesh.bindposes;target.subMeshCount=mesh.subMeshCount;
    for(int sub=0;sub<mesh.subMeshCount;sub++)target.SetTriangles(mesh.GetTriangles(sub),sub);
    target.RecalculateBounds();target.UploadMeshData(false);EditorUtility.SetDirty(target);AssetDatabase.SaveAssets();
    Debug.Log("TRACKSUIT_WAIST_IMPORT vertices="+target.vertexCount+" triangles="+target.triangles.Length/3);UnityEngine.Object.DestroyImmediate(mesh);
   }finally{UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(model);}
  }
 }
 public static partial class M1MaleGameplayChecks {
  public static async Task TracksuitWaistGameplay(){
   string stage=File.Exists("Temp/TracksuitWaist.stage")?File.ReadAllText("Temp/TracksuitWaist.stage").Trim():"Before";
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/TracksuitWaist/"+stage);Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);results.Clear();
   File.WriteAllText("Temp/TracksuitWaist.result","RUNNING "+stage+"\n");
   try{
    Warmup();await Setup(true);var own=left.GetComponent<M1CharacterVisual>();
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    var data=M1AppearanceStore.Load();data.Character=0;data.SetOutfit(0,"outfit.navy_tracksuit.male.v1");M1AppearanceStore.Save(data,out _);left.GetComponent<M0aCapsule>().SetCharacterChoice(0);
    await Delay(.4);Check(own.PresentedCharacter==0,"actual male gameplay player");
    capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=true;capture.RemoteView=false;capture.RecordFrames=false;capture.CaptureEveryFrame=true;
    capture.FrameAudit=()=>{OutfitPoseAudit.Save(own.Character.gameObject,"waist_"+stage+"_"+Time.frameCount);};
    foreach(float angle in new[]{0f,180f,45f}){
     Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,4));drive.Input=default;opponent.Input=default;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.25);
     Check(own.Character.GetComponent<M1OutfitPresentation>().ActiveId=="outfit.navy_tracksuit.male.v1","male Tracksuit bound "+angle);
     await Pickup(0);drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.2);
     capture.EvidenceSideYaw=angle;Mark(stage+"_Side"+angle+"_Hold_Release_Lower");capture.RecordFrames=true;await Delay(.4);AimStart(false);await AimHold(false,.45f);
     Check(own.GripActive,"grip active "+angle);
     var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);
     bool fired=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds);Check(fired,"release "+angle);
     ulong shot=match.Snapshot.Ball.ShotId;left.SetAcceptedChargeFacing(Vector3.right);match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);ChargeFlag(false);
     await Wait(()=>match.Snapshot.Ball.ShotId>shot,"throw accepted "+angle);await Delay(1.1);capture.RecordFrames=false;
    }
    capture.EvidenceSideYaw=0;Mark(stage+"_Standing_Crouch_Stand");capture.RecordFrames=true;await Delay(.3);drive.Input.Crouch=true;await Delay(.8);drive.Input.Crouch=false;await Delay(.7);capture.RecordFrames=false;
    File.AppendAllLines("Temp/TracksuitWaist.result",results);
   }finally{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;}
  }
 }
}
