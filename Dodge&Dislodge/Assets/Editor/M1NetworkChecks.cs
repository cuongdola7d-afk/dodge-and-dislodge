using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor
{
 public static class M1NetworkChecks
 {
  const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
  class Context:IM0bSessionContext,IM0cRecoveryContext
  {
   public string RoomId=>"m1-loopback";
   public string AuthenticationId{get;set;}
   public bool Connected=>true;public bool Enabled=>true;
   public IReadOnlyList<string> MemberIds=>new[]{"auth-A","auth-B"};
   public NetworkManager Manager;public ulong A,B=ulong.MaxValue;
   public bool TryResolvePeer(ulong client,out string id,out Vector3 position,out Quaternion rotation)
   {
    id=client==A?"auth-A":client==B?"auth-B":"";position=default;rotation=Quaternion.identity;
    foreach(var n in Manager.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject&&n.OwnerClientId==client){position=n.transform.position;rotation=n.transform.rotation;break;}
    return id!="";
   }
   public bool RestoreLocalPose(Vector3 p,Quaternion q)=>false;
  }
  static void Check(bool ok,string why){if(!ok)throw new Exception("[M1 NGO] "+why);}
  static async Task Wait(Func<bool> f,string why,double seconds=8)
  {double until=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>until)throw new TimeoutException("[M1 NGO] "+why);await Task.Yield();}}
  static async Task Delay(double seconds){double end=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static NetworkVariable<M1MovementSnapshot> State(M1Movement body)=>(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",Flags).GetValue(body);
  static NetworkConfig Config(UnityTransport transport)
  {
   var c=new NetworkConfig{NetworkTransport=transport,NetworkTopology=NetworkTopologyTypes.DistributedAuthority,PlayerPrefab=null,AutoSpawnPlayerPrefabClientSide=false,EnableSceneManagement=false};
   c.Prefabs.NetworkPrefabsLists.Add(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset"));return c;
  }
  static M1Movement Spawn(NetworkManager manager,string id,int slot)
  {
   var obj=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath)).GetComponent<NetworkObject>();
   typeof(NetworkObject).GetField("NetworkManagerOwner",Flags).SetValue(obj,manager);obj.SpawnAsPlayerObject(manager.LocalClientId);
   var capsule=obj.GetComponent<M0aCapsule>();
   ((NetworkVariable<FixedString64Bytes>)typeof(M0aCapsule).GetField("_authenticationId",Flags).GetValue(capsule)).Value=new FixedString64Bytes(id);
   ((NetworkVariable<int>)typeof(M0aCapsule).GetField("_side",Flags).GetValue(capsule)).Value=slot;
   var body=obj.GetComponent<M1Movement>();var s=M1MovementRules.Create(body.Settings,"m1-loopback",id,slot,0);State(body).Value=s;return body;
  }
  public static async Task RunAsync(NetworkManager host)
  {
   var original=host.NetworkConfig;NetworkManager client=null;GameObject marker=null;
   try
   {
    var transport=host.GetComponent<UnityTransport>();host.NetworkConfig=Config(transport);transport.SetConnectionData("127.0.0.1",0,"127.0.0.1");
    Check(host.StartHost(),"Host start");var match=M0bMatchState.FindFor(host);
    if(match==null){var n=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath)).GetComponent<NetworkObject>();typeof(NetworkObject).GetField("NetworkManagerOwner",Flags).SetValue(n,host);n.Spawn();match=n.GetComponent<M0bMatchState>();}
    var a=new Context{Manager=host,AuthenticationId="auth-A",A=host.LocalClientId};match.Context=a;var hr=match.GetComponent<M0cRecoveryState>();hr.Context=a;
    await Wait(()=>match.Ready,"Match init");
    var left=Spawn(host,"auth-A",0);
    client=new GameObject("M1 actual loopback peer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();
    var transport2=client.GetComponent<UnityTransport>();client.NetworkConfig=Config(transport2);transport2.SetConnectionData("127.0.0.1",transport.GetLocalEndpoint().Port);
    Check(client.StartClient(),"Client start");await Wait(()=>client.IsConnectedClient&&M0bMatchState.FindFor(client)!=null,"Peer join");
    var peer=M0bMatchState.FindFor(client);var b=new Context{Manager=client,AuthenticationId="auth-B",A=host.LocalClientId,B=client.LocalClientId};a.B=client.LocalClientId;peer.Context=b;
    var pr=peer.GetComponent<M0cRecoveryState>();pr.Context=b;var right=Spawn(client,"auth-B",1);
    marker=new GameObject("M1 fixture mode");marker.AddComponent<M1Prototype>().Settings=left.Settings;
    await Wait(()=>hr.Snapshot.Armed&&pr.Ready,"Motion heartbeat handshake");
    var readerLeft=client.SpawnManager.SpawnedObjects[left.NetworkObjectId].GetComponent<M1Movement>();
    var writerRight=host.SpawnManager.SpawnedObjects[right.NetworkObjectId].GetComponent<M1Movement>();
    await Wait(()=>readerLeft.Snapshot.Equals(left.Snapshot)&&writerRight.Snapshot.Equals(right.Snapshot),"Initial late join owner snapshot");
    Check(!State(readerLeft).CanClientWrite(client.LocalClientId)&&State(left).CanClientWrite(host.LocalClientId),"Owner write permissions");
    var ls=left.Snapshot;M1MovementRules.Step(ref ls,left.Settings,new M1MovementInput{JumpPressed=true},0.25f,0,false);ls.Stamina=1.2f;ls.StaminaWait=0.7f;ls.DashCooldown=1.4f;State(left).Value=ls;
    var rs=right.Snapshot;M1MovementRules.Step(ref rs,right.Settings,new M1MovementInput{DashPressed=true,Aim=Vector3.forward},0.075f,1,false);rs.Stamina=0.8f;rs.StaminaWait=0.4f;State(right).Value=rs;
    await Wait(()=>readerLeft.Snapshot.Equals(ls)&&writerRight.Snapshot.Equals(rs),"Independent owners and action snapshots");
    Check(readerLeft.GetComponent<CapsuleCollider>().height==ls.Height&&readerLeft.transform.position==ls.Feet,"Reader collider/root mismatch");
    Check(!right.Restore(rs,"wrong-room","auth-B",1,1)&&!right.Restore(rs,"m1-loopback","auth-A",1,1),"Restore wrong scope accepted");
    match.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing);await Wait(()=>peer.Snapshot.Phase==M0bPhase.Playing,"Playing replication");
    pr.TestMuteHeartbeat=true;
    await Wait(()=>hr.Snapshot.Stage==M0cRecoveryStage.Reconnecting&&pr.GameplayPaused,"Pause on lost lease");
    var held=hr.Snapshot;Check(held.Left.Motion.Equals(ls)&&held.Right.Motion.Equals(rs),"Frozen partial jump/dash/stamina/cooldown differs");
    await Delay(0.4);Check(hr.Snapshot.Left.Motion.Equals(held.Left.Motion)&&hr.Snapshot.Right.Motion.Equals(held.Right.Motion),"Held action progressed");
    typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(host,new object[]{client.LocalClientId});
    pr.TestMuteHeartbeat=false;
    await Wait(()=>peer.CanWrite&&pr.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown,"Full motion restoration ACK + takeover countdown");
    Check(pr.Snapshot.Deadline==held.Deadline,"Deadline extended");
    Check(right.Snapshot.Epoch==pr.Snapshot.Epoch&&right.Snapshot.DashElapsed==rs.DashElapsed&&right.Snapshot.Stamina==rs.Stamina&&right.Snapshot.DashCooldown==rs.DashCooldown,"Dash restoration lost action state");
    Check(left.Snapshot.JumpElapsed==ls.JumpElapsed&&left.Snapshot.Feet==ls.Feet&&left.GetComponent<CapsuleCollider>().height==ls.Height,"Jump/collider restoration");
    await Wait(()=>pr.Snapshot.Stage==M0cRecoveryStage.Running&&!hr.GameplayPaused,"3s countdown resume",6);
    Check(host.SpawnManager.SpawnedObjects.Values.Count(o=>o.GetComponent<M1Movement>()!=null)==2&&client.SpawnManager.SpawnedObjects.Values.Count(o=>o.GetComponent<M1Movement>()!=null)==2,"Duplicated movement bodies");
    if(System.IO.File.Exists(M2ProjectTools.SettingsPath))await M2NetworkChecks.RunAsync(match,peer,left,right,hr,pr);
    if(System.IO.File.Exists(M3ProjectTools.SettingsPath))await M3NetworkChecks.RunAsync(match,peer,left,right,hr,pr);
    Debug.Log("[M1] Real two-peer UTP/NGO loopback PASS: independent owner variables, late join full snapshot, reader collider/root, write permission, scope rejection, partial jump/dash/stamina/delay/cooldown frozen, takeover unchanged deadline, actual collider restore before ACK, 3s countdown and two capsules. Auth/Lobby are fixtures; NOT Cloud/keyboard/reconnect transport evidence.");
   }
   finally
   {
    if(marker!=null)UnityEngine.Object.Destroy(marker);
    if(client!=null){await M0aNetworkShutdown.StopAsync(client,null);UnityEngine.Object.Destroy(client.gameObject);}
    await M0aNetworkShutdown.StopAsync(host,null);host.NetworkConfig=original;
   }
  }
 }
}
