using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M1;
using DodgeDislodge.M4a;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static string LobbyEvidence=>Path.GetFullPath("../Evidence");
        static M6aFrontend lobbyUi;
        static RoomLobbyRecorder lobbyRecorder;
        static List<IReadOnlyPlayer> lobbyMembers;
        public class LobbyRoom : DispatchProxy
        {
            public List<IReadOnlyPlayer> Members;
            public string Code="";
            protected override object Invoke(MethodInfo m,object[] args)
            {
                switch(m.Name)
                {
                    case "get_Id":return Room;case "get_State":return Unity.Services.Multiplayer.SessionState.Connected;
                    case "get_IsMember":case "get_IsHost":return true;case "get_Code":return Code;case "get_Name":return "Local Room Lobby fixture";
                    case "get_PlayerCount":return Members.Count;case "get_MaxPlayers":return 2;case "get_Players":return Members;
                    case "get_Properties":return new Dictionary<string,SessionProperty>();case "get_Host":return "male-A";
                    case "HasPlayer":return Members.Any(p=>p.Id==args[0].ToString());
                }
                return m.ReturnType==typeof(Task)?Task.CompletedTask:m.ReturnType==typeof(void)?null:m.ReturnType.IsValueType?Activator.CreateInstance(m.ReturnType):null;
            }
        }
        public class LobbyPlayer : DispatchProxy
        {
            public string Id,Name;
            protected override object Invoke(MethodInfo m,object[] args)=>m.Name=="get_Properties"?new Dictionary<string,PlayerProperty>{{M0aLocalSettings.DisplayNameKey,new PlayerProperty(Name,VisibilityPropertyOptions.Member)}}:m.Name=="get_Id"?Id:m.ReturnType==typeof(void)?null:m.ReturnType.IsValueType?Activator.CreateInstance(m.ReturnType):null;
        }
        sealed class LobbyContext : IM0bSessionContext,IM0cRecoveryContext
        {
            public string RoomId=>Room;public string AuthenticationId{get;set;}public bool Connected=>true;public bool Enabled=>true;
            public IReadOnlyList<string> MemberIds=>lobbyMembers.Select(p=>p.Id).ToArray();
            public NetworkManager Manager;public ulong A,B=ulong.MaxValue;
            public bool TryResolvePeer(ulong clientId,out string id,out Vector3 position,out Quaternion rotation)
            {
                id=clientId==A?"male-A":clientId==B?"male-B":"";position=default;rotation=Quaternion.identity;
                foreach(var n in Manager.SpawnManager.SpawnedObjects.Values)if(n.IsPlayerObject&&n.OwnerClientId==clientId){position=n.transform.position;rotation=n.transform.rotation;break;}return id!="";
            }
            public bool RestoreLocalPose(Vector3 p,Quaternion q)=>false;
        }
        public static void RunRoomLobbyBatch()
        {
            Directory.CreateDirectory(LobbyEvidence);results.Clear();File.Delete(Path.Combine(LobbyEvidence,"failure.txt"));
            EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            var source=UnityEngine.Object.FindFirstObjectByType<M0bMatchState>();var clone=UnityEngine.Object.Instantiate(source.gameObject);
            PrefabUtility.SaveAsPrefabAsset(clone,JumpMatchPath);UnityEngine.Object.DestroyImmediate(clone);
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=RoomEntered;EditorApplication.EnterPlaymode();
        }
        static async void RoomEntered(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=RoomEntered;
            try{await Delay(1);await RoomLobbySuite();File.WriteAllLines(Path.Combine(LobbyEvidence,"results.txt"),results);Debug.Log("ROOM_LOBBY_NATIVE_PASS "+results.Count);EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(LobbyEvidence,"failure.txt"),e+"\n"+string.Join("\n",results));EditorApplication.Exit(1);}
        }
        static NetworkConfig LobbyConfig(UnityTransport transport)
        {
            var list=ScriptableObject.CreateInstance<NetworkPrefabsList>();foreach(var entry in AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M1/NetworkPrefabs.asset").PrefabList)
                list.Add(entry.Prefab.GetComponent<M0bMatchState>()?new NetworkPrefab{Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(JumpMatchPath)}:entry);
            var config=new NetworkConfig { NetworkTransport=transport, NetworkTopology=NetworkTopologyTypes.DistributedAuthority,AutoSpawnPlayerPrefabClientSide=false,EnableSceneManagement=false };
            config.Prefabs.NetworkPrefabsLists.Add(list);return config;
        }
        static IReadOnlyPlayer LobbyMember(string id,string name)
        {var player=DispatchProxy.Create<IReadOnlyPlayer,LobbyPlayer>();var data=(LobbyPlayer)(object)player;data.Id=id;data.Name=name;return player;}
        static void LobbyPress(string id){var b=lobbyUi.B(id);b.Focus();using(var ev=NavigationSubmitEvent.GetPooled())b.SendEvent(ev);}
        static async Task LobbySnapshot(string name){await Delay(.2);lobbyRecorder.Snapshot(Path.Combine(LobbyEvidence,name+".png"));}
        static async Task LobbyTypeAudit(string name)
        {
            await Delay(.15);
            var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");
            foreach(string id in new[]{"right-waiting","right-share","lobby-status"})
            {
                var label=lobbyUi.Root.Q<Label>(id);float opacity=1;
                for(var parent=(VisualElement)label;parent!=null;parent=parent.parent)opacity*=parent.resolvedStyle.opacity;
                Check(opacity>.999f&&label.enabledInHierarchy,"no empty/disabled parent opacity on "+id+" "+name);
                Check(label.resolvedStyle.color.a>.999f&&label.resolvedStyle.color.r<.25f&&label.resolvedStyle.color.b<.5f,"actual dark navy text colour "+id+" "+name);
                var expected=id=="right-share"?style.BodyFont:style.HeadingFont;
                Check(label.resolvedStyle.unityFontDefinition.font==expected,"actual explicit licensed font, no fallback "+id+" "+name+" actual="+label.resolvedStyle.unityFontDefinition+" expected="+expected.name);
                Check(label.resolvedStyle.unityTextOutlineWidth==0,"no white halo/outline "+id+" "+name);
            }
            if(lobbyUi.Root.Q("right-empty").resolvedStyle.display==DisplayStyle.Flex)
            {
                var label=lobbyUi.Root.Q<Label>("right-waiting");var bounds=lobbyUi.Root.worldBound;var box=label.worldBound;
                var target=lobbyRecorder.Ui;var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);var previous=RenderTexture.active;RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();RenderTexture.active=previous;
                int x0=Mathf.Clamp(Mathf.FloorToInt((box.xMin-bounds.xMin)*target.width/bounds.width),0,target.width-1),x1=Mathf.Clamp(Mathf.CeilToInt((box.xMax-bounds.xMin)*target.width/bounds.width),0,target.width);
                int y0=Mathf.Clamp(Mathf.FloorToInt((1-(box.yMax-bounds.yMin)/bounds.height)*target.height),0,target.height-1),y1=Mathf.Clamp(Mathf.CeilToInt((1-(box.yMin-bounds.yMin)/bounds.height)*target.height),0,target.height);
                var pixels=texture.GetPixels32();int navy=0;for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){var c=pixels[y*target.width+x];if(c.r<70&&c.g<90&&c.b<130)navy++;}
                UnityEngine.Object.Destroy(texture);Check(navy>150,"rendered Waiting glyphs contain solid navy pixels "+name+" count="+navy);
            }
        }
        static void LobbyPreviewAudit()
        {
            var materialInfo=new List<string>();
            foreach(int slot in new[]{0,1})
            {
                var image=lobbyUi.Root.Q<UnityEngine.UIElements.Image>("lobby-model-"+slot);var target=(RenderTexture)image.image;
                var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);var previous=RenderTexture.active;RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();RenderTexture.active=previous;
                var pixels=texture.GetPixels32();int brightTransparent=0,clearColour=0,opaque=0;
                foreach(var c in pixels){if(c.a==0&&c.r>220&&c.g>220&&c.b>200)clearColour++;if(c.a>0&&c.a<128&&c.r>220&&c.g>220&&c.b>200)brightTransparent++;if(c.a==255)opaque++;}
                File.WriteAllBytes(Path.Combine(LobbyEvidence,"RawPreview_"+slot+".png"),texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);
                Check(clearColour==0&&brightTransparent==0,"no white RGB baked into transparent preview edge "+slot+" opaque pixels="+opaque);
            }
            foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.gameObject.layer==27||r.gameObject.layer==28))
            {
                if(renderer.GetComponent<SkinnedMeshRenderer>())
                    foreach(var material in renderer.sharedMaterials)materialInfo.Add(renderer.name+" / "+material.name+" / "+(material.HasProperty("_BaseColor")?material.GetColor("_BaseColor").ToString():"unlit"));
                Check(renderer.GetComponentsInParent<NetworkBehaviour>(true).Length==0,"preview renderer has no gameplay network parent "+renderer.name);
            }
            File.WriteAllLines(Path.Combine(LobbyEvidence,"preview_materials.txt"),materialInfo.Distinct());
            Check(UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>t.gameObject.layer!=27&&t.gameObject.layer!=28),"no world nametag TextMesh captured by preview layers");
        }
        static async Task RoomLobbySuite()
        {
            session=M0aSessionController.Instance;session.enabled=false;session.Recovery.enabled=false;
            lobbyUi=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();Check(lobbyUi&&lobbyUi.Current==M6aFrontend.View.Main,"real M6b frontend boots Main without network");
            // Warm the existing world/character shader variants before the two-second recovery
            // lease and UTP transport are running. Never loosen production network timeouts.
            lobbyUi.Show(M6aFrontend.View.Gameplay);await Delay(.25);Warmup();
            var warmFemale=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("FemaleCharacterVisual"));
            M1ToyLook.Attach(warmFemale);Resources.Load<M6aLobbyStyle>("RoomLobbyStyle").Idle.SampleAnimation(warmFemale,0);
            var warmTarget=RenderTexture.GetTemporary(1280,720,24);
            foreach(bool high in new[]{false,true,false})
            {
                M6bGraphics.Instance.SetQuality(high,false);await Delay(.2);
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(Camera.main,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=warmTarget});await Delay(.2);
            }
            warmFemale.SetActive(false);UnityEngine.Object.Destroy(warmFemale);RenderTexture.ReleaseTemporary(warmTarget);lobbyUi.Show(M6aFrontend.View.Main);await Delay(.2);
            // Preserve the actual live trees/callbacks when redirecting the panel for evidence.
            var doc=lobbyUi.GetComponent<UIDocument>();var front=lobbyUi.Root;var matchUi=lobbyUi.GetComponent<M6bMatchUi>();var matchTree=(VisualElement)typeof(M6bMatchUi).GetField("tree",F).GetValue(matchUi);
            var panel=UnityEngine.Object.Instantiate(doc.panelSettings);var target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);target.Create();panel.targetTexture=target;panel.clearColor=true;panel.colorClearValue=Color.clear;
            typeof(M6bMatchUi).GetMethod("Unsubscribe",F).Invoke(matchUi,null);doc.panelSettings=panel;doc.rootVisualElement.Clear();doc.rootVisualElement.Add(front);doc.rootVisualElement.Add(matchTree);Set(matchUi,"documentRoot",doc.rootVisualElement);
            lobbyRecorder=new GameObject("TEST Room Lobby recorder").AddComponent<RoomLobbyRecorder>();lobbyRecorder.Panel=panel;lobbyRecorder.Ui=target;lobbyRecorder.Camera=Camera.main;lobbyRecorder.Folder=LobbyEvidence;
            var sampledPoses=new HashSet<string>();
            lobbyRecorder.FrameAudit=()=>
            {
                var motion=(M6aLobbyPreview)typeof(M6aFrontend).GetField("lobbyPreview",F).GetValue(lobbyUi);
                for(int slot=0;slot<2;slot++)
                {
                    var info=motion.Motion(slot);if(!info.Present||info.Gesture==0||info.Age<1.3f||info.Age>1.8f)continue;
                    string pose="Live_"+slot+"_"+info.Gesture;if(sampledPoses.Add(pose))lobbyRecorder.Snapshot(Path.Combine(LobbyEvidence,pose+".png"));
                }
            };
            await Delay(.5);
            foreach(var x in UnityEngine.Object.FindObjectsByType<M0bMatchState>())if(!x.IsSpawned)x.gameObject.SetActive(false);
            var offline=GameObject.Find("Offline preview - hidden while connected");if(offline)offline.SetActive(false);
            lobbyMembers=new List<IReadOnlyPlayer>{LobbyMember("male-A","Minh Nguyen")};var room=DispatchProxy.Create<ISession,LobbyRoom>();var metadata=(LobbyRoom)(object)room;metadata.Members=lobbyMembers;metadata.Code=Guid.NewGuid().ToString("N").Substring(0,7).ToUpperInvariant();
            ((M0aRoomLifetime)typeof(M0aSessionController).GetField("_rooms",F).GetValue(session)).Attach(new RoomHandle{Session=room},false);
            Set(session,"<PlayerId>k__BackingField","male-A");Set(session,"<DisplayName>k__BackingField","Minh Nguyen");Set(session.Recovery,"<RoomId>k__BackingField",Room);
            host=session.Netcode;var ht=host.GetComponent<UnityTransport>();host.NetworkConfig=LobbyConfig(ht);ht.SetConnectionData("127.0.0.1",0,"127.0.0.1");Check(host.StartHost(),"native host starts");
            var obj=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JumpMatchPath)).GetComponent<NetworkObject>();Set(obj,"NetworkManagerOwner",host);obj.Spawn();match=obj.GetComponent<M0bMatchState>();recovery=obj.GetComponent<M0cRecoveryState>();
            var contextA=new LobbyContext{Manager=host,AuthenticationId="male-A",A=host.LocalClientId};match.Context=contextA;recovery.Context=contextA;
            await Wait(()=>match.Ready,"one-member match ready");left=Spawn(host,"male-A",0);left.GetComponent<M0aCapsule>().SetCharacterChoice(0);
            await Wait(()=>lobbyUi.Current==M6aFrontend.View.Lobby,"actual frontend enters Room Lobby from session");await Delay(2);
            Check(lobbyUi.Root.Q<Label>("right-name").text=="OPEN SLOT","missing opponent is an empty slot");
            var emptyPreview=(M6aLobbyPreview)typeof(M6aFrontend).GetField("lobbyPreview",F).GetValue(lobbyUi);
            Check(!emptyPreview.Motion(1).Present,"empty slot has no animated model or skeleton");
            var flat=new Texture2D(1,1);flat.LoadImage(File.ReadAllBytes("Assets/Art/UI/RoomLobby_v001/OpenSlotSilhouette.png"));var colours=flat.GetPixels32().Where(c=>c.a>0).Select(c=>(c.r<<16)|(c.g<<8)|c.b).Distinct().Count();UnityEngine.Object.Destroy(flat);Check(colours==1,"empty silhouette contains exactly one flat RGB fill and alpha contour");
            Check(M6aFrontend.RoomLobbyOnScreen&&left.GetComponent<M0aCapsule>().LobbyHidesNameTag,"actual IMGUI nametag guard is active only in Room Lobby");
            var debug=UnityEngine.Object.FindFirstObjectByType<M1CharacterDebug>();Check(debug&&debug.LobbyHidesDebug,"actual rig/capsule/hair footer guard active in lobby");
            Check(lobbyUi.Root.Q("left-portrait").Q<UnityEngine.UIElements.Image>().image is RenderTexture,"full model remains a live 3D target, not a portrait");
            await LobbySnapshot("Waiting_720");await LobbyTypeAudit("Waiting_720");await LobbyViewport(1920,1080,"Waiting_1080");await LobbyViewport(2560,1080,"Waiting_Wide");await LobbyViewport(1280,720,"Waiting_Return_720");
            Check(lobbyUi.Root.Q("left-you").resolvedStyle.display==DisplayStyle.Flex&&lobbyUi.Root.Q("right-you").resolvedStyle.display==DisplayStyle.None,"YOU belongs to actual local slot");
            await LobbySnapshot("Waiting_720");LobbyPress("copy");await Delay(.3);Check(GUIUtility.systemCopyBuffer==metadata.Code&&lobbyUi.Root.Q<Label>("copy-status").text=="Code copied!","copy actual buffer="+GUIUtility.systemCopyBuffer+" expected="+metadata.Code+" feedback="+lobbyUi.Root.Q<Label>("copy-status").text+" enabled="+lobbyUi.B("copy").enabledInHierarchy+" busy="+session.UiBusy);
            await LobbySnapshot("Waiting_720");lobbyRecorder.Record=true;await Delay(7);
            // A real second NGO/UTP peer joins. Auth and cloud session metadata remain an explicit fixture.
            lobbyMembers.Add(LobbyMember("male-B","Linh Tran"));await Delay(.3);
            Check(lobbyUi.Root.Q<Label>("right-ready").text=="CONNECTING"&&lobbyUi.Root.Q<Label>("right-name").text=="Linh Tran","session member before native body is CONNECTING, not OPEN SLOT");
            await LobbyJoinPeer(ht,contextA);
            var presenter=new M6aRoomPresenter(session);Check(presenter.Player(0).Character==0&&presenter.Player(1).Character==1&&presenter.Player(1).HasAppearance,"preview choices come from replicated capsules");
            await Delay(3);await LobbySnapshot("Joined_720");LobbyPreviewAudit();
            var motionPreview=(M6aLobbyPreview)typeof(M6aFrontend).GetField("lobbyPreview",F).GetValue(lobbyUi);
            var beforeClock=motionPreview.Motion(0).Clock;await Delay(.35);Check(motionPreview.Motion(0).Clock>beforeClock,"card refresh does not restart lobby motion clock");
            var motionRows=new List<string>();float lowHip=float.MaxValue,highHip=float.MinValue;bool highQuality=false,readyGesture=false;var poseShots=new HashSet<string>();
            double gestureEnd=Time.realtimeSinceStartupAsDouble+100;
            while(true)
            {
                var a=motionPreview.Motion(0);var b=motionPreview.Motion(1);lowHip=Mathf.Min(lowHip,a.Hips.y);highHip=Mathf.Max(highHip,a.Hips.y);
                motionRows.Add(JsonUtility.ToJson(new LobbyMotionRow {clock=a.Clock,otherClock=b.Clock,gesture=a.Gesture,otherGesture=b.Gesture,age=a.Age,otherAge=b.Age,hips=a.Hips.y,footL=a.FeetL,footR=a.FeetR,root=a.Root,scale=a.Scale}));
                CheckMotionRoot(a);CheckMotionRoot(b);
                foreach(var pair in new[]{(0,a),(1,b)})if(pair.Item2.Gesture!=0&&pair.Item2.Age>1.25f&&pair.Item2.Age<1.8f)
                {string shot="Gesture_"+pair.Item1+"_"+pair.Item2.Gesture;if(poseShots.Add(shot))lobbyRecorder.Snapshot(Path.Combine(LobbyEvidence,shot+".png"));}
                if(!readyGesture&&a.Gesture!=0&&a.Age>.65f&&a.Age<1.5f)
                {
                    int kind=a.Gesture;float clock=a.Clock;LobbyPress("ready-action");await Wait(()=>match.Snapshot.Loop.LeftReady,"Ready responds during gesture",2);await Delay(.12);
                    Check(motionPreview.Motion(0).Clock>clock&&motionPreview.Motion(0).Gesture==kind,"gesture continues across Ready snapshot refresh");
                    LobbyPress("ready-action");await Wait(()=>!match.Snapshot.Loop.LeftReady,"Unready responds during gesture",2);readyGesture=true;
                }
                if(!highQuality&&a.Clock>26){M6bGraphics.Instance.SetQuality(true,false);highQuality=true;}
                if(a.Scratch>0&&a.Look>0&&b.Scratch>0&&b.Look>0&&a.Gesture==0&&b.Gesture==0)break;
                if(Time.realtimeSinceStartupAsDouble>gestureEnd)throw new TimeoutException("normal 12-22 second scheduler did not show both gestures");
                await Delay(.15);
            }
            File.WriteAllLines(Path.Combine(LobbyEvidence,"lobby_motion.jsonl"),motionRows);
            Check(highHip-lowHip>=.010f&&highHip-lowHip<=.018f,"visible soft hip bob 1-1.8 cm, no root translation");
            Check(Mathf.Abs(motionPreview.Motion(0).Phase-motionPreview.Motion(1).Phase)>.05f,"independent idle phases");
            Check(motionPreview.Motion(0).Scratch>0&&motionPreview.Motion(0).Look>0&&motionPreview.Motion(1).Scratch>0&&motionPreview.Motion(1).Look>0,"natural scheduler shows both shared gestures on male and female");
            float beforeReadyClock=motionPreview.Motion(0).Clock;LobbyPress("ready-action");await Wait(()=>match.Snapshot.Loop.LeftReady,"actual Ready callback authority request");await Delay(1.5);Check(motionPreview.Motion(0).Clock>beforeReadyClock,"Ready reacts without resetting gesture or waiting for it");
            LobbyPress("ready-action");await Wait(()=>!match.Snapshot.Loop.LeftReady,"actual unready callback");await Delay(1);
            // Validate the peer's own Ready RPC without replacing frontend state with an invented snapshot.
            peer.GetComponent<M4aMatchLoop>().RequestReady(true);await Wait(()=>match.Snapshot.Loop.RightReady,"remote Ready replicated");await Delay(1.5);
            lobbyRecorder.Record=false;
            var preview=(M6aLobbyPreview)typeof(M6aFrontend).GetField("lobbyPreview",F).GetValue(lobbyUi);Check(preview.BlinkCount>0,"live approved expression mesh blinks during preview");Check(preview.PlayerBlinkCount(0)>0&&preview.PlayerBlinkCount(1)>0,"both live 3D previews blink independently");Check(preview.MaximumIdleFootShift<.0015f,"lobby two-bone solve pins feet within 1.5 mm numerical tolerance");
            var cameraCount=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            for(int i=0;i<4;i++){lobbyUi.enabled=false;lobbyUi.Show(M6aFrontend.View.Play);await Delay(.1);int renders=preview.RenderCount;await Delay(.15);Check(preview.RenderCount==renders,"preview stops outside Lobby "+i);Check(!left.GetComponent<M0aCapsule>().LobbyHidesNameTag,"nametag is not globally disabled outside lobby "+i);lobbyUi.Show(M6aFrontend.View.Lobby);lobbyUi.enabled=true;await Delay(.15);}
            Check(Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name=="Lobby shared soft foot shadow")==1,"one cached shadow material after repeated entry");
            Check(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Room Lobby")).Count()==1,"one cached preview camera");
            Check(UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include,FindObjectsSortMode.None).Count(a=>a.name.StartsWith("Lobby visual "))==2,"exactly two preview models after repeated entry");
            Check(cameraCount==UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length,"no camera multiplication after Lobby reentry");
            // Long valid names and actual-format longer room codes, on the same production tree.
            Check(left.GetComponent<M0aCapsule>().SetCharacterChoice(1)&&right.GetComponent<M0aCapsule>().SetCharacterChoice(0),"owners can swap real existing character choice");await Delay(.4);
            Check(new M6aRoomPresenter(session).Player(0).Character==1&&new M6aRoomPresenter(session).Player(1).Character==0,"both preview choices follow replicated swap");await LobbySnapshot("FemaleLocal_720");
            left.GetComponent<M0aCapsule>().SetCharacterChoice(0);right.GetComponent<M0aCapsule>().SetCharacterChoice(1);await Delay(.4);
            Set(session,"<PlayerId>k__BackingField","male-B");Set(session,"<Netcode>k__BackingField",client);await Delay(.3);
            Check(lobbyUi.Root.Q("right-you").resolvedStyle.display==DisplayStyle.Flex&&lobbyUi.Root.Q("left-you").resolvedStyle.display==DisplayStyle.None,"guest perspective YOU follows right slot on peer data");
            Set(session,"<PlayerId>k__BackingField","male-A");Set(session,"<Netcode>k__BackingField",host);await Delay(.3);
            Check(Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t=>t.name.StartsWith("Lobby preview "))==2,"exactly two cached preview render targets");
            var originalName=((LobbyPlayer)(object)lobbyMembers[0]).Name;((LobbyPlayer)(object)lobbyMembers[0]).Name="Alexandria Nguyen Phuong";var originalCode=metadata.Code;metadata.Code="AB12CD34EF56";
            await LobbyViewport(1920,1080,"Long_1080");await LobbyViewport(2560,1080,"Wide_1080");
            ((LobbyPlayer)(object)lobbyMembers[0]).Name=originalName;metadata.Code=originalCode;
            await LobbyViewport(1280,720,"Normal_720");
            M6bGraphics.Instance.SetQuality(true,false);await Delay(.5);await LobbySnapshot("High_720");M6bGraphics.Instance.SetQuality(false,false);await Delay(.4);
            Check(Camera.main.cullingMask==0,"covered gameplay camera cannot see preview");
            Check(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.name.StartsWith("Room Lobby")).All(l=>!l.enabled),"preview lights off outside synchronous render");
            var renderTimes=new List<double>();for(int i=0;i<60;i++){await Delay(.04);renderTimes.Add(preview.LastRenderMilliseconds);}File.WriteAllText(Path.Combine(LobbyEvidence,"cost.txt"),"SubmitRenderRequest CPU wall ms, two 512x640 previews at <=30Hz: mean="+renderTimes.Average()+" max="+renderTimes.Max()+"; Editor, GPU not measured");
            LobbyPress("leave");await Delay(.1);Check(lobbyUi.Root.Q<Label>("modal-title").text=="LEAVE ROOM?","existing Leave confirmation opens without leaving");LobbyPress("modal-close");await Delay(.1);Check(session.Session!=null,"cancel leave preserves room");
            Check(client.IsConnectedClient,"peer remains connected through viewport/quality checks");
            lobbyRecorder.Record=true;
            peer.GetComponent<M4aMatchLoop>().RequestReady(false);await Wait(()=>!match.Snapshot.Loop.RightReady,"guest unready before leaving");await Delay(.5);
            client.Shutdown();lobbyMembers.RemoveAt(1);await Wait(()=>!client.IsListening,"native guest disconnect completes");contextA.B=ulong.MaxValue;
            await Wait(()=>lobbyUi.Root.Q<Label>("right-name").text=="OPEN SLOT","actual membership removal clears guest card");await Delay(1.5);
            UnityEngine.Object.Destroy(client.gameObject);
            // The service controller is deliberately disabled in this offline fixture. Clean its
            // abandoned transferred player before reconnecting the same identity, as teardown would.
            foreach(var old in host.SpawnManager.SpawnedObjects.Values.Where(n=>n.GetComponent<M0aCapsule>()?.AuthenticationId=="male-B").ToArray())if(old.IsOwner)old.Despawn(true);
            lobbyMembers.Add(LobbyMember("male-B","Linh Tran"));await LobbyJoinPeer(ht,contextA);await Delay(1.5);
            peer.GetComponent<M4aMatchLoop>().RequestReady(true);await Wait(()=>match.Snapshot.Loop.RightReady,"rejoined guest Ready via RPC");await Delay(1);
            ulong sequence=match.Snapshot.Loop.LeftSequence;LobbyPress("ready-action");await Wait(()=>match.Snapshot.Phase!=M0bPhase.Waiting,"both real ready flags start match",15);Check(match.Snapshot.Loop.LeftSequence==sequence+1,"one final UI submit sends exactly one Ready request after reentry");await Wait(()=>lobbyUi.Current==M6aFrontend.View.Gameplay,"production frontend hands off to gameplay");await Delay(.15);lobbyRecorder.Record=false;
            Check(!M6aFrontend.RoomLobbyOnScreen&&!left.GetComponent<M0aCapsule>().LobbyHidesNameTag,"gameplay nametag branch restored after lobby");
            Check(!debug.LobbyHidesDebug,"existing debug behavior outside lobby preserved");
            int stopped=preview.RenderCount;await Delay(.3);Check(preview.RenderCount==stopped,"preview rendering stops in match");
            Check(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.gameObject.layer==27||r.gameObject.layer==28).All(r=>r.forceRenderingOff),"all lobby geometry hidden from ordinary cameras");
        }
        [Serializable]class LobbyMotionRow {public float clock,otherClock,age,otherAge,hips;public int gesture,otherGesture;public Vector3 footL,footR,root,scale;}
        static void CheckMotionRoot(M6aLobbyPreview.MotionInfo info)
        {
            if(info.Scale!=Vector3.one||Quaternion.Angle(info.RootRotation,Quaternion.identity)>.001f||Mathf.Abs(info.Root.y)>.00001f)throw new Exception("lobby animation moved/scaled the model root");
        }
        static async Task LobbyJoinPeer(UnityTransport ht,LobbyContext contextA)
        {
            client=new GameObject("Room Lobby actual UTP peer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();var ct=client.GetComponent<UnityTransport>();client.NetworkConfig=LobbyConfig(ct);ct.SetConnectionData("127.0.0.1",ht.GetLocalEndpoint().Port);Check(client.StartClient(),"real second peer joins localhost");
            await Wait(()=>client.IsConnectedClient&&M0bMatchState.FindFor(client)!=null,"peer match available");peer=M0bMatchState.FindFor(client);peerRecovery=peer.GetComponent<M0cRecoveryState>();contextA.B=client.LocalClientId;
            var contextB=new LobbyContext{Manager=client,AuthenticationId="male-B",A=host.LocalClientId,B=client.LocalClientId};peer.Context=contextB;peerRecovery.Context=contextB;right=Spawn(client,"male-B",1);right.GetComponent<M0aCapsule>().SetCharacterChoice(1);
            await Wait(()=>recovery.Snapshot.Armed&&peerRecovery.Ready,"native recovery handshake",20);
            var ls=left.Snapshot;ls.Epoch=recovery.Snapshot.Epoch;State(left).Value=ls;var rs=right.Snapshot;rs.Epoch=peerRecovery.Snapshot.Epoch;State(right).Value=rs;
            await Wait(()=>session.GameReadyCount==2,"both native peers synchronized",25);await Delay(.5);
        }
        static async Task LobbyViewport(int width,int height,string name)
        {
            var old=lobbyRecorder.Ui;var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);target.Create();lobbyRecorder.Panel.targetTexture=target;lobbyRecorder.Ui=target;await Delay(.3);old.Release();UnityEngine.Object.Destroy(old);
            foreach(string side in new[]{"left","right"})
            {
                var card=lobbyUi.Root.Q(side+"-card").worldBound;var label=lobbyUi.Root.Q<Label>(side+"-name");Check(card.Contains(label.worldBound.center),"name inside card at "+width);
                Check(label.MeasureTextSize(label.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x<=label.contentRect.width+1,"long player name fits without clipping at "+width);
            }
            Check(lobbyUi.B("ready-action").worldBound.yMin>lobbyUi.Root.Q("left-card").worldBound.yMax,"Ready clear of cards at "+width);await LobbySnapshot(name);await LobbyTypeAudit(name);
        }
    }
}
