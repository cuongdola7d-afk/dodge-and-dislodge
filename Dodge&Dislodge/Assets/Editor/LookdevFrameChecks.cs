using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static class LookdevFrameChecks {
  const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Phase=>DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-lookdev","before");
  public static string Folder=>Path.GetFullPath("../Evidence/"+Phase);
  static object Field(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
  static async Task Delay(float n){double end=Time.realtimeSinceStartupAsDouble+n;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  public static M6bGraphicsRefinement Swap(M6bGraphicsRefinement settings){var graphics=M6bGraphics.Instance;var old=graphics.Refinement;typeof(M6bGraphics).GetField("<Refinement>k__BackingField",F).SetValue(graphics,settings);graphics.SetQuality(graphics.High,false);return old;}
  public static M6bGraphicsRefinement Baseline=>AssetDatabase.LoadAssetAtPath<M6bGraphicsRefinement>("Assets/Art/Graphics/Lookdev_v002/Refinement_v001_Baseline.asset");
  public static void Main(){Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorApplication.playModeStateChanged+=Entered;EditorApplication.EnterPlaymode();}
  static async void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;try{await Run();Debug.Log("LOOKDEV_MAIN_PASS");EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
  public static RenderTexture Target(){var r=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);r.Create();return r;}
  public static void Save(RenderTexture rt,string path){var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prev;}
  public static void Composite(Camera camera,RenderTexture ui,string path){
   var world=Target();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=world});var prev=RenderTexture.active;
   var a=new Texture2D(1920,1080,TextureFormat.RGBA32,false);var b=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
   RenderTexture.active=world;a.ReadPixels(new Rect(0,0,1920,1080),0,0);a.Apply();RenderTexture.active=ui;b.ReadPixels(new Rect(0,0,1920,1080),0,0);b.Apply();var pixels=a.GetPixels32();var overlay=b.GetPixels32();
   for(int i=0;i<pixels.Length;i++){int inv=255-overlay[i].a;pixels[i]=new Color32((byte)Mathf.Min(255,overlay[i].r+pixels[i].r*inv/255),(byte)Mathf.Min(255,overlay[i].g+pixels[i].g*inv/255),(byte)Mathf.Min(255,overlay[i].b+pixels[i].b*inv/255),255);}
   a.SetPixels32(pixels);a.Apply();File.WriteAllBytes(path,a.EncodeToPNG());RenderTexture.active=prev;UnityEngine.Object.Destroy(a);UnityEngine.Object.Destroy(b);world.Release();UnityEngine.Object.Destroy(world);
  }
  static async Task Run(){
   await Delay(2);if(Phase=="sun")M6bGraphics.Instance.Refinement.PreviewOwnSun=true;M6bGraphics.Instance.SetQuality(true,false);var ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();ui.enabled=false;var preview=(M6aLobbyPreview)Field(ui,"mainPreview");
   var panel=ui.GetComponent<UIDocument>().panelSettings;var output=Target();panel.targetTexture=output;Camera.main.aspect=16f/9;
   M1HairPresentation.OverrideId="hair.default";preview.SetPlayer(0,null,0,true);preview.SetPlayer(0,"main-local",0,false);preview.SetVisible(true);
   for(int i=0;i<60;i++)preview.Tick(1f/60);typeof(M6aLobbyPreview).GetField("next",F).SetValue(preview,0d);preview.Tick(0);await Delay(.25f);
   Composite(Camera.main,output,Path.Combine(Folder,"Main.png"));
   var cam=(Camera)Field(preview,"camera");var slot=((Array)Field(preview,"slots")).GetValue(0);Save((RenderTexture)Field(slot,"Target"),Path.Combine(Folder,"Main_Raw.png"));
   File.WriteAllText(Path.Combine(Folder,"main_config.txt"),"High / "+QualitySettings.renderPipeline.name+"; camera="+cam.transform.position+" rotation="+cam.transform.eulerAngles+" ortho="+cam.orthographicSize+"; pose: main-local, 60 x 1/60s; sun="+(RenderSettings.sun?RenderSettings.sun.name:"null")+"; preview RT="+((RenderTexture)Field(slot,"Target")).width+"x"+((RenderTexture)Field(slot,"Target")).height);
   if(Phase=="after"){
    var current=Swap(Baseline);typeof(M6aLobbyPreview).GetField("next",F).SetValue(preview,0d);preview.Tick(0);await Delay(.25f);Composite(Camera.main,output,Path.Combine(Folder,"Main_BeforeMatched.png"));Swap(current);
   }
  }
 }
}
