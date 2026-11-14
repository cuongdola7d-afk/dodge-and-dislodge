using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 // Entry for AccessoryGameplay() alone: Temp/AccessoryGameplayOnly.request -> Temp/AccessoryGameplayOnly.result.
 // Unlike Temp/Accessory.request it never calls CharacterAccessoryTools.Prepare, writes no thumbnail or other
 // asset and saves no scene. Evidence goes to Temp/AccessoryGameplay. Saved appearance (PlayerPrefs) is restored.
 // Play Mode scripted; host + client NetworkManager over UTP loopback in ONE process. Not cloud, not two machines.
 public static partial class M1MaleGameplayChecks {
  const string AccessoryOnlyPending="dd.accessory.gameplayonly.pending",AccessoryOnlyRequest="Temp/AccessoryGameplayOnly.request",AccessoryOnlyResult="Temp/AccessoryGameplayOnly.result";
  static bool accessoryOnlyRunning;
  [InitializeOnLoadMethod]static void AccessoryOnlyHook(){EditorApplication.update+=AccessoryOnlyTick;}
  static void AccessoryOnlyTick(){
   if(accessoryOnlyRunning||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(AccessoryOnlyRequest)){
    File.Delete(AccessoryOnlyRequest);var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(AccessoryOnlyResult,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+" (active="+scene.path+", dirty="+scene.isDirty+"); nothing was run\n");return;}
    File.WriteAllText(AccessoryOnlyResult,"ENTERING PLAY MODE\n");UnityEditor.SessionState.SetBool(AccessoryOnlyPending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&UnityEditor.SessionState.GetBool(AccessoryOnlyPending,false)){UnityEditor.SessionState.SetBool(AccessoryOnlyPending,false);accessoryOnlyRunning=true;AccessoryOnlyRun();}
  }
  static async void AccessoryOnlyRun(){
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);string outcome;
   try{
    File.WriteAllText(AccessoryOnlyResult,"RUNNING\n");await Delay(3);
    var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6a.M6aFrontend>();if(!ui||ui.Current!=DodgeDislodge.M6a.M6aFrontend.View.Main)throw new Exception("actual M6bFrontend Main not shown");
    await AccessoryGameplay();
    outcome="COMPLETE Play Mode scripted; two NetworkManagers over UTP loopback in one process; no Prepare, no asset or scene write; no physical input, cloud room or two machines claim";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();}
   File.WriteAllText(AccessoryOnlyResult,string.Join("\n",results)+"\n"+outcome+"\n");accessoryOnlyRunning=false;EditorApplication.ExitPlaymode();
  }
 }
}
