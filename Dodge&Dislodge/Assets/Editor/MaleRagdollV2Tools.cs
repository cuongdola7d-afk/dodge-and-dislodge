using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static class MaleRagdollV2Tools {
  public const string Folder="Assets/Art/Characters/RoundAthleteMale/RagdollVisual_v002";
  public const string Prefab=Folder+"/DD_Male_RagdollVisual_v002.prefab";
  static void Asset(UnityEngine.Object obj,string path){AssetDatabase.CreateAsset(obj,path);}
  public static void Prepare(){
   if(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))throw new Exception("Preserve existing v002 prefab; use a new asset version to regenerate");
   AssetDatabase.Refresh();var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+"/StunAt_256.png");ti.alphaIsTransparency=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=256;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();
   var eyeMat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="StunAt_Black"};eyeMat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/StunAt_256.png"));eyeMat.SetFloat("_AlphaClip",1);eyeMat.SetFloat("_Cutoff",.35f);eyeMat.SetFloat("_Cull",0);eyeMat.EnableKeyword("_ALPHATEST_ON");eyeMat.renderQueue=2450;Asset(eyeMat,Folder+"/StunAt_Black.mat");
   var gold=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="StunHalo_Gold"};gold.SetColor("_BaseColor",new Color(1,.72f,.08f,1));gold.SetFloat("_Cull",0);Asset(gold,Folder+"/StunHalo_Gold.mat");
   var contact=new PhysicsMaterial("MaleRagdollContact_v002"){dynamicFriction=.30f,staticFriction=.35f,bounciness=.025f,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};Asset(contact,"Assets/Resources/MaleRagdollContact_v002.physicMaterial");
   var model=PrefabUtility.LoadPrefabContents(MaleRagdollTools.Prefab);
   try{
    model.SetActive(true);model.name="DD_Male_RagdollVisual_v002";var skin=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name.Contains("Body"));var head=skin.bones.Single(x=>x.name=="Head");int ink=Array.FindIndex(skin.sharedMaterials,m=>m.name.Contains("EyeInk"));if(ink<0)throw new Exception("Eye submesh missing");
    var source=skin.sharedMesh;var baked=new Mesh();skin.BakeMesh(baked);var vertices=baked.vertices;var inkIndices=source.GetTriangles(ink).Distinct().ToArray();var eyes=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();var report=new List<string>();
    foreach(int sign in new[]{-1,1}){
     var points=inkIndices.Select(i=>skin.transform.TransformPoint(vertices[i])).Where(p=>Mathf.Sign(p.x)==sign).ToArray();if(points.Length==0)throw new Exception("Eye side empty");var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
     var center=bounds.center;center.z=bounds.max.z+.006f;report.Add("Eye "+sign+" world bounds "+bounds+" quad centre "+center);
     int start=eyes.Count;var turn=Quaternion.Euler(0,sign*12,0);foreach(var q in new[]{new Vector3(-.095f,-.105f,0),new Vector3(.095f,-.105f,0),new Vector3(.095f,.105f,0),new Vector3(-.095f,.105f,0)})eyes.Add(head.InverseTransformPoint(center+turn*q));uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)});tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
    }
    UnityEngine.Object.DestroyImmediate(baked);var mesh=UnityEngine.Object.Instantiate(source);mesh.name="Body_Stunned_NoNormalEyes_v002";mesh.SetTriangles(Array.Empty<int>(),ink);Asset(mesh,Folder+"/Body_Stunned_NoNormalEyes_v002.asset");skin.sharedMesh=mesh;
    var eyeMesh=new Mesh{name="StunAt_Eyes"};eyeMesh.SetVertices(eyes);eyeMesh.SetUVs(0,uv);eyeMesh.SetTriangles(tris,0);eyeMesh.RecalculateNormals();eyeMesh.RecalculateBounds();Asset(eyeMesh,Folder+"/StunAt_Eyes.asset");AddMesh("StunEyes",head,eyeMesh,eyeMat);
    var halo=Halo();Asset(halo,Folder+"/StunHalo_ThreeStars.asset");AddMesh("StunHalo",model.transform,halo,gold);
    PrefabUtility.SaveAsPrefabAsset(model,Prefab);var settings=AssetDatabase.LoadAssetAtPath<M3ModelSettings>(MaleRagdollTools.Settings);settings.Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"stun_eye_placement.txt"),report);
   }finally{PrefabUtility.UnloadPrefabContents(model);}
   // NGO config hash rejects the previous six-part snapshot BEFORE deserialization.
   var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var manager=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NetworkManager>(true)).Single();manager.NetworkConfig.ProtocolVersion=M6bProjectTools.ProtocolVersion;EditorUtility.SetDirty(manager);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Validate();
  }
  static void AddMesh(string name,Transform parent,Mesh mesh,Material material){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
  static Mesh Halo(){
   var v=new List<Vector3>();var t=new List<int>();void Tri(Vector3 a,Vector3 b,Vector3 c){int i=v.Count;v.Add(a);v.Add(b);v.Add(c);t.AddRange(new[]{i,i+1,i+2});}
   for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;Vector3 P(float angle,float radius)=>new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);Tri(P(a,.333f),P(b,.333f),P(b,.347f));Tri(P(a,.333f),P(b,.347f),P(a,.347f));}
   for(int star=0;star<3;star++){float a=star*Mathf.PI*2/3;var center=new Vector3(Mathf.Cos(a)*.34f,0,Mathf.Sin(a)*.34f);var q=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);Vector3 P(int i,float z){float angle=Mathf.PI*.5f+i*Mathf.PI/5;float r=i%2==0?.09f:.04f;return center+q*new Vector3(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r,z);}for(int i=0;i<10;i++){Tri(center+q*new Vector3(0,0,.018f),P(i,.018f),P(i+1,.018f));Tri(center+q*new Vector3(0,0,-.018f),P(i+1,-.018f),P(i,-.018f));Tri(P(i,.018f),P(i,-.018f),P(i+1,-.018f));Tri(P(i,.018f),P(i+1,-.018f),P(i+1,.018f));}}
   var mesh=new Mesh{name="StunHalo_ThreeStars"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
  }
  public static void Validate(){
   var model=PrefabUtility.LoadPrefabContents(Prefab);var old=PrefabUtility.LoadPrefabContents(MaleRagdollTools.Prefab);
   try{model.SetActive(true);var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();var skin=skins.Single(x=>x.name.Contains("Body"));var original=old.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name.Contains("Body")).sharedMesh;int ink=Array.FindIndex(skin.sharedMaterials,m=>m.name.Contains("EyeInk"));var mesh=skin.sharedMesh;
    if(mesh.vertexCount!=original.vertexCount||!mesh.vertices.SequenceEqual(original.vertices)||mesh.GetIndexCount(ink)!=0||!skin.bones.Single(b=>b.name=="Head").Find("StunEyes"))throw new Exception("Stun face asset mismatch");for(int i=0;i<mesh.subMeshCount;i++)if(i!=ink&&!mesh.GetTriangles(i).SequenceEqual(original.GetTriangles(i)))throw new Exception("Non-eye topology changed");
    if(model.GetComponentsInChildren<Rigidbody>(true).Length+model.GetComponentsInChildren<Collider>(true).Length+model.GetComponentsInChildren<NetworkObject>(true).Length!=0)throw new Exception("Cosmetic physics/network found");
    int triangles=skins.Sum(s=>s.sharedMesh.triangles.Length/3)+model.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3);string report=$"parts={M3RigDefinition.Count}; joints=9; bones={skin.bones.Length}; active renderers={model.GetComponentsInChildren<Renderer>().Length}; active triangles={triangles}; eye triangles removed={original.GetIndexCount(ink)/3}; eye texture=256x256 RGBA; no cosmetic physics/network; shared non-eye geometry unchanged";
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"asset_audit.txt"),report);Debug.Log("RAGDOLL_V2_ASSET_PASS "+report);
   }finally{PrefabUtility.UnloadPrefabContents(model);PrefabUtility.UnloadPrefabContents(old);}
  }
  public static void Build(){Validate();PenetrationTools.Build();}
 }
}
