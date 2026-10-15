using System;using UnityEditor;using UnityEditor.Build;using UnityEditor.Build.Reporting;using UnityEditor.SceneManagement;
namespace DodgeDislodge.Editor { public static class M6aRejoinTools {
 public static void RunEditor(){var route=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-rejoin-route","frontend");EditorSceneManager.OpenScene(route=="frontend"?M6aProjectTools.ScenePath:M4cProjectTools.ScenePath);EditorApplication.isPlaying=true;}
 public static void BuildCompare(){M4cProjectTools.Validate();var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{M4cProjectTools.ScenePath},locationPathName="Builds/M6aCompareM4c/DodgeDislodge.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Compare build failed");}
 }}
