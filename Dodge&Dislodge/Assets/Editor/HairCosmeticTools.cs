using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static class HairCosmeticTools {
  public const string Folder="Assets/Art/Characters/HairCosmetics/IvyLeague_v001";
  public const string Male="Assets/Art/Characters/RoundAthleteMale/DD_Male_Crouch_Model_v011.fbx";
  public const string Female="Assets/Art/Characters/RoundAthleteFemale/DD_Female_Model_v002.fbx";
  public static void Prepare(){
   AssetDatabase.Refresh();var importer=(ModelImporter)AssetImporter.GetAtPath(Folder+"/DD_Hair_IvyLeague_v001.fbx");
   importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;importer.bakeAxisConversion=true;importer.globalScale=1;importer.useFileScale=true;importer.SaveAndReimport();
   var male=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Male));var hair=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/DD_Hair_IvyLeague_v001.fbx"));
   try {
    var body=male.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));var head=body.bones.First(t=>t.name=="Head");
    var filter=hair.GetComponentInChildren<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name="IvyLeague_HeadLocal_v001";
    var matrix=head.worldToLocalMatrix*filter.transform.localToWorldMatrix;var v=mesh.vertices;var n=mesh.normals;
    for(int i=0;i<v.Length;i++){v[i]=matrix.MultiplyPoint3x4(v[i]);n[i]=matrix.inverse.transpose.MultiplyVector(n[i]).normalized;}
    mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();
    string path=Folder+"/IvyLeague_HeadLocal.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
    var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");if(!catalog){catalog=ScriptableObject.CreateInstance<M1HairCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/Resources/HairCosmeticCatalog.asset");}
    var entries=catalog.Items.ToList();
    var ivy=entries.FirstOrDefault(i=>i.Id==M1HairPresentation.IvyId);
    if(ivy==null){ivy=new M1HairCatalog.Item{Id=M1HairPresentation.IvyId};entries.Add(ivy);}
    ivy.Male=true;ivy.Female=false;ivy.DisplayName="IVY LEAGUE";ivy.CharacterSelectable=true;ivy.HeadLocalMesh=mesh;
    ivy.Material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Characters/RoundAthleteMale/Materials/DD_MAT_HairBrown.mat");
    catalog.Items=entries.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
    Directory.CreateDirectory("../Evidence");using(var log=new StreamWriter("../Evidence/import_audit.txt")){
     log.WriteLine("Ivy triangles="+mesh.triangles.Length/3+" vertices="+mesh.vertexCount+" world bounds="+filter.GetComponent<Renderer>().bounds+" head="+head.position);
     foreach(string model in new[]{Male,Female}){
      var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));try {
       log.WriteLine(model);foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
        log.WriteLine(r.name+" triangles="+r.sharedMesh.triangles.Length/3+" vertices="+r.sharedMesh.vertexCount+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m.name))+" bones="+r.bones.Length);
        if(r.name.Contains("Hair")){var used=r.sharedMesh.boneWeights.Select(w=>r.bones[w.boneIndex0].name+":"+w.weight0).Distinct();log.WriteLine("dominant weights="+string.Join(",",used));}
       }
      }finally{UnityEngine.Object.DestroyImmediate(go);}
     }
    }
    Debug.Log("HAIR_PREPARE_PASS triangles="+mesh.triangles.Length/3);
   }finally{UnityEngine.Object.DestroyImmediate(male);UnityEngine.Object.DestroyImmediate(hair);}
  }
 }
}
