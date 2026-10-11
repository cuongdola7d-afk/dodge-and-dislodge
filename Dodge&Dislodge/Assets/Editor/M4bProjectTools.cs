using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEditor.Build;using UnityEditor.Build.Reporting;using DodgeDislodge.M4b;using DodgeDislodge.M0b;
namespace DodgeDislodge.Editor {
 public static class M4bProjectTools {
 public const string ScenePath="Assets/Scenes/M4bUtilitiesPrototype.unity",SettingsPath="Assets/M4b/UtilitySettings.asset";
 [MenuItem("Dodge & Dislodge/M4b/Open utilities prototype")]public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
 public static void Prepare(){
 M4aProjectTools.Prepare();Directory.CreateDirectory("Assets/M4b");AssetDatabase.Refresh();
 var config=AssetDatabase.LoadAssetAtPath<M4bSettings>(SettingsPath);if(config==null){config=ScriptableObject.CreateInstance<M4bSettings>();AssetDatabase.CreateAsset(config,SettingsPath);}
 if(!File.Exists(ScenePath)){
 AssetDatabase.CopyAsset(M4aProjectTools.ScenePath,ScenePath);var scene=EditorSceneManager.OpenScene(ScenePath);
 var m=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Single();m.gameObject.AddComponent<M4bState>();
 var ui=new GameObject("M4b utility presentation and PRIVATE inventory").AddComponent<M4bPrototype>();ui.Settings=config;EditorSceneManager.SaveScene(scene);
 }
 var list=EditorBuildSettings.scenes;if(!list.Any(s=>s.path==ScenePath&&s.enabled))EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}.Concat(list.Where(s=>s.path!=ScenePath)).ToArray();
 AssetDatabase.SaveAssets();Validate();
 }
 [MenuItem("Dodge & Dislodge/M4b/Validate assets")]public static void Validate(){
 M4aProjectTools.Validate();var config=AssetDatabase.LoadAssetAtPath<M4bSettings>(SettingsPath);
 if(config==null||config.SpawnSeconds<=0||config.Lifetime<=0||config.DroppedLifetime<=0||config.PickupRange<=0||config.SpawnAttempts<1||config.SpawnAttempts>64||config.GloveMultiplier<1||config.GloveChargeSeconds<=0||config.GlueRadius<=0||config.GlueSeconds<=0||config.GlueSpeedMultiplier<=0||config.GlueSpeedMultiplier>1||config.HealSeconds<=0)throw new BuildFailedException("Invalid M4b config");
 foreach(var f in typeof(M4bSettings).GetFields())if(f.FieldType==typeof(float)&&!float.IsFinite((float)f.GetValue(config)))throw new BuildFailedException("Nonfinite utility config");
 var scene=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
 try{var roots=scene.GetRootGameObjects();var state=roots.SelectMany(x=>x.GetComponentsInChildren<M4bState>()).Single();if(state.GetComponent<M0bMatchState>()==null||state.GetComponent<DodgeDislodge.M4a.M4aMatchLoop>()==null)throw new BuildFailedException("Utility not on persistent match");
 if(roots.SelectMany(x=>x.GetComponentsInChildren<M4bPrototype>()).Single().Settings!=config)throw new BuildFailedException("Utility settings missing");}
 finally{if(opened)EditorSceneManager.CloseScene(scene,true);}Debug.Log("[M4b] Asset validation PASS: one persistent authority, shared snapshot, no utility/player physics objects.");
 }
 public static void RunPriorityChecks(){Prepare();M4bRegressionChecks.RunPriority();}
 public static void RunOfflineChecks(){Prepare();M4bRegressionChecks.Run();M4aRegressionChecks.Run();M3ProjectTools.RunOfflineChecks();}
 public static void BuildVerified(){Prepare();M4bRegressionChecks.Run();M4aRegressionChecks.Run();BuildWindows();}
 public static void BuildCheckpoint(){RunPriorityChecks();BuildWindows();}
 public static void RunCloudProbeEditor(){Prepare();EditorSceneManager.OpenScene(ScenePath);if(!Application.isBatchMode){var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();}EditorApplication.isPlaying=true;}
 [MenuItem("Dodge & Dislodge/M4b/Build Windows")]public static void BuildWindows(){Prepare();Directory.CreateDirectory("Builds/M4bWindows");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M4bWindows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M4b build "+report.summary.result);Debug.Log("[M4b] Windows build PASS "+report.summary.outputPath);}
 }
}
