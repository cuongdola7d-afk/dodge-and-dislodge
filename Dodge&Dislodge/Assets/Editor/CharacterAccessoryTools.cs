using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static class CharacterAccessoryTools {
  public const string Folder="Assets/Art/Characters/Accessories/Collection_v001";
  public static readonly string[] Styles={"GoldChain","SilverHelix","BlackShades","ChampionBelt","Headphones","ShortCape"};
  public static readonly string[] Ids={"gold_chain","silver_helix","black_shades","champion_belt","headphones","short_cape"};
  public static readonly string[] Titles={"GOLD CHAIN","SILVER HELIX","BLACK SHADES","CHAMPION BELT","HEADPHONES","SHORT CAPE"};
  [MenuItem("Dodge & Dislodge/Character/Import accessories")]
  public static void Prepare(){
   AssetDatabase.Refresh();var catalog=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");
   if(!catalog){catalog=ScriptableObject.CreateInstance<M1AccessoryCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/Resources/AccessoryCatalog.asset");}
   var materials=new Dictionary<string,Material>();
   Material Make(string name,Color color,float metallic,float smooth){
    string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
    m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",2);EditorUtility.SetDirty(m);materials[name]=m;return m;
   }
   Make("ACC_Gold",new Color(.98f,.66f,.17f),.45f,.58f);Make("ACC_Silver",new Color(.8f,.86f,.92f),.6f,.62f);Make("ACC_Ink",new Color(.023f,.032f,.047f),0,.36f);Make("ACC_Navy",new Color(.035f,.07f,.14f),0,.30f);
   Make("ACC_Cream",new Color(.96f,.9f,.75f),0,.30f);Make("ACC_Red",new Color(.86f,.055f,.14f),0,.28f);Make("ACC_Lens",new Color(.025f,.037f,.05f),.1f,.74f);Make("ACC_LightGold",new Color(1,.80f,.34f),.35f,.55f);
   var items=new List<M1AccessoryCatalog.Item>();
   foreach(byte sex in new byte[]{0,1}){
    var none=catalog.Resolve(M1AccessoryCatalog.None,sex)??new M1AccessoryCatalog.Item();none.Id=M1AccessoryCatalog.None;none.Character=sex;none.DisplayName="None";items.Add(none);
    for(int i=0;i<Styles.Length;i++){
     string gender=sex==0?"Male":"Female",path=Folder+"/DD_ACC_"+Styles[i]+"_"+gender+"_v001.fbx";
     var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;importer.bakeAxisConversion=true;importer.globalScale=1;importer.useFileScale=true;importer.animationType=ModelImporterAnimationType.Generic;importer.SaveAndReimport();
     var src=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(sex==0?HairCosmeticTools.Male:HairCosmeticTools.Female));
     try{
      var skin=src.GetComponentInChildren<SkinnedMeshRenderer>();var body=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));var mesh=UnityEngine.Object.Instantiate(skin.sharedMesh);mesh.name=Styles[i]+"_"+gender+"_BodyLocal";
      var matrix=body.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;var normal=matrix.inverse.transpose;mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();
      var names=skin.bones.Select(b=>b.name).ToArray();mesh.bindposes=names.Select(n=>body.sharedMesh.bindposes[Array.FindIndex(body.bones,b=>b.name==n)]).ToArray();mesh.RecalculateBounds();
      if(mesh.boneWeights.Any(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f))throw new Exception("Unweighted accessory");
      string mp=Folder+"/"+mesh.name+".asset";var target=AssetDatabase.LoadAssetAtPath<Mesh>(mp);
      if(target){target.Clear();target.vertices=mesh.vertices;target.normals=mesh.normals;target.uv=mesh.uv;target.boneWeights=mesh.boneWeights;target.bindposes=mesh.bindposes;target.subMeshCount=mesh.subMeshCount;for(int sub=0;sub<mesh.subMeshCount;sub++)target.SetTriangles(mesh.GetTriangles(sub),sub);target.RecalculateBounds();target.UploadMeshData(false);EditorUtility.SetDirty(target);UnityEngine.Object.DestroyImmediate(mesh);}else{target=mesh;AssetDatabase.CreateAsset(target,mp);}
      // Preserve garment-only morphs when rebuilding the body-local mesh in place.
      target.ClearBlendShapes();var original=skin.sharedMesh;
      for(int shape=0;shape<original.blendShapeCount;shape++)for(int frame=0;frame<original.GetBlendShapeFrameCount(shape);frame++){
       var dv=new Vector3[original.vertexCount];var dn=new Vector3[dv.Length];var dt=new Vector3[dv.Length];original.GetBlendShapeFrameVertices(shape,frame,dv,dn,dt);
       for(int v=0;v<dv.Length;v++){dv[v]=matrix.MultiplyVector(dv[v]);dn[v]=normal.MultiplyVector(dn[v]);dt[v]=normal.MultiplyVector(dt[v]);}
       target.AddBlendShapeFrame(original.GetBlendShapeName(shape),original.GetBlendShapeFrameWeight(shape,frame),dv,dn,dt);
      }
      EditorUtility.SetDirty(target);
      string id="accessory."+Ids[i]+".v1";var item=catalog.Items.FirstOrDefault(x=>x.Id==id&&x.Character==sex)??new M1AccessoryCatalog.Item();item.Id=id;item.DisplayName=Titles[i];item.Character=sex;item.Mesh=target;item.Bones=names;
      item.Materials=skin.sharedMaterials.Select(m=>materials.First(pair=>m.name.StartsWith(pair.Key,StringComparison.Ordinal)).Value).ToArray();items.Add(item);
      Debug.Log("ACCESSORY_IMPORT "+id+" "+gender+" vertices="+target.vertexCount+" triangles="+target.triangles.Length/3);
     }finally{UnityEngine.Object.DestroyImmediate(src);UnityEngine.Object.DestroyImmediate(model);}
    }
   }
   catalog.Items=items.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
  }
 }
}
