using System;
using System.IO;
using System.Linq;
using System.Text;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class MaleToyLookTools {
  const string Folder="Assets/Art/Characters/RoundAthleteMale/ToyLook_v001";
  public static void PrepareAndReview(){Prepare();M1MaleGameplayChecks.RunToyLookBatch();}
  public static void Prepare(){
   Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
   var report=new StringBuilder();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   report.AppendLine("Scene="+M6bProjectTools.ScenePath+" Unity="+Application.unityVersion+" GPU="+SystemInfo.graphicsDeviceName);
   foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))report.AppendLine($"Light {l.name} type={l.type} shadows={l.shadows} intensity={l.intensity} rotation={l.transform.eulerAngles}");
   report.AppendLine($"Ambient={RenderSettings.ambientMode} sky={RenderSettings.ambientSkyColor} reflection={RenderSettings.defaultReflectionMode}");
   var player=AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath);var visual=player.GetComponent<M1CharacterVisual>();
   report.AppendLine("Player="+M1ProjectTools.PlayerPath+" model="+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual.Character.gameObject));
   foreach(var r in visual.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    var mesh=r.sharedMesh;report.AppendLine($"Mesh={r.name} source={AssetDatabase.GetAssetPath(mesh)} vertices={mesh.vertexCount} normals={mesh.normals.Length} shadow={r.shadowCastingMode} receive={r.receiveShadows}");
   }
   var originals=AssetDatabase.FindAssets("t:Material",new[]{"Assets/Art/Characters/RoundAthleteMale/Materials"}).Select(g=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(m=>m.name).ToArray();
   var trial=new Material[originals.Length];
   for(int i=0;i<originals.Length;i++){
    var old=originals[i];report.AppendLine($"Material={old.name} shader={old.shader.name} color={old.GetColor("_BaseColor")} smoothness={old.GetFloat("_Smoothness")} metallic={old.GetFloat("_Metallic")}");
    string path=Folder+"/"+old.name+"_Toy.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(old);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(old);
    m.shader=Shader.Find("Universal Render Pipeline/Lit");m.SetFloat("_Metallic",0);
    float smooth=old.name.Contains("Eye")?.7f:old.name.Contains("Turquoise")?.52f:old.name.Contains("Hair")?.4f:old.name.Contains("Face")||old.name.Contains("Nose")?.32f:.22f;
    m.SetFloat("_Smoothness",smooth);m.SetFloat("_ReceiveShadows",1);m.DisableKeyword("_RECEIVE_SHADOWS_OFF");m.SetFloat("_SpecularHighlights",1);m.SetFloat("_EnvironmentReflections",1);m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");EditorUtility.SetDirty(m);trial[i]=m;
   }
   var cube=new Cubemap(64,TextureFormat.RGBAHalf,true);cube.name="Toy soft studio reflection";
   for(int face=0;face<6;face++){
    var pixels=new Color[64*64];for(int y=0;y<64;y++)for(int x=0;x<64;x++){
     float u=2*(x+.5f)/64-1,v=2*(y+.5f)/64-1;Vector3 d=face==0?new Vector3(1,-v,-u):face==1?new Vector3(-1,-v,u):face==2?new Vector3(u,1,v):face==3?new Vector3(u,-1,-v):face==4?new Vector3(u,-v,1):new Vector3(-u,-v,-1);d.Normalize();
     float soft=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.4f,.75f,-.5f).normalized)),8);
     pixels[y*64+x]=Color.Lerp(new Color(.11f,.14f,.19f),new Color(.4f,.49f,.6f),(d.y+1)*.5f)+new Color(2.5f,2.4f,2.25f)*soft;
    }cube.SetPixels(pixels,(CubemapFace)face);
   }cube.Apply(true,false);
   string cp=Folder+"/SoftStudio.asset";var existing=AssetDatabase.LoadAssetAtPath<Cubemap>(cp);if(existing){EditorUtility.CopySerialized(cube,existing);UnityEngine.Object.DestroyImmediate(cube);cube=existing;}else AssetDatabase.CreateAsset(cube,cp);
   const string sp="Assets/Resources/MaleToyLookSettings.asset";var settings=AssetDatabase.LoadAssetAtPath<M1ToyLookSettings>(sp);if(!settings){settings=ScriptableObject.CreateInstance<M1ToyLookSettings>();AssetDatabase.CreateAsset(settings,sp);}settings.Originals=originals;settings.Trial=trial;settings.Reflection=cube;EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
   Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"source_audit.txt"),report.ToString());Debug.Log("MALE_TOY_PREPARED\n"+report);
  }
  [MenuItem("Dodge & Dislodge/Art Trial/Toy materials and lighting (Play Mode)")]
  public static void Enable(){if(Application.isPlaying)M1ToyLook.SetTrial(true,true);}
  [MenuItem("Dodge & Dislodge/Art Trial/Original look (Play Mode)")]
  public static void Disable(){if(Application.isPlaying)M1ToyLook.SetTrial(false,false);}
  public static void Build(){ChargeAimTools.Build();}
 }
}
