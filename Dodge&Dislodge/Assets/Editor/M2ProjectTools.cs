using System;using System.IO;using System.Linq;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;
using Unity.Netcode;using UnityEditor;using UnityEditor.Build;using UnityEditor.Build.Reporting;using UnityEditor.SceneManagement;using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class M2ProjectTools {
  public const string ScenePath="Assets/Scenes/M2BallLoopPrototype.unity",SettingsPath="Assets/M2/BallLoopSettings.asset";
  [MenuItem("Dodge & Dislodge/M2/Open ball loop")]
  public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
  public static void Prepare() {
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
   Directory.CreateDirectory("Assets/M2");AssetDatabase.Refresh();
   var config=AssetDatabase.LoadAssetAtPath<M2BallSettings>(SettingsPath);
   if(config==null){config=ScriptableObject.CreateInstance<M2BallSettings>();AssetDatabase.CreateAsset(config,SettingsPath);}
   if(!File.Exists(ScenePath)) {
    AssetDatabase.CopyAsset(M1ProjectTools.ScenePath,ScenePath);
    var scene=EditorSceneManager.OpenScene(ScenePath);
    var prototype=new GameObject("M2 one-ball loop and private charge HUD").AddComponent<M2Prototype>();prototype.Settings=config;
    EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();Validate();
  }
  [MenuItem("Dodge & Dislodge/M2/Validate assets")]
  public static void Validate() {
   M1ProjectTools.Validate();
   var c=AssetDatabase.LoadAssetAtPath<M2BallSettings>(SettingsPath);
   if(c==null||c.PickupRange<=0||c.ChargeSeconds<=0||c.MinimumSpeed<=0||c.MaximumSpeed<c.MinimumSpeed||c.ControlSeconds<=0||c.OutsideSeconds<=0||!float.IsFinite(c.PickupSeconds)||c.PickupSeconds<=0||!float.IsFinite(c.RetrievalStopSpeed)||c.RetrievalStopSpeed<=0||!float.IsFinite(c.RetrievalWaitSeconds)||c.RetrievalWaitSeconds<=0)throw new BuildFailedException("Invalid M2 loop config");
   var scene=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
   try {
    var roots=scene.GetRootGameObjects();
    if(roots.SelectMany(o=>o.GetComponentsInChildren<M2Prototype>()).Single().Settings!=c)throw new BuildFailedException("Missing loop configuration");
    if(roots.SelectMany(o=>o.GetComponentsInChildren<M1Prototype>()).Count()!=1||roots.SelectMany(o=>o.GetComponentsInChildren<M0dArena>()).Count()!=1)throw new BuildFailedException("Duplicate presentation");
    var n=roots.SelectMany(o=>o.GetComponentsInChildren<NetworkManager>()).Single();
    if(n.NetworkConfig.NetworkTopology!=NetworkTopologyTypes.DistributedAuthority||n.NetworkConfig.PlayerPrefab!=AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath))throw new BuildFailedException("Wrong DA prefab");
    var match=roots.SelectMany(o=>o.GetComponentsInChildren<M0bMatchState>()).Single();
    if(!match.NetworkObject.DontDestroyWithOwner||match.GetComponent<M0cRecoveryState>()==null||match.GetComponent<M0dBallState>()==null)throw new BuildFailedException("Persistent recovery/ball missing");
   }finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
   Debug.Log("[M2] Asset validation PASS");
  }
  public static void RunOfflineChecks(){Prepare();M2RegressionChecks.Run();M1RegressionChecks.Run();M0dRegressionChecks.Run();M0aOfflinePlayCheck.Run();}
  [MenuItem("Dodge & Dislodge/M2/Build Windows")]
  public static void BuildWindows() {
   Prepare();Directory.CreateDirectory("Builds/M2Windows");
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M2Windows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M2 build "+report.summary.result);
   Debug.Log("[M2] Windows build succeeded: "+report.summary.outputPath);
  }
 }
}