using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
namespace DodgeDislodge.Editor {
 public static class HairCosmeticChecks {
  const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
  static string Folder=>Path.GetFullPath("../Evidence/HairMenu");
  static async Task Delay(double seconds){double end=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Check(bool ok,string text){if(!ok)throw new Exception(text);Debug.Log("HAIR_CHECK_PASS "+text);}
  public static void Begin(){EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorApplication.playModeStateChanged+=Entered;EditorApplication.EnterPlaymode();}
  public static void PrepareAndBegin(){HairCosmeticTools.Prepare();Begin();}
  static async void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;
   try{await Run();Debug.Log("HAIR_MENU_PASS");EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
  static async Task Run(){
   Directory.CreateDirectory(Folder);await Delay(2);
   var ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();var doc=ui.GetComponent<UIDocument>();
   var panel=doc.panelSettings;var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();panel.targetTexture=rt;
   var recorder=new GameObject("Hair evidence recorder").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=rt;recorder.Camera=Camera.main;recorder.Folder=Folder;
   var settings=Resources.Load<M1CharacterTestSettings>("CharacterTestSettings");
   foreach(byte sex in new byte[]{0,1}){
    settings.LocalCharacter=(M1CharacterChoice)sex;M1HairPresentation.OverrideId="hair.default";await Delay(.5);recorder.Record=true;await Delay(1.2);
    M1HairPresentation.OverrideId=M1HairPresentation.IvyId;await Delay(1.5);recorder.Record=false;
    var model=UnityEngine.Object.FindObjectsByType<M1HairPresentation>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(h=>h.name.StartsWith("Lobby visual"));
    Check(model.ActiveChoiceCount==1&&model.ActiveId==M1HairPresentation.IvyId,"Main one Ivy choice sex="+sex);
    var mesh=model.ActiveRenderer.GetComponent<MeshFilter>().sharedMesh;var material=model.ActiveRenderer.sharedMaterial;int renderers=model.GetComponentsInChildren<Renderer>(true).Length;
    var transform=model.ActiveRenderer.transform;Vector3 position=transform.localPosition;Quaternion rotation=transform.localRotation;
    for(int i=0;i<40;i++){M1HairPresentation.OverrideId=i%2==0?"bad.id":M1HairPresentation.IvyId;await Delay(.015);Check(model.ActiveChoiceCount==1,"switch keeps one hair");}
    Check(model.ActiveRenderer.GetComponent<MeshFilter>().sharedMesh==mesh&&model.ActiveRenderer.sharedMaterial==material&&model.GetComponentsInChildren<Renderer>(true).Length==renderers,"switch reuses mesh/material/objects");
    Check(transform.parent==model.Head&&transform.localPosition==position&&transform.localRotation==rotation,"head-local attachment invariant");
    var preview=(M6aLobbyPreview)typeof(M6aFrontend).GetField("mainPreview",F).GetValue(ui);
    preview.SetVisible(false);await Delay(.1);preview.SetVisible(true);await Delay(.2);Check(model.ActiveChoiceCount==1,"Main hide/show retains hair");
   }
   M1HairPresentation.OverrideId=M1HairPresentation.IvyId;
   // Exercise the real Room Lobby renderer/gesture path without inventing network membership.
   var hosts=new VisualElement();foreach(string id in new[]{"left-portrait","right-portrait"}){var h=new VisualElement{name=id};h.style.width=320;h.style.height=400;hosts.Add(h);}ui.Root.Add(hosts);
   var lobby=new M6aLobbyPreview(Resources.Load<M6aLobbyStyle>("RoomLobbyStyle"),hosts);
   try{lobby.SetPlayer(0,"test-male",0,false);lobby.SetPlayer(1,"test-female",1,false);lobby.SetVisible(true);
    for(int i=0;i<600;i++)lobby.Tick(.05f);
    foreach(var h in UnityEngine.Object.FindObjectsByType<M1HairPresentation>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(h.name.StartsWith("Lobby visual"))Check(h.ActiveChoiceCount==1&&h.ActiveRenderer.transform.parent==h.Head,"Lobby gesture hair remains attached");
    lobby.SetVisible(false);lobby.SetVisible(true);lobby.Tick(.02f);
   }finally{lobby.Dispose();hosts.RemoveFromHierarchy();}
   Thumbnails();UnityEngine.Object.Destroy(recorder.gameObject);await Delay(.1);
  }
  static void Thumbnails(){
   string folder=HairCosmeticTools.Folder+"/Thumbnails";Directory.CreateDirectory(folder);
   var camera=new GameObject("Hair thumbnail camera").AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=.61f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.94f,.91f,.84f);camera.cullingMask=1<<26;camera.nearClipPlane=.01f;camera.farClipPlane=10;
   camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
   Vector3 origin=new Vector3(20000,0,0);camera.transform.position=origin+new Vector3(0,1.65f,4);camera.transform.rotation=Quaternion.identity;camera.transform.LookAt(origin+new Vector3(0,1.65f,0));
   var light=new GameObject("Hair thumbnail key").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(35,-35,0);light.intensity=1.4f;light.cullingMask=1<<26;light.shadows=LightShadows.Soft;
   var target=new RenderTexture(512,512,24);target.Create();var read=new Texture2D(512,512,TextureFormat.RGB24,false);
   try{foreach(byte sex in new byte[]{0,1}){
    var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(sex==0?HairCosmeticTools.Male:HairCosmeticTools.Female));go.transform.position=origin;
    try {var binding=M1HairPresentation.Ensure(go,sex);M1ToyLook.Attach(go);foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=26;
     foreach(string id in new[]{"hair.default",M1HairPresentation.IvyId}){
      binding.Apply(id,true);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
      var old=RenderTexture.active;RenderTexture.active=target;read.ReadPixels(new Rect(0,0,512,512),0,0);read.Apply();RenderTexture.active=old;
      File.WriteAllBytes(folder+"/"+(sex==0?"Male":"Female")+"_"+(id=="hair.default"?"Default":"IvyLeague")+".png",read.EncodeToPNG());
     }
    }finally{UnityEngine.Object.DestroyImmediate(go);}
   }}finally{UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(light.gameObject);target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(read);}
   AssetDatabase.Refresh();
  }
 }
}
