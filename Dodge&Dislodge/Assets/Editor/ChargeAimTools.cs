using System.IO;
using DodgeDislodge.M2;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class ChargeAimTools {
  public const string SettingsPath="Assets/M4c/ChargeAimSettings.asset";
  public static void Prepare(){
   var settings=AssetDatabase.LoadAssetAtPath<M2ChargeAimSettings>(SettingsPath);
   if(!settings){settings=ScriptableObject.CreateInstance<M2ChargeAimSettings>();AssetDatabase.CreateAsset(settings,SettingsPath);}
   const string path="Assets/M4c/ChargeAimIndicator.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!mat){mat=new Material(Shader.Find("DodgeDislodge/ChargeAimIndicator"));AssetDatabase.CreateAsset(mat,path);}settings.Material=mat;EditorUtility.SetDirty(settings);
   var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{var component=root.GetComponent<M2ChargeAimIndicator>()??root.AddComponent<M2ChargeAimIndicator>();component.Settings=settings;PrefabUtility.SaveAsPrefabAsset(root,M1ProjectTools.PlayerPath);}finally{PrefabUtility.UnloadPrefabContents(root);}
   AssetDatabase.SaveAssets();Debug.Log("CHARGE_AIM_PREPARED");
  }
  public static void Build(){CrouchHighChecks.Run();PenetrationTools.Build();}
 }
}
