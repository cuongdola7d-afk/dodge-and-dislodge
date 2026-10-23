using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool ToyLook=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="toy-look";
  public static void RunToyLookBatch(){RunChargeAimBatch();}
  static void ToyRender(Camera camera,string path,List<double> times=null){
   var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var tex=new Texture2D(960,540,TextureFormat.RGB24,false);var previous=RenderTexture.active;
   try{var watch=System.Diagnostics.Stopwatch.StartNew();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();watch.Stop();times?.Add(watch.Elapsed.TotalMilliseconds);if(path!=null)File.WriteAllBytes(path,tex.EncodeToPNG());}
   finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
  }
  static void ToyPair(){
   string folder=Path.Combine(M1MaleIntegrationTools.Evidence,"Comparison");Directory.CreateDirectory(folder);
   var camera=new GameObject("TEST matched look camera").AddComponent<Camera>();camera.enabled=false;camera.CopyFrom(capture.GameplayCamera);camera.enabled=false;camera.cullingMask&=~(1<<31);camera.cullingMask&=~(1<<28);
   var v=left.GetComponent<M1CharacterVisual>();var skins=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true);var meshes=skins.Select(s=>s.sharedMesh).ToArray();var original=skins.Select(s=>s.sharedMaterials).ToArray();
   var perf=new List<string>{"Synchronous camera submit + GPU readback wall time, 960x540, same frozen live Play Mode pose. 4 warmups + 16 samples each. PNG encoding excluded. NOT game FPS or isolated GPU time.","GPU="+SystemInfo.graphicsDeviceName+" API="+SystemInfo.graphicsDeviceType};
   foreach(bool close in new[]{false,true}){
    if(close){var focus=left.PresentationFeet+Vector3.up;camera.orthographic=true;camera.orthographicSize=1.25f;var offset=new Vector3(3,1.2f,-4);camera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));}
    foreach(int mode in new[]{0,1,2}){
     M1ToyLook.SetTrial(mode>0,mode==2);for(int i=0;i<4;i++)ToyRender(camera,null);
     string name=(close?"Close":"Gameplay")+"_"+(mode==0?"Before":mode==1?"MaterialsOnly":"After");ToyRender(camera,Path.Combine(folder,name+".png"));
     var samples=new List<double>();for(int i=0;i<16;i++)ToyRender(camera,null,samples);samples.Sort();perf.Add($"{name}: median_ms={samples[8]:F3} p95_ms={samples[15]:F3} samples=16");
     Check(skins.Select((s,i)=>s.sharedMesh==meshes[i]).All(x=>x),"look switch preserves mesh references "+name);
    }
   }
   M1ToyLook.SetTrial(false,false);Check(skins.Select((s,i)=>s.sharedMaterials.SequenceEqual(original[i])).All(x=>x),"original materials restored exactly");
   M1ToyLook.SetTrial(true,true);Check(skins.SelectMany(s=>s.sharedMaterials).Where(m=>m.name.Contains("DD_MAT")).All(m=>M1ToyLook.Settings.Trial.Contains(m)),"male uses separate trial materials");
   for(int i=0;i<M1ToyLook.Settings.Originals.Length;i++)Check(M1ToyLook.Settings.Originals[i].GetColor("_BaseColor")==M1ToyLook.Settings.Trial[i].GetColor("_BaseColor"),"base palette unchanged "+M1ToyLook.Settings.Originals[i].name);
   File.WriteAllLines(Path.Combine(folder,"render_cost.txt"),perf);UnityEngine.Object.Destroy(camera.gameObject);
  }
  static async Task ToyLookSuite(){
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   M1ToyLook.SetTrial(false,false);drive.Input=default;drive.Input.Aim=new Vector3(.4f,0,-1).normalized;Seed(left,0,new Vector3(-3,0,0));await Delay(.3);
   bool paired=false;capture.FrameAudit=()=>{if(paired)return;paired=true;ToyPair();};Mark("Toy_Comparison_SamePose");await Wait(()=>paired,"matched frame comparison");capture.FrameAudit=null;
   await Delay(.2);
   foreach(bool side in new[]{false,true}){
    capture.Side=side;drive.Input=default;drive.Input.Aim=new Vector3(.4f,0,-1).normalized;Seed(left,0,new Vector3(-3,0,0));Mark("Toy_Idle");await Delay(1);
    Mark("Toy_Walk");drive.Input.Direction=Vector3.forward;await Delay(1.2);drive.Input.Direction=default;
    Mark("Toy_Crouch");drive.Input.Crouch=true;await Delay(.8);drive.Input.Crouch=false;await Delay(.4);
    await Pickup(0);await Delay(.2);Mark("Toy_ChargeMove");AimStart(true);drive.Input.Direction=Vector3.forward;await AimHold(true,1.2f);drive.Input.Direction=default;
    Mark("Toy_ChargeCrouch");drive.Input.Crouch=true;await AimHold(true,.65f);AimStop();drive.Input.Crouch=false;await Delay(.25);
    Mark("Toy_Hit_Ragdoll_Recover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.6);
   }
   Check(left.GetComponent<M1CharacterVisual>().Character.GetComponent<M1ToyLookBinding>(),"male live appearance retains trial after recover");
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"toy_results.txt"),results);Mark("Complete");
  }
 }
}
