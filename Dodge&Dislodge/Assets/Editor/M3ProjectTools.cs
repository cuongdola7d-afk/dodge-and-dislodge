using System;using System.IO;using System.Linq;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEditor.Build;using UnityEditor.Build.Reporting;
using DodgeDislodge.M3;using DodgeDislodge.M0b;using DodgeDislodge.M2;using DodgeDislodge.M0d;
namespace DodgeDislodge.Editor {
 public static class M3ProjectTools {
  public const string ScenePath="Assets/Scenes/M3RagdollPrototype.unity",SettingsPath="Assets/M3/BodySettings.asset";
  [MenuItem("Dodge & Dislodge/M3/Open ragdoll prototype")]
  public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
  public static void Prepare(){
   Directory.CreateDirectory("Assets/M3");AssetDatabase.Refresh();
   var c=AssetDatabase.LoadAssetAtPath<M3Settings>(SettingsPath);
   if(c==null){c=ScriptableObject.CreateInstance<M3Settings>();AssetDatabase.CreateAsset(c,SettingsPath);}
   if(!File.Exists(ScenePath)){
    AssetDatabase.CopyAsset(M2ProjectTools.ScenePath,ScenePath);var s=EditorSceneManager.OpenScene(ScenePath);
    var marker=new GameObject("M3 ragdoll and body return HUD").AddComponent<M3Prototype>();marker.Settings=c;
    marker.LeftMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/LeftBlue.mat");marker.RightMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/RightOrange.mat");
    s.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<DodgeDislodge.M1.M1Prototype>()).Single().FramingHeight=9;
    var match=s.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Single();match.gameObject.AddComponent<M3State>();
    EditorSceneManager.SaveScene(s);
   }
   AssetDatabase.SaveAssets();Validate();
  }
  [MenuItem("Dodge & Dislodge/M3/Validate assets")]
  public static void Validate(){
   M2ProjectTools.Validate();
   var c=AssetDatabase.LoadAssetAtPath<M3Settings>(SettingsPath);
   if(c==null||c.RagdollSeconds<=0||c.DropHeight<=0||c.GetUpSeconds<=0||c.FallingGuardSeconds<=0||c.GetUpGuardSeconds<c.GetUpSeconds||c.MaximumLinearSpeed<=0||c.MaximumAngularSpeed<=0||c.PhysicsStep<=0||c.PhysicsStep>.02f||c.PublishSeconds<=0||c.MaximumHorizontalKick<0)throw new BuildFailedException("Invalid M3 config");
   foreach(var field in typeof(M3Settings).GetFields())if(field.FieldType==typeof(float)&&!float.IsFinite((float)field.GetValue(c)))throw new BuildFailedException("Nonfinite M3 config");
   var s=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!s.isLoaded;if(opened)s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
   try{
    var roots=s.GetRootGameObjects();var marker=roots.SelectMany(x=>x.GetComponentsInChildren<M3Prototype>()).Single();
    if(marker.Settings!=c||marker.LeftMaterial==null||marker.RightMaterial==null)throw new BuildFailedException("M3 presentation/config missing");
    if(roots.SelectMany(x=>x.GetComponentsInChildren<M3State>()).Count()!=1||roots.SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Count()!=1||roots.SelectMany(x=>x.GetComponentsInChildren<M2Prototype>()).Count()!=1)throw new BuildFailedException("M3 duplicate identity/state");
   }finally{if(opened)EditorSceneManager.CloseScene(s,true);}
   Debug.Log("[M3] Asset validation PASS: persistent match snapshot, unchanged M1 player identity, one M3 body runtime and retained M2.");
  }
  public static void RunCloudProbeEditor(){
   Prepare();EditorSceneManager.OpenScene(ScenePath);
   if(!Application.isBatchMode&&Environment.GetCommandLineArgs().Contains("-dd-m3-visual-evidence")){
    // Opt-in rendered evidence needs the Game view active for WaitForEndOfFrame.
    var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
   }
   EditorApplication.isPlaying=true;
  }
  public static void RunOfflineChecks(){Prepare();M2ProjectTools.RunOfflineChecks();}
  [MenuItem("Dodge & Dislodge/M3/Build Windows")]
  public static void BuildWindows(){
   Prepare();Directory.CreateDirectory("Builds/M3Windows");
   var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M3Windows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   if(r.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M3 build "+r.summary.result);
   Debug.Log("[M3] Windows build PASS: "+r.summary.outputPath);
  }
 }
}
