using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 public static class GraphicsRefinementTools {
  const string Folder="Assets/Art/Graphics/Refinement_v001/";
  static T Copy<T>(T source,string name) where T:UnityEngine.Object {
   string path=Folder+name+Path.GetExtension(AssetDatabase.GetAssetPath(source));
   var result=AssetDatabase.LoadAssetAtPath<T>(path);
   if(!result){if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path))throw new Exception("Copy failed: "+path);result=AssetDatabase.LoadAssetAtPath<T>(path);}return result;
  }
  public static void Generate() {
   Directory.CreateDirectory(Folder);AssetDatabase.Refresh();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();var profile=Resources.Load<M6bGraphicsProfile>("M6bGraphicsProfile");
   var source=Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");
   var settings=Resources.Load<M6bGraphicsRefinement>("GraphicsRefinement");
   if(!settings){settings=ScriptableObject.CreateInstance<M6bGraphicsRefinement>();AssetDatabase.CreateAsset(settings,"Assets/Resources/GraphicsRefinement.asset");}
   var surfaces=new List<M6bGraphicsRefinement.Surface>();
   foreach(var original in source.Trial.Distinct()) {
    if(!original)continue;var pair=profile.Materials.FirstOrDefault(p=>p.Low==original);var high=pair.High?pair.High:original;
    var lowCopy=Copy(original,"Low_"+original.name);var highCopy=Copy(high,"High_"+original.name);
    string n=original.name.ToLowerInvariant();float smooth=n.Contains("eye")?.70f:n.Contains("hair")?.34f:n.Contains("skin")||n.Contains("face")||n.Contains("nose")?.27f:n.Contains("turquoise")||n.Contains("body")?.30f:.14f;
    foreach(var m in new[]{lowCopy,highCopy}){m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);EditorUtility.SetDirty(m);}
    surfaces.Add(new M6bGraphicsRefinement.Surface{Original=original,Low=lowCopy,High=highCopy});
    Debug.Log("REFINEMENT_SURFACE "+original.name+" smooth="+smooth);
   }
   const string gym="Assets/Art/Arena/SchoolGym/Revision_v003/";
   var floor=AssetDatabase.LoadAssetAtPath<Material>(gym+"Maple_Satin_Clearcoat.mat");var floorHigh=profile.Materials.First(p=>p.Low==floor).High;
   var lowFloor=Copy(floor,"Low_Maple");var highFloor=Copy(floorHigh,"High_Maple");
   const int size=1024;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    int row=y/64,offset=(row*101+row/3*47)%256,xx=(x+offset)%size,col=xx/256;
    float v=((row*31+col*17)%23-11)*.003f;
    float grain=Mathf.Sin(x*.10f+Mathf.Sin(y*.11f)*1.8f)*.0025f+Mathf.Sin(x*.029f+y*.18f)*.002f;
    var c=new Color(.83f+v+grain,.59f+v+grain,.335f+v+grain);texture.SetPixel(x,y,y%64<2||xx%256<3?c*.86f:c);
   }
   texture.Apply();string texPath=Folder+"Honey_Maple_1024.png";File.WriteAllBytes(texPath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texPath);
   var importer=(TextureImporter)AssetImporter.GetAtPath(texPath);importer.mipmapEnabled=true;importer.anisoLevel=8;importer.wrapMode=TextureWrapMode.Repeat;importer.sRGBTexture=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
   foreach(var m in new[]{lowFloor,highFloor}){m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.40f);EditorUtility.SetDirty(m);}
   surfaces.Add(new M6bGraphicsRefinement.Surface{Original=floor,Low=lowFloor,High=highFloor});settings.Surfaces=surfaces.ToArray();
   settings.LowLighting=Copy(layout.LightingOverride,"Low_Daylight");settings.HighLighting=Copy(profile.HighLighting,"High_Daylight");
   foreach(var light in new[]{settings.LowLighting,settings.HighLighting}){
    light.KeyColor=new Color(1,.94f,.85f);light.KeyIntensity=1.95f;light.Sky=new Color(.70f,.78f,.89f);light.Equator=new Color(.57f,.59f,.63f);light.Ground=new Color(.46f,.43f,.38f);light.ReflectionIntensity=.90f;EditorUtility.SetDirty(light);
   }
   settings.LowGrading=Copy(profile.LowGrading,"Low_Colour");settings.HighGrading=Copy(profile.HighGrading,"High_Colour");
   // Bake a separate probe with the trial surfaces, retaining the original scene and reflection.
   QualitySettings.renderPipeline=layout.PresentationPipeline;
   foreach(var r in layout.Gym.GetComponentsInChildren<Renderer>(true)){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++){var replacement=settings.Resolve(mats[i],false);if(replacement)mats[i]=replacement;}r.sharedMaterials=mats;}
   var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);M1ToyLook.ApplyEnvironment(settings.LowLighting,sun);
   var fillObject=new GameObject("Refinement bake fill");var fill=fillObject.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;fill.color=settings.FillColor;fill.intensity=settings.FillIntensity;fill.transform.rotation=Quaternion.Euler(profile.FillEuler);
   var preview=GameObject.Find("Offline preview - hidden while connected");if(preview)preview.SetActive(false);
   var probe=layout.Gym.GetComponentInChildren<ReflectionProbe>();var reflection=Copy(probe.customBakedTexture,"Gym_Reflection");string reflectionPath=AssetDatabase.GetAssetPath(reflection);
   if(!Lightmapping.BakeReflectionProbe(probe,reflectionPath))throw new Exception("Reflection bake failed");AssetDatabase.ImportAsset(reflectionPath);
   settings.RoomReflection=AssetDatabase.LoadAssetAtPath<Cubemap>(reflectionPath);if(!settings.RoomReflection)throw new Exception("Reflection is not a cubemap");
   settings.LowLighting.Reflection=settings.HighLighting.Reflection=settings.RoomReflection;EditorUtility.SetDirty(settings.LowLighting);EditorUtility.SetDirty(settings.HighLighting);EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
   UnityEngine.Object.DestroyImmediate(fillObject);Debug.Log("GRAPHICS_REFINEMENT_ASSETS_READY; scene not saved");
  }
 }
}
