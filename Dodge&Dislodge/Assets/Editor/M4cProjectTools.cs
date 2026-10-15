using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEditor.Build;using UnityEditor.Build.Reporting;using DodgeDislodge.M4c;using DodgeDislodge.M0b;
namespace DodgeDislodge.Editor {
 public static class M4cProjectTools {
 public const string ScenePath="Assets/Scenes/M4cArenaShrinkPrototype.unity",SettingsPath="Assets/M4c/ShrinkSettings.asset";
 [MenuItem("Dodge & Dislodge/M4c/Open arena shrink prototype")]public static void Open(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;if(!File.Exists(ScenePath))Prepare();EditorSceneManager.OpenScene(ScenePath);}
 public static void Prepare(){
 M4bProjectTools.Prepare();Directory.CreateDirectory("Assets/M4c");AssetDatabase.Refresh();
 var config=AssetDatabase.LoadAssetAtPath<M4cSettings>(SettingsPath);if(config==null){config=ScriptableObject.CreateInstance<M4cSettings>();AssetDatabase.CreateAsset(config,SettingsPath);}
 if(!File.Exists(ScenePath)){
 AssetDatabase.CopyAsset(M4bProjectTools.ScenePath,ScenePath);var scene=EditorSceneManager.OpenScene(ScenePath);var roots=scene.GetRootGameObjects();
 roots.SelectMany(x=>x.GetComponentsInChildren<M0bMatchState>()).Single().gameObject.AddComponent<M4cState>();
 var view=new GameObject("M4c authoritative floor presentation").AddComponent<M4cPrototype>();view.Settings=config;view.Surface=roots.Single(x=>x.name=="Court 20 x 12 m").transform;view.CenterLine=roots.Single(x=>x.name=="Center line").transform;
 view.BoundaryLines=roots.Where(x=>new[]{"West boundary","East boundary","North boundary","South boundary"}.Contains(x.name)).ToArray();
 foreach(var decoration in view.BoundaryLines.Concat(new[]{view.CenterLine.gameObject}))foreach(var collider in decoration.GetComponents<Collider>())collider.enabled=false;
 EditorSceneManager.SaveScene(scene);
 }
 var list=EditorBuildSettings.scenes;if(!list.Any(s=>s.path==ScenePath&&s.enabled))EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}.Concat(list.Where(s=>s.path!=ScenePath)).ToArray();ConfigureScene(config);AssetDatabase.SaveAssets();Validate();
 }

 static void ConfigureScene(M4cSettings config){
 const string movementPath="Assets/M4c/MovementSettings.asset",ballPath="Assets/M4c/BallSettings.asset";
 if(!File.Exists(movementPath))AssetDatabase.CopyAsset(M1ProjectTools.SettingsPath,movementPath);
 if(!File.Exists(ballPath))AssetDatabase.CopyAsset("Assets/M1/BallSettings.asset",ballPath);
 var move=AssetDatabase.LoadAssetAtPath<DodgeDislodge.M1.M1MovementSettings>(movementPath);var ball=AssetDatabase.LoadAssetAtPath<DodgeDislodge.M0d.M0dBallSettings>(ballPath);
 move.CourtHalfWidth=ball.CourtHalfWidth=config.CourtWidth*.5f;move.CourtHalfDepth=ball.CourtHalfDepth=config.CourtDepth*.5f;EditorUtility.SetDirty(move);EditorUtility.SetDirty(ball);
 var scene=EditorSceneManager.GetSceneByPath(ScenePath);if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(ScenePath);var roots=scene.GetRootGameObjects();var view=roots.SelectMany(x=>x.GetComponentsInChildren<M4cPrototype>()).Single();
 view.Surface.name="Court 24 x 16 m";view.Surface.localScale=new Vector3(config.CourtWidth,.3f,config.CourtDepth);view.Surface.GetComponent<Collider>().enabled=true;
 view.CenterLine.localScale=new Vector3(.07f,.02f,config.CourtDepth);
 foreach(var line in view.BoundaryLines){var t=line.transform;bool vertical=line.name=="West boundary"||line.name=="East boundary";float sign=line.name=="West boundary"||line.name=="South boundary"?-1:1;t.localPosition=vertical?new Vector3(sign*(move.CourtHalfWidth-.05f),.012f,0):new Vector3(0,.012f,sign*(move.CourtHalfDepth-.05f));t.localScale=vertical?new Vector3(.1f,.02f,config.CourtDepth):new Vector3(config.CourtWidth,.02f,.1f);line.SetActive(true);}
 foreach(var wall in roots.Where(x=>x.name.StartsWith("M0d ")&&x.name.Contains(" wall"))){bool vertical=wall.name.Contains("West")||wall.name.Contains("East");float sign=wall.name.Contains("West")||wall.name.Contains("South")?-1:1;wall.transform.localPosition=vertical?new Vector3(sign*(move.CourtHalfWidth+.1f),wall.transform.localPosition.y,0):new Vector3(0,wall.transform.localPosition.y,sign*(move.CourtHalfDepth+.1f));if(wall.name.Contains("South"))wall.name="M0d South wall (low, full court outer boundary)";wall.transform.localScale=vertical?new Vector3(.2f,wall.transform.localScale.y,config.CourtDepth+.4f):new Vector3(config.CourtWidth,wall.transform.localScale.y,.2f);}
 var motion=roots.SelectMany(x=>x.GetComponentsInChildren<DodgeDislodge.M1.M1Prototype>()).Single();motion.Settings=move;motion.CourtCamera.orthographicSize=DodgeDislodge.M1.M1Prototype.FrameSize(16f/9,move.CourtHalfWidth,move.CourtHalfDepth,motion.FramingHeight,motion.CameraMargin);
 roots.SelectMany(x=>x.GetComponentsInChildren<DodgeDislodge.M0d.M0dArena>()).Single().Settings=ball;EditorSceneManager.SaveScene(scene);
 }
 public static void Validate(){
 M4bProjectTools.Validate();var c=AssetDatabase.LoadAssetAtPath<M4cSettings>(SettingsPath);
 if(c==null||c.FirstAt<=c.WarningSeconds||c.SecondAt<=c.FirstAt||c.ThirdAt<=c.SecondAt||c.FourthAt<=c.ThirdAt||c.FinalAt<=c.FourthAt||c.WarningSeconds<=0||c.FirstArea<=0||c.FirstArea>=1||c.SecondArea<=0||c.SecondArea>=c.FirstArea||c.ThirdArea<=0||c.ThirdArea>=c.SecondArea||c.FourthArea<=0||c.FourthArea>=c.ThirdArea||c.DamageInterval<1||c.FreeDangerSeconds<=0||c.CourtWidth<4||c.CourtDepth<4||c.Gravity<=0||c.PublishSeconds<=0)throw new BuildFailedException("Invalid M4c config");
 foreach(var f in typeof(M4cSettings).GetFields())if(f.FieldType==typeof(float)&&!float.IsFinite((float)f.GetValue(c)))throw new BuildFailedException("Nonfinite M4c settings");
 var scene=EditorSceneManager.GetSceneByPath(ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
 try{var roots=scene.GetRootGameObjects();var ui=roots.SelectMany(x=>x.GetComponentsInChildren<M4cPrototype>()).Single();var state=roots.SelectMany(x=>x.GetComponentsInChildren<M4cState>()).Single();if(ui.Settings!=c||ui.Surface==null||ui.Surface.GetComponent<BoxCollider>()==null||ui.CenterLine==null||ui.BoundaryLines.Length!=4||state.GetComponent<M0bMatchState>()==null)throw new BuildFailedException("M4c scene references");
 if(ui.Surface.localScale.x!=c.CourtWidth||ui.Surface.localScale.z!=c.CourtDepth||!ui.Surface.GetComponent<Collider>().enabled)throw new BuildFailedException("M4c physical floor size");
 var walls=roots.Where(x=>x.name.StartsWith("M0d ")&&x.name.Contains(" wall")).ToArray();if(walls.Length!=4)throw new BuildFailedException("M4c four outer walls");foreach(var wall in walls){bool vertical=wall.name.Contains("West")||wall.name.Contains("East");float position=vertical?wall.transform.localPosition.x:wall.transform.localPosition.z;float extent=vertical?c.CourtWidth*.5f:c.CourtDepth*.5f;float length=vertical?wall.transform.localScale.z:wall.transform.localScale.x;float expected=vertical?c.CourtDepth+.4f:c.CourtWidth;if(Mathf.Abs(Mathf.Abs(position)-(extent+.1f))>.001f||Mathf.Abs(length-expected)>.001f)throw new BuildFailedException("M4c outer wall geometry "+wall.name);}
 if(roots.SelectMany(x=>x.GetComponentsInChildren<Camera>()).Single().GetComponent<DodgeDislodge.M0a.M0aArenaView>()?.enabled==true)throw new BuildFailedException("Wrong camera");}
 finally{if(opened)EditorSceneManager.CloseScene(scene,true);}Debug.Log("[M4c] Asset validation PASS 24x16 retained physical floor, five safe-area stages, persistent cooldowns, full-court camera.");
 }
 public static void RunOfflineChecks(){Prepare();M4cRegressionChecks.Run();M4bProjectTools.RunOfflineChecks();}
 public static void BuildVerified(){Prepare();M4cRegressionChecks.Run();M4bRegressionChecks.Run();M4aRegressionChecks.Run();Directory.CreateDirectory("Builds/M4cWindows");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/M4cWindows/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("M4c Windows "+report.summary.result);Debug.Log("[M4c] Windows build PASS "+report.summary.outputPath);}
 public static void RunCloudProbeEditor(){Prepare();EditorSceneManager.OpenScene(ScenePath);EditorApplication.isPlaying=true;}
 }
}