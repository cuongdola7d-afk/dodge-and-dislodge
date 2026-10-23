using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class MaleExpressionTools {
  public static void Prepare(){
   const string folder="Assets/Art/Characters/RoundAthleteMale/Expression_v001";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
   var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath));
   try{
    var visual=root.GetComponent<M1CharacterVisual>();visual.CrouchPoseSpace.SampleAnimation(visual.Character.gameObject,0);
    var skin=visual.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));var source=skin.sharedMesh;
    int material=Array.FindIndex(skin.sharedMaterials,m=>m.name.Contains("EyeInk"));if(material<0)throw new Exception("No eye material");
    var indices=source.GetTriangles(material).Distinct().ToArray();var vertices=source.vertices;var normals=source.normals;var weights=source.boneWeights;int head=Array.FindIndex(skin.bones,b=>b.name=="Head");var bind=source.bindposes[head];
    if(indices.Any(i=>weights[i].boneIndex0!=head||weights[i].weight0<.999f))throw new Exception("Eyes not rigid to Head; do not mutate unrelated skin");
    Vector3 World(int i)=>skin.bones[head].TransformPoint(bind.MultiplyPoint3x4(vertices[i]));
    Vector3 Delta(Vector3 w)=>bind.inverse.MultiplyVector(skin.bones[head].InverseTransformVector(w));
    float mid=indices.Average(i=>World(i).x);var blink=new Vector3[vertices.Length];var gaze=new Vector3[vertices.Length];
    string audit="Source="+AssetDatabase.GetAssetPath(source)+"\nEye vertices="+indices.Length+" rigid Head\n";
    foreach(bool right in new[]{false,true}){
     var eye=indices.Where(i=>(World(i).x>mid)==right).ToArray();float low=eye.Min(i=>World(i).y),high=eye.Max(i=>World(i).y),center=(low+high)*.5f;
     if(high-low<.02f||high-low>.15f)throw new Exception("Unexpected eye up axis/height: "+(high-low));
     audit+=$"Eye {right}: world height={high-low:R}, center={center:R}\n";
     foreach(int i in eye){blink[i]=Delta(Vector3.up*((center-World(i).y)*.94f-.001f));gaze[i]=Delta(Vector3.right*.006f);}
    }
    var mesh=UnityEngine.Object.Instantiate(source);mesh.name="DD_Male_Body_Expression_v001";var zero=new Vector3[vertices.Length];mesh.AddBlendShapeFrame("ExpressionBlink",100,blink,zero,zero);mesh.AddBlendShapeFrame("ExpressionGazeHorizontal",100,gaze,zero,zero);
    const string path=folder+"/MaleBodyExpressions.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
    const string config="Assets/Resources/MaleExpressionSettings.asset";var settings=AssetDatabase.LoadAssetAtPath<M1ExpressionSettings>(config);if(!settings){settings=ScriptableObject.CreateInstance<M1ExpressionSettings>();AssetDatabase.CreateAsset(settings,config);}settings.OriginalBody=source;settings.ExpressionBody=mesh;EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    if(!source.vertices.SequenceEqual(mesh.vertices)||!source.triangles.SequenceEqual(mesh.triangles)||!source.normals.SequenceEqual(mesh.normals)||!source.boneWeights.SequenceEqual(mesh.boneWeights))throw new Exception("Base mesh changed");
    audit+=$"Base mesh/normals/weights/triangles identical. Added 2 blendshapes only. Existing shapes={source.blendShapeCount}; new={mesh.blendShapeCount}\nHead bound to egg torso: gaze eyes only; no head rotation.\n";
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"expression_asset_audit.txt"),audit);Debug.Log("EXPRESSION_ASSET_PASS\n"+audit);
   }finally{UnityEngine.Object.DestroyImmediate(root);}
  }
  [MenuItem("Dodge & Dislodge/Art Trial/Expressions ON (Play Mode)")]
  public static void Enable(){if(Application.isPlaying)M1ExpressionSettings.SetTrial(true);}
  [MenuItem("Dodge & Dislodge/Art Trial/Expressions OFF (Play Mode)")]
  public static void Disable(){if(Application.isPlaying)M1ExpressionSettings.SetTrial(false);}
  public static void Build(){ChargeAimTools.Build();}
 }
}
