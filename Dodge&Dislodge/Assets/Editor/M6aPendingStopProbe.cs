using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using DodgeDislodge.M0a;
namespace DodgeDislodge.Editor {
 public static class M6aPendingStopProbe {
  sealed class Handler:INetworkHandler {
   public readonly TaskCompletionSource<bool> Done=new TaskCompletionSource<bool>(); public int Stops;
   public Task StartAsync(NetworkConfiguration config)=>Task.CompletedTask;
   public Task StopAsync(){Stops++;return Done.Task;}
  }
  public static async void Run(){GameObject go=null;int code=1;try {
   go=new GameObject("Offline pending SDK stop fixture");var manager=go.AddComponent<NetworkManager>();
   var first=new Handler();bool blocked=false;
   try{await M0aNetworkShutdown.StopAsync(manager,first);}catch(TimeoutException){blocked=true;}
   if(!blocked||first.Stops!=1)throw new Exception("Pending SDK stop was not blocked");
   var second=new Handler();var retry=M0aNetworkShutdown.StopAsync(manager,second);
   if(retry.IsCompleted||second.Stops!=0)throw new Exception("Cleanup started overlapping SDK Stop");
   first.Done.SetResult(true);await retry;
   second.Done.SetResult(true);await M0aNetworkShutdown.StopAsync(manager,second);
   if(first.Stops!=1||second.Stops!=1)throw new Exception("Retired stop interfered with subsequent lifecycle");
   Debug.Log("[M6a pending stop] OFFLINE PASS: bounded stop throws/locks; Retry drains same task; no overlapping handler; completed old stop cannot stop next handler.");code=0;
  }catch(Exception e){Debug.LogException(e);}finally{if(go!=null)UnityEngine.Object.DestroyImmediate(go);EditorApplication.Exit(code);}}
 }
}
