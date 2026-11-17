using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
 // HUD portrait BASE images: one per selectable hair style per sex, the starting point for hand/AI paint-overs.
 //   Temp/PortraitBase.request (any content) -> Temp/PortraitBase.result
 //   Output: <PortraitRoot>/base/<hairId>.png  (1024x1024, flat magenta #FF00FF, never overwritten: existing files are skipped)
 // Play Mode scripted in the saved M6bFrontend scene. The model is dressed by a private M6aLobbyPreview instance in
 // Character mode (default outfit, no accessory, hair from the catalog, idle pose at t=0, eyes open) - the preview class
 // itself is unchanged. This tool renders that model with its OWN camera and lights; the lights copy the Character-screen
 // preview lighting (GraphicsRefinement Preview* values, mirrored key) so the look matches the in-game preview.
 // Framing is identical for every image: the head (vertices skinned >98% to the Head bone) is the same size and position
 // for both sexes; the tallest hair of the catalog leaves TopMargin of the frame free; the frame bottom cuts the neck.
 // No asset, scene or project setting is written. Rendered at 2048 and box-filtered to 1024 (soft edges for chroma key).
 public static class PortraitBaseTools {
  public const string PortraitRoot="F:/Dodge&Dislodge/DodgeDislodge_Art/Portraits";
  const string Request="Temp/PortraitBase.request",Result="Temp/PortraitBase.result",Pending="dd.portraitbase.pending";
  const int Size=1024,Render=2048;
  public const float Yaw=27,HeadFraction=.70f,TopMargin=.12f,ChinDrop=.12f;
  static readonly Color Magenta=new Color(1,0,1,1);
  static bool running;static readonly List<string> log=new List<string>();
  [InitializeOnLoadMethod]static void Hook(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(Request)){
    File.Delete(Request);var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(Result,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+"; nothing was run\n");return;}
    File.WriteAllText(Result,"ENTERING PLAY MODE\n");SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);running=true;Run();}
  }
  static void Note(string s){log.Add(s);File.WriteAllText(Result,"RUNNING\n"+string.Join("\n",log)+"\n");}
  const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  static object Field(object o,string name)=>o.GetType().GetField(name,F).GetValue(o);
  sealed class Shot{public byte Sex;public string Hair;public float HeadTop,HeadBottom,HeadX,HairTop;}
  static async void Run(){
   log.Clear();string outcome;M6aLobbyPreview preview=null;Camera camera=null;var lights=new List<Light>();int written=0,skipped=0;
   var mode=RenderSettings.ambientMode;var sky=RenderSettings.ambientSkyColor;var equator=RenderSettings.ambientEquatorColor;var ground=RenderSettings.ambientGroundColor;
   var reflectionMode=RenderSettings.defaultReflectionMode;var reflection=RenderSettings.customReflection;float strength=RenderSettings.reflectionIntensity;var sun=RenderSettings.sun;
   try{
    double deadline=Time.realtimeSinceStartupAsDouble+20;
    while(true){var ui=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();if(ui&&ui.Current==M6aFrontend.View.Main)break;if(Time.realtimeSinceStartupAsDouble>deadline)throw new Exception("M6bFrontend Main not shown within 20 s");await Task.Yield();}
    var graphics=M6bGraphics.Instance;Note("quality="+(graphics?(graphics.High?"High":"Low"):"unmanaged")+" refinement="+(M6bGraphics.ActiveRefinement?M6bGraphics.ActiveRefinement.name:"none"));
    var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
    var root=new VisualElement();root.Add(new VisualElement{name="character-preview"});
    preview=new M6aLobbyPreview(style,root,false,true);preview.SetVisible(true);
    var shots=new List<Shot>();
    foreach(byte sex in new byte[]{0,1})foreach(var item in catalog.Items.Where(i=>i.CharacterSelectable&&(sex==1?i.Female:i.Male)))shots.Add(new Shot{Sex=sex,Hair=item.Id});
    Note("hair styles: "+string.Join(", ",shots.Select(s=>(s.Sex==1?"F ":"M ")+s.Hair)));
    camera=new GameObject("Portrait base camera (temporary)").AddComponent<Camera>();camera.enabled=false;camera.cameraType=CameraType.Preview;
    camera.orthographic=true;camera.nearClipPlane=.1f;camera.farClipPlane=12;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Magenta;
    camera.allowHDR=false;camera.allowMSAA=false;camera.cullingMask=1<<27;
    var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;data.requiresColorOption=data.requiresDepthOption=CameraOverrideOption.Off;
    Light MakeLight(string name){var l=new GameObject(name).AddComponent<Light>();l.type=LightType.Directional;l.shadows=LightShadows.None;l.GetUniversalAdditionalLightData().renderingLayers=128;l.renderingLayerMask=128;l.cullingMask=1<<27;l.enabled=false;lights.Add(l);return l;}
    Light key=MakeLight("Portrait key"),fill=MakeLight("Portrait fill"),rim=MakeLight("Portrait rim"),bounce=MakeLight("Portrait bounce");
    // Pass 1 measures, pass 2 renders with one shared framing.
    GameObject Dress(Shot s){
     preview.SetPlayer(0,"portrait-base",s.Sex,false,s.Hair,M1OutfitCatalog.Default(s.Sex),M1AccessoryCatalog.None);
     var slot=((Array)Field(preview,"slots")).GetValue(0);var model=(GameObject)Field(slot,"Model");
     var renderers=(Renderer[])Field(slot,"Renderers");var baseMaterials=(Material[][])Field(slot,"BaseMaterials");
     for(int i=0;i<renderers.Length;i++)renderers[i].sharedMaterials=baseMaterials[i].Select(m=>M6bGraphics.Resolve(M6bGraphics.Unresolve(m))).ToArray();
     foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=27;
     var eyes=(SkinnedMeshRenderer)Field(slot,"Eyes");int blink=(int)Field(slot,"Blink");if(eyes&&blink>=0)eyes.SetBlendShapeWeight(blink,0);
     return model;
    }
    void Aim(GameObject model,Vector3 target){
     var rot=Quaternion.Euler(0,Yaw,0);camera.transform.position=target+rot*new Vector3(0,.15f,5);camera.transform.LookAt(target);
     // Face must point to the viewer's RIGHT; mirror the yaw if this rig faces the other way.
     if(camera.transform.InverseTransformDirection(model.transform.forward).x<0){rot=Quaternion.Euler(0,-Yaw,0);camera.transform.position=target+rot*new Vector3(0,.15f,5);camera.transform.LookAt(target);}
    }
    List<Vector3> HeadPoints(GameObject model){
     var slot=((Array)Field(preview,"slots")).GetValue(0);var body=(SkinnedMeshRenderer)Field(slot,"Eyes");var head=(Transform)Field(slot,"Head");
     if(!body||!head)throw new Exception("body/head bone not found");
     var mesh=new Mesh();body.BakeMesh(mesh);var v=mesh.vertices;var w=body.sharedMesh.boneWeights;int h=Array.IndexOf(body.bones,head);var points=new List<Vector3>();
     for(int i=0;i<v.Length&&i<w.Length;i++){var b=w[i];float a=(b.boneIndex0==h?b.weight0:0)+(b.boneIndex1==h?b.weight1:0)+(b.boneIndex2==h?b.weight2:0)+(b.boneIndex3==h?b.weight3:0);if(a>.98f)points.Add(body.transform.TransformPoint(v[i]));}
     // The round character has no separate neck: head + body skin to the Head bone. The portrait head runs from the top of
     // that region down to the chin = bottom of the face-material submesh plus ChinDrop of the face height.
     float faceMin=float.PositiveInfinity,faceMax=float.NegativeInfinity;var materials=body.sharedMaterials;
     for(int sub=0;sub<mesh.subMeshCount&&sub<materials.Length;sub++){
      var source=M6bGraphics.Unresolve(materials[sub]);string name=(source?source.name:"")+"|"+(materials[sub]?materials[sub].name:"");
      if(name.IndexOf("Face",StringComparison.OrdinalIgnoreCase)<0)continue;
      foreach(int i in mesh.GetTriangles(sub)){float y=body.transform.TransformPoint(v[i]).y;faceMin=Mathf.Min(faceMin,y);faceMax=Mathf.Max(faceMax,y);}
     }
     UnityEngine.Object.DestroyImmediate(mesh);if(points.Count==0)throw new Exception("no head-bone vertices");
     if(float.IsInfinity(faceMin))throw new Exception("face submesh not found on "+body.name+" ("+string.Join(",",materials.Select(m=>m?m.name:"null"))+")");
     float chin=faceMin-ChinDrop*(faceMax-faceMin);points=points.Where(p=>p.y>=chin).ToList();
     points.Add(new Vector3(points.Aggregate(Vector3.zero,(a,p)=>a+p).x/points.Count,chin,points.Aggregate(Vector3.zero,(a,p)=>a+p).z/points.Count));
     return points;
    }
    float HairTop(GameObject model){
     var slot=((Array)Field(preview,"slots")).GetValue(0);var hair=(M1HairPresentation)Field(slot,"Hair");var r=hair?hair.ActiveRenderer:null;float top=float.NegativeInfinity;if(!r)return top;
     Vector3[] v;Matrix4x4 m=r.transform.localToWorldMatrix;
     if(r is SkinnedMeshRenderer skin){var mesh=new Mesh();skin.BakeMesh(mesh);v=mesh.vertices;UnityEngine.Object.DestroyImmediate(mesh);}else v=r.GetComponent<MeshFilter>().sharedMesh.vertices;
     foreach(var p in v)top=Mathf.Max(top,camera.transform.InverseTransformPoint(m.MultiplyPoint3x4(p)).y);return top;
    }
    foreach(var s in shots){
     var model=Dress(s);await Task.Yield();await Task.Yield();
     var points=HeadPoints(model);var center=points.Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count;Aim(model,center);
     var view=points.Select(p=>camera.transform.InverseTransformPoint(p)).ToList();
     s.HeadTop=view.Max(p=>p.y);s.HeadBottom=view.Min(p=>p.y);s.HeadX=(view.Max(p=>p.x)+view.Min(p=>p.x))*.5f;s.HairTop=Mathf.Max(HairTop(model),s.HeadTop);
     Note("measure "+s.Hair+": head height "+(s.HeadTop-s.HeadBottom).ToString("F3")+" m, hair above head "+((s.HairTop-s.HeadTop)/(s.HeadTop-s.HeadBottom)).ToString("F2")+" x head");
    }
    float over=shots.Max(s=>(s.HairTop-s.HeadTop)/(s.HeadTop-s.HeadBottom));
    float headFraction=Mathf.Min(HeadFraction,(1-TopMargin-.06f)/(1+over)); // keep >= 6% of neck below the head
    float headTopFromTop=TopMargin+over*headFraction;
    Note("framing: head "+(headFraction*100).ToString("F0")+"% of height, head top at "+(headTopFromTop*100).ToString("F1")+"% from the top, tallest hair at "+(TopMargin*100).ToString("F0")+"%, yaw "+Yaw+" deg (face to the viewer's right)");
    Directory.CreateDirectory(PortraitRoot+"/base");Directory.CreateDirectory(PortraitRoot+"/ai");
    var target=new RenderTexture(Render,Render,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=1};target.Create();
    var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};var manifest=new List<string>();
    foreach(var s in shots){
     string path=PortraitRoot+"/base/"+s.Hair+".png";if(File.Exists(path)){skipped++;Note("SKIPPED "+s.Hair+": base image exists (never overwritten)");continue;}
     var model=Dress(s);await Task.Yield();await Task.Yield();
     var points=HeadPoints(model);var center=points.Aggregate(Vector3.zero,(a,p)=>a+p)/points.Count;Aim(model,center);
     float height=(s.HeadTop-s.HeadBottom)/headFraction;camera.orthographicSize=height*.5f;
     float frameTop=s.HeadTop+headTopFromTop*height;camera.transform.position+=camera.transform.right*s.HeadX+camera.transform.up*(frameTop-height*.5f);
     // Character-screen preview lighting (same source values as M6aLobbyPreview, mirrored key).
     var refinement=M6bGraphics.ActiveRefinement;var e=refinement?refinement.PreviewKeyEuler:new Vector3(35,125,0);
     key.transform.rotation=Quaternion.Euler(e.x,-e.y,0);key.color=refinement?refinement.PreviewKey:new Color(1,.96f,.88f);key.intensity=refinement?refinement.PreviewKeyIntensity:1.55f;
     fill.color=refinement?refinement.PreviewFill:new Color(.81f,.91f,1);fill.intensity=.55f;fill.transform.rotation=Quaternion.Euler(10,45,0);
     rim.enabled=refinement&&refinement.PreviewRimIntensity>0;if(rim.enabled){rim.color=refinement.PreviewRim;rim.intensity=refinement.PreviewRimIntensity;rim.transform.rotation=Quaternion.Euler(refinement.PreviewRimEuler.x,-refinement.PreviewRimEuler.y,0);}
     bounce.enabled=refinement&&refinement.PreviewBounceIntensity>0;if(bounce.enabled){bounce.color=refinement.PreviewBounce;bounce.intensity=refinement.PreviewBounceIntensity;bounce.transform.rotation=Quaternion.Euler(refinement.PreviewBounceEuler.x,-refinement.PreviewBounceEuler.y,0);}
     if(refinement&&refinement.PreviewOwnSun)RenderSettings.sun=key;
     RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=refinement?refinement.PreviewSky:new Color(.68f,.75f,.83f);RenderSettings.ambientEquatorColor=refinement?refinement.PreviewEquator:new Color(.55f,.56f,.57f);RenderSettings.ambientGroundColor=refinement?refinement.PreviewGround:new Color(.4f,.35f,.28f);
     if(style.Look&&style.Look.Reflection){RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=style.Look.Reflection;RenderSettings.reflectionIntensity=.65f;}
     if(refinement)RenderSettings.reflectionIntensity=refinement.PreviewReflection;
     key.enabled=fill.enabled=true;var renderers=model.GetComponentsInChildren<Renderer>(true);var off=renderers.Select(r=>r.forceRenderingOff).ToArray();
     try{foreach(var r in renderers)r.forceRenderingOff=false;RenderPipeline.SubmitRenderRequest(camera,request);}
     finally{for(int i=0;i<renderers.Length;i++)renderers[i].forceRenderingOff=off[i];foreach(var l in lights)l.enabled=false;
      RenderSettings.ambientMode=mode;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.defaultReflectionMode=reflectionMode;RenderSettings.customReflection=reflection;RenderSettings.reflectionIntensity=strength;RenderSettings.sun=sun;}
     var previous=RenderTexture.active;RenderTexture.active=target;var big=new Texture2D(Render,Render,TextureFormat.RGB24,false);big.ReadPixels(new Rect(0,0,Render,Render),0,0);big.Apply();RenderTexture.active=previous;
     var src=big.GetPixels32();UnityEngine.Object.DestroyImmediate(big);var dst=new Color32[Size*Size];
     for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){int i=(2*y)*Render+2*x;var a=src[i];var b=src[i+1];var c=src[i+Render];var d=src[i+Render+1];dst[y*Size+x]=new Color32((byte)((a.r+b.r+c.r+d.r+2)/4),(byte)((a.g+b.g+c.g+d.g+2)/4),(byte)((a.b+b.b+c.b+d.b+2)/4),255);}
     var outTex=new Texture2D(Size,Size,TextureFormat.RGB24,false);outTex.SetPixels32(dst);outTex.Apply();
     using(var stream=new FileStream(path,FileMode.CreateNew)){var bytes=outTex.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}UnityEngine.Object.DestroyImmediate(outTex);
     written++;Note("IMAGE "+path);manifest.Add(s.Hair+"\t"+(s.Sex==1?"female":"male"));
    }
    target.Release();UnityEngine.Object.DestroyImmediate(target);
    if(manifest.Count>0)File.AppendAllLines(PortraitRoot+"/base/_rendered.txt",new[]{"# "+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+" PortraitBaseTools, yaw "+Yaw+", head "+(headFraction*100).ToString("F0")+"%, top margin "+(TopMargin*100)+"%, "+Size+"x"+Size+" magenta"}.Concat(manifest));
    outcome="COMPLETE written="+written+" skipped="+skipped+"; Editor Play Mode, own camera + copied Character preview lighting, no post-processing";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{
    try{preview?.Dispose();}catch(Exception e){Debug.LogException(e);}
    foreach(var l in lights)if(l)UnityEngine.Object.Destroy(l.gameObject);if(camera)UnityEngine.Object.Destroy(camera.gameObject);
    RenderSettings.ambientMode=mode;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.defaultReflectionMode=reflectionMode;RenderSettings.customReflection=reflection;RenderSettings.reflectionIntensity=strength;RenderSettings.sun=sun;
   }
   File.WriteAllText(Result,string.Join("\n",log)+"\n"+outcome+"\n");running=false;EditorApplication.ExitPlaymode();
  }
 }
}
