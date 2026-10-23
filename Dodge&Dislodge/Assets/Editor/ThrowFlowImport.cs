using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class ThrowFlowImport {
  public const string Folder=M1MaleIntegrationTools.AnimationRoot+"/Throw";
  public static void Run(){
   Directory.CreateDirectory(Folder);
   foreach(var file in Directory.GetFiles(Path.Combine(M1MaleIntegrationTools.Evidence,"Exports"),"*.fbx"))File.Copy(file,Path.Combine(Folder,Path.GetFileName(file)),true);
   AssetDatabase.Refresh();var avatar=AssetDatabase.LoadAllAssetsAtPath(M1MaleIntegrationTools.Model).OfType<Avatar>().Single();
   foreach(var file in Directory.GetFiles(Folder,"*.fbx")){
    var path=file.Replace('\\','/');var i=(ModelImporter)AssetImporter.GetAtPath(path);
    i.animationType=ModelImporterAnimationType.Generic;i.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;i.sourceAvatar=avatar;
    i.motionNodeName="Root";i.globalScale=1;i.useFileScale=true;i.bakeAxisConversion=true;i.preserveHierarchy=true;i.optimizeGameObjects=false;
    i.importAnimation=true;i.importCameras=false;i.importLights=false;i.animationCompression=ModelImporterAnimationCompression.Off;i.resampleCurves=false;
    var clips=i.defaultClipAnimations;if(clips.Length!=1)throw new Exception("One action expected: "+path);
    var c=clips[0];c.loopTime=c.loopPose=false;c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;i.clipAnimations=clips;i.SaveAndReimport();
   }
   var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
   try{var v=root.GetComponent<M1CharacterVisual>();v.ThrowLow=M1MaleIntegrationTools.Animation(Folder+"/DD_Male@ThrowLow_v013.fbx");v.ThrowHigh=M1MaleIntegrationTools.Animation(Folder+"/DD_Male@ThrowHigh_v013.fbx");v.GripEnabled=true;PrefabUtility.SaveAsPrefabAsset(root,M1ProjectTools.PlayerPath);}
   finally{PrefabUtility.UnloadPrefabContents(root);}
   M1MaleIntegrationTools.Validate();CameraControlsChecks.Run();Debug.Log("THROW_FLOW_IMPORT_PASS");
  }
 }
}
