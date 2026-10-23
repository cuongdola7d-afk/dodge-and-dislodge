using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class RunIdleArmsTools {
  public const string Folder=M1MaleIntegrationTools.AnimationRoot+"/Locomotion";
  public const string IdleFolder=M1MaleIntegrationTools.AnimationRoot+"/Idle";
  public static readonly string[] Directions={"Forward","Backward","Left","Right"};
  public static AnimationClip[] Clips(bool old)=>Directions.Select(d=>M1MaleIntegrationTools.Animation(old?CompactRunArmsTools.Folder+"/DD_Run_"+d+"_v015_CompactArms.fbx":Folder+"/DD_Run_"+d+"_v016_ActiveArms.fbx")).ToArray();
  public static void Prepare(){
   Directory.CreateDirectory(Folder);
   AssetDatabase.Refresh();var avatar=AssetDatabase.LoadAllAssetsAtPath(M1MaleIntegrationTools.Model).OfType<Avatar>().Single();
   foreach(var file in Directory.GetFiles(Folder,"*.fbx")){
    var i=(ModelImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));i.animationType=ModelImporterAnimationType.Generic;i.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;i.sourceAvatar=avatar;
    i.motionNodeName="Root";i.globalScale=1;i.useFileScale=true;i.bakeAxisConversion=true;i.preserveHierarchy=true;i.optimizeGameObjects=false;i.importAnimation=true;i.importCameras=i.importLights=false;
    i.animationCompression=ModelImporterAnimationCompression.Off;i.resampleCurves=false;var clips=i.defaultClipAnimations;if(clips.Length!=1)throw new Exception("Unexpected FBX actions");var c=clips[0];c.loopTime=true;c.loopPose=false;c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;i.clipAnimations=clips;i.SaveAndReimport();
   }
   var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);try{var visual=root.GetComponent<M1CharacterVisual>();visual.RunDirections=Clips(false);visual.HeldRunDirections=Clips(true);visual.FreeIdle=M1MaleIntegrationTools.Animation(IdleFolder+"/DD_FreeIdle_v016.fbx");PrefabUtility.SaveAsPrefabAsset(root,M1ProjectTools.PlayerPath);}finally{PrefabUtility.UnloadPrefabContents(root);}
   Audit();AssetDatabase.SaveAssets();Debug.Log("RUN_ARMS_IMPORT_PASS");
  }
  public static void Audit(){
   var lines=new List<string>();var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath));var v=root.GetComponent<M1CharacterVisual>();v.enabled=false;
   const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
   try{
    var old=Clips(true);var updated=Clips(false);
    var ts=v.Character.GetComponentsInChildren<Transform>(true).Where(t=>!t.GetComponent<Renderer>()&&t!=v.Character.transform).ToArray();
    for(int d=0;d<4;d++){
     if(Mathf.Abs(old[d].length-updated[d].length)>.00001f)throw new Exception("Clip duration changed");
     // FBX resampling: verify every unchanged bone at half-frame intervals.
     for(int f=0;f<=48;f++){
      float t=old[d].length*f/48;old[d].SampleAnimation(v.Character.gameObject,t);var pos=ts.Select(x=>x.localPosition).ToArray();var rot=ts.Select(x=>x.localRotation).ToArray();var scale=ts.Select(x=>x.localScale).ToArray();
      updated[d].SampleAnimation(v.Character.gameObject,t);
      for(int b=0;b<ts.Length;b++){bool arm=new[]{"Clavicle.","UpperArm.","ForeArm.","Hand."}.Any(ts[b].name.StartsWith);if(Vector3.Distance(pos[b],ts[b].localPosition)>.00001f||Vector3.Distance(scale[b],ts[b].localScale)>.00001f||!arm&&Quaternion.Angle(rot[b],ts[b].localRotation)>.02f)throw new Exception("Unexpected non-arm change "+ts[b].name);}
     }
    }
    foreach(bool before in new[]{true,false}){
     typeof(M1CharacterVisual).GetField("compactPoleBias",flags).SetValue(v,before?.35f:.15f);var clip=Clips(before)[0];float maxHand=0,maxElbow=0,minBend=180,maxBend=0;
     for(int f=0;f<=48;f++){
      clip.SampleAnimation(v.Character.gameObject,clip.length*f/48);typeof(M1CharacterVisual).GetMethod("ConfigureSkins",flags).Invoke(v,null);typeof(M1CharacterVisual).GetMethod("ConfigureGrip",flags).Invoke(v,null);
      foreach(string side in new[]{"L","R"}){
       var upper=ts.First(t=>t.name=="UpperArm."+side);var fore=ts.First(t=>t.name=="ForeArm."+side);var hand=ts.First(t=>t.name=="Hand."+side);var h=hand.position;var e=fore.position;
       var arm=typeof(M1CharacterVisual).GetField(side=="R"?"rightArm":"leftArm",flags).GetValue(v);typeof(M1CharacterVisual).GetMethod("ClearLocomotionArm",flags).Invoke(v,new object[]{arm,1f});
       maxHand=Mathf.Max(maxHand,Vector3.Distance(h,hand.position));maxElbow=Mathf.Max(maxElbow,Vector3.Distance(e,fore.position));float bend=Vector3.Angle(fore.position-upper.position,hand.position-fore.position);minBend=Mathf.Min(minBend,bend);maxBend=Mathf.Max(maxBend,bend);
      }
     }
     lines.Add($"{(before?"BEFORE":"AFTER")} runtime ClearFreeArm displacement: hand max {maxHand:R}m elbow max {maxElbow:R}m; final flexion {minBend:R}..{maxBend:R}deg");
    }
    lines.Add("PASS four clips same duration; non-arm rotations, ALL bone translations/scales unchanged after FBX import at 49 samples each. Same avatar; no model/rest/weight edits.");
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"run_arms_import_audit.txt"),lines);Debug.Log(string.Join("\n",lines));
   }finally{UnityEngine.Object.DestroyImmediate(root);}
  }
  public static void Build(){ChargeAimTools.Build();}
  public static void PrepareAndTest(){Prepare();M1MaleGameplayChecks.RunArmsBatch();}
 }
}

