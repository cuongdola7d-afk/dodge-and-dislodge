using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 public static class GraphicsRefinementChecks {
  const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
  static string Phase=>DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-refine","before");
  static string Folder=>Path.GetFullPath("../Evidence/"+Phase+"_menu");
  static async Task Delay(double n){double end=Time.realtimeSinceStartupAsDouble+n;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static object Field(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
  static void Write(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
  public static void Begin(){Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorApplication.playModeStateChanged+=Entered;EditorApplication.EnterPlaymode();}
  static async void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;try{await Run();Debug.Log("REFINEMENT_MENU_PASS "+Phase);EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
  static void Snapshot(RenderTexture target,string file){var old=RenderTexture.active;RenderTexture.active=target;var tex=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Folder,file+".png"),tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=old;}
  static void Force(M6aLobbyPreview preview){Write(preview,"next",0d);preview.Tick(0);}
  static async Task Run(){
   await Delay(2);var ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();ui.enabled=false;
   var preview=(M6aLobbyPreview)Field(ui,"mainPreview");var slot=((Array)Field(preview,"slots")).GetValue(0);var camera=(Camera)Field(preview,"camera");
   var panel=ui.GetComponent<UIDocument>().panelSettings;var output=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);output.Create();panel.targetTexture=output;
   var recorder=new GameObject("Graphics refinement live UI evidence").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=output;recorder.Camera=Camera.main;recorder.Folder=Folder;
   var notes=new List<string>();
   foreach(bool high in new[]{false,true}){
    M6bGraphics.Instance.SetQuality(high,false);await Delay(.2);
    foreach(byte sex in new byte[]{0,1})foreach(string id in new[]{"hair.default",M1HairPresentation.IvyId}){
     if(Phase=="probe"&&(sex!=0||id!="hair.default"))continue;
     string tag=(high?"High":"Low")+"_"+sex+"_"+(id=="hair.default"?"Default":"Ivy");M1HairPresentation.OverrideId=id;
     preview.SetPlayer(0,null,sex,true);preview.SetPlayer(0,"main-local",sex,false);preview.SetVisible(true);
     for(int i=0;i<60;i++)preview.Tick(1f/60);Force(preview);await Delay(.15);
     var model=(GameObject)Field(slot,"Model");var h=model.GetComponent<M1HairPresentation>();
     if(h.ActiveChoiceCount!=1)throw new Exception("hair overlap "+tag);
     Snapshot((RenderTexture)Field(slot,"Target"),tag+"_Raw");Snapshot(output,tag+"_UI");
     notes.Add(tag+" pipeline="+QualitySettings.renderPipeline.name+" camera="+camera.transform.position+" shadows="+camera.GetUniversalAdditionalCameraData().renderShadows+" post="+camera.GetUniversalAdditionalCameraData().renderPostProcessing+" AA="+camera.allowMSAA+" hair="+h.ActiveId);
     foreach(var r in model.GetComponentsInChildren<Renderer>())notes.Add(r.name+" "+string.Join(";",r.sharedMaterials.Select(m=>m.name+"/"+m.shader.name+"/smooth="+(m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):0))));
     if(Phase!="after"&&sex==0&&id=="hair.default")Probe(preview,slot,camera,high,tag);
     if(high&&Phase!="probe"){recorder.Record=true;double end=Time.realtimeSinceStartupAsDouble+(Phase=="before"?1.5:4.5);while(Time.realtimeSinceStartupAsDouble<end){preview.Tick(Time.unscaledDeltaTime);await Task.Yield();}recorder.Record=false;}
    }
   }
   if(Phase=="after")await Lifecycle(ui,preview,notes);
   File.WriteAllLines(Path.Combine(Folder,"audit.txt"),notes);UnityEngine.Object.Destroy(recorder.gameObject);await Delay(.1);
  }
  static async Task Lifecycle(M6aFrontend ui,M6aLobbyPreview main,List<string> notes){
   main.SetVisible(false);var hosts=new VisualElement();foreach(string id in new[]{"left-portrait","right-portrait"})hosts.Add(new VisualElement{name=id});ui.Root.Add(hosts);
   int count=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
   int shadowMaterials=Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name=="Lobby shared soft foot shadow");
   for(int repeat=0;repeat<3;repeat++){
    using(var lobby=new M6aLobbyPreview(Resources.Load<M6aLobbyStyle>("RoomLobbyStyle"),hosts)){
     lobby.SetPlayer(0,"graphics-male",0,false);lobby.SetPlayer(1,"graphics-female",1,false);lobby.SetVisible(true);
     foreach(bool high in new[]{false,true}){
      M6bGraphics.Instance.SetQuality(high,false);M1HairPresentation.OverrideId=repeat%2==0?M1HairPresentation.IvyId:"hair.default";
      for(int i=0;i<120;i++)lobby.Tick(1f/30);Force(lobby);
      var slots=(Array)Field(lobby,"slots");
      foreach(var s in slots){var model=(GameObject)Field(s,"Model");var hair=model.GetComponent<M1HairPresentation>();bool attached=hair.ActiveRenderer is SkinnedMeshRenderer skin?skin.bones.Contains(hair.Head):hair.ActiveRenderer.transform.parent==hair.Head;if(hair.ActiveChoiceCount!=1||!attached)throw new Exception("Lobby hair attachment");
       var renderers=(Renderer[])Field(s,"Renderers");var originals=(Material[][])Field(s,"BaseMaterials");
       for(int j=0;j<renderers.Length;j++){var materials=renderers[j].sharedMaterials;for(int k=0;k<materials.Length;k++)if(materials[k]!=M6bGraphics.Resolve(originals[j][k]))throw new Exception("Lobby stale quality material");}
      }
      if(repeat==0){int j=0;foreach(var s in slots)Snapshot((RenderTexture)Field(s,"Target"),"Lobby_"+(high?"High":"Low")+"_"+j++);}
     }
     lobby.SetVisible(false);lobby.SetVisible(true);Force(lobby);
    }
    await Delay(.1);
    if(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length!=count)throw new Exception("Preview renderer lifetime leak");
    if(Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name=="Lobby shared soft foot shadow")!=shadowMaterials)throw new Exception("Preview shadow material lifetime leak");
   }
   hosts.RemoveFromHierarchy();main.SetVisible(true);Force(main);notes.Add("Lifecycle: 3 Lobby create/dispose, male/female Low/High material references, single attached hair, hide/show and renderer count stable. Scripted Play Mode, not physical input.");
  }
  static void Probe(M6aLobbyPreview preview,object slot,Camera camera,bool high,string tag){
   var target=(RenderTexture)Field(slot,"Target");var model=(GameObject)Field(slot,"Model");var shadow=(GameObject)Field(slot,"Shadow");
   var h=model.GetComponent<M1HairPresentation>();h.Apply("hair.default",false);
   // Hide only hair renderer after Tick's state refresh, then render the exact camera directly.
   var rs=(Renderer[])Field(slot,"Renderers");var lights=((GameObject)Field(preview,"stage")).GetComponentsInChildren<Light>(true);
   // The regular synchronous path is used for every probe; no altered screenshot compositor.
   Color old=camera.backgroundColor;camera.backgroundColor=new Color(.6f,.6f,.6f,1);Force(preview);Snapshot(target,tag+"_OpaqueClear");camera.backgroundColor=old;
   var originals=rs.Select(r=>r.sharedMaterials).ToArray();var replacements=new List<Material>();
   for(int i=0;i<rs.Length;i++){if(rs[i].name.Contains("shadow"))continue;rs[i].sharedMaterials=originals[i].Select(m=>{var n=new Material(Shader.Find("Universal Render Pipeline/Unlit"));n.SetColor("_BaseColor",m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white);replacements.Add(n);return n;}).ToArray();}
   Force(preview);Snapshot(target,tag+"_Unlit");for(int i=0;i<rs.Length;i++)rs[i].sharedMaterials=originals[i];foreach(var m in replacements)UnityEngine.Object.Destroy(m);
   var pos=model.transform.position;var shadowPos=shadow.transform.position;model.transform.position=Vector3.zero;shadow.transform.position=Vector3.zero;Force(preview);Snapshot(target,tag+"_NearOrigin");model.transform.position=pos;shadow.transform.position=shadowPos;
   var pipe=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;var serialized=new SerializedObject(pipe);var list=serialized.FindProperty("m_RendererDataList");var data=list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
   var states=data.rendererFeatures.Select(f=>f.isActive).ToArray();for(int i=0;i<data.rendererFeatures.Count;i++)data.rendererFeatures[i].SetActive(false);Force(preview);Snapshot(target,tag+"_NoFeatures");for(int i=0;i<data.rendererFeatures.Count;i++)data.rendererFeatures[i].SetActive(states[i]);
   var fill=(Light)Field(preview,"fill");var rotation=fill.transform.rotation;float power=fill.intensity;
   fill.transform.rotation=Quaternion.Euler(-18,-145,0);fill.intensity=.65f;Force(preview);Snapshot(target,tag+"_BounceFill");fill.transform.rotation=rotation;fill.intensity=power;
   var probe=RenderSettings.ambientProbe;var sh=new SphericalHarmonicsL2();sh.AddAmbientLight(new Color(.25f,.25f,.25f));RenderSettings.ambientProbe=sh;Force(preview);Snapshot(target,tag+"_AmbientProbe");RenderSettings.ambientProbe=probe;
   Force(preview);
  }
 }
}
