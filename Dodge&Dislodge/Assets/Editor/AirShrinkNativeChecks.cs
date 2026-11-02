using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using DodgeDislodge.M4c;
using DodgeDislodge.M6b;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        [Serializable] class AirDiagnostic
        {
            public string test;public int frame;public double now,inputAt;
            public Vector3 input,target,velocity,root,display,mesh,aim,peerRoot,peerDisplay;
            public bool jumping,grounded,owner;public float elapsed,jumpSample,jumpWeight,knee,peerJumpSample;
        }
        static readonly List<AirDiagnostic> airDiagnostics=new List<AirDiagnostic>();
        static double airInputAt;
        static Transform airKnee;
        static void AirDirection(Vector3 direction){drive.Input.Direction=direction;airInputAt=Time.realtimeSinceStartupAsDouble;}
        static void AirAudit()
        {
            var s=left.Snapshot;var v=left.GetComponent<M1CharacterVisual>();
            airDiagnostics.Add(new AirDiagnostic{test=capture.Case,frame=Time.frameCount,now=Time.realtimeSinceStartupAsDouble,inputAt=airInputAt,input=drive.Input.Direction,
                target=Vector3.ClampMagnitude(drive.Input.Direction,1)*left.Settings.WalkSpeed,velocity=s.Velocity,root=left.transform.position,display=left.PresentationFeet,mesh=v.Character.transform.position,aim=s.Aim,
                peerRoot=reader.transform.position,peerDisplay=reader.PresentationFeet,owner=left.IsOwner,jumping=s.Jumping,grounded=s.Grounded,elapsed=s.JumpElapsed,
                jumpSample=v.PresentedJumpSample,jumpWeight=(float)typeof(M1CharacterVisual).GetField("jumpWeight",F).GetValue(v),knee=airKnee.localEulerAngles.x,peerJumpSample=reader.GetComponent<M1CharacterVisual>().PresentedJumpSample});
        }
        static string flashCase;
        static readonly HashSet<string> flashRendered=new HashSet<string>();
        static readonly HashSet<string> flashGloveRendered=new HashSet<string>();
        static bool unrelatedTinted;
        static int flashRenderChecks;
        static readonly MaterialPropertyBlock flashProbe=new MaterialPropertyBlock();
        static void ProbeShrink(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=capture?.GameplayCamera)return;
            var ballRenderers=(Renderer[])typeof(M0dArena).GetField("_ballRenderers",F).GetValue(M0dArena.Instance);
            if(ballRenderers!=null)foreach(var r in ballRenderers){r.GetPropertyBlock(flashProbe,0);unrelatedTinted|=flashProbe.HasColor("_BaseColor");}
            foreach(var movement in new[]{left,reader})
            {
                var v=movement.GetComponent<M1CharacterVisual>();if(v.ShrinkFlashStrength<.35f)continue;
                bool red=false;
                foreach(var r in v.Character.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    r.GetPropertyBlock(flashProbe,0);var c=flashProbe.GetColor("_BaseColor");red|=c.r>c.g+.08f;
                }
                if(red)flashRendered.Add(flashCase+(movement==reader?"_peer":"_owner"));
                // The worn cosmetic is explicit; held heal/glue/ball/VFX are outside these targets.
                var worn=v.Character.transform.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Worn power glove cosmetic ONLY");
                if(worn){foreach(var r in worn.GetComponentsInChildren<Renderer>()){r.GetPropertyBlock(flashProbe,0);var c=flashProbe.GetColor("_BaseColor");if(c.r>c.g+.08f)flashGloveRendered.Add(flashCase);}}
                flashRenderChecks++;
            }
        }
        static async Task AirShrinkSuite()
        {
            capture.RecordFrames=false;capture.Side=false;capture.FastJpeg=true;capture.AuditMeshes=false;capture.Width=1280;capture.Height=720;capture.CompactArenaLabel=true;capture.MatchPipelineAA=true;capture.ReadNormalGameplayFrame=true;
            capture.CompactTrialLabel="Air control | scripted localhost";
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            var f=M1Prototype.Instance;f.enabled=false;M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,f.Settings.CourtHalfWidth,f.Settings.CourtHalfDepth,f.BroadcastActionHeight,f.BroadcastPitch,f.BroadcastFov,f.CameraMargin,f.BroadcastHorizontalFill,f.BroadcastVerticalFill,f.BroadcastTargetHeight);
            await GymSourceHud();await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"air/shrink fixture ready after warmup",25);
            drive.FaceMovement=true;drive.UseJumpGate=true;drive.Input=default;opponent.Input=default;
            var visual=left.GetComponent<M1CharacterVisual>();
            string jumpPath=UnityEditor.AssetDatabase.GetAssetPath(visual.JumpMotion);
            Check(jumpPath.Contains("/Shared/Animations/")&&visual.GraphValid,"actual player uses shared current Jump clip: "+jumpPath);
            Check(left.Settings.JumpHeight==1.4f&&left.Settings.JumpSeconds==.58f,"actual scene keeps jump height/time");
            Check(left.Settings.AirAccelerationSeconds==.04f&&left.Settings.AirBrakeSeconds==.03f,"actual scene uses new air response");
            capture.FrameAudit=AirAudit;
            for(int gender=0;gender<2;gender++)
            {
                Check(left.GetComponent<M0aCapsule>().SetCharacterChoice((byte)gender),"select air test appearance "+gender);
                await Wait(()=>visual.PresentedCharacter==gender&&reader.GetComponent<M1CharacterVisual>().PresentedCharacter==gender,"appearance replicated");
                airKnee=visual.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Shin.L");
                Seed(left,0,new Vector3(-7,0,-2));drive.Input=default;drive.FaceMovement=true;await Delay(.15);
                capture.RecordFrames=true;Mark("Air_"+gender+"_Idle_Jump");drive.Input.JumpPressed=true;airInputAt=Time.realtimeSinceStartupAsDouble;
                await Wait(()=>left.Snapshot.Jumping,"idle jump accepted");await Wait(()=>left.Snapshot.Grounded&&!left.Snapshot.Jumping,"idle jump lands",3);await Delay(.18);
                for(int attempt=0;attempt<3;attempt++)
                {
                    Mark("Air_"+gender+"_Turn_Release_Land_"+attempt);AirDirection(Vector3.right);await Delay(.20);drive.Input.JumpPressed=true;airInputAt=Time.realtimeSinceStartupAsDouble;
                    await Wait(()=>left.Snapshot.Jumping,"moving jump accepted");
                    await Wait(()=>left.Snapshot.JumpElapsed>.06f,"ascending phase");AirDirection(M1CameraControls.WorldMove(Vector2.up,capture.GameplayCamera.transform.rotation));
                    await Delay(.08);Check(left.Snapshot.Velocity.z>4.2f,"90 degree air control settles during ascent");
                    await Wait(()=>left.Snapshot.JumpElapsed>.31f,"falling phase");AirDirection(Vector3.back);await Delay(.09);
                    Check(left.Snapshot.Velocity.z< -4.3f,"180 degree air control settles during descent");
                    AirDirection(Vector3.zero);await Delay(.04);Check(new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<.15f,"release has no long air drift");
                    AirDirection(Vector3.forward);await Wait(()=>!left.Snapshot.Jumping&&left.Snapshot.Grounded,"controlled landing",3);
                    Check(left.Snapshot.Velocity.z>4.3f,"landing continues held input without animation lock");await Delay(.1);
                }
                AirDirection(Vector3.zero);await Delay(.2);capture.RecordFrames=false;
            }
            capture.FrameAudit=null;
            Check(airDiagnostics.Where(x=>x.jumping).All(x=>Vector3.Distance(x.root,x.display)<.0001f&&Vector3.Distance(x.mesh,x.display)<.001f),"owner root/display/model have no extra position smoothing in air");
            Check(airDiagnostics.Where(x=>x.jumping).All(x=>Mathf.Abs(x.peerRoot.y-x.peerDisplay.y)<.0001f),"remote jump height follows snapshot phase; only horizontal position is interpolated");
            Check(airDiagnostics.Any(x=>x.jumping&&x.jumpWeight>.999f)&&airDiagnostics.Where(x=>x.jumping).All(x=>x.jumpWeight>.999f),"air uses full jump pose, never a walk cycle");
            Check(airDiagnostics.Where(x=>x.jumping).Max(x=>x.jumpSample)-airDiagnostics.Where(x=>x.jumping).Min(x=>x.jumpSample)>.65f,"takeoff, flight and fall sample distinct jump phases");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"air_runtime.jsonl"),airDiagnostics.Select(JsonUtility.ToJson));
            // The following visual tests use confirmed native shrink ticks. No production rules changed.
            capture.CompactTrialLabel="Shrink damage | scripted localhost";
            RenderPipelineManager.beginCameraRendering+=ProbeShrink;
            Seed(left,0,new Vector3(-5,0,0));Seed(right,1,new Vector3(5,0,0));drive.Input=default;
            var ballFixture=match.Snapshot;DodgeDislodge.M2.M2BallRules.Initialize(ref ballFixture,DodgeDislodge.M2.M2Prototype.Instance.Settings,M0dArena.Instance.Settings,0,ballFixture.MatchElapsed(match.ClockNow));
            Check(match.TryCommitBall(ballFixture,ballFixture.Revision),"fresh ball loop fixture retires expired pickup budget before visual cases");await Pickup(0);
            Check(match.GetComponent<M4cState>().TestNear(0),"advance fixture near shrink; actual shrink stage remains production-driven");
            await Wait(()=>match.Snapshot.Arena.Stage==1,"first safe area shrink",8);
            var outside=new Vector3(-left.Settings.CourtHalfWidth+left.Settings.Radius+.08f,0,-2);
            for(int quality=0;quality<2;quality++)for(int gender=0;gender<2;gender++)
            {
                Seed(left,0,new Vector3(-5,0,0));M6bGraphics.Instance.SetQuality(quality==1,false);
                Check(left.GetComponent<M0aCapsule>().SetCharacterChoice((byte)gender),"select shrink appearance "+gender);
                await Wait(()=>visual.PresentedCharacter==gender&&reader.GetComponent<M1CharacterVisual>().PresentedCharacter==gender,"shrink appearance replicated");
                if(match.Snapshot.Left.Hp!=3){var hpFixture=match.Snapshot;hpFixture.Left.Hp=3;Check(match.TryCommitLoop(hpFixture,hpFixture.Revision),"fixture HP3 between visual matrix cases; damage rules untouched");}
                await Delay(.25);
                Seed(left,0,new Vector3(-5,0,0));if(!match.Snapshot.Utilities.Left.Glove)await Wear(0);await Wait(()=>visual.WornGloveVisible,"worn glove ready");await Delay(.25);
                RenderPipelineManager.beginCameraRendering-=ProbeShrink;RenderPipelineManager.beginCameraRendering+=ProbeShrink;
                var bodyRenderer=visual.Character.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));
                var originalBlock=new MaterialPropertyBlock();bodyRenderer.GetPropertyBlock(originalBlock,0);
                var sentinel=new MaterialPropertyBlock();bodyRenderer.GetPropertyBlock(sentinel,0);sentinel.SetFloat("_DDExternalProbe",.73f);bodyRenderer.SetPropertyBlock(sentinel,0);
                var material=bodyRenderer.sharedMaterials[0];var originalColor=material.GetColor("_BaseColor");
                int ownerPulses=visual.ShrinkFlashCount,peerPulses=reader.GetComponent<M1CharacterVisual>().ShrinkFlashCount;
                ulong count=match.Snapshot.Arena.LeftDamageCount;
                flashCase=(gender==0?"Male":"Female")+(quality==0?"Low":"High");capture.RemoteView=gender==1;Mark("Shrink_"+flashCase+"_TwoTicks");
                Seed(left,0,outside);await Delay(.04);capture.RecordFrames=true;
                await Wait(()=>match.Snapshot.Arena.LeftDamageCount>=count+2,"two confirmed danger damage ticks",18);
                await Delay(.24);capture.RecordFrames=false;Seed(left,0,new Vector3(-5,0,0));await Delay(.12);
                Check(visual.ShrinkFlashCount==ownerPulses+2&&reader.GetComponent<M1CharacterVisual>().ShrinkFlashCount==peerPulses+2,"exactly two owner/peer flashes for two shrink ticks "+flashCase);
                Check(visual.ShrinkFlashStrength==0&&reader.GetComponent<M1CharacterVisual>().ShrinkFlashStrength==0,"restored normal between ticks and after entry "+flashCase);
                Check(flashRendered.Contains(flashCase+"_owner")&&flashRendered.Contains(flashCase+"_peer"),"red tint reached render path owner/peer "+flashCase);
                Check(flashGloveRendered.Contains(flashCase),"worn glove participates in tint "+flashCase);
                bodyRenderer.GetPropertyBlock(flashProbe,0);
                Check(Mathf.Abs(flashProbe.GetFloat("_DDExternalProbe")-.73f)<.0001f&&flashProbe.HasColor("_BaseColor")==originalBlock.HasColor("_BaseColor")&&material.GetColor("_BaseColor")==originalColor,"render-context tint restores shared color and preserves other property blocks "+flashCase);
                bodyRenderer.SetPropertyBlock(originalBlock.isEmpty?null:originalBlock,0);
                // Re-enter briefly while the actual gameplay cooldown is still pending.
                count=match.Snapshot.Arena.LeftDamageCount;Seed(left,0,outside);await Delay(.1);Seed(left,0,new Vector3(-5,0,0));await Delay(.12);
                Check(match.Snapshot.Arena.LeftDamageCount==count&&visual.ShrinkFlashStrength==0,"outside without a damage tick does not flash "+flashCase);
            }
            capture.RemoteView=false;
            int beforeHeal=visual.ShrinkFlashCount;await BeginHeal(0,false);await Wait(()=>!match.Snapshot.Utilities.Left.Healing&&match.Snapshot.Left.Hp==2,"heal after shrink succeeds",6);await Delay(.25);
            Check(visual.ShrinkFlashCount==beforeHeal&&visual.ShrinkFlashStrength==0,"heal HP increase does not flash");
            // Pause a confirmed pulse using the actual replicated pause setter, not a frozen video clock.
            Seed(left,0,outside);ulong prior=match.Snapshot.Arena.LeftDamageCount;await Wait(()=>match.Snapshot.Arena.LeftDamageCount>prior&&visual.ShrinkFlashStrength>.1f,"pulse to pause",3);
            Seed(left,0,new Vector3(-5,0,0));recovery.enabled=peerRecovery.enabled=false;match.SetGameplayPaused(true);await Delay(.05);
            float strength=visual.ShrinkFlashStrength;await Delay(.22);Check(Mathf.Abs(visual.ShrinkFlashStrength-strength)<.001f,"replicated pause freezes an active red pulse");
            match.SetGameplayPaused(false);recovery.enabled=peerRecovery.enabled=true;await Delay(.25);Check(visual.ShrinkFlashStrength==0,"resume finishes the original short pulse");
            // A lethal danger tick hides the eliminated body as before, never re-enables it for VFX.
            int round=match.Snapshot.Round;Seed(left,0,outside);await Wait(()=>match.Snapshot.Left.Hp==0,"lethal shrink damage",4);await Delay(.2);
            Check(!visual.ModelVisible&&visual.ShrinkFlashStrength==0,"elimination clears tint without resurrecting renderer");
            await Wait(()=>match.Snapshot.Round>round&&match.Snapshot.Phase==M0bPhase.Playing,"native round reset and respawn",18);await Delay(.2);
            Check(visual.ModelVisible&&visual.ShrinkFlashStrength==0&&reader.GetComponent<M1CharacterVisual>().ShrinkFlashStrength==0,"new round/body has no leftover flash");
            RenderPipelineManager.beginCameraRendering-=ProbeShrink;
            Check(!unrelatedTinted,"cherry ball never receives the character tint property block");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"air_shrink_results.txt"),results);Debug.Log("AIR_SHRINK_NATIVE_PASS "+results.Count+" renderChecks="+flashRenderChecks);
        }
    }
}
