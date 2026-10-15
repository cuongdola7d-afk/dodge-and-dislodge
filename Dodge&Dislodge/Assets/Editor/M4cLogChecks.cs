using System;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using Unity.Burst;using Unity.Jobs;using DodgeDislodge.M0a;
namespace DodgeDislodge.Editor {
 public static class M4cLogChecks {
  const string Key="dd.m4c.log-native-fixture";
  static double start,lastAt;static long baseline,lastSize;static int expectedErrors,nativeFaults;static bool completing;
  [BurstCompile(CompileSynchronously=true)] struct BurstLogJob:IJob {public void Execute(){Debug.LogError("[DD NET FIXTURE] Burst worker error, expected once; logger and first stack remain enabled.");}}
  static long Size()=>new FileInfo(Application.consoleLogPath).Length;
  public static void Run(){
   if(!Application.isBatchMode)throw new InvalidOperationException("Logging fixture requires isolated batch Editor.");
   M4cProjectTools.Prepare();start=lastAt=EditorApplication.timeSinceStartup;baseline=lastSize=Size();
   EditorApplication.update+=Idle;
  }
  static void Idle(){
   if(EditorApplication.timeSinceStartup-start<3)return;EditorApplication.update-=Idle;
   File.WriteAllText("Logs/M4c-log-idle-size.json",JsonUtility.ToJson(new Measure{phase="isolated Editor idle",seconds=EditorApplication.timeSinceStartup-start,startBytes=baseline,endBytes=Size()},true));
   EditorSceneManager.OpenScene(M4cProjectTools.ScenePath);
   M0aEditorTransportSafety.SetErrorPause(true);SessionState.SetBool(Key,true);
   EditorApplication.isPlaying=true;
  }
  [InitializeOnLoadMethod] static void Resume(){
   if(!SessionState.GetBool(Key,false))return;SessionState.SetBool(Key,false);
   EditorApplication.delayCall+=Begin;
  }
  static void Begin(){
   start=lastAt=EditorApplication.timeSinceStartup;baseline=lastSize=Size();expectedErrors=nativeFaults=0;
   Application.logMessageReceivedThreaded+=Observe;EditorApplication.update+=Play;
   if(M0aEditorTransportSafety.ErrorPause||!Debug.unityLogger.logEnabled){Fail("Guard did not suspend ONLY Error Pause");return;}
   new BurstLogJob().Schedule().Complete();
  }
  static void Observe(string message,string stack,LogType type){if(message.StartsWith("[DD NET FIXTURE]"))System.Threading.Interlocked.Increment(ref expectedErrors);if(message.Contains("ALLOC_TEMP_MAIN")||message.Contains("ProgressBarPushScope"))System.Threading.Interlocked.Increment(ref nativeFaults);}
  static void Play(){
   if(completing)return;if(nativeFaults>0){Fail("Native allocator/wrong-thread regression");return;}double now=EditorApplication.timeSinceStartup;long size=Size();
   if(now-lastAt>=1){if(size-lastSize>2*1024*1024){Fail("Log grew >2MB/sec; bounded fixture stopped");return;}lastAt=now;lastSize=size;}
   if(EditorApplication.isPaused){Fail("Burst logging triggered automatic Pause");return;}
   if(now-start<6)return;
   completing=true;Application.logMessageReceivedThreaded-=Observe;EditorApplication.update-=Play;
   File.WriteAllText("Logs/M4c-log-play-size.json",JsonUtility.ToJson(new Measure{phase="prototype Play + one real Burst worker error (offline)",seconds=now-start,startBytes=baseline,endBytes=size},true));
   // Native Burst logs are not routed through managed callbacks in every Editor mode.
   // Verify the real file too, bounded to this fixture's small output.
   string text;
   using(var stream=new FileStream(Application.consoleLogPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
   using(var reader=new StreamReader(stream)) {
       if(stream.Length>8*1024*1024){Fail("Fixture file exceeded bound");return;}
       text=reader.ReadToEnd();
   }
   int lines=0;foreach(var line in text.Split('\n'))if(line.StartsWith("[DD NET FIXTURE]"))lines++;
   if(lines!=1){Fail("Expected first native error missing/repeated in actual file");return;}
   EditorApplication.isPlaying=false;EditorApplication.delayCall+=Finish;
  }
  static void Finish(){
   if(!M0aEditorTransportSafety.ErrorPause){Fail("Original Error Pause not restored on Exit Play");return;}
   M0aEditorTransportSafety.SetErrorPause(false);
   Debug.Log("[M4c LOG] PASS native Burst error preserved exactly once, no ProgressScope/Temp dump, manual pause untouched, original Error Pause restored.");
   EditorApplication.Exit(0);
  }
  static void Fail(string message){completing=true;Application.logMessageReceivedThreaded-=Observe;EditorApplication.update-=Play;Debug.LogError("[M4c LOG] FAIL "+message);M0aEditorTransportSafety.Release();EditorApplication.Exit(1);}
  [Serializable] class Measure {public string phase;public double seconds;public long startBytes,endBytes;}
 }
}
