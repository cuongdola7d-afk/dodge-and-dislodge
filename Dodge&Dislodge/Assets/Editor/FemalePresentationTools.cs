using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class FemalePresentationTools {
  public static void PrepareAndCheck(){Prepare();M1MaleGameplayChecks.RunChargeAimBatch();}
  public static void Prepare(){
   FemaleGameplayTools.Validate();
   const string folder="Assets/Art/Characters/RoundAthleteFemale/Presentation";
   Directory.CreateDirectory(folder);AssetDatabase.Refresh();
   var go=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("FemaleCharacterVisual"));
   try {
    var skin=go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name.Contains("Body"));var source=skin.sharedMesh;
    var male=AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath).GetComponent<M1CharacterVisual>();
    var maleSkin=male.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));
    for(int i=0;i<skin.bones.Length;i++){int j=Array.FindIndex(maleSkin.bones,b=>b.name==skin.bones[i].name);if(j<0)throw new Exception("Missing shared bone");var a=source.bindposes[i];var b=maleSkin.sharedMesh.bindposes[j];for(int k=0;k<16;k++)if(Mathf.Abs(a[k]-b[k])>.0001f)throw new Exception("Bind pose mismatch "+skin.bones[i].name);}
    string PathOf(Transform t){string p="";while(t&&t!=go.transform){p=t.name+"/"+p;t=t.parent;}return p;}
    foreach(var b in skin.bones){string bonePath=PathOf(b);if(!male.Character.transform.Find(bonePath.TrimEnd('/')))throw new Exception("Generic hierarchy path mismatch "+bonePath);}
    Debug.Log("FEMALE_RIG_COMPATIBLE: exact bind poses and Generic hierarchy paths; root scale="+go.transform.localScale);
    var vertices=source.vertices;var weights=source.boneWeights;int head=Array.FindIndex(skin.bones,b=>b.name=="Head");var bind=source.bindposes[head];
    // Material mapping includes the lashes, so they close with the normal eyes.
    var indices=skin.sharedMaterials.Select((m,i)=>new{m,i}).Where(x=>x.m.name.Contains("EyeInk")).SelectMany(x=>source.GetTriangles(x.i)).Distinct().ToArray();
    if(indices.Length==0||indices.Any(i=>weights[i].boneIndex0!=head||weights[i].weight0<.999f))throw new Exception("Female eyes/lashes must be rigid Head");
    Vector3 World(int i)=>skin.bones[head].TransformPoint(bind.MultiplyPoint3x4(vertices[i]));
    Vector3 Delta(Vector3 w)=>bind.inverse.MultiplyVector(skin.bones[head].InverseTransformVector(w));
    float mid=indices.Average(i=>World(i).x);var blink=new Vector3[vertices.Length];var gaze=new Vector3[vertices.Length];
    foreach(bool right in new[]{false,true}){var eye=indices.Where(i=>(World(i).x>mid)==right).ToArray();float center=(eye.Min(i=>World(i).y)+eye.Max(i=>World(i).y))*.5f;foreach(int i in eye){blink[i]=Delta(Vector3.up*((center-World(i).y)*.94f-.001f));gaze[i]=Delta(Vector3.right*.006f);}}
    var mesh=UnityEngine.Object.Instantiate(source);mesh.name="FemaleBodyExpressions";var zero=new Vector3[vertices.Length];mesh.AddBlendShapeFrame("ExpressionBlink",100,blink,zero,zero);mesh.AddBlendShapeFrame("ExpressionGazeHorizontal",100,gaze,zero,zero);
    string path=folder+"/FemaleBodyExpressions.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
    var settings=Resources.Load<M1ExpressionSettings>("FemaleExpressionSettings");if(!settings){settings=UnityEngine.Object.Instantiate(Resources.Load<M1ExpressionSettings>("MaleExpressionSettings"));AssetDatabase.CreateAsset(settings,"Assets/Resources/FemaleExpressionSettings.asset");}settings.OriginalBody=source;settings.ExpressionBody=mesh;EditorUtility.SetDirty(settings);
    if(!source.vertices.SequenceEqual(mesh.vertices)||!source.triangles.SequenceEqual(mesh.triangles)||!source.boneWeights.SequenceEqual(mesh.boneWeights))throw new Exception("Female base geometry/weight changed");
    var look=Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");var originals=look.Originals.ToList();var trial=look.Trial.ToList();
    foreach(var old in go.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r=>r.sharedMaterials).Distinct()){
     if(originals.Contains(old))continue;
     var shared=originals.FirstOrDefault(m=>m.name==old.name&&m.GetColor("_BaseColor")==old.GetColor("_BaseColor"));
     Material m;if(shared)m=trial[originals.IndexOf(shared)];else {m=new Material(old);m.shader=Shader.Find("Universal Render Pipeline/Lit");m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",old.name.Contains("Eye")?.7f:old.name.Contains("Turquoise")?.52f:old.name.Contains("Hair")?.4f:old.name.Contains("Face")||old.name.Contains("Nose")?.32f:.22f);string mp=folder+"/"+old.name+"_Toy.mat";var stored=AssetDatabase.LoadAssetAtPath<Material>(mp);if(stored){EditorUtility.CopySerialized(m,stored);UnityEngine.Object.DestroyImmediate(m);m=stored;}else AssetDatabase.CreateAsset(m,mp);}
     originals.Add(old);trial.Add(m);
    }
    look.Originals=originals.ToArray();look.Trial=trial.ToArray();EditorUtility.SetDirty(look);AssetDatabase.SaveAssets();
    Debug.Log("FEMALE_PRESENTATION_READY: existing geometry/weights unchanged, shared material mapping, eye+lash blendshapes, original cloth shapes retained");
   }finally{UnityEngine.Object.DestroyImmediate(go);}
  }
 }
}
