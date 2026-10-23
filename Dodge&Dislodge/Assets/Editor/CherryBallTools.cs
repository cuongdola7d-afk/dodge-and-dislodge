using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M0d;
using DodgeDislodge.M4c;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class CherryBallTools {
  public const string Folder="Assets/Art/Props/DodgeballCherry_v001";
  public const string Prefab=Folder+"/DD_Dodgeball_Cherry_v001.prefab";
  public const string Material=Folder+"/DD_Dodgeball_Cherry_Rubber_v001.mat";
  [Serializable]class Audit {public string scene,settings,shader;public int triangles,vertices,materials,renderers;public Vector3 bounds,center;public float diameter,radius,metallic,smoothness;public bool colliderFree,rigidbodyFree,rigFree,readable;public Color floorColor,wallColor;public string[] textures;public string[] lights;}
  public static void Import(){
   Directory.CreateDirectory(Folder);var evidence=M1MaleIntegrationTools.Evidence;
   File.Copy(Path.Combine(evidence,"Exports/DD_Dodgeball_Cherry_v001.fbx"),Folder+"/DD_Dodgeball_Cherry_v001.fbx",true);
   foreach(var p in Directory.GetFiles(Path.Combine(evidence,"Textures"),"*.png"))File.Copy(p,Folder+"/"+Path.GetFileName(p),true);
   AssetDatabase.Refresh();var model=(ModelImporter)AssetImporter.GetAtPath(Folder+"/DD_Dodgeball_Cherry_v001.fbx");
   model.importAnimation=false;model.animationType=ModelImporterAnimationType.None;model.materialImportMode=ModelImporterMaterialImportMode.None;model.importCameras=model.importLights=false;
   model.globalScale=1;model.useFileScale=true;model.bakeAxisConversion=true;model.meshCompression=ModelImporterMeshCompression.Off;model.isReadable=false;model.importNormals=ModelImporterNormals.Import;model.importTangents=ModelImporterTangents.CalculateMikk;model.SaveAndReimport();
   foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath)){
    var i=(TextureImporter)AssetImporter.GetAtPath(path);bool normal=path.Contains("_Normal");i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;i.sRGBTexture=!normal;i.maxTextureSize=512;i.mipmapEnabled=true;i.filterMode=FilterMode.Trilinear;i.wrapMode=TextureWrapMode.Repeat;i.textureCompression=TextureImporterCompression.Compressed;i.SaveAndReimport();
   }
   var material=AssetDatabase.LoadAssetAtPath<Material>(Material);
   if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,Material);}
   material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/DD_Dodgeball_Cherry_v001_BaseColor.png"));material.SetColor("_BaseColor",Color.white);material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.48f);
   material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/DD_Dodgeball_Cherry_v001_Normal.png"));material.SetFloat("_BumpScale",.35f);material.EnableKeyword("_NORMALMAP");material.SetFloat("_SpecularHighlights",1);material.SetFloat("_EnvironmentReflections",1);EditorUtility.SetDirty(material);
   var mesh=AssetDatabase.LoadAllAssetsAtPath(Folder+"/DD_Dodgeball_Cherry_v001.fbx").OfType<Mesh>().Single();
   var root=new GameObject("DD_Dodgeball_Cherry_v001",typeof(MeshFilter),typeof(MeshRenderer));root.GetComponent<MeshFilter>().sharedMesh=mesh;root.GetComponent<MeshRenderer>().sharedMaterial=material;
   PrefabUtility.SaveAsPrefabAsset(root,Prefab);UnityEngine.Object.DestroyImmediate(root);
   EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var arena=UnityEngine.Object.FindAnyObjectByType<M0dArena>();var settings=arena.Settings;
   settings.BallVisualPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();Validate();HighFlightChecks.Run();M2RegressionChecks.Run();Debug.Log("CHERRY_BALL_IMPORT_PASS");
  }
  public static void Validate(){
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=M6bProjectTools.ScenePath)EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   var arena=UnityEngine.Object.FindAnyObjectByType<M0dArena>();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);var mesh=prefab.GetComponent<MeshFilter>().sharedMesh;var mat=prefab.GetComponent<MeshRenderer>().sharedMaterial;
   var floor=UnityEngine.Object.FindAnyObjectByType<M4cPrototype>().Surface.GetComponent<Renderer>().sharedMaterial;
   var a=new Audit{scene=M6bProjectTools.ScenePath,settings=AssetDatabase.GetAssetPath(arena.Settings),shader=mat.shader.name,triangles=(int)mesh.GetIndexCount(0)/3,vertices=mesh.vertexCount,materials=prefab.GetComponent<MeshRenderer>().sharedMaterials.Length,renderers=prefab.GetComponentsInChildren<Renderer>(true).Length,bounds=mesh.bounds.size,center=mesh.bounds.center,diameter=arena.Settings.Diameter,radius=arena.Settings.Radius,metallic=mat.GetFloat("_Metallic"),smoothness=mat.GetFloat("_Smoothness"),colliderFree=prefab.GetComponentsInChildren<Collider>(true).Length==0,rigidbodyFree=prefab.GetComponentsInChildren<Rigidbody>(true).Length==0,rigFree=prefab.GetComponentsInChildren<Animator>(true).Length==0,readable=mesh.isReadable,floorColor=floor.color,textures=new[]{"BaseColor 512x512 sRGB + mips, compressed","Normal 512x512 linear + mips, compressed"},lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Select(l=>l.type+" intensity="+l.intensity+" colour="+l.color+" rotation="+l.transform.eulerAngles).ToArray()};
   if(a.triangles!=1224||a.materials!=1||a.renderers!=1||Vector3.Distance(a.bounds,Vector3.one)>.00001f||a.center.magnitude>.00001f||!a.colliderFree||!a.rigidbodyFree||!a.rigFree||a.readable||Mathf.Abs(a.diameter-.42f)>.0001f||arena.Settings.BallVisualPrefab!=prefab)throw new Exception("Cherry ball import invariant failed");
   Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"import_audit.json"),JsonUtility.ToJson(a,true));Debug.Log("CHERRY_BALL_ASSET_VALIDATE_PASS");
  }
  public static void Build(){Validate();AssetDatabase.ExportPackage(Folder,Path.Combine(M1MaleIntegrationTools.Evidence,"Exports/DD_Dodgeball_Cherry_v001_Unity.unitypackage"),ExportPackageOptions.Recurse);M6bCurrentBuildTools.Build();}
 }
}
