using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M1;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor
{
    // Actual NGO/UTP on two managers, following the existing M1NetworkChecks fixture.
    // Auth/Lobby are local fixtures. This is not an online/reconnect-transport certification.
    public static class M1CrouchNetworkChecks
    {
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        class Context:IM0bSessionContext,IM0cRecoveryContext {
            public string RoomId=>"crouch-loopback";
            public string AuthenticationId{get;set;}
            public bool Connected=>true; public bool Enabled=>true;
            public IReadOnlyList<string> MemberIds=>new[]{"auth-A","auth-B"};
            public NetworkManager Manager;public ulong A,B=ulong.MaxValue;
            public bool TryResolvePeer(ulong client,out string id,out Vector3 p,out Quaternion q) {
                id=client==A?"auth-A":client==B?"auth-B":"";p=default;q=Quaternion.identity;
                foreach(var n in Manager.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject&&n.OwnerClientId==client){p=n.transform.position;q=n.transform.rotation;break;}
                return id!="";
            }
            public bool RestoreLocalPose(Vector3 p,Quaternion q)=>false;
        }
        static void Check(bool ok,string why){if(!ok)throw new Exception("[Crouch NGO] "+why);}
        static async Task Wait(Func<bool> f,string why,double seconds=8){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("[Crouch NGO] "+why);await Task.Yield();}}
        static async Task Delay(double t){double end=Time.realtimeSinceStartupAsDouble+t;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
        static NetworkVariable<M1MovementSnapshot> State(M1Movement m)=>(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",Flags).GetValue(m);
        static NetworkConfig Config(UnityTransport transport){var c=new NetworkConfig{NetworkTransport=transport,NetworkTopology=NetworkTopologyTypes.DistributedAuthority,AutoSpawnPlayerPrefabClientSide=false,EnableSceneManagement=false};c.Prefabs.NetworkPrefabsLists.Add(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset"));return c;}
        static M1Movement Spawn(NetworkManager manager,string id,int slot) {
            var n=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath)).GetComponent<NetworkObject>();
            typeof(NetworkObject).GetField("NetworkManagerOwner",Flags).SetValue(n,manager);n.SpawnAsPlayerObject(manager.LocalClientId);
            var cap=n.GetComponent<M0aCapsule>();
            ((NetworkVariable<FixedString64Bytes>)typeof(M0aCapsule).GetField("_authenticationId",Flags).GetValue(cap)).Value=new FixedString64Bytes(id);
            ((NetworkVariable<int>)typeof(M0aCapsule).GetField("_side",Flags).GetValue(cap)).Value=slot;
            var m=n.GetComponent<M1Movement>();State(m).Value=M1MovementRules.Create(m.Settings,"crouch-loopback",id,slot,0);return m;
        }
        public static async Task RunAsync(NetworkManager host) {
            var original=host.NetworkConfig;NetworkManager client=null;GameObject marker=null;
            try {
                var transport=host.GetComponent<UnityTransport>();host.NetworkConfig=Config(transport);transport.SetConnectionData("127.0.0.1",0,"127.0.0.1");
                Check(host.StartHost(),"host start");
                var n=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath)).GetComponent<NetworkObject>();typeof(NetworkObject).GetField("NetworkManagerOwner",Flags).SetValue(n,host);n.Spawn();
                var match=n.GetComponent<M0bMatchState>();var a=new Context{Manager=host,AuthenticationId="auth-A",A=host.LocalClientId};match.Context=a;var hr=match.GetComponent<M0cRecoveryState>();hr.Context=a;
                await Wait(()=>match.Ready,"match ready");var left=Spawn(host,"auth-A",0);
                client=new GameObject("Crouch actual loopback peer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();
                var ct=client.GetComponent<UnityTransport>();client.NetworkConfig=Config(ct);ct.SetConnectionData("127.0.0.1",transport.GetLocalEndpoint().Port);Check(client.StartClient(),"client start");
                await Wait(()=>client.IsConnectedClient&&M0bMatchState.FindFor(client)!=null,"peer join");
                var peer=M0bMatchState.FindFor(client);var b=new Context{Manager=client,AuthenticationId="auth-B",A=host.LocalClientId,B=client.LocalClientId};a.B=client.LocalClientId;peer.Context=b;var pr=peer.GetComponent<M0cRecoveryState>();pr.Context=b;
                var right=Spawn(client,"auth-B",1);marker=new GameObject("Crouch fixture settings");marker.AddComponent<M1Prototype>().Settings=left.Settings;
                await Wait(()=>hr.Snapshot.Armed&&pr.Ready,"heartbeat handshake");
                var reader=client.SpawnManager.SpawnedObjects[left.NetworkObjectId].GetComponent<M1Movement>();
                var ls=left.Snapshot;M1MovementRules.Step(ref ls,left.Settings,new M1MovementInput{Crouch=true},.06f,0,false);State(left).Value=ls;
                var rs=right.Snapshot;M1MovementRules.Step(ref rs,right.Settings,new M1MovementInput{Crouch=true},.15f,1,false);M1MovementRules.Step(ref rs,right.Settings,default,.045f,1,false);State(right).Value=rs;
                await Wait(()=>reader.Snapshot.Equals(ls)&&host.SpawnManager.SpawnedObjects[right.NetworkObjectId].GetComponent<M1Movement>().Snapshot.Equals(rs),"entry/exit replication");
                Check(reader.GetComponent<CapsuleCollider>().height==ls.Height,"reader capsule geometry");
                Check(!State(reader).CanClientWrite(client.LocalClientId),"owner permissions");
                Check(!right.Restore(rs,"wrong-room","auth-B",1,1),"scope rejection");
                match.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing);await Wait(()=>peer.Snapshot.Phase==M0bPhase.Playing,"Playing replication");
                pr.TestMuteHeartbeat=true;await Wait(()=>hr.Snapshot.Stage==M0cRecoveryStage.Reconnecting&&pr.GameplayPaused,"lease loss pause");
                var held=hr.Snapshot;Check(held.Left.Motion.Crouch.Equals(ls.Crouch)&&held.Right.Motion.Crouch.Equals(rs.Crouch),"freeze partial crouch");
                await Delay(.4);Check(hr.Snapshot.Left.Motion.Equals(held.Left.Motion)&&hr.Snapshot.Right.Motion.Equals(held.Right.Motion),"paused progress changed");
                typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Invoke(host,new object[]{client.LocalClientId});pr.TestMuteHeartbeat=false;
                await Wait(()=>peer.CanWrite&&pr.Snapshot.Stage==M0cRecoveryStage.ResumeCountdown,"takeover and restore ACK");
                Check(pr.Snapshot.Deadline==held.Deadline&&right.Snapshot.Crouch.Equals(rs.Crouch)&&left.Snapshot.Crouch.Equals(ls.Crouch),"restoration reset crouch or deadline");
                Check(right.GetComponent<CapsuleCollider>().height==rs.Height,"collider not restored before ACK");
                await Wait(()=>pr.Snapshot.Stage==M0cRecoveryStage.Running&&!hr.GameplayPaused,"resume countdown",6);
                rs=right.Snapshot;M1MovementRules.Step(ref rs,right.Settings,new M1MovementInput{Crouch=true},.015f,1,false);State(right).Value=rs;
                await Wait(()=>host.SpawnManager.SpawnedObjects[right.NetworkObjectId].GetComponent<M1Movement>().Snapshot.Equals(rs),"repress after restore");
                Check(Mathf.Abs(rs.Crouch.Progress-.8f)<.0001f,"resumed from wrong progress");
                Debug.Log("[Crouch NGO] PASS: two actual local peers, owner permissions, entry/exit replication and collider, frozen partial progress, scoped restore before ACK, authority takeover, unchanged deadline, countdown and repress continuity. Loopback only; Auth/Lobby fixtures, not online evidence.");
            } finally {
                if(marker)UnityEngine.Object.Destroy(marker);
                if(client){await M0aNetworkShutdown.StopAsync(client,null);UnityEngine.Object.Destroy(client.gameObject);}
                await M0aNetworkShutdown.StopAsync(host,null);host.NetworkConfig=original;
            }
        }
    }
}
