using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using DodgeDislodge.M4a;
using DodgeDislodge.M6b;
using Unity.Profiling;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static async Task CrowdSuite()
        {
            capture.RecordFrames=false;capture.Width=1280;capture.Height=720;capture.Side=false;capture.FastJpeg=true;capture.AuditMeshes=false;capture.MatchPipelineAA=true;capture.CompactArenaLabel=true;capture.CompactTrialLabel="Crowd v001 | scripted localhost";
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            var f=M1Prototype.Instance;f.enabled=false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,f.Settings.CourtHalfWidth,f.Settings.CourtHalfDepth,f.BroadcastActionHeight,f.BroadcastPitch,f.BroadcastFov,f.CameraMargin,f.BroadcastHorizontalFill,f.BroadcastVerticalFill,f.BroadcastTargetHeight);
            await GymSourceHud();await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"crowd ready after shader warmup",25);
            var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();var crowd=layout.Gym.GetComponentInChildren<M1Crowd>();
            Check(crowd&&crowd.Profile.Seats.Length>80,"saved v003 spectators extracted into shared crowd");
            Check(M1Crowd.Install(layout.Gym)==crowd,"repeated installation is idempotent");
            Check(crowd.GetComponentsInChildren<Transform>().Length==1&&crowd.GetComponents<Renderer>().Length==1,"one object/renderer, no individual spectator objects");
            Check(!crowd.GetComponent<Animator>()&&!crowd.GetComponent<Collider>()&&!crowd.GetComponent<Rigidbody>()&&!crowd.GetComponent<Unity.Netcode.NetworkObject>(),"cosmetic only; no Animator, physics or network object");
            CrowdPureChecks(crowd.Profile);
            int reactionBase=crowd.ReactionCount;crowd.React(1);crowd.React(1);crowd.React(1);
            Check(crowd.ReactionCount==reactionBase+1,"rapid hits do not restart the reaction envelope");
            crowd.React(3);Check(crowd.ReactionCount==reactionBase+2&&crowd.LastReaction==3,"result upgrades a hit burst without waiting for hit cooldown");
            // Inspect a cluster on the actual unchanged gameplay camera before full rollout.
            crowd.InspectGesture(0,1,12);GraphicsFrame("Crowd_Cluster_Rest");
            crowd.InspectGesture(1,5.5f/1.65f,12);GraphicsFrame("Crowd_Cluster_ClapContact");
            crowd.InspectGesture(2,1.0f,12);GraphicsFrame("Crowd_Cluster_Cheer");
            crowd.InspectGesture(2,1.0f,int.MaxValue);
            Check(crowd.AnimatedMesh.vertices.All(v=>crowd.AnimatedMesh.bounds.Contains(v)),"raised hands remain inside conservative culling bounds");
            crowd.InspectGesture(2,1.0f,12);
            File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"cluster_ready.txt"),"Inspect the three temporary actual-camera frames, then create cluster_continue.txt");
            await Wait(()=>File.Exists(Path.Combine(M1MaleIntegrationTools.Evidence,"cluster_continue.txt")),"cluster visual review",900);
            UnityEngine.Object.DestroyImmediate(crowd.gameObject);crowd=M1Crowd.Install(layout.Gym);
            drive.Input=default;opponent.Input=default;Seed(left,0,new Vector3(-7,0,-2));Seed(right,1,new Vector3(7,0,2));
            // Before/after on the same geometry/camera/players; recorder is off for cost samples.
            foreach(bool high in new[]{false,true})
            {
                M6bGraphics.Instance.SetQuality(high,false);
                UnityEngine.Object.DestroyImmediate(crowd.gameObject);await CrowdCost("Before_"+(high?"High":"Low"),null);
                crowd=M1Crowd.Install(layout.Gym);await CrowdCost("After_"+(high?"High":"Low"),crowd);
            }
            M6bGraphics.Instance.SetQuality(false,false);
            // Direct controller allocation measurement excludes the async test harness and network fixture.
            crowd.Sample(crowd.PresentationSeconds);long bytes=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<90;i++)crowd.Sample(crowd.PresentationSeconds+i*.0334f);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(allocated==0,"90 crowd geometry updates allocate zero managed bytes ("+allocated+")");
            UnityEngine.Object.DestroyImmediate(crowd.gameObject);crowd=M1Crowd.Install(layout.Gym);
            double occupancy=0;
            for(int i=0;i<600;i++){crowd.Sample(i*.1f);occupancy+=(double)crowd.ActivePeople/crowd.Profile.Seats.Length;}
            occupancy/=600;Check(occupancy>.25&&occupancy<.35,"background active fraction over 60 simulated presentation seconds="+occupancy);
            UnityEngine.Object.DestroyImmediate(crowd.gameObject);crowd=M1Crowd.Install(layout.Gym);
            var peerGo=new GameObject("TEST peer crowd presentation");var peerCrowd=peerGo.AddComponent<M1Crowd>();peerCrowd.Profile=crowd.Profile;peerCrowd.Initialize();peerCrowd.SourceOverride=peer;peerCrowd.GetComponent<Renderer>().enabled=false;
            await Delay(.2);int before=crowd.ReactionCount,peerBefore=peerCrowd.ReactionCount;
            capture.RecordFrames=true;Mark("Crowd_Background_Low");drive.FaceMovement=true;drive.Input.Direction=Vector3.forward;
            await Delay(1.8);drive.Input.Direction=Vector3.back;await Delay(1.8);drive.Input=default;await Delay(3.4);
            Check(crowd.ReactionCount==before&&peerCrowd.ReactionCount==peerBefore,"ambient crowd does not manufacture match events");
            capture.RecordFrames=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"ready for real crowd hit",25);
            await Pickup(1);Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,0));drive.Input=default;opponent.Input=default;await Delay(.2);
            before=crowd.ReactionCount;peerBefore=peerCrowd.ReactionCount;int hp=match.Snapshot.Left.Hp;ulong hits=match.Snapshot.Ball.HitCount;
            capture.RecordFrames=true;Mark("Crowd_Confirmed_Damage_Reaction");peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.Low,1);
            await Wait(()=>match.Snapshot.Ball.HitCount==hits+1&&match.Snapshot.Left.Hp==hp-1,"real ball collision damages capsule",4);
            await Wait(()=>crowd.ReactionCount==before+1&&peerCrowd.ReactionCount==peerBefore+1,"owner and peer presentation react once to confirmed hit",4);
            await Delay(4);Check(crowd.ReactionCount==before+1&&peerCrowd.ReactionCount==peerBefore+1,"ragdoll/HP/repeated snapshots do not duplicate hit reaction");
            capture.RecordFrames=false;
            // Joining an already damaged match establishes a baseline, never a cheer burst.
            var late=new M1CrowdEvents();Check(late.Observe(peer.Snapshot)==0&&late.Observe(peer.Snapshot)==0,"late join does not replay prior hit");
            await Wait(()=>match.Snapshot.Bodies.Left.Phase==M3Phase.Playing,"ragdoll recovers",20);
            peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"actual recovery pause",15);await Delay(.1);
            float clock=crowd.PresentationSeconds;var frozen=crowd.AnimatedMesh.vertices;
            await Delay(.35);Check(crowd.PresentationSeconds==clock&&frozen.SequenceEqual(crowd.AnimatedMesh.vertices),"pause freezes clock and exact vertex positions");
            peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"crowd resumes after recovery",15);
            float resumed=crowd.PresentationSeconds;await Delay(.15);Check(crowd.PresentationSeconds>resumed&&crowd.PresentationSeconds-resumed<.4f,"resume advances without paused-time phase jump");
            M6bGraphics.Instance.SetQuality(true,false);capture.RecordFrames=true;Mark("Crowd_High_Background");await Delay(5);
            before=crowd.ReactionCount;peerBefore=peerCrowd.ReactionCount;
            Mark("Crowd_Round_Result_Reaction");Check(match.GetComponent<M4aMatchLoop>().TestResult(0),"fixture elimination uses existing round resolver");
            await Wait(()=>crowd.ReactionCount>before&&peerCrowd.ReactionCount>peerBefore,"both peers receive result reaction",4);
            Check(crowd.LastReaction>=3&&peerCrowd.LastReaction>=3,"round result takes priority over elimination/hit");await Delay(2.5);capture.RecordFrames=false;
            await Wait(()=>match.Snapshot.Phase==M0bPhase.Playing,"next round starts",30);
            int count=crowd.ReactionCount;await Delay(.35);Check(crowd.ReactionCount==count&&layout.Gym.GetComponentsInChildren<M1Crowd>().Length==1,"round reset has no history replay or duplicate controllers");
            // Multiple result transitions including match completion, through the common resolver.
            for(int i=0;i<2;i++)
            {
                Check(match.GetComponent<M4aMatchLoop>().TestResult(0),"next result fixture "+i);
                if(i==0)await Wait(()=>match.Snapshot.Phase==M0bPhase.Playing,"next playing round",30);
                else await Wait(()=>match.Snapshot.Phase==M0bPhase.MatchEnd&&crowd.LastReaction==4&&peerCrowd.LastReaction==4,"match-end priority on both peers",8);
            }
            Check(layout.Gym.GetComponentsInChildren<Collider>().Length==0,"crowd adds no gameplay collision");
            UnityEngine.Object.DestroyImmediate(peerGo);
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"crowd_checks.txt"),results);
            Debug.Log("CROWD_CHECKS_PASS count="+results.Count+" people="+crowd.Profile.Seats.Length+" meshVertices="+crowd.AnimatedMesh.vertexCount+" triangles="+crowd.AnimatedMesh.triangles.Length/3+" materials="+crowd.Profile.Materials.Length);
        }
        static void CrowdPureChecks(M1CrowdProfile profile)
        {
            var events=new M1CrowdEvents();var s=new M0bMatchSnapshot{RoomId="crowd-check",Revision=1,Round=1,Phase=M0bPhase.Playing};s.Left.Present=s.Right.Present=true;s.Left.Hp=s.Right.Hp=3;
            s.Ball.HitCount=8;s.Ball.LastHitShotId=8;Check(events.Observe(s)==0,"initial snapshot with hit history is silent");
            s.Revision++;s.Left.Hp=2;s.Bodies.Left.Phase=M3Phase.Ragdoll;Check(events.Observe(s)==0,"HP/ragdoll alone does not invent ball hit event");
            s.Revision++;s.Ball.HitCount++;s.Ball.LastHitShotId++;Check(events.Observe(s)==1&&events.Observe(s)==0,"confirmed hit consumes exactly once");
            s.Revision++;s.Ball.ResetGeneration++;Check(events.Observe(s)==0,"ball reset is silent");
            s.Revision++;s.Left.Hp=0;s.Bodies.Left.Phase=M3Phase.Eliminated;Check(events.Observe(s)==2,"elimination independent of hit");
            s.Revision++;s.Phase=M0bPhase.RoundEnd;Check(events.Observe(s)==3,"round end priority");
            s.Revision++;s.Round++;s.Phase=M0bPhase.Playing;Check(events.Observe(s)==0,"new round baselines history");
            s.Revision++;s.Phase=M0bPhase.MatchEnd;Check(events.Observe(s)==4,"match end priority");
            s.Revision++;s.Loop.MatchGeneration++;Check(events.Observe(s)==0,"rematch generation baselines history");
            float maxError=0,minHands=100,maxSide=0,minHeight=100;
            var seat=profile.Seats[0];
            for(int action=1;action<=2;action++)for(int variant=0;variant<3;variant++)for(int i=0;i<=120;i++)for(int blend=0;blend<=10;blend++)
            {
                M1Crowd.ArmPose(seat,action,variant,i/30f,blend/10f,-1,out var a,out var b,out var c);
                M1Crowd.ArmPose(seat,action,variant,i/30f,blend/10f,1,out var d,out var e,out var f);
                M1Crowd.RestArm(seat,-1,out var ra,out var rb,out var rc);
                maxError=Mathf.Max(maxError,Mathf.Abs(Vector3.Distance(a,b)-Vector3.Distance(ra,rb)),Mathf.Abs(Vector3.Distance(b,c)-Vector3.Distance(rb,rc)));
                minHands=Mathf.Min(minHands,Vector3.Distance(c,f));maxSide=Mathf.Max(maxSide,Mathf.Abs(c.x-seat.Origin.x),Mathf.Abs(b.x-seat.Origin.x));minHeight=Mathf.Min(minHeight,c.y-seat.Origin.y);
            }
            Check(maxError<.0001f,"all gesture/blend samples preserve arm segment lengths");
            Check(minHands>=.179f,"clapping hands meet without deep overlap; min centers="+minHands);
            Check(maxSide+.09f<.54f&&minHeight>.29f,"arms remain in seat width and above lap; maxSide="+maxSide);
        }
        [Serializable] class CrowdMeasurement
        {
            public string label,gpu; public int frames,renderers,triangles;public double cpuMeanMs,cpuP95Ms,drawCalls,crowdUpdateMeanMs,crowdUpdateP95Ms,memoryMiB,gcBytes;
        }
        static async Task CrowdCost(string label,M1Crowd crowd)
        {
            var cam=capture.GameplayCamera;var old=cam.targetTexture;var target=new RenderTexture(1280,720,24){antiAliasing=M6bGraphics.Instance.High?4:1};target.Create();cam.targetTexture=target;
            int oldFPS=Application.targetFrameRate,oldVsync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;await Delay(2);
            var c=new CrowdMeasurement{label=label,gpu=SystemInfo.graphicsDeviceName};var values=new List<double>();var updates=new List<double>();int last=-1;
            using(var cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1))
            using(var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1))
            using(var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1))
            using(var memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory",1))
            using(var motion=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"DD.Crowd.UpdateMesh",1))
            {
                for(int i=0;i<180;i++)
                {
                    while(Time.frameCount==last)await Task.Yield();last=Time.frameCount;c.frames++;
                    values.Add(cpu.LastValue/1e6);c.drawCalls+=draws.LastValue;c.gcBytes+=gc.LastValue;c.memoryMiB+=memory.LastValue/1048576.0;
                    if(crowd&&motion.Valid&&motion.LastValue>0)updates.Add(motion.LastValue/1e6);
                }
            }
            values.Sort();updates.Sort();c.cpuMeanMs=values.Average();c.cpuP95Ms=values[(int)(values.Count*.95)];c.drawCalls/=c.frames;c.gcBytes/=c.frames;c.memoryMiB/=c.frames;
            if(updates.Count>0){c.crowdUpdateMeanMs=updates.Average();c.crowdUpdateP95Ms=updates[(int)(updates.Count*.95)];}
            var gym=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>().Gym;c.renderers=gym.GetComponentsInChildren<Renderer>().Length;c.triangles=gym.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3);
            File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"CrowdCost_"+label+".json"),JsonUtility.ToJson(c,true));Debug.Log("CROWD_COST "+JsonUtility.ToJson(c));
            cam.targetTexture=old;target.Release();UnityEngine.Object.Destroy(target);Application.targetFrameRate=oldFPS;QualitySettings.vSyncCount=oldVsync;
        }
    }
}
