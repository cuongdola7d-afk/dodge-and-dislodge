using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 public static class LookdevSurfaceTools {
  const string Dir="Assets/Art/Graphics/Lookdev_v002/";
  static T Copy<T>(T item,string name) where T:UnityEngine.Object {string p=Dir+name+Path.GetExtension(AssetDatabase.GetAssetPath(item));if(!AssetDatabase.LoadAssetAtPath<T>(p)&&!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(item),p))throw new Exception(p);return AssetDatabase.LoadAssetAtPath<T>(p);}
  [MenuItem("Dodge & Dislodge/Graphics/Restore refinement v001")]
  public static void RestoreV001(){var baseline=AssetDatabase.LoadAssetAtPath<M6bGraphicsRefinement>(Dir+"Refinement_v001_Baseline.asset");var target=Resources.Load<M6bGraphicsRefinement>("GraphicsRefinement");if(!baseline||!target)throw new Exception("Missing lookdev baseline");EditorUtility.CopySerialized(baseline,target);target.name="GraphicsRefinement";EditorUtility.SetDirty(target);AssetDatabase.SaveAssets();Debug.Log("Restored refinement v001; restart Play Mode to refresh presentation.");}
  public static void Generate(){
   Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var config=Resources.Load<M6bGraphicsRefinement>("GraphicsRefinement");
   Copy(config,"Refinement_v001_Baseline");
   for(int i=0;i<config.Surfaces.Length;i++){
    var s=config.Surfaces[i];s.Low=Copy(s.Low,s.Low.name);s.High=Copy(s.High,s.High.name);
    foreach(var m in new[]{s.Low,s.High}){
     string n=m.name.ToLowerInvariant();bool floor=n.Contains("maple"),eye=n.Contains("eye"),hair=n.Contains("hair"),body=n.Contains("turquoise"),face=n.Contains("face")||n.Contains("nose");
     if(!eye){m.SetFloat("_WorkflowMode",0);m.EnableKeyword("_SPECULAR_SETUP");m.SetTexture("_SpecGlossMap",null);m.DisableKeyword("_METALLICSPECGLOSSMAP");m.DisableKeyword("_SPECGLOSSMAP");float spec=floor?.10f:hair?.09f:body||face?.025f:.012f;m.SetColor("_SpecColor",new Color(spec,spec,spec));m.SetFloat("_Smoothness",floor?.66f:hair?.45f:body?.36f:face?.28f:.22f);m.SetFloat("_EnvironmentReflections",1);m.SetFloat("_GlossyReflections",1);m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");}
     EditorUtility.SetDirty(m);
    }
    config.Surfaces[i]=s;
   }
   config.PreviewOwnSun=true;config.PreviewKeyEuler=new Vector3(35,125,0);config.PreviewKeyIntensity=1.8f;config.PreviewFillIntensity=.30f;config.PreviewKey=new Color(1,.94f,.84f);config.PreviewReflection=.45f;config.PreviewContactOpacity=1.5f;
   config.PreviewSky=new Color(.55f,.62f,.73f);config.PreviewEquator=new Color(.39f,.43f,.49f);config.PreviewGround=new Color(.32f,.29f,.25f);config.PreviewSoleContact=true;
   config.LowLighting=Copy(config.LowLighting,"Low_Daylight");config.HighLighting=Copy(config.HighLighting,"High_Daylight");
   foreach(var l in new[]{config.LowLighting,config.HighLighting}){l.KeyIntensity=2.3f;l.KeyColor=new Color(1,.94f,.85f);l.Equator=new Color(.60f,.58f,.53f);l.Ground=new Color(.48f,.43f,.36f);l.ReflectionIntensity=1;EditorUtility.SetDirty(l);}
   config.FillColor=new Color(1,.93f,.83f);config.FillIntensity=.55f;
   EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);config=AssetDatabase.LoadAssetAtPath<M6bGraphicsRefinement>("Assets/Resources/GraphicsRefinement.asset");var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();QualitySettings.renderPipeline=layout.PresentationPipeline;
   foreach(var r in layout.Gym.GetComponentsInChildren<Renderer>(true)){var materials=r.sharedMaterials;for(int i=0;i<materials.Length;i++){var m=config.Resolve(materials[i],false);if(m)materials[i]=m;}r.sharedMaterials=materials;}
   var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);M1ToyLook.ApplyEnvironment(config.LowLighting,sun);
   var g=new GameObject("Bake only existing fill");var fill=g.AddComponent<Light>();fill.type=LightType.Directional;fill.color=config.FillColor;fill.intensity=config.FillIntensity;fill.transform.rotation=Quaternion.Euler(Resources.Load<M6bGraphicsProfile>("M6bGraphicsProfile").FillEuler);
   var offline=GameObject.Find("Offline preview - hidden while connected");if(offline)offline.SetActive(false);
   var probe=layout.Gym.GetComponentInChildren<ReflectionProbe>();var copy=Copy(config.RoomReflection,"Gym_Reflection");string path=AssetDatabase.GetAssetPath(copy);
   if(!Lightmapping.BakeReflectionProbe(probe,path))throw new Exception("Probe bake failed");AssetDatabase.ImportAsset(path);config.RoomReflection=AssetDatabase.LoadAssetAtPath<Cubemap>(path);config.LowLighting.Reflection=config.HighLighting.Reflection=config.RoomReflection;
   EditorUtility.SetDirty(config);EditorUtility.SetDirty(config.LowLighting);EditorUtility.SetDirty(config.HighLighting);AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(g);Debug.Log("LOOKDEV_V002_READY");
  }
 }
}
