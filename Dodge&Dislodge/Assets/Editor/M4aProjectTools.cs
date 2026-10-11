using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEditor.Build;using UnityEditor.Build.Reporting;using DodgeDislodge.M4a;using DodgeDislodge.M0b;
namespace DodgeDislodge.Editor {
 public static class M4aProjectTools {
 public const string ScenePath="Assets/Scenes/M4aMatchLoopPrototype.unity";
 [MenuItem("Dodge & Dislodge/M4a/Open match loop")]public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
 public static void Prepare(){
 M3ProjectTools.Prepare();
 if(!File.Exists(ScenePath)){AssetDatabase.CopyAsset(M3ProjectTools.ScenePath,ScenePath);var s=EditorSceneManager.OpenScene(ScenePath);s.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Single().gameObject.AddComponent<M4aMatchLoop>();EditorSceneManager.SaveScene(s);}
 AssetDatabase.SaveAssets();
 var scenes=EditorBuildSettings.scenes;if(!scenes.Any(x=>x.path==ScenePath&&x.enabled))EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}.Concat(scenes.Where(x=>x.path!=ScenePath)).ToArray();
 Validate();
 }
 [MenuItem("Dodge & Dislodge/M4a/Validate")]public static void Validate(){
 M3ProjectTools.Validate();var s=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!s.isLoaded;if(opened)s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
 try{var roots=s.GetRootGameObjects();if(roots.SelectMany(x=>x.GetComponentsInChildren<M4aMatchLoop>()).Count()!=1)throw new BuildFailedException("M4a loop missing/duplicate");var m=roots.SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Single();if(m.GetComponent<M4aMatchLoop>()==null||m.GetComponent<DodgeDislodge.M3.M3State>()==null||m.GetComponent<DodgeDislodge.M0c.M0cRecoveryState>()==null)throw new BuildFailedException("M4a persistent state missing");}
 finally{if(opened)EditorSceneManager.CloseScene(s,true);}Debug.Log("[M4a] Asset validation PASS");}
 public static void RunOfflineChecks(){Prepare();M4aRegressionChecks.Run();M3ProjectTools.RunOfflineChecks();}
 public static void RunCloudProbeEditor(){Prepare();EditorSceneManager.OpenScene(ScenePath);if(!Application.isBatchMode){var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();}EditorApplication.isPlaying=true;}
 [MenuItem("Dodge & Dislodge/M4a/Build Windows")]public static void BuildWindows(){
 Prepare();Directory.CreateDirectory("Builds/M4aWindows");
 var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M4aWindows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
 if(r.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M4a build "+r.summary.result);Debug.Log("[M4a] Windows build PASS "+r.summary.outputPath);
 }
 }
}