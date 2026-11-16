using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 // Safe, file-driven Editor control for an agent that must not send keys or kill Unity.
 //   Temp/EditorRefresh.request (any content) -> AssetDatabase.Refresh (imports/compiles changed files) -> Logs/EditorRefresh.result
 //   Temp/QuitEditor.request    (any content) -> Logs/QuitEditor.result, then EditorApplication.Exit(0) ONLY when nothing is unsaved.
 // Results go to Logs/ because Unity deletes Temp/ on a clean exit. Requests are not handled while compiling or importing,
 // so a REFRESHED result written after a compile also means the new code is loaded ("Editor ready").
 // Quit is refused (Editor stays open, reason written) when: Play Mode is on or changing, a loaded scene or an open
 // prefab stage is dirty, or a persistent asset is marked dirty (unsaved). Nothing is ever saved or discarded by this tool.
 // A request file older than this Editor process is stale (left from a previous session): it is ignored, never acted on.
 public static class EditorQuitTools {
  const string QuitRequest="Temp/QuitEditor.request",QuitResult="Logs/QuitEditor.result";
  const string RefreshRequest="Temp/EditorRefresh.request",RefreshResult="Logs/EditorRefresh.result";
  static bool quitting;static string compareError;
  [InitializeOnLoadMethod]static void Hook(){EditorApplication.update+=Tick;}
  static bool Stale(string path){
   try{return File.GetLastWriteTime(path)<Process.GetCurrentProcess().StartTime;}catch(Exception){return false;}
  }
  static string Stamp=>DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
  static void Tick(){
   // Requests wait while compiling/importing, so a result also means "this Editor has finished loading new code".
   if(quitting||Application.isBatchMode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(File.Exists(RefreshRequest)){
    bool stale=Stale(RefreshRequest);File.Delete(RefreshRequest);
    if(stale){File.WriteAllText(RefreshResult,"IGNORED stale request (older than this Editor process) "+Stamp+"\n");return;}
    AssetDatabase.Refresh();
    File.WriteAllText(RefreshResult,"REFRESHED "+Stamp+(EditorApplication.isCompiling?" (compiling)":"")+"\n");
    return;
   }
   if(!File.Exists(QuitRequest))return;
   bool old=Stale(QuitRequest);File.Delete(QuitRequest);
   if(old){File.WriteAllText(QuitResult,"IGNORED stale request (older than this Editor process) "+Stamp+"\n");return;}
   var reasons=Unsaved();
   if(reasons.Count>0){
    File.WriteAllText(QuitResult,"REFUSED "+Stamp+": Editor left open, nothing saved or discarded\n"+string.Join("\n",reasons.Select(r=>"- "+r))+"\n");
    UnityEngine.Debug.LogWarning("[EditorQuit] refused: "+string.Join("; ",reasons));return;
   }
   quitting=true;
   File.WriteAllText(QuitResult,"QUITTING "+Stamp+" pid "+Process.GetCurrentProcess().Id+": no unsaved scene, prefab or asset\n");
   UnityEngine.Debug.Log("[EditorQuit] clean; EditorApplication.Exit(0)");
   EditorApplication.Exit(0);
  }
  public static List<string> Unsaved(){
   var reasons=new List<string>();
   if(EditorApplication.isPlayingOrWillChangePlaymode)reasons.Add("Play Mode is on");
   for(int i=0;i<EditorSceneManager.sceneCount;i++){var s=EditorSceneManager.GetSceneAt(i);if(s.isDirty)reasons.Add("unsaved scene "+(s.path.Length>0?s.path:"(untitled)"));}
   var stage=UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
   if(stage&&stage.scene.isDirty)reasons.Add("unsaved prefab stage "+stage.assetPath);
   foreach(var o in Resources.FindObjectsOfTypeAll<UnityEngine.Object>()){
    if(!o||!EditorUtility.IsPersistent(o)||!EditorUtility.IsDirty(o))continue;
    string path=AssetDatabase.GetAssetPath(o);
    // Only project assets the user could save; Library/built-in/package-cache objects are not user changes.
    if(!path.StartsWith("Assets/")&&!path.StartsWith("ProjectSettings/"))continue;
    // Dynamic font atlases (sub-assets of a .ttf) are always dirty at runtime and are never saved by the user.
    if(!AssetDatabase.IsMainAsset(o)&&AssetDatabase.LoadMainAssetAtPath(path) is Font)continue;
    // A dirty flag alone is not a change (M6bGraphics sets and restores QualitySettings in Play Mode): for a
    // single-object text asset, serialize the in-memory object to Temp and compare with the file on disk.
    compareError=null;if(SameAsDisk(o,path))continue;
    reasons.Add("unsaved asset "+path+" ("+o.GetType().Name+" "+o.name+")"+(compareError!=null?" [compare failed: "+compareError+"]":""));
    if(reasons.Count>25){reasons.Add("...");break;}
   }
   return reasons.Distinct().ToList();
  }
  static bool SameAsDisk(UnityEngine.Object o,string path){
   try{
    if(!File.Exists(path))return false;string disk=File.ReadAllText(path);
    if(!disk.StartsWith("%YAML")||disk.Split(new[]{"\n--- !u!"},StringSplitOptions.None).Length!=2)return false;
    // Load the file into a separate, unregistered object and compare serialized fields with the live one.
    var loaded=UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(path);
    if(loaded==null||loaded.Length!=1||!loaded[0]){compareError="file could not be loaded separately";return false;}
    string memory=EditorJsonUtility.ToJson(o,true),saved=EditorJsonUtility.ToJson(loaded[0],true);
    UnityEngine.Object.DestroyImmediate(loaded[0]);
    if(memory==saved)return true;
    // Keep both sides of a real difference for inspection (Temp only; the project file is untouched).
    string name=Path.GetFileNameWithoutExtension(path);
    File.WriteAllText("Temp/EditorQuitCompare_"+name+"_memory.json",memory);File.WriteAllText("Temp/EditorQuitCompare_"+name+"_disk.json",saved);
    return false;
   }catch(Exception e){compareError=e.GetType().Name+": "+e.Message;return false;}
  }
 }
}
