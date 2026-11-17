using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using DodgeDislodge.M6b;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static async Task GraphicsSuite()
        {
            var graphics = M6bGraphics.Instance;
            Check(graphics && !graphics.High, "default/low command selects original scene appearance");
            Check(!M6bGraphics.ChooseHigh("low", true) && M6bGraphics.ChooseHigh("HIGH", false) && M6bGraphics.ChooseHigh("", true), "CLI overrides local preference only when specified");
            var front = UnityEngine.Object.FindFirstObjectByType<M6a.M6aFrontend>(FindObjectsInactive.Include);
            Check(front.Root.Q<M6bSettingChoice>("graphics-quality") != null, "main Settings screen has the Low/High selector");
            Check(UnityEngine.Object.FindFirstObjectByType<M6bMatchUi>(FindObjectsInactive.Include).Root.Q<M6bSettingChoice>("match-graphics-quality")!=null,"in-match Settings exposes the same local quality choice");
            foreach (var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>()) v.ShowCapsuleWire = false;
            capture.Width = 1280; capture.Height = 720; capture.Side = false; capture.FastJpeg = true;
            capture.AuditMeshes = false; capture.MatchPipelineAA = true; capture.CompactArenaLabel = true; capture.RecordFrames = false;
            var f = M1Prototype.Instance; f.enabled = false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera, 16f/9, f.Settings.CourtHalfWidth, f.Settings.CourtHalfDepth, f.BroadcastActionHeight, f.BroadcastPitch, f.BroadcastFov, f.CameraMargin, f.BroadcastHorizontalFill, f.BroadcastVerticalFill, f.BroadcastTargetHeight);
            await GymSourceHud();
            await Wait(() => !recovery.GameplayPaused && !peerRecovery.GameplayPaused, "graphics fixture ready", 25);
            Seed(left, 0, new Vector3(-6, 0, -3)); Seed(right, 1, new Vector3(6, 0, -3)); drive.Input = default; opponent.Input = default;
            await GraphicsDrops(); await Delay(.3);
            var layout = UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
            var low = (UniversalRenderPipelineAsset)graphics.LowPipeline;
            var high = graphics.Profile.HighPipeline;
            var details = new List<string> {
                "Unity="+Application.unityVersion+" GPU="+SystemInfo.graphicsDeviceName+" CPU="+SystemInfo.processorType+" API="+SystemInfo.graphicsDeviceType,
                "Windows Quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]+" actual="+GraphicsSettings.currentRenderPipeline.name,
                "Low renderScale="+low.renderScale+" MSAA="+low.msaaSampleCount+" shadowDistance="+low.shadowDistance+" cascades="+low.shadowCascadeCount,
                "High renderScale="+high.renderScale+" MSAA="+high.msaaSampleCount+" shadowDistance="+high.shadowDistance+" cascades="+high.shadowCascadeCount,
                "Camera="+capture.GameplayCamera.transform.position+" post="+capture.GameplayCamera.GetUniversalAdditionalCameraData().renderPostProcessing+" AA="+capture.GameplayCamera.GetUniversalAdditionalCameraData().antialiasing,
                "Geometry saved in prefab; renderers="+layout.Gym.GetComponentsInChildren<Renderer>().Length+" lightmapCount="+LightmapSettings.lightmaps.Length+" lightProbeGroups="+layout.Gym.GetComponentsInChildren<LightProbeGroup>().Length,
                "UV2 meshes="+layout.Gym.GetComponentsInChildren<MeshFilter>().Count(x=>x.sharedMesh.uv2.Length>0)+" / "+layout.Gym.GetComponentsInChildren<MeshFilter>().Length,
                "Reflection="+string.Join(";",layout.Gym.GetComponentsInChildren<ReflectionProbe>().Select(p=>p.mode+"/"+p.refreshMode+"/"+p.customBakedTexture?.name)),
                "Volumes="+UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Length
            };
            foreach (var t in new[] { "Maple_Staggered_1024.png", "Maple_MicroNormal_512.png" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Arena/SchoolGym/Revision_v003/"+t);
                details.Add(t+" mip="+imp.mipmapEnabled+" filter="+imp.filterMode+" aniso="+imp.anisoLevel);
            }
            foreach (var mat in graphics.Profile.Materials)
                Check(mat.Low != mat.High && mat.Low.shader == mat.High.shader && mat.Low.GetColor("_BaseColor") == mat.High.GetColor("_BaseColor"), "separate variant preserves palette/shader "+mat.Low.name);
            int triangles = layout.Gym.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3);
            var savedMotion = left.Snapshot; var savedMatch = JsonUtility.ToJson(match.Snapshot);
            var cameraPose = capture.GameplayCamera.transform.localToWorldMatrix;
            var first = GraphicsFrame("Low_Matched");
            graphics.SetQuality(true, false); var enhanced = GraphicsFrame("High_Matched");
            graphics.SetQuality(false, false); var restored = GraphicsFrame("Low_Restored");
            double pixelError = first.Zip(restored,(a,b)=>(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b))/3.0).Average();
            details.Add("Low restore mean absolute error 8-bit="+pixelError);
            Check(pixelError < 1, "Low High Low original full frame restored within 1/255");
            Check(first.Zip(enhanced,(a,b)=>a.Equals(b)?0:1).Sum()>first.Length*.05, "High has visible image change, not just renamed profile");
            Check(JsonUtility.ToJson(left.Snapshot)==JsonUtility.ToJson(savedMotion) && JsonUtility.ToJson(match.Snapshot)==savedMatch, "quality switch never writes motion or match snapshot");
            Check(capture.GameplayCamera.transform.localToWorldMatrix==cameraPose && triangles==layout.Gym.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3), "camera and geometry unchanged");
            for (int i=0;i<4;i++) graphics.SetQuality(i%2==0,false);
            Check(!graphics.High && QualitySettings.renderPipeline==graphics.LowPipeline, "repeated switches restore Low pipeline");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"graphics_baseline.txt"),details);
            foreach(bool level in new[]{false,true}) { graphics.SetQuality(level,false); await GraphicsBenchmark(level); }
            foreach(bool level in new[]{false,true})
            {
                graphics.SetQuality(level,false); capture.CompactTrialLabel=level?"HIGH | MSAA 4x":"LOW | Original appearance";
                await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"ready before quality comparison",25);
                await GraphicsDrops(); await Receiver(0);
                Seed(left,0,new Vector3(-7,0,-4)); Seed(right,1,new Vector3(7,0,4)); drive.Input=default; opponent.Input=default; drive.FaceMovement=true;
                await Delay(.25); capture.RecordFrames=true;
                Mark((level?"High":"Low")+"_Walk_Crouch"); drive.Input.Direction=Vector3.forward; await Delay(.7); drive.Input.Crouch=true; await Delay(.35); drive.Input=default; await Delay(.25);
                capture.RecordFrames=false; await Pickup(0); Seed(left,0,new Vector3(-7,0,-3)); drive.Input=default; drive.Input.Aim=Vector3.right; drive.FaceMovement=false; await Delay(.2);
                capture.RecordFrames=true;
                foreach(bool highShot in new[]{false,true})
                {
                    if(highShot){capture.RecordFrames=false;await Pickup(0);Seed(left,0,new Vector3(-7,0,-3));await Delay(.2);capture.RecordFrames=true;}
                    Mark((level?"High":"Low")+(highShot?"_HIGH_Charge_Fire":"_LOW_Charge"));
                    if(highShot) await Wear(0);
                    AimStart(highShot); await AimHold(highShot,.65f);
                    var c=M2.M2Prototype.Instance.Charge; float full=M4bRules.ChargeSeconds(match.Snapshot,0); ulong shot=match.Snapshot.Ball.ShotId;
                    if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);
                    ChargeFlag(false); await Wait(()=>match.Snapshot.Ball.ShotId>shot,"graphics throw accepted"); await Delay(1.5);
                }
                capture.RecordFrames=false;
                await Receiver(1); Seed(left,0,new Vector3(-7,0,-3));drive.Input=default;await Delay(.15);
                capture.RecordFrames=true;Mark((level?"High":"Low")+"_Heal");await BeginHeal(0);
                await Wait(()=>!match.Snapshot.Utilities.Left.Healing&&match.Snapshot.Left.Hp==3,"graphics heal finishes",5);await Delay(.75);
                Mark((level?"High":"Low")+"_Glue_Target_Puddle");
                glueUi=M4bPrototype.Instance;glueUi.enabled=false;
                capture.FrameAudit=()=>{typeof(M4bPrototype).GetMethod("Render",F).Invoke(glueUi,new object[]{match.Snapshot});if((bool)typeof(M4bPrototype).GetField("preview",F).GetValue(glueUi))typeof(M4bPrototype).GetMethod("DrawGlueArc",F).Invoke(glueUi,new object[]{match.Snapshot,left,true});};
                var target=new Vector3(5,0,-3);await GlueAim(0,target);await Delay(.7);
                HealState(0).Request(GlueCell(0),M4bAction.PlaceGlue,target);glueUi.CancelPreview("graphics scripted click");
                await Wait(()=>LatestGlue(0).Id!=0&&LatestGlue(0).Active(GlueClock),"graphics puddle lands",5);await Delay(.7);
                capture.FrameAudit=null;glueUi.enabled=true;capture.RecordFrames=false;
            }
            // Real recovery pause; switching is local presentation and cannot resume simulation.
            graphics.SetQuality(true,false); peerRecovery.TestMuteHeartbeat=true;
            await Wait(()=>recovery.GameplayPaused,"graphics heartbeat pause",15); await Delay(.1);
            var feet=left.Snapshot.Feet; graphics.SetQuality(false,false); graphics.SetQuality(true,false); await Delay(.15);
            Check(left.Snapshot.Feet==feet&&recovery.GameplayPaused,"switch during pause retains frozen simulation");
            peerRecovery.TestMuteHeartbeat=false; await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"graphics resume",15);
            await HitShot(M0dShotKind.Low,false);
            // Current material chain (lần 007/008): with GraphicsRefinement enabled, bodies resolve through Refinement.Surfaces
            // (M6bGraphics.Resolve); Profile.Materials is only the fallback when refinement is off (-dd-look previous).
            var highOnly=new HashSet<Material>(graphics.RefinementEnabled?graphics.Refinement.Surfaces.Select(s=>s.High):graphics.Profile.Materials.Select(p=>p.High));
            highOnly.ExceptWith(graphics.RefinementEnabled?graphics.Refinement.Surfaces.Select(s=>s.Low):graphics.Profile.Materials.Select(p=>p.Low));highOnly.Remove(null);
            Material[] Body()=>left.GetComponent<M1CharacterVisual>().Character.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m).ToArray();
            bool Current(Material[] body)=>body.All(m=>m==M6bGraphics.Resolve(M6bGraphics.Unresolve(m)));
            var bodyHigh=Body();
            Check(bodyHigh.Any(highOnly.Contains)&&Current(bodyHigh), "recovered body gets current High materials ("+(graphics.RefinementEnabled?"GraphicsRefinement":"Profile")+", "+bodyHigh.Count(highOnly.Contains)+"/"+bodyHigh.Length+" High-only)");
            graphics.SetQuality(false,false);
            var bodyLow=Body();
            Check(!bodyLow.Any(highOnly.Contains)&&Current(bodyLow),"recovered body returns to approved Low materials ("+(graphics.RefinementEnabled?"GraphicsRefinement":"Profile")+")");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"graphics_results.txt"),results);
            Debug.Log("GRAPHICS_NATIVE_PASS "+results.Count);
        }

        static async Task GraphicsDrops()
        {
            var next=match.Snapshot;
            // Controlled comparison fixture only: prevent an unrelated timed wave from
            // changing the population midway through the paired captures/measurements.
            next.Utilities.NextSpawnAt=next.MatchElapsed(match.ClockNow)+90;
            for(int i=0;i<M4bSnapshot.DropCapacity;i++) next.Utilities.SetDrop(i,default);
            for(int i=0;i<16;i++) next.Utilities.SetZone(i,default);
            Check(match.TryCommitLoop(next,match.Snapshot.Revision),"reset test-only ground items"); await Delay(.05);
            // A fixture deletes active zones early rather than letting their gameplay expiry
            // run out. Clear the corresponding cosmetic pool too for the identical replay.
            foreach(var glue in UnityEngine.Object.FindObjectsByType<M4bGlueVisual>())glue.Clear();
            var state=match.GetComponent<M4bState>();
            Check(state.TestSpawn(0,M4bKind.Heal,new Vector3(-10,0,5)),"graphics heal display");
            Check(state.TestSpawn(0,M4bKind.Glove,new Vector3(-6,0,5)),"graphics glove display");
            Check(state.TestSpawn(1,M4bKind.Glue,new Vector3(7,0,6)),"graphics far glue display");
        }

        static Color32[] GraphicsFrame(string name)
        {
            var c=capture.GameplayCamera; int samples=((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).msaaSampleCount;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,samples);
            var resolved=RenderTexture.GetTemporary(1280,720,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var before=RenderTexture.active; var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try { for(int i=0;i<3;i++)RenderPipeline.SubmitRenderRequest(c,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                Graphics.Blit(target,resolved); RenderTexture.active=resolved; tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
                File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,name+".png"),tex.EncodeToPNG());return tex.GetPixels32();
            } finally { RenderTexture.active=before;RenderTexture.ReleaseTemporary(target);RenderTexture.ReleaseTemporary(resolved);UnityEngine.Object.Destroy(tex); }
        }

        [Serializable] sealed class GraphicsCost
        {
            public string level,gpu,api,scope="Unity Editor Play Mode, uncaptured 1280x720 camera target; 120 frames after warmup; two native localhost peers in-process. Not Player FPS.";
            public int frames; public double cpuMainMs,cpuFrameMs,gpuFrameMs,drawCalls,usedMemoryMiB,gcBytes,cpuP50Ms,cpuP95Ms; public bool gpuAvailable,frameTimingAvailable;
        }
        static async Task GraphicsBenchmark(bool high)
        {
            capture.RecordFrames=false;
            var c=capture.GameplayCamera;var old=c.targetTexture;
            int oldTarget=Application.targetFrameRate,oldSync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
            var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32){antiAliasing=high?4:1};rt.Create();c.targetTexture=rt;
            using(var cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1))
            using(var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1))
            using(var memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory",1))
            using(var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1))
            {
                var cost=new GraphicsCost{level=high?"High":"Low",gpu=SystemInfo.graphicsDeviceName,api=SystemInfo.graphicsDeviceType.ToString(),frameTimingAvailable=FrameTimingManager.IsFeatureEnabled()};
                var timing=new FrameTiming[1]; int cpuFrames=0,gpuFrames=0,last=-1;ulong stamp=0;var cpuSamples=new List<double>();
                await Delay(3);
                for(int i=0;i<120;i++)
                {
                    while(Time.frameCount==last)await Task.Yield();last=Time.frameCount;cost.frames++;
                    if(cpu.Valid){double sample=cpu.LastValue/1000000.0;cost.cpuMainMs+=sample;cpuSamples.Add(sample);}
                    if(draws.Valid)cost.drawCalls+=draws.LastValue;
                    if(memory.Valid)cost.usedMemoryMiB+=memory.LastValue/1048576.0;
                    if(alloc.Valid)cost.gcBytes+=alloc.LastValue;
                    if(cost.frameTimingAvailable){FrameTimingManager.CaptureFrameTimings();if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].frameStartTimestamp!=stamp){stamp=timing[0].frameStartTimestamp;if(timing[0].cpuFrameTime>0){cost.cpuFrameMs+=timing[0].cpuFrameTime;cpuFrames++;}if(timing[0].gpuFrameTime>0){cost.gpuFrameMs+=timing[0].gpuFrameTime;gpuFrames++;}}}
                }
                cost.cpuMainMs/=cost.frames;cost.drawCalls/=cost.frames;cost.usedMemoryMiB/=cost.frames;cost.gcBytes/=cost.frames;
                cost.cpuFrameMs/=Math.Max(1,cpuFrames);cost.gpuFrameMs/=Math.Max(1,gpuFrames);cost.gpuAvailable=gpuFrames>0;
                cpuSamples.Sort();if(cpuSamples.Count>0){cost.cpuP50Ms=cpuSamples[cpuSamples.Count/2];cost.cpuP95Ms=cpuSamples[(int)(cpuSamples.Count*.95)];}
                File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"GraphicsCost_"+cost.level+".json"),JsonUtility.ToJson(cost,true));Debug.Log("GRAPHICS_COST "+JsonUtility.ToJson(cost));
            }
            c.targetTexture=old;rt.Release();UnityEngine.Object.Destroy(rt);Application.targetFrameRate=oldTarget;QualitySettings.vSyncCount=oldSync;
        }
    }
}
