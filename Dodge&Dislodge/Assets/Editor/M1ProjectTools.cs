using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor
{
 public static class M1ProjectTools
 {
  public const string ScenePath="Assets/Scenes/M1MovementPrototype.unity";
  public const string SettingsPath="Assets/M1/MovementSettings.asset", PlayerPath="Assets/M1/M1Player.prefab";
  [MenuItem("Dodge & Dislodge/M1/Open movement prototype")]
  public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
  [MenuItem("Dodge & Dislodge/M1/Prepare missing movement assets")]
  public static void Prepare()
  {
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
   if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   M0dProjectTools.Validate();
   Directory.CreateDirectory("Assets/M1");AssetDatabase.Refresh();
   var settings=AssetDatabase.LoadAssetAtPath<M1MovementSettings>(SettingsPath);
   if(settings==null){settings=ScriptableObject.CreateInstance<M1MovementSettings>();AssetDatabase.CreateAsset(settings,SettingsPath);}
   if(!File.Exists("Assets/M1/BallSettings.asset"))AssetDatabase.CopyAsset(M0dProjectTools.SettingsPath,"Assets/M1/BallSettings.asset");
   var ball=AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M1/BallSettings.asset");
   ball.CapsuleRadius=settings.Radius;ball.CapsuleHeight=settings.StandingHeight;EditorUtility.SetDirty(ball);
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
   if(prefab==null)
   {
    var root=new GameObject("M1Player",typeof(NetworkObject),typeof(CapsuleCollider),typeof(M0aCapsule),typeof(M1Movement));
    var n=root.GetComponent<NetworkObject>();n.DontDestroyWithOwner=false;
    var ns=new SerializedObject(n);ns.FindProperty("Ownership").intValue=(int)NetworkObject.OwnershipStatus.None;ns.ApplyModifiedPropertiesWithoutUndo();
    var collider=root.GetComponent<CapsuleCollider>();collider.radius=settings.Radius;collider.height=settings.StandingHeight;collider.center=Vector3.up*settings.StandingHeight/2;
    var visual=GameObject.CreatePrimitive(PrimitiveType.Capsule);visual.name="Capsule mesh (presentation only)";visual.transform.SetParent(root.transform,false);
    UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
    visual.transform.localScale=new Vector3(settings.Radius*2,settings.StandingHeight/2,settings.Radius*2);
    visual.transform.localPosition=Vector3.up*settings.StandingHeight/2;
    var left=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/LeftBlue.mat");var right=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/RightOrange.mat");
    visual.GetComponent<Renderer>().sharedMaterial=left;
    var aim=GameObject.CreatePrimitive(PrimitiveType.Cube);aim.name="Aim marker";aim.transform.SetParent(root.transform,false);
    UnityEngine.Object.DestroyImmediate(aim.GetComponent<Collider>());aim.transform.localPosition=new Vector3(0,0.99f,0.55f);aim.transform.localScale=new Vector3(0.08f,0.08f,0.5f);
    aim.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/Lines.mat");
    var cap=new SerializedObject(root.GetComponent<M0aCapsule>());cap.FindProperty("body").objectReferenceValue=visual.GetComponent<Renderer>();
    cap.FindProperty("leftMaterial").objectReferenceValue=left;cap.FindProperty("rightMaterial").objectReferenceValue=right;cap.ApplyModifiedPropertiesWithoutUndo();
    var movement=root.GetComponent<M1Movement>();movement.Settings=settings;movement.BodyVisual=visual.transform;movement.AimVisual=aim.transform;
    PrefabUtility.SaveAsPrefabAsset(root,PlayerPath);UnityEngine.Object.DestroyImmediate(root);
    AssetDatabase.ImportAsset(PlayerPath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
    prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);EditorUtility.SetDirty(prefab.GetComponent<NetworkObject>());PrefabUtility.SavePrefabAsset(prefab);
   }
   var list=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset");
   if(list==null){list=ScriptableObject.CreateInstance<NetworkPrefabsList>();list.Add(new NetworkPrefab{Prefab=prefab});
    list.Add(new NetworkPrefab{Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath)});AssetDatabase.CreateAsset(list,"Assets/M1/NetworkPrefabs.asset");}
   AssetDatabase.SaveAssets();
   if(!File.Exists(ScenePath))
   {
    AssetDatabase.CopyAsset(M0dProjectTools.ScenePath,ScenePath);var scene=EditorSceneManager.OpenScene(ScenePath);
    var roots=scene.GetRootGameObjects();var camera=roots.SelectMany(o=>o.GetComponentsInChildren<Camera>()).Single();
    var old=camera.GetComponent<M0aArenaView>();if(old!=null)old.enabled=false;
    var prototype=new GameObject("M1 movement HUD and fixed camera").AddComponent<M1Prototype>();prototype.Settings=settings;prototype.CourtCamera=camera;
    camera.orthographicSize=M1Prototype.FrameSize(16f/9,10,6,7,0.8f);
    camera.transform.SetPositionAndRotation(new Vector3(0,23.5f,-20/Mathf.Tan(60*Mathf.Deg2Rad)),Quaternion.Euler(60,0,0));
    var manager=roots.SelectMany(o=>o.GetComponentsInChildren<NetworkManager>()).Single();
    manager.NetworkConfig.PlayerPrefab=prefab;manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);
    roots.SelectMany(o=>o.GetComponentsInChildren<M0dArena>()).Single().Settings=ball;
    foreach(var root in roots)foreach(var t in root.GetComponentsInChildren<Transform>())
      if(t.name=="Left preview"||t.name=="Right preview"){t.localScale=new Vector3(0.7f,0.9f,0.7f);t.position=new Vector3(t.position.x,0.9f,t.position.z);}
    EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();Validate();Debug.Log("[M1] Prepared separate scene, owner-motion prefab and Inspector configuration; legacy M0d assets retained.");
  }
  [MenuItem("Dodge & Dislodge/M1/Validate assets")]
  public static void Validate()
  {
   M0dProjectTools.Validate();
   var s=AssetDatabase.LoadAssetAtPath<M1MovementSettings>(SettingsPath);
   if(s==null||s.CrouchingHeight<2*s.Radius||s.StandingHeight<s.CrouchingHeight||s.MaxStep<=0||s.JumpSeconds<=0||s.DashSeconds<=0||s.StaminaRefillSeconds<=0)throw new BuildFailedException("Invalid M1 configuration.");
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);var m=prefab?.GetComponent<M1Movement>();
   if(m==null||m.Settings!=s||m.BodyVisual==null||m.AimVisual==null||prefab.GetComponent<CapsuleCollider>()==null||prefab.GetComponent<Unity.Netcode.Components.NetworkTransform>()!=null)
    throw new BuildFailedException("M1 requires one owner motion stream, actual collider and child visuals.");
   var scene=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
   try
   {
    var roots=scene.GetRootGameObjects();var manager=roots.SelectMany(o=>o.GetComponentsInChildren<NetworkManager>()).Single();
    if(manager.NetworkConfig.NetworkTopology!=NetworkTopologyTypes.DistributedAuthority||manager.NetworkConfig.PlayerPrefab!=prefab
      ||!manager.NetworkConfig.AutoSpawnPlayerPrefabClientSide)throw new BuildFailedException("Wrong DA/player configuration.");
    var entries=manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Where(l=>l!=null && l.PrefabList!=null).SelectMany(l=>l.PrefabList).ToArray();
    if(entries.Length!=2||entries.Count(e=>e.Prefab==prefab)!=1)throw new BuildFailedException("Duplicate/missing M1 prefabs.");
    var match=roots.SelectMany(o=>o.GetComponentsInChildren<M0bMatchState>()).Single();
    if(match.GetComponent<M0cRecoveryState>()==null||match.GetComponent<M0dBallState>()==null||!match.NetworkObject.DontDestroyWithOwner)throw new BuildFailedException("Persistent match/recovery/ball missing.");
    var prototype=roots.SelectMany(o=>o.GetComponentsInChildren<M1Prototype>()).Single();
    if(prototype.CourtCamera==null||prototype.Settings!=s||prototype.CourtCamera.GetComponent<M0aArenaView>().enabled)throw new BuildFailedException("Camera competing with legacy framing.");
    var ball=roots.SelectMany(o=>o.GetComponentsInChildren<M0dArena>()).Single().Settings;
    if(ball.CapsuleRadius!=s.Radius||ball.CapsuleHeight!=s.StandingHeight||ball.DamageCutoffSpeed!=8||ball.FloorDrag!=0.8f||ball.Gravity!=9.81f)throw new BuildFailedException("M1 ball rules changed.");
   }finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
   Debug.Log("[M1] Asset validation PASS: separate player/scene, 0.7 x 1.8/0.8 geometry, owner NV, DA persistent match, camera and unchanged ball defaults.");
  }
  public static void RunOfflineChecks(){Prepare();M1RegressionChecks.Run();M1CrouchRegressionChecks.Run();M0dRegressionChecks.Run();M0aOfflinePlayCheck.Run();}
  [MenuItem("Dodge & Dislodge/M1/Build Windows test")]
  public static void BuildWindows()
  {
   Prepare();Directory.CreateDirectory("Builds/M1Windows");
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M1Windows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M1 Windows build "+report.summary.result);
   Debug.Log("[M1] Windows build succeeded: "+report.summary.outputPath);
  }
 }
}
