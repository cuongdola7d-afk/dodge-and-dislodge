using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    // Native gameplay objects and NGO/UTP, with offline Auth/Lobby metadata only.
    // Scripted input is disclosed. Human input remains in the unchanged M1Movement/M2Prototype.
    [InitializeOnLoad]
    public static partial class M1MaleGameplayChecks
    {
        static M1MaleGameplayChecks(){EditorApplication.playModeStateChanged+=Entered;}
        const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
        static bool Review=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="review";
        static bool Focused=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="focused";
        static bool HighFlight=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="high-flight";
        const string Room="male-gameplay-loopback";
        static NetworkManager host,client;static M0aSessionController session;
        static M0bMatchState match,peer;static M0cRecoveryState recovery,peerRecovery;
        static M1Movement left,right,reader;static M1GameplayTrialInput drive,opponent;
        static M1GameplayTrialCapture capture;static bool batch;static readonly List<string> results=new List<string>();
        public class SessionProxy:DispatchProxy{
            public IReadOnlyList<IReadOnlyPlayer> Players;
            protected override object Invoke(MethodInfo m,object[] a){
                switch(m.Name){case "get_Id":return Room;case "get_State":return Unity.Services.Multiplayer.SessionState.Connected;case "get_IsMember":case "get_IsHost":return true;
                    case "get_Code":return "LOCAL";case "get_Name":return "Male local validation";case "get_PlayerCount":case "get_MaxPlayers":return 2;case "get_Players":return Players;
                    case "get_Properties":return new Dictionary<string,SessionProperty>();case "get_Host":return "male-A";case "HasPlayer":return a[0].ToString()=="male-A"||a[0].ToString()=="male-B";}
                if(m.ReturnType==typeof(Task))return Task.CompletedTask;return m.ReturnType==typeof(void)?null:m.ReturnType.IsValueType?Activator.CreateInstance(m.ReturnType):null;
            }
        }
        public class PlayerProxy:DispatchProxy{
            public string Id;protected override object Invoke(MethodInfo m,object[] a)=>m.Name=="get_Properties"?new Dictionary<string,PlayerProperty>():m.Name=="get_Id"?Id:m.ReturnType==typeof(void)?null:m.ReturnType.IsValueType?Activator.CreateInstance(m.ReturnType):null;
        }
        sealed class RoomHandle:IM0aRoomSession{
            public ISession Session{get;set;}public bool IsMember=>true;public bool IsHost=>true;public Unity.Services.Multiplayer.SessionState State=>Unity.Services.Multiplayer.SessionState.Connected;
            public event Action Deleted;public event Action Removed;public event Action<Unity.Services.Multiplayer.SessionState> StateChanged;public event Action<string> HostChanged;public event Action NetworkDisconnected;
            public Task LeaveAsync()=>Task.CompletedTask;public Task DeleteAsync()=>Task.CompletedTask;public Task StopNetworkAsync()=>Task.CompletedTask;
        }
        sealed class Context:IM0bSessionContext,IM0cRecoveryContext{
            public string RoomId=>Room;public string AuthenticationId{get;set;}public bool Connected=>true;public bool Enabled=>true;public IReadOnlyList<string> MemberIds=>new[]{"male-A","male-B"};
            public NetworkManager Manager;public ulong A,B=ulong.MaxValue;
            public bool TryResolvePeer(ulong c,out string id,out Vector3 p,out Quaternion q){id=c==A?"male-A":c==B?"male-B":"";p=default;q=Quaternion.identity;
                foreach(var n in Manager.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject&&n.OwnerClientId==c){p=n.transform.position;q=n.transform.rotation;break;}return id!="";}
            public bool RestoreLocalPose(Vector3 p,Quaternion q)=>false;
        }
        static void Check(bool ok,string why){if(!ok)throw new Exception("[Male gameplay] "+why);results.Add("PASS: "+why);}
        static async Task Wait(Func<bool> f,string why,double seconds=10){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!f()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("[Male gameplay] "+why);await Task.Yield();}}
        static async Task Delay(double seconds){double end=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
        static void Set(object o,string name,object v)=>o.GetType().GetField(name,F).SetValue(o,v);
        static NetworkVariable<M1MovementSnapshot> State(M1Movement m)=>(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",F).GetValue(m);
        static NetworkConfig Config(UnityTransport t){var c=new NetworkConfig{NetworkTransport=t,NetworkTopology=NetworkTopologyTypes.DistributedAuthority,AutoSpawnPlayerPrefabClientSide=false,EnableSceneManagement=false};var list=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset");
            if(JumpResponse||MaleRagdoll||GymCurrent||SupportItems||HealTrial||GlueTrial||GloveTrial){var trial=ScriptableObject.CreateInstance<NetworkPrefabsList>();foreach(var entry in list.PrefabList)trial.Add(entry.Prefab.GetComponent<M0bMatchState>()?new NetworkPrefab{Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(JumpMatchPath)}:entry);list=trial;}
            c.Prefabs.NetworkPrefabsLists.Add(list);return c;}
        static void Layers(GameObject go,int layer){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
        static M1Movement Spawn(NetworkManager n,string id,int slot){
            var obj=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath)).GetComponent<NetworkObject>();Set(obj,"NetworkManagerOwner",n);obj.SpawnAsPlayerObject(n.LocalClientId);
            var cap=obj.GetComponent<M0aCapsule>();((NetworkVariable<FixedString64Bytes>)typeof(M0aCapsule).GetField("_authenticationId",F).GetValue(cap)).Value=new FixedString64Bytes(id);
            ((NetworkVariable<int>)typeof(M0aCapsule).GetField("_side",F).GetValue(cap)).Value=slot;
            if(FemaleTrial)Check(cap.SetCharacterChoice(slot==0?(byte)1:(byte)0),"owner writes test character choice");
            var m=obj.GetComponent<M1Movement>();var s=M1MovementRules.Create(m.Settings,Room,id,slot,0);s.Aim=slot==0?Vector3.right:Vector3.left;State(m).Value=s;return m;
        }
        static void Seed(M1Movement m,int slot,Vector3 feet){
            var s=M1MovementRules.Create(m.Settings,Room,slot==0?"male-A":"male-B",slot,recovery.Snapshot.Epoch);s.Feet=feet;s.BodyGeneration=match.Snapshot.Bodies.Body(slot).Generation;s.Aim=slot==0?Vector3.right:Vector3.left;s.Revision=m.Snapshot.Revision+1;if(AirShrinkTrial||GraphicsTrial||SupportItems||HealTrial||GlueTrial||GloveTrial)s.UtilityStopId=match.Snapshot.Utilities.Peer(slot).HealStopId;State(m).Value=s;
        }
        static void Mark(string name){capture.Case=name;Debug.Log("[Male gameplay] CASE "+(capture.Side?"Side/":"Gameplay/")+name);}
        static void Warmup(){
            if(RefinementTrial||HairTrial||HudTrial||AirShrinkTrial||FemaleTrial||HealTrial||GlueTrial||GloveTrial){
                M1ToyLook.SetTrial(true,true);M1ExpressionSettings.SetTrial(true);
                var female=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("FemaleCharacterVisual"));
                M1ToyLook.Attach(female);female.transform.position=Vector3.zero;
                var pv=AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath).GetComponent<M1CharacterVisual>();
                pv.CrouchPoseSpace.SampleAnimation(female,0);
                var pre=RenderTexture.GetTemporary(960,540,24);UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(Camera.main,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=pre});RenderTexture.ReleaseTemporary(pre);female.SetActive(false);UnityEngine.Object.DestroyImmediate(female);
            }
            // Shader compilation is outside the native two-second heartbeat lease test.
            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath));
            var visual=root.GetComponent<M1CharacterVisual>();visual.enabled=false;visual.Character.gameObject.SetActive(true);
            root.GetComponent<M1Movement>().BodyVisual.GetComponent<Renderer>().enabled=false;
            var sample=root.AddComponent<M1CrouchVisual>();sample.Character=visual.Character;sample.CrouchPoseSpace=visual.CrouchPoseSpace;
            var camera=Camera.main;var target=RenderTexture.GetTemporary(960,540,24);
            GameObject warmBall=null;var warmItems=new List<GameObject>();
            if(SupportItems||HealTrial||GlueTrial||GloveTrial)foreach(var kind in new[]{DodgeDislodge.M4b.M4bKind.Heal,DodgeDislodge.M4b.M4bKind.Glove,DodgeDislodge.M4b.M4bKind.Glue}){var model=UnityEngine.Object.Instantiate(DodgeDislodge.M4b.M4bPickupVisual.Prefab(kind));model.transform.position=new Vector3(warmItems.Count-1,0,0);warmItems.Add(model);}
            if(PickupEffects){var item=new GameObject("TEMP warm item ring");DodgeDislodge.M4b.M4bPickupVisual.Attach(DodgeDislodge.M4b.M4bKind.Glove,item.transform);var fx=item.AddComponent<DodgeDislodge.M4b.M4bGroundItemEffect>();fx.Initialize(DodgeDislodge.M4b.M4bKind.Glove,item.transform.GetChild(0));var drop=new DodgeDislodge.M4b.M4bDrop{Item=new DodgeDislodge.M4b.M4bItem{Id=1,Kind=DodgeDislodge.M4b.M4bKind.Glove,DropRemaining=30},ExpiresAt=30};fx.Begin(drop,.2,false);warmItems.Add(item);UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});}
            if(CherryBall||Penetration||ChargeAim){warmBall=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CherryBallTools.Prefab));warmBall.transform.position=new Vector3(0,.15f,0);warmBall.transform.localScale=Vector3.one*.3f;}
            if(GloveTrial){var worn=UnityEngine.Object.Instantiate(Resources.Load<M1GloveVisualSettings>("GloveVisualSettings").Prefab);worn.transform.position=new Vector3(0,.8f,0);warmItems.Add(worn);var effect=new GameObject("TEMP warm comet shader").AddComponent<DodgeDislodge.M0d.M0dFireballVisual>();var shot=new DodgeDislodge.M0d.M0dBallSnapshot{Mode=DodgeDislodge.M0d.M0dBallMode.Attack,FireActive=true,ShotId=1,Velocity=Vector3.right*27};for(int i=0;i<12;i++){effect.Draw(shot,new Vector3(-1+i*.1f,.7f,0),i*.02,true);UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});}UnityEngine.Object.DestroyImmediate(effect.gameObject);FireLookBenchmark.Run(M1MaleIntegrationTools.Evidence);if(FireMotionOnly)FireMotionChecks.Run(M1MaleIntegrationTools.Evidence);}
            foreach(float p in new[]{0f,1f,.5f,0f}){sample.Sample(p);UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});}
            if(HudTrial||AirShrinkTrial){var graphics=DodgeDislodge.M6b.M6bGraphics.Instance;graphics.SetQuality(true,false);var highTarget=new RenderTexture(1280,720,24){antiAliasing=4};highTarget.Create();for(int i=0;i<4;i++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=highTarget});highTarget.Release();UnityEngine.Object.DestroyImmediate(highTarget);graphics.SetQuality(false,false);}
            foreach(var item in warmItems){item.SetActive(false);UnityEngine.Object.DestroyImmediate(item);}
            if(warmBall){warmBall.SetActive(false);UnityEngine.Object.Destroy(warmBall);}
            RenderTexture.ReleaseTemporary(target);root.SetActive(false);UnityEngine.Object.Destroy(root);
            Debug.Log("[Male gameplay] Warmed actual character materials before network start; no lease/timing parameters changed.");
        }
        static async Task Setup(bool scripted){
            session=M0aSessionController.Instance;Check(session&&session.Session==null&&!session.Netcode.IsListening,"offline main frontend before fixture");
            session.enabled=false;session.Recovery.enabled=false;
            foreach(var x in UnityEngine.Object.FindObjectsByType<DodgeDislodge.M6a.M6aFrontend>(FindObjectsSortMode.None))x.enabled=false;
            foreach(var x in UnityEngine.Object.FindObjectsByType<DodgeDislodge.M6b.M6bMatchUi>(FindObjectsSortMode.None))x.enabled=false;
            foreach(var x in UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))x.enabled=false;
            foreach(var x in UnityEngine.Object.FindObjectsByType<M0bMatchState>(FindObjectsSortMode.None))if(!x.IsSpawned)x.gameObject.SetActive(false);
            var preview=GameObject.Find("Offline preview - hidden while connected");if(preview)preview.SetActive(false);
            var players=new List<IReadOnlyPlayer>();foreach(string id in new[]{"male-A","male-B"}){var player=DispatchProxy.Create<IReadOnlyPlayer,PlayerProxy>();((PlayerProxy)(object)player).Id=id;players.Add(player);}
            var room=DispatchProxy.Create<ISession,SessionProxy>();((SessionProxy)(object)room).Players=players;
            ((M0aRoomLifetime)typeof(M0aSessionController).GetField("_rooms",F).GetValue(session)).Attach(new RoomHandle{Session=room},false);
            Set(session,"<PlayerId>k__BackingField","male-A");Set(session,"<DisplayName>k__BackingField","Male local test");Set(session.Recovery,"<RoomId>k__BackingField",Room);
            session.MatchUiOwnsOverlay=true;session.FrontendVisible=false;session.ExternalUiBlocksInput=false;
            host=session.Netcode;var ht=host.GetComponent<UnityTransport>();host.NetworkConfig=Config(ht);ht.SetConnectionData("127.0.0.1",0,"127.0.0.1");Check(host.StartHost(),"native DA host started");
            var obj=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JumpResponse||MaleRagdoll||GymCurrent||SupportItems||HealTrial||GlueTrial||GloveTrial?JumpMatchPath:M0bProjectTools.PrefabPath)).GetComponent<NetworkObject>();Set(obj,"NetworkManagerOwner",host);obj.Spawn();match=obj.GetComponent<M0bMatchState>();
            var a=new Context{Manager=host,AuthenticationId="male-A",A=host.LocalClientId};match.Context=a;recovery=match.GetComponent<M0cRecoveryState>();recovery.Context=a;
            await Wait(()=>match.Ready,"host match ready");left=Spawn(host,"male-A",0);
            client=new GameObject("Male actual UTP loopback peer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();var ct=client.GetComponent<UnityTransport>();client.NetworkConfig=Config(ct);ct.SetConnectionData("127.0.0.1",ht.GetLocalEndpoint().Port);
            Check(client.StartClient(),"native DA peer started");await Wait(()=>client.IsConnectedClient&&M0bMatchState.FindFor(client)!=null,"peer joined");peer=M0bMatchState.FindFor(client);
            var b=new Context{Manager=client,AuthenticationId="male-B",A=host.LocalClientId,B=client.LocalClientId};a.B=client.LocalClientId;peer.Context=b;peerRecovery=peer.GetComponent<M0cRecoveryState>();peerRecovery.Context=b;right=Spawn(client,"male-B",1);
            await Wait(()=>recovery.Snapshot.Armed&&peerRecovery.Ready,"recovery handshake");
            var ls=left.Snapshot;ls.Epoch=recovery.Snapshot.Epoch;State(left).Value=ls;var rs=right.Snapshot;rs.Epoch=peerRecovery.Snapshot.Epoch;State(right).Value=rs;
            await Wait(()=>session.GameReadyCount==2,"both native bodies restored");if(JumpResponse||MaleRagdoll||GymCurrent||SupportItems||HealTrial||GlueTrial||GloveTrial)await StartJumpMatch();else Check(match.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing),"actual match Playing transition");
            if(!match.GetComponent<M3State>())match.gameObject.AddComponent<M3State>();if(!peer.GetComponent<M3State>())peer.gameObject.AddComponent<M3State>();
            await Wait(()=>match.Snapshot.Bodies.Enabled&&left.Snapshot.BodyGeneration==match.Snapshot.Bodies.Left.Generation,"body generation initialized");
            reader=client.SpawnManager.SpawnedObjects[left.NetworkObjectId].GetComponent<M1Movement>();
            left.enabled=!scripted;right.enabled=false;M2Prototype.Instance.enabled=!scripted;
            if(scripted){drive=new GameObject("TEST scripted owner input").AddComponent<M1GameplayTrialInput>();drive.Movement=left;drive.Match=match;drive.Recovery=recovery;drive.Slot=0;drive.Input.Aim=Vector3.right;}
            opponent=new GameObject("TEST scripted opponent input").AddComponent<M1GameplayTrialInput>();opponent.Movement=right;opponent.Match=peer;opponent.Recovery=peerRecovery;opponent.Slot=1;opponent.Input.Aim=Vector3.left;
            Seed(left,0,new Vector3(-3,0,0));Seed(right,1,new Vector3(3,0,0));
            foreach(var n in host.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject)Layers(n.gameObject,30);
            foreach(var n in client.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject)Layers(n.gameObject,31);
            var camera=Camera.main;camera.cullingMask&=~(1<<31);var side=new GameObject("TEST camera Side").AddComponent<Camera>();side.tag="MainCamera";side.orthographic=true;side.orthographicSize=1.65f;side.cullingMask=camera.cullingMask;side.clearFlags=CameraClearFlags.Skybox;side.enabled=false;
            capture=new GameObject("TEST live gameplay recorder").AddComponent<M1GameplayTrialCapture>();capture.Owner=left;capture.RemoteReader=reader;capture.Match=match;capture.RemoteMatch=peer;capture.GameplayCamera=camera;capture.SideCamera=side;capture.Folder=Path.Combine(M1MaleIntegrationTools.Evidence,scripted?(Focused?"RuntimeFocused":Review?"RuntimeReview":"Runtime"):"InteractiveRuntime");capture.Scripted=scripted;capture.RecordFrames=scripted;
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=true;
            await Delay(.2);Check(left.GetComponent<M1CharacterVisual>().ModelVisible&&reader.GetComponent<M1CharacterVisual>().ModelVisible,"owner and remote reader model visible");
            File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"ready.json"),"{\"ready\":true,\"scripted\":"+scripted.ToString().ToLowerInvariant()+"}");
        }
        static async Task ExpectPose(){await Wait(()=>Mathf.Abs(reader.PresentationSnapshot.Crouch.Progress-left.PresentationSnapshot.Crouch.Progress)<.001f&&Mathf.Abs(left.GetComponent<M1CharacterVisual>().PresentedCrouch-left.PresentationSnapshot.Crouch.Progress)<.001f&&Mathf.Abs(reader.GetComponent<M1CharacterVisual>().PresentedCrouch-reader.PresentationSnapshot.Crouch.Progress)<.001f,"reader pose replication and completed visual LateUpdate");
            var v=left.GetComponent<M1CharacterVisual>();var r=reader.GetComponent<M1CharacterVisual>();Check(Mathf.Abs(v.PresentedCrouch-left.PresentationSnapshot.Crouch.Progress)<.001f&&Mathf.Abs(r.PresentedCrouch-reader.PresentationSnapshot.Crouch.Progress)<.001f,"graphs sample effective owner/reader snapshot progress");
            Check(Vector3.Distance(v.Character.transform.position,left.PresentationFeet)<.0001f&&Vector3.Distance(r.Character.transform.position,reader.PresentationFeet)<.0001f,"model follows each manager's PresentationFeet");}
        static async Task Receiver(int slot){var next=match.Snapshot;var ball=next.Ball;var loop=ball.Loop;loop.ReceiverSlot=slot;ball.Loop=loop;next.Ball=ball;M2BallRules.Recall(ref next,M0dArena.Instance.Settings,next.MatchElapsed(match.ClockNow),M2RecallReason.TestReset);Check(match.TryCommitBall(next,match.Snapshot.Revision),"fixture reset free receiver");await Delay(.12);}
        static async Task Pickup(int slot){await Receiver(slot);var m=slot==0?left:right;var p=match.Snapshot.Ball.Position;p.y=0;Seed(m,slot,p);await Delay(.12);(slot==0?match:peer).GetComponent<M0dBallState>().RequestPickup();await Wait(()=>match.Snapshot.Ball.Mode==M0dBallMode.Held&&match.Snapshot.Ball.Loop.HolderSlot==slot,"actual pickup RPC");}
        static async Task HitShot(M0dShotKind kind,bool fallen){
            drive.Input=default;drive.Input.Aim=Vector3.right;drive.Input.Crouch=true;Seed(left,0,new Vector3(fallen?-4:-1,0,0));await Delay(.2);
            await Pickup(1);Seed(right,1,new Vector3(fallen?5:1,0,0));await Delay(.1);int hp=match.Snapshot.Left.Hp;ulong hit=match.Snapshot.Ball.HitCount;
            if(HealTrial)Check(match.Snapshot.Utilities.Left.Healing,"heal still active immediately before native hit shot");
            peer.GetComponent<M0dBallState>().RequestThrow(fallen?Vector3.right:Vector3.left,kind,1);await Wait(()=>match.Snapshot.Left.Hp==hp-1,"actual "+(fallen?"fallen HIGH":"LOW")+" capsule hit",3);
            Check(match.Snapshot.Ball.HitCount==hit+1,"one damage event, no HIGH immunity");drive.Input.Crouch=false;await Wait(()=>!left.GetComponent<M1CharacterVisual>().ModelVisible&&!reader.GetComponent<M1CharacterVisual>().ModelVisible,"both models hidden for native ragdoll");
            Check(!left.GetComponent<CapsuleCollider>().enabled&&!left.BodyVisual.gameObject.activeSelf,"native body/collider hidden during ragdoll");
            for(int i=0;i<2;i++){var rig=match.GetComponent<M3State>().Rig(i);if(rig!=null)foreach(var part in rig.Parts)Layers(part.gameObject,30);var pr=peer.GetComponent<M3State>().Rig(i);if(pr!=null)foreach(var part in pr.Parts)Layers(part.gameObject,31);}
            await Wait(()=>match.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&left.GetComponent<M1CharacterVisual>().ModelVisible&&reader.GetComponent<M1CharacterVisual>().ModelVisible,"native recover/respawn visual return",18);
            // Ragdoll v002 eases the displayed body back after gameplay resumes.
            // Wait for that existing presentation blend before checking exact feet alignment.
            await Wait(()=>Vector3.Distance(left.GetComponent<M1CharacterVisual>().Character.transform.position,left.PresentationFeet)<.0001f&&Vector3.Distance(reader.GetComponent<M1CharacterVisual>().Character.transform.position,reader.PresentationFeet)<.0001f,"recover presentation blend settles at owner/reader feet");
            await ExpectPose();Check(left.Snapshot.BodyGeneration==match.Snapshot.Bodies.Left.Generation,"new generation model, no old body ghost");
        }
        static async Task Suite(){
            for(int view=0;view<2;view++){
                capture.Side=view==1;drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-4,0,0));Mark("Neutral");await Delay(.3);await ExpectPose();
                foreach(var item in new[]{("Forward",Vector3.right),("Backward",Vector3.left),("Strafe",Vector3.forward)}){Mark("Walk_"+item.Item1+"_NominalCadence");drive.Input.Direction=item.Item2;await Delay(.65);}
                drive.Input.Direction=default;Mark("Crouch_Hold_Exit");drive.Input.Crouch=true;await Delay(.35);await ExpectPose();Check(Mathf.Abs(left.GetComponent<CapsuleCollider>().height-.8f)<.0001f,"full crouch capsule unchanged .8 m");drive.Input.Crouch=false;await Delay(.22);
                Mark("EarlyRelease_Reversal");drive.Input.Crouch=true;await Delay(.045);drive.Input.Crouch=false;await Delay(.04);drive.Input.Crouch=true;await Delay(.22);await ExpectPose();
                Mark("CrouchMove_NoNewClip");drive.Input.Direction=Vector3.back;await Delay(.4);drive.Input.Direction=default;
                Mark("Hair_Toggle_OnSameSkeleton");var v=left.GetComponent<M1CharacterVisual>();for(int i=0;i<4;i++){v.SelectHair(i);reader.GetComponent<M1CharacterVisual>().SelectHair(i);await Delay(.08);Check(v.VisibleHairCount==1,"one hair active "+i);}v.SetHairVisible(false);await Delay(.08);v.SetHairVisible(true);v.SelectHair(0);reader.GetComponent<M1CharacterVisual>().SelectHair(0);await Delay(.1);
                Mark("CapsuleComparison");v.UseModel=false;await Delay(.12);Check(!v.ModelVisible&&left.BodyVisual.GetComponent<Renderer>().enabled,"capsule comparison without overlapping model");v.UseModel=true;await Delay(.12);
                drive.Input.Crouch=false;await Delay(.2);Mark("Pause_Restore_Partial");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.Snapshot.Right.SeenAt+M0cRecoveryRules.LeaseSeconds-match.ClockNow<.075,"approach actual heartbeat lease deadline");drive.Input.Crouch=true;await Wait(()=>recovery.GameplayPaused,"actual heartbeat pause");var held=left.Snapshot;await Delay(.25);Check(left.Snapshot.Crouch.Equals(held.Crouch),"paused crouch state frozen");Check(left.Restore(held,Room,"male-A",0,recovery.Snapshot.Epoch),"scoped snapshot restore");await ExpectPose();peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"actual ACK/countdown resume",8);await Delay(.22);drive.Input.Crouch=false;await Delay(.22);
                Mark("Jump_MissingDedicatedAnimation");drive.Input.JumpPressed=true;await Delay(.25);Check(left.Snapshot.Feet.y>.1f,"jump gameplay height unaffected");await Delay(.9);
                Seed(left,0,new Vector3(-5,0,0));Mark("Dash_MissingDedicatedAnimation");drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;await Delay(.16);drive.Input.Direction=default;Check(left.Snapshot.Feet.x>-3,"dash distance unaffected");await Delay(.1);
                Mark("Pickup_Charge_NeutralToThrowReady_NoReleaseClip");await Pickup(0);var charge=M2Prototype.Instance.Charge;ulong gen=match.Snapshot.Ball.ResetGeneration;charge.Update(true,false,true,false,false,true,true,false,true,gen,0,1,out _,out _);
                double end=Time.realtimeSinceStartupAsDouble+1.1;while(Time.realtimeSinceStartupAsDouble<end){charge.Update(true,false,false,false,false,true,true,false,true,gen,Time.deltaTime,1,out _,out _);await Task.Yield();}
                Check(v.PresentedThrowProgress>.99f,"approved ThrowReady endpoint reached during charge");ulong shot=match.Snapshot.Ball.ShotId;
                if(charge.Update(false,false,false,false,false,true,true,false,true,gen,0,1,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);
                await Wait(()=>match.Snapshot.Ball.ShotId>shot,"actual release RPC accepted without Animation Event");await Delay(.05);await Receiver(0);
                Mark("HIGH_FullCrouch_VisualOverlap_NoCapsuleHit");drive.Input.Crouch=true;Seed(left,0,new Vector3(-3,0,0));await Delay(.2);await Pickup(1);Seed(right,1,new Vector3(3,0,0));await Delay(.1);int hp=match.Snapshot.Left.Hp;peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,1);await Delay(.4);Check(match.Snapshot.Left.Hp==hp,"reference HIGH first pass no capsule hit, visual may overlap");await Receiver(0);
                Mark("LOW_FullCrouch_Hit_Ragdoll_Recover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);
                Mark("FallenHIGH_FullCrouch_Hit_Ragdoll_Recover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.High,true);
                Mark("Peer_Visual_AfterRecover");await ExpectPose();await Delay(.15);
            }
            capture.RemoteView=true;capture.Side=true;Mark("RemoteReader_Neutral_Crouch_Walk");drive.Input.Crouch=false;await Delay(.25);await ExpectPose();drive.Input.Crouch=true;await Delay(.3);await ExpectPose();drive.Input.Crouch=false;await Delay(.2);drive.Input.Direction=Vector3.forward;await Delay(.5);drive.Input.Direction=default;
            Mark("Complete");File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"gameplay_results.txt"),results);
        }
        static async Task FocusedSuite(){
            capture.Side=true;Mark("Focused_ValidBody_Crouch");drive.Input.Crouch=true;await Delay(.25);await ExpectPose();
            // The legacy capsule direction bar (AimVisual) was retired on purpose (M1CharacterVisual: "Retire the legacy capsule
            // direction bar; charge aiming has its own local renderer", commit c1ca789a). The body must stay visible; the bar stays off.
            Check(left.GetComponent<M1CharacterVisual>().ModelVisible&&!left.AimVisual.GetComponent<Renderer>().enabled,"valid scoped body remains visible; retired capsule direction bar stays hidden");
            drive.Input.Crouch=false;await Delay(.2);await Pickup(0);
            var next=match.Snapshot;DodgeDislodge.M4b.M4bRules.Reset(ref next.Utilities,next.Round,next.Loop.MatchGeneration,next.MatchElapsed(match.ClockNow),DodgeDislodge.M4b.M4bPrototype.Instance.Settings.Capture(left.Settings.CourtHalfWidth,left.Settings.CourtHalfDepth));next.Utilities.Left.Charging=true;
            Check(match.TryCommitLoop(next,match.Snapshot.Revision),"seed replicated Charging presentation flag (not a charge RPC test)");capture.RemoteView=true;Mark("Remote_ChargingFlag_ApproximateEntry");
            await Wait(()=>reader.GetComponent<M1CharacterVisual>().PresentedThrowProgress>.99f,"reader ThrowReady from replicated flag",4);Check(reader.GetComponent<M1CharacterVisual>().PresentedThrowProgress>.99f,"remote preparation graph reaches endpoint");await Delay(.1);
            next=match.Snapshot;next.Utilities.Left.Charging=false;Check(match.TryCommitLoop(next,match.Snapshot.Revision),"clear replicated charge flag");capture.RemoteView=false;
            for(int attempt=0;attempt<5&&!capture.SawVisualOverlap;attempt++){
                Mark("HIGH_FullCrouch_RenderedSphere_Overlap_Attempt_"+attempt);drive.Input.Crouch=true;Seed(left,0,new Vector3(-3,0,0));await Delay(.2);await Pickup(1);Seed(right,1,new Vector3(3,0,0));await Delay(.1);int hp=match.Snapshot.Left.Hp;
                peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,1);await Delay(.42);Check(match.Snapshot.Left.Hp==hp,"rendered HIGH visual contact does not expand capsule");await Receiver(0);
            }
            Check(capture.SawVisualOverlap,"recorded rendered sphere/triangle intersection above capsule while CanDamage=true");
            Mark("Native_Despawn_NoModelOrAimGhost");right.NetworkObject.Despawn(false);await Delay(.1);Check(!right.IsSpawned&&!right.GetComponent<M1CharacterVisual>().ModelVisible&&!right.AimVisual.GetComponent<Renderer>().enabled,"pooled native despawn hides model and aim");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"focused_results.txt"),results);
        }
        [MenuItem("Dodge & Dislodge/Male trial/Start local human-input trial")]
        public static void StartInteractive(){if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Stop Play first; the local trial never replaces an active session.");return;}if(!UnityEngine.Object.FindFirstObjectByType<M0aSessionController>()){Debug.LogWarning("Open M6aFrontend or M6bFrontend before starting the local trial.");return;}batch=false;UnityEditor.SessionState.SetBool("dd.male.batch",false);UnityEditor.SessionState.SetBool("dd.male.pending",true);UnityEditor.SessionState.SetBool("dd.male.human",true);EditorApplication.EnterPlaymode();}
        public static void RunBatch(){batch=true;UnityEditor.SessionState.SetBool("dd.male.batch",true);try{EditorSceneManager.OpenScene(M6aProjectTools.ScenePath);M1MaleIntegrationTools.Prepare();if(!Focused&&!Review){M1RegressionChecks.Run();M2RegressionChecks.Run();}UnityEditor.SessionState.SetBool("dd.male.human",false);UnityEditor.SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
        static async void Entered(PlayModeStateChange s){
            if(s==PlayModeStateChange.EnteredEditMode&&UnityEditor.SessionState.GetBool("dd.male.exit",false)){UnityEditor.SessionState.SetBool("dd.male.exit",false);if(UnityEditor.SessionState.GetBool("dd.male.batch",false)){if(JumpResponse||MaleRagdoll||GymCurrent||SupportItems||HealTrial||GlueTrial||GloveTrial)CleanupJumpFixture();EditorApplication.Exit(0);}return;}
            if(s!=PlayModeStateChange.EnteredPlayMode||!UnityEditor.SessionState.GetBool("dd.male.pending",false))return;
            UnityEditor.SessionState.SetBool("dd.male.pending",false);batch=UnityEditor.SessionState.GetBool("dd.male.batch",false);
            try{bool human=UnityEditor.SessionState.GetBool("dd.male.human",false);await Delay(.2);if(!human&&!Focused&&!Review&&!HighFlight&&!Locomotion&&!CameraControls&&!ChargeMoveJump&&!ThrowFlow&&!CherryBall&&!Penetration&&!ChargeAim&&!ToyLook&&!Expressions&&!RunArms)M3RegressionChecks.Run();if(MaleRagdoll)MaleRagdollDynamicsChecks.Run();Warmup();await Delay(.1);if(ChargeMoveJump||ThrowFlow||CherryBall||Penetration||ChargeAim)await ChargeMoveJumpChecks.UiEvents();await Setup(!human);if(human){Debug.Log("[Male gameplay] Human-input local fixture ready. Auth/Lobby simulated, NGO/UTP real.");return;}if(RefinementTrial)await RefinementSuite();else if(HairTrial)await HairSuite();else if(GloveTrial)await GloveSuite();else if(GlueTrial)await GlueSuite();else if(HealTrial)await HealSuite();else if(SupportItems)await SupportItemsSuite();else if(MaleRagdoll)await MaleRagdollSuite();else if(JumpResponse)await JumpResponseSuite();else if(RunArms)await RunArmsSuite();else if(Expressions)await ExpressionSuite();else if(ToyLook)await ToyLookSuite();else if(ChargeAim)await ChargeAimSuite();else if(Penetration)await PenetrationSuite();else if(CherryBall)await CherryBallSuite();else if(ThrowFlow)await ThrowFlowSuite();else if(ChargeMoveJump)await ChargeMoveJumpSuite();else if(CameraControls)await CameraControlsSuite();else if(Locomotion)await LocomotionSuite();else if(HighFlight)await HighFlightSuite();else if(Focused)await FocusedSuite();else await Suite();capture.StopCapture();session.Recovery.Cancel();await M0aNetworkShutdown.StopAsync(client,null);await M0aNetworkShutdown.StopAsync(host,null);Debug.Log("[Male gameplay] SCRIPTED NATIVE LOCAL+TWO-PEER PASS; physical keyboard/mouse and online NOT tested.");UnityEditor.SessionState.SetBool("dd.male.exit",true);EditorApplication.ExitPlaymode();}catch(Exception e){Fail(e);}}
        static void Exit(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredEditMode&&batch)EditorApplication.Exit(0);}
        static void Fail(Exception e){if(MaleRagdoll)SaveRagdollAudit();session?.Recovery?.Cancel();Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"failure.txt"),e.ToString()+"\n"+string.Join("\n",results));Debug.LogException(e);if(batch)EditorApplication.Exit(1);}
    }
}
