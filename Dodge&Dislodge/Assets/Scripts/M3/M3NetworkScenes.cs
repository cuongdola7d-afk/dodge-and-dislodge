using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace DodgeDislodge.M3 {
 // NGO enumerates loaded Unity scenes during late join, even scenes with no NetworkObjects.
 // M3 private PhysX scenes have no asset path and are reconstructed from MatchState instead.
 [RequireComponent(typeof(NetworkManager))]
 public sealed class M3NetworkScenes:MonoBehaviour {
  const string Prefix="M3 private body ";
  NetworkManager manager;NetworkSceneManager installed;
  NetworkSceneManager.VerifySceneBeforeLoadingDelegateHandler previousLoad;
  NetworkSceneManager.VerifySceneBeforeUnloadingDelegateHandler previousUnload;
  readonly HashSet<string> rejected=new HashSet<string>();
  public static bool LocalOnly(string name)=>name!=null&&name.StartsWith(Prefix,StringComparison.Ordinal);
  void Awake(){manager=GetComponent<NetworkManager>();manager.OnClientStarted+=Install;manager.OnServerStarted+=Install;Install();}
  public void Install(){
   if(manager.SceneManager==null||ReferenceEquals(installed,manager.SceneManager))return;
   Detach();installed=manager.SceneManager;previousLoad=installed.VerifySceneBeforeLoading;previousUnload=installed.VerifySceneBeforeUnloading;
   installed.VerifySceneBeforeLoading=VerifyLoad;installed.VerifySceneBeforeUnloading=VerifyUnload;
   installed.OnSceneEvent+=Trace;
   rejected.Clear();
  }
  bool VerifyLoad(int index,string name,LoadSceneMode mode){
   if(LocalOnly(name)){
    if(rejected.Add(name)){
     var scene=SceneManager.GetSceneByName(name);
     Debug.Log($"[M3 scene] LOCAL ONLY excluded before hash: name={name}, path='{scene.path}', index={index}, client={manager.LocalClientId}, owner={manager.CurrentSessionOwner}");
    }
    return false;
   }
   return previousLoad?.Invoke(index,name,mode)??true;
  }
  bool VerifyUnload(Scene scene)=>!LocalOnly(scene.name)&&(previousUnload?.Invoke(scene)??true);
  void Trace(SceneEvent e){
   if(e.SceneEventType==SceneEventType.Synchronize||e.SceneEventType==SceneEventType.SynchronizeComplete)
    Debug.Log($"[M3 scene] {e.SceneEventType}: local={manager.LocalClientId}, peer={e.ClientId}, name='{e.SceneName}', room={M0a.M0aSessionController.Instance?.Recovery?.RoomId}, utc={DateTime.UtcNow:O}");
  }
  void Detach(){
   if(installed==null)return;
   if(installed.VerifySceneBeforeLoading==VerifyLoad)installed.VerifySceneBeforeLoading=previousLoad;
   if(installed.VerifySceneBeforeUnloading==VerifyUnload)installed.VerifySceneBeforeUnloading=previousUnload;
   installed.OnSceneEvent-=Trace;installed=null;
  }
  void OnDestroy(){manager.OnClientStarted-=Install;manager.OnServerStarted-=Install;Detach();}
 }
}
