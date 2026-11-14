using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static class CharacterOutfitTools {
  public const string Folder="Assets/Art/Characters/Outfits/VarsityBlue_v001";
  [MenuItem("Dodge & Dislodge/Character/Import Varsity Blue")]
  public static void Prepare(){
   AssetDatabase.Refresh();var catalog=Resources.Load<M1OutfitCatalog>("OutfitCatalog");
   if(!catalog){catalog=ScriptableObject.CreateInstance<M1OutfitCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/Resources/OutfitCatalog.asset");}
   Material Make(string name,Color color){string p=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
    if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
    m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.24f);m.SetFloat("_WorkflowMode",0);m.EnableKeyword("_SPECULAR_SETUP");m.SetColor("_SpecColor",new Color(.015f,.015f,.015f));EditorUtility.SetDirty(m);return m;
   }
   var navy=Make("Raglan_Navy",new Color(.055f,.10f,.19f));
   var mats=new[]{Make("Varsity_Blue",new Color(.055f,.29f,.76f)),Make("Varsity_Cream",new Color(.96f,.9f,.74f)),Make("Varsity_Orange",new Color(1,.38f,.08f))};
   var orangeBody=Make("Varsity_OrangeBody",new Color(1,.36f,.095f));var coral=Make("Hoodie_Coral",new Color(1,.31f,.17f));var darkCoral=Make("Hoodie_DarkCoral",new Color(.79f,.18f,.08f));var darkNavy=Make("Tracksuit_DarkNavy",new Color(.035f,.06f,.12f));
   var items=new List<M1OutfitCatalog.Item>();
   foreach(byte sex in new byte[]{0,1})foreach(string style in new[]{"VarsityBlue","VarsityOrange","CreamRaglan","NavyTracksuit","CoralHoodie"}){
    string gender=sex==0?"Male":"Female",id="outfit."+(style=="VarsityBlue"?"varsity_blue":style=="VarsityOrange"?"varsity_orange":style=="CreamRaglan"?"cream_raglan":style=="NavyTracksuit"?"navy_tracksuit":"coral_hoodie")+"."+gender.ToLowerInvariant()+".v1";
    var standard=catalog.Resolve(M1OutfitCatalog.Default(sex),sex)??new M1OutfitCatalog.Item();standard.Id=M1OutfitCatalog.Default(sex);standard.Character=sex;standard.DisplayName="DEFAULT";if(style=="VarsityBlue")items.Add(standard);
    string assetFolder="Assets/Art/Characters/Outfits/"+style+"_v001";
    string path=assetFolder+"/DD_"+style+"_"+gender+"_v001.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
    importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;importer.bakeAxisConversion=true;importer.globalScale=1;importer.useFileScale=true;importer.animationType=ModelImporterAnimationType.Generic;importer.SaveAndReimport();
    var src=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(sex==0?HairCosmeticTools.Male:HairCosmeticTools.Female));
    try{
     var skin=src.GetComponentInChildren<SkinnedMeshRenderer>();var body=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));
     if(!skin)throw new Exception("FBX has no skinned shirt; export must include its armature: "+path);
     var mesh=UnityEngine.Object.Instantiate(skin.sharedMesh);mesh.name=style+"_"+gender+"_BodyLocal";
     var matrix=body.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;var normal=matrix.inverse.transpose;
     mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();
     mesh.bindposes=mesh.bindposes.Select(b=>b*matrix.inverse).ToArray();mesh.RecalculateBounds();
     var names=skin.bones.Select(b=>b.name).ToArray();
     var targetBind=names.Select(n=>body.sharedMesh.bindposes[Array.FindIndex(body.bones,b=>b.name==n)]).ToArray();
     File.WriteAllText("Temp/OutfitBind_"+gender+".txt","matrix "+matrix+"\nsource shirt bind Head "+mesh.bindposes[Array.IndexOf(names,"Head")]+"\ntarget body bind Head "+targetBind[Array.IndexOf(names,"Head")]+"\nsource shirt transform "+skin.transform.localToWorldMatrix+"\ntarget body transform "+body.transform.localToWorldMatrix);
     mesh.bindposes=targetBind;if(names.Any(n=>!body.bones.Any(b=>b.name==n)))throw new Exception("Missing outfit bone in "+gender);
     if(mesh.boneWeights.Any(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f))throw new Exception("Unweighted outfit vertex");
     string mp=assetFolder+"/"+mesh.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(mp);
     if(old){old.Clear();old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.boneWeights=mesh.boneWeights;old.bindposes=mesh.bindposes;old.subMeshCount=mesh.subMeshCount;for(int sub=0;sub<mesh.subMeshCount;sub++)old.SetTriangles(mesh.GetTriangles(sub),sub);old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,mp);
     var item=catalog.Items.FirstOrDefault(i=>i.Id==id)??new M1OutfitCatalog.Item();item.Id=id;item.Character=sex;item.DisplayName=style=="VarsityBlue"?"VARSITY BLUE":style=="VarsityOrange"?"VARSITY ORANGE":style=="CreamRaglan"?"CREAM RAGLAN":style=="NavyTracksuit"?"NAVY TRACKSUIT":"CORAL HOODIE";item.ReplacesLowerGarment=style=="NavyTracksuit";item.Mesh=mesh;item.Bones=names;
     item.Materials=skin.sharedMaterials.Select(m=>m.name.Contains("Cream")?mats[1]:m.name.Contains("DarkCoral")?darkCoral:m.name.Contains("Coral")?coral:m.name.Contains("DarkNavy")?darkNavy:m.name.Contains("Navy")?navy:m.name.Contains("OrangeBody")?orangeBody:m.name.Contains("Orange")?mats[2]:mats[0]).ToArray();items.Add(item);
     Debug.Log("OUTFIT_IMPORT "+gender+" vertices="+mesh.vertexCount+" triangles="+mesh.triangles.Length/3+" bones="+string.Join(",",names));
    }finally{UnityEngine.Object.DestroyImmediate(src);UnityEngine.Object.DestroyImmediate(model);}
   }
   catalog.Items=items.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
  }
 }
}
