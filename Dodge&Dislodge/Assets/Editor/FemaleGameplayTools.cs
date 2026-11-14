using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;
namespace DodgeDislodge.Editor {
 public static class FemaleGameplayTools {
  public const string Folder="Assets/Art/Characters/RoundAthleteFemale";
  public const string Model=Folder+"/DD_Female_Model_v002.fbx";
  [Serializable]class Palette {public Entry[] materials;}
  [Serializable]class Entry {public string name;public float[] linear_rgba;public float roughness,metallic;}
  public static void Prepare(){
   AssetDatabase.Refresh();Directory.CreateDirectory(Folder+"/Materials");
   if(!Resources.Load<M1CharacterTestSettings>("CharacterTestSettings"))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<M1CharacterTestSettings>(),"Assets/Resources/CharacterTestSettings.asset");
   var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(Folder+"/female_prepare_audit.json"));
   var importer=(ModelImporter)AssetImporter.GetAtPath(Model);
   importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.motionNodeName="Root";
   importer.globalScale=1;importer.useFileScale=true;importer.bakeAxisConversion=true;importer.preserveHierarchy=true;importer.optimizeGameObjects=false;
   importer.importAnimation=false;importer.importBlendShapes=true;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;
   importer.meshCompression=ModelImporterMeshCompression.Off;importer.skinWeights=ModelImporterSkinWeights.Custom;importer.maxBonesPerVertex=4;importer.minBoneWeight=.00001f;
   foreach(var p in palette.materials){
    string path=Folder+"/Materials/"+p.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=p.name};AssetDatabase.CreateAsset(m,path);}
    m.SetColor("_BaseColor",new Color(p.linear_rgba[0],p.linear_rgba[1],p.linear_rgba[2],p.linear_rgba[3]).gamma);m.SetFloat("_Smoothness",1-p.roughness);m.SetFloat("_Metallic",p.metallic);EditorUtility.SetDirty(m);
    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),p.name),m);
   }
   AssetDatabase.SaveAssets();importer.SaveAndReimport();
   var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
   try{
    go.name="DD_Female_Visual_v002";var animator=go.GetComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;}
    PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/FemaleCharacterVisual.prefab");
    var male=PrefabUtility.LoadPrefabContents(MaleRagdollV2Tools.Prefab);
    try{
     var skin=go.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name.Contains("Body"));var head=skin.bones.Single(t=>t.name=="Head");var mesh=UnityEngine.Object.Instantiate(skin.sharedMesh);mesh.name="Female_Stunned_NoNormalEyes";
     for(int i=0;i<skin.sharedMaterials.Length;i++)if(skin.sharedMaterials[i].name.Contains("EyeInk"))mesh.SetTriangles(Array.Empty<int>(),i);
     string meshPath=Folder+"/Female_Stunned_NoNormalEyes.asset";var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
     if(oldMesh){EditorUtility.CopySerialized(mesh,oldMesh);UnityEngine.Object.DestroyImmediate(mesh);mesh=oldMesh;}else AssetDatabase.CreateAsset(mesh,meshPath);skin.sharedMesh=mesh;
     var maleHead=male.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Head");var eye=UnityEngine.Object.Instantiate(maleHead.Find("StunEyes").gameObject,head,false);eye.name="StunEyes";
     var halo=UnityEngine.Object.Instantiate(male.transform.Find("StunHalo").gameObject,go.transform,false);halo.name="StunHalo";
     var prefab=PrefabUtility.SaveAsPrefabAsset(go,Folder+"/DD_Female_Ragdoll_v002.prefab");
     var settings=AssetDatabase.LoadAssetAtPath<M3ModelSettings>("Assets/Resources/FemaleRagdollVisualSettings.asset");
     if(!settings){settings=UnityEngine.Object.Instantiate(Resources.Load<M3ModelSettings>("MaleRagdollVisualSettings"));AssetDatabase.CreateAsset(settings,"Assets/Resources/FemaleRagdollVisualSettings.asset");}
     settings.Prefab=prefab;EditorUtility.SetDirty(settings);
    }finally{PrefabUtility.UnloadPrefabContents(male);}
   }finally{UnityEngine.Object.DestroyImmediate(go);}
   var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var manager=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NetworkManager>(true)).Single();manager.NetworkConfig.ProtocolVersion=M6bProjectTools.ProtocolVersion;EditorUtility.SetDirty(manager);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Validate();
  }
  public static void Validate(){
   var female=PrefabUtility.LoadPrefabContents("Assets/Resources/FemaleCharacterVisual.prefab");var male=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{
    var a=female.GetComponentsInChildren<SkinnedMeshRenderer>(true);var source=male.GetComponent<M1CharacterVisual>().Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).First().bones;
    foreach(var b in a[0].bones){var other=source.Single(x=>x.name==b.name);if(Vector3.Distance(b.localPosition,other.localPosition)>.00002f||Quaternion.Angle(b.localRotation,other.localRotation)>.01f||Vector3.Distance(b.localScale,other.localScale)>.00002f||b.parent.name!=other.parent.name)throw new Exception("Rest skeleton mismatch "+b.name);}
    int max=0,missing=0;foreach(var r in a)foreach(var w in r.sharedMesh.boneWeights){int n=(w.weight0>0?1:0)+(w.weight1>0?1:0)+(w.weight2>0?1:0)+(w.weight3>0?1:0);max=Math.Max(max,n);if(n==0)missing++;}
    if(missing>0||max>4||a.Length!=2||a[0].bones.Length!=20||female.GetComponentsInChildren<Collider>(true).Length!=0)throw new Exception("Female weights/renderers/collider validation");
    string report=$"PASS exact 20-bone local rest transforms/parents against gameplay male; no collider; renderers={a.Length}; triangles={a.Sum(r=>r.sharedMesh.triangles.Length/3)}; vertices={a.Sum(r=>r.sharedMesh.vertexCount)}; material slots={a.Sum(r=>r.sharedMaterials.Length)}; unique materials={a.SelectMany(r=>r.sharedMaterials).Distinct().Count()}; max influences={max}; unweighted={missing}";
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"female_import_audit.txt"),report);Debug.Log(report);
   }finally{PrefabUtility.UnloadPrefabContents(female);PrefabUtility.UnloadPrefabContents(male);}
  }
  public static void Build(){Validate();PenetrationTools.Build();}
 }
}
