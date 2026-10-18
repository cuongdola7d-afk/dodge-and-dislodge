using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
public static class MaleLocomotionImport {
 public const string Folder=M1MaleIntegrationTools.Assets+"/Locomotion_v012";
 static readonly string[] Directions={"Forward","Backward","Left","Right"};
 static AnimationClip Load(string name)=>M1MaleIntegrationTools.Animation(Folder+"/DD_Male@"+name+"_v012.fbx");
 public static void Run(){
  Directory.CreateDirectory(Folder);
  foreach(var file in Directory.GetFiles(Path.Combine(M1MaleIntegrationTools.Evidence,"Exports"),"*.fbx"))File.Copy(file,Path.Combine(Folder,Path.GetFileName(file)),true);
  AssetDatabase.Refresh();
  var avatar=AssetDatabase.LoadAllAssetsAtPath(M1MaleIntegrationTools.Model).OfType<Avatar>().Single();
  foreach(var file in Directory.GetFiles(Folder,"*.fbx")){
   string path=file.Replace('\\','/');var i=(ModelImporter)AssetImporter.GetAtPath(path);
   i.animationType=ModelImporterAnimationType.Generic;i.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;i.sourceAvatar=avatar;
   i.motionNodeName="Root";i.globalScale=1;i.useFileScale=true;i.bakeAxisConversion=true;i.preserveHierarchy=true;i.optimizeGameObjects=false;
   i.importAnimation=true;i.importCameras=false;i.importLights=false;i.animationCompression=ModelImporterAnimationCompression.Off;i.resampleCurves=false;
   var clips=i.defaultClipAnimations;if(clips.Length!=1)throw new Exception("Expected one explicit action: "+path);
   var c=clips[0];c.loopTime=!path.Contains("Jump")&&!path.Contains("Dash");c.loopPose=false;
   c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
   i.clipAnimations=clips;i.SaveAndReimport();
  }
  var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
  try {var v=root.GetComponent<M1CharacterVisual>();
   v.WalkDirections=Directions.Select(d=>Load("Walk_"+d)).ToArray();v.RunDirections=Directions.Select(d=>Load("Run_"+d)).ToArray();
   v.CrouchDirections=Directions.Select(d=>Load("Crouch_"+d)).ToArray();v.DashDirections=Directions.Select(d=>Load("Dash_"+d)).ToArray();v.JumpMotion=Load("Jump");
   PrefabUtility.SaveAsPrefabAsset(root,M1ProjectTools.PlayerPath);
  } finally {PrefabUtility.UnloadPrefabContents(root);}
  M1MaleIntegrationTools.Validate();MaleLocomotionChecks.Run();
  Debug.Log("LOCOMOTION_IMPORT_PASS: 17 clips, approved stationary crouch/throw references retained");
 }
}}
