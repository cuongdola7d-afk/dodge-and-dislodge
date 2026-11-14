using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static class CharacterHairTools {
  public const string Folder="Assets/Art/Characters/HairCosmetics/Collection_v001";
  [MenuItem("Dodge & Dislodge/Character/Import hair collection")]
  public static void Prepare(){
   AssetDatabase.Refresh();
   var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
   var items=new List<M1HairCatalog.Item>();
   string[] codes={"M01","M02","M03","M04","M05","F01","F02","F03","F04","F05"};
   string[] ids={"mohawk","ivy_league","curls","modern_bowl","soft_mullet","twin_buns","short_wolf_cut","asymmetric_pixie","hime_cut","double_bubble_braids"};
   string[] names={"MOHAWK","IVY LEAGUE","CURLS","MODERN BOWL","SOFT MULLET","TWIN BUNS","SHORT WOLF CUT","ASYMMETRIC PIXIE","HIME CUT","DOUBLE BUBBLE BRAIDS"};
   var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Characters/RoundAthleteMale/Materials/DD_MAT_HairBrown.mat");
   items.Add(catalog.Resolve("hair.default.male",0));items.Add(catalog.Resolve("hair.default.female",1));
   var ivy=catalog.Items.First(i=>i.Id==M1HairPresentation.IvyId);ivy.Male=true;ivy.Female=false;ivy.CharacterSelectable=true;ivy.DisplayName="IVY LEAGUE";
   for(int i=0;i<codes.Length;i++){
    string path=codes[i]=="M02"?HairCosmeticTools.Folder+"/DD_Hair_IvyLeague_v001.fbx":Folder+"/DD_Hair_"+codes[i]+"_v001.fbx";
    var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;importer.bakeAxisConversion=true;importer.globalScale=1;importer.useFileScale=true;importer.SaveAndReimport();
    byte sex=codes[i][0]=='F'?(byte)1:(byte)0;
    var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(sex==1?HairCosmeticTools.Female:HairCosmeticTools.Male));
    var hair=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
    try{
     model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;
     var body=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));var head=body.bones.First(t=>t.name=="Head");
     var filter=hair.GetComponentInChildren<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name=codes[i]+"_HeadLocal";
     // Collection FBX uses Blender -Y front; the current character FBX faces Unity +Z.
     // Convert the collection's forward convention before binding into the existing Head.
     var matrix=head.worldToLocalMatrix*Matrix4x4.Rotate(Quaternion.Euler(0,180,0))*filter.transform.localToWorldMatrix;var normalsMatrix=matrix.inverse.transpose;var v=mesh.vertices;var n=mesh.normals;
     if(codes[i]=="F05")File.WriteAllText("Temp/CharacterAxes.txt","conversion v2\nhead "+head.localToWorldMatrix+"\nhair "+filter.transform.localToWorldMatrix+"\nroot "+hair.transform.localToWorldMatrix+"\nsource bounds "+mesh.bounds);
     for(int j=0;j<v.Length;j++){v[j]=matrix.MultiplyPoint3x4(v[j]);n[j]=normalsMatrix.MultiplyVector(n[j]).normalized;}mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();
     string meshPath=codes[i]=="M02"?HairCosmeticTools.Folder+"/IvyLeague_HeadLocal.asset":Folder+"/"+codes[i]+"_HeadLocal.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
     if(old){old.Clear();old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.triangles=mesh.triangles;old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,meshPath);
     string id="hair."+ids[i]+".brown.v1";var item=catalog.Items.FirstOrDefault(x=>x.Id==id)??new M1HairCatalog.Item();
     item.Id=id;item.DisplayName=names[i];item.Male=sex==0;item.Female=sex==1;item.CharacterSelectable=true;item.HeadLocalMesh=mesh;item.Material=material;
     items.Add(item);
    }finally{UnityEngine.Object.DestroyImmediate(model);UnityEngine.Object.DestroyImmediate(hair);}
   }
   catalog.Items=items.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
   Debug.Log("CHARACTER_HAIR_IMPORT: "+items.Count+" choices; male="+items.Count(i=>i.Male)+" female="+items.Count(i=>i.Female));
  }
 }
}
