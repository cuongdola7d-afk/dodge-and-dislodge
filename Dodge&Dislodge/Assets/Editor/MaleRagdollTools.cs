using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using UnityEditor.SceneManagement;
namespace DodgeDislodge.Editor {
 public static class MaleRagdollTools {
  public const string Folder="Assets/Art/Characters/RoundAthleteMale/RagdollVisual_v001";
  public const string Prefab=Folder+"/DD_Male_RagdollVisual_v001.prefab";
  public const string Settings="Assets/Resources/MaleRagdollVisualSettings.asset";
  public static void Prepare(){
   Directory.CreateDirectory(Folder);Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{var v=root.GetComponent<M1CharacterVisual>();v.CrouchPoseSpace.SampleAnimation(v.Character.gameObject,0);
    var model=UnityEngine.Object.Instantiate(v.Character.gameObject);model.name="DD_Male_RagdollVisual_v001";model.transform.SetParent(null);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;
    var animator=model.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.enabled=false;
    foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;for(int i=0;i<skin.sharedMesh.blendShapeCount;i++)skin.SetBlendShapeWeight(i,0);skin.gameObject.SetActive(skin.name.Contains("Body")||skin.name=="DD_CurrentHair_Crouch_v011");}
    if(model.GetComponentsInChildren<Rigidbody>(true).Length!=0||model.GetComponentsInChildren<Collider>(true).Length!=0||model.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length!=0)throw new Exception("Visual prefab must contain no physics/network objects");
    PrefabUtility.SaveAsPrefabAsset(model,Prefab);UnityEngine.Object.DestroyImmediate(model);
    var settings=AssetDatabase.LoadAssetAtPath<M3ModelSettings>(Settings);if(!settings){settings=ScriptableObject.CreateInstance<M3ModelSettings>();AssetDatabase.CreateAsset(settings,Settings);}settings.Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
   }finally{PrefabUtility.UnloadPrefabContents(root);}
   Audit();Debug.Log("MALE_RAGDOLL_PREPARED");
  }
  // Native M3 checks require Play Mode and run in MaleRagdollNativeChecks, not here.
  public static void Build(){Validate();PenetrationTools.Build();}
  [Serializable]class ModelAudit {public int bones,triangles,materialSlots,submeshes,activeSkins,rigidbodies,colliders,networkObjects,unweighted,maximumInfluences;public bool sameMeshesAndMaterials,animatorDisabled,rootMotion;}
  public static void Validate(){
   var model=PrefabUtility.LoadPrefabContents(Prefab);var player=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{
    // The saved source Character is inactive. Present() activates its clone at runtime.
    model.SetActive(true);
    var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);var originals=player.GetComponent<M1CharacterVisual>().Character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    var active=skins.Where(s=>s.gameObject.activeInHierarchy&&s.enabled).ToArray();var animator=model.GetComponent<Animator>();
    var a=new ModelAudit{bones=skins.First(s=>s.name.Contains("Body")).bones.Length,activeSkins=active.Length,triangles=active.Sum(s=>Enumerable.Range(0,s.sharedMesh.subMeshCount).Sum(i=>(int)s.sharedMesh.GetIndexCount(i)/3)),materialSlots=active.Sum(s=>s.sharedMaterials.Length),submeshes=active.Sum(s=>s.sharedMesh.subMeshCount),rigidbodies=model.GetComponentsInChildren<Rigidbody>(true).Length,colliders=model.GetComponentsInChildren<Collider>(true).Length,networkObjects=model.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length,animatorDisabled=animator&&!animator.enabled&&!animator.runtimeAnimatorController,rootMotion=animator&&animator.applyRootMotion,sameMeshesAndMaterials=skins.All(s=>originals.Any(o=>o.name==s.name&&o.sharedMesh==s.sharedMesh&&o.sharedMaterials.SequenceEqual(s.sharedMaterials)))};
    foreach(var skin in skins){var counts=skin.sharedMesh.GetBonesPerVertex();foreach(var n in counts){if(n==0)a.unweighted++;a.maximumInfluences=Math.Max(a.maximumInfluences,n);}}
    if(a.bones!=20||a.activeSkins!=2||a.rigidbodies!=0||a.colliders!=0||a.networkObjects!=0||!a.sameMeshesAndMaterials||!a.animatorDisabled||a.rootMotion||a.unweighted!=0||a.maximumInfluences>4)throw new Exception("Ragdoll visual asset validation failed: "+JsonUtility.ToJson(a));
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"ragdoll_asset_audit.json"),JsonUtility.ToJson(a,true));Debug.Log("MALE_RAGDOLL_ASSET_PASS "+JsonUtility.ToJson(a));
   }finally{PrefabUtility.UnloadPrefabContents(model);PrefabUtility.UnloadPrefabContents(player);}
  }
  public static void Audit(){
   var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{var v=root.GetComponent<M1CharacterVisual>();var c=v.Character;v.CrouchPoseSpace.SampleAnimation(c.gameObject,0);
    var lines=new List<string>{"Character root rotation "+c.transform.rotation+" scale "+c.transform.lossyScale};
    foreach(var t in c.GetComponentsInChildren<Transform>(true).Where(t=>!t.GetComponent<Renderer>()))lines.Add(t.name+" parent="+(t.parent?t.parent.name:"")+" position="+t.position.ToString("F5")+" local="+t.localPosition.ToString("F5")+" rotation="+t.rotation.ToString("F5"));
    foreach(var skin in c.GetComponentsInChildren<SkinnedMeshRenderer>(true)){lines.Add("SKIN "+skin.name+" root="+skin.rootBone.name+" bones="+skin.bones.Length+" bounds="+skin.bounds);}
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"rest_audit.txt"),lines);Debug.Log("RAGDOLL_REST_AUDIT_PASS");
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
 }
}
