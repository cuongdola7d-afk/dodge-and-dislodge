using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static bool HealTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="heal-animation";
        static M1CharacterVisual HealView(int slot,bool remote=false)=>(remote?(slot==0?reader:host.SpawnManager.SpawnedObjects[right.NetworkObjectId].GetComponent<M1Movement>()):slot==0?left:right).GetComponent<M1CharacterVisual>();
        static M4bState HealState(int slot)=>(slot==0?match:peer).GetComponent<M4bState>();
        static void AckHeal(int slot)
        {
            var body=slot==0?left:right;var s=body.Snapshot;var p=match.Snapshot.Utilities.Peer(slot);s.UtilityStopId=p.HealStopId;s.Feet=p.HealStopMotion.Feet;s.Velocity=Vector3.zero;State(body).Value=s;
        }
        static async Task BeginHeal(int slot,bool hpFixture=true)
        {
            var state=match.GetComponent<M4bState>();var p=match.Snapshot.Utilities.Peer(slot);
            if(hpFixture)Check(state.TestHp(slot),"fixture HP2 before heal "+slot);
            if(!p.Q.Exists&&!p.E.Exists)Check(state.TestGrant(slot,M4bKind.Heal),"grant fixture heal item "+slot);
            await Wait(()=>peer.Snapshot.Utilities.Peer(slot).Equals(match.Snapshot.Utilities.Peer(slot)),"fixture inventory reaches actual peer");
            p=match.Snapshot.Utilities.Peer(slot);int cell=p.Q.Kind==M4bKind.Heal?0:1;
            HealState(slot).Request(cell,M4bAction.Use);await Wait(()=>match.Snapshot.Utilities.Peer(slot).Healing,"accepted heal RPC "+slot);AckHeal(slot);
            await Wait(()=>HealView(slot).PresentedHealPhase==M1HealVisualPhase.Enter||HealView(slot).PresentedHealPhase==M1HealVisualPhase.Loop,"single graph begins heal "+slot);
        }
        static void HealClose(int slot,string name)
        {
            var v=HealView(slot);var cam=new GameObject("TEMP heal close check").AddComponent<Camera>();cam.enabled=false;cam.cullingMask=capture.GameplayCamera.cullingMask;cam.fieldOfView=36;cam.aspect=16f/9;
            cam.transform.position=v.Character.transform.position+v.Character.transform.forward*3.6f+v.Character.transform.right*1.2f+Vector3.up*1.4f;cam.transform.LookAt(v.Character.transform.position+Vector3.up*.8f);
            var target=RenderTexture.GetTemporary(1280,720,24);for(int i=0;i<4;i++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});
            var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,"TEMP_"+name+".png"),image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(cam.gameObject);
        }
        static M0dArena healPeerArena;
        static readonly System.Collections.Generic.HashSet<int> healOrbitScreens=new System.Collections.Generic.HashSet<int>();
        static readonly System.Collections.Generic.List<string> healOrbitRows=new System.Collections.Generic.List<string>();
        static void AuditHealOrbit(){for(int slot=0;slot<2;slot++){var v=HealView(slot);if(v.PresentedHealPhase!=M1HealVisualPhase.Loop)continue;var ts=v.Character.GetComponentsInChildren<Transform>(true);var fore=ts.First(t=>t.name=="ForeArm.L");var hand=ts.First(t=>t.name=="Hand.L");var elbow=ts.First(t=>t.name=="ForeArm.R");float phase=((v.PresentedHealProgress*2.5f-.6f)% .8f)/.8f;int quarter=Mathf.FloorToInt(phase*4);if(slot==0&&phase-quarter*.25f>.10f&&healOrbitScreens.Add(quarter))HealClose(slot,"Orbit"+quarter);
            var intrusion=typeof(M1CharacterVisual).GetMethod("Intrusion",F);float depth=(float)intrusion.Invoke(v,new object[]{v.HealWrappingPalm,.055f,1f});
            var delta=v.HealWrappingPalm-v.HealBandPosition;var axis=(hand.position-fore.position).normalized;var up=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;var front=Vector3.Cross(axis,up);healOrbitRows.Add(JsonUtility.ToJson(new OrbitRow{slot=slot,time=Time.realtimeSinceStartupAsDouble,progress=v.PresentedHealProgress,bodyIntrusion=depth,up=Vector3.Dot(delta,up),front=Vector3.Dot(delta,front),along=Vector3.Dot(delta,axis),palm=v.HealWrappingPalm,band=v.HealBandPosition,elbow=elbow.position,leftAxis=axis}));}}
        [Serializable]class OrbitRow{public int slot;public double time;public float progress,bodyIntrusion,up,front,along;public Vector3 palm,band,elbow,leftAxis;}
        static async Task HealComplete(int slot,string label)
        {
            var v=HealView(slot);var rv=HealView(slot,true);int n=v.HealSuccessCount,rn=rv.HealSuccessCount;
            await BeginHeal(slot);await Wait(()=>v.PresentedHealPhase==M1HealVisualPhase.Loop,"loop reached "+label);await Delay(.12);
            Check(v.HealPropVisible&&v.HealBandVisible&&rv.HealPropVisible,"prop/band owner and actual remote visible "+label);
            var hips=v.Character.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Hips");Check(hips.position.y-(slot==0?left:right).PresentationFeet.y<.5f,"authored pelvis lowering is actually bound "+label);
            var anchor=v.HealPropPosition;await Delay(.12);Check(Vector3.Distance(anchor,v.HealPropPosition)<.0001f,"prop stays planted after setting down "+label);
            Check((slot==0?left:right).GetComponent<CapsuleCollider>().height>1.79f,"kneeling does not crouch collider "+label);
            bool held=match.Snapshot.Ball.Mode==M0dBallMode.Held&&match.Snapshot.Ball.Loop.HolderSlot==slot;
            if(held){Check(!M0dArena.Instance.BallVisualVisible&&!healPeerArena.BallVisualVisible&&!v.GripActive&&!rv.GripActive,"both peers hide only held renderers and release hands "+label);Check(M0dArena.Instance.RenderedBall.activeInHierarchy,"held visual root stays alive "+label);int beforeRebind=rv.HealSuccessCount;rv.enabled=false;rv.enabled=true;await Delay(.10);Check(!healPeerArena.BallVisualVisible&&rv.HealSuccessCount==beforeRebind&&rv.PresentedHealPhase==M1HealVisualPhase.Loop,"rebinding active held snapshot keeps renderers hidden without replay "+label);}
            HealClose(slot,label);
            if(label=="Retry")peerRecovery.TestMuteHeartbeat=true;
            await Wait(()=>!match.Snapshot.Utilities.Peer(slot).Healing&&match.Snapshot.Slot(slot).Hp==3,"authority HP+1 and item consumed "+label,5);
            await Wait(()=>v.HealSuccessCount==n+1&&rv.HealSuccessCount==rn+1,"confirmed plus once on owner and peer "+label);
            await Delay(.18);Check(v.HealSuccessVisible&&v.HealVisiblePlusCount>=6&&Mathf.Abs(v.HealRingPosition.y-(slot==0?left:right).PresentationFeet.y-.018f)<.002f,"green floor ring and 6-10 rising pluses are actually enabled "+label);HealClose(slot,label+"Success");
            if(label=="Retry"){
                await Wait(()=>recovery.GameplayPaused&&peerRecovery.GameplayPaused,"heartbeat pause while confirmed VFX is alive",5);var frozen=v.HealSuccessPosition;Check(v.HealSuccessVisible,"success VFX alive at pause");await Delay(.25);Check(v.HealSuccessVisible&&Vector3.Distance(frozen,v.HealSuccessPosition)<.00001f,"pause freezes rising green pluses");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume confirmed VFX",10);
            }
            await Delay(.40);if(held){await Wait(()=>M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible&&v.GripActive&&rv.GripActive,"both peers restore current held ball only after grip "+label);Check(v.GripReachError<.08f,"restored grip has no arm stretching "+label);}
            Check(!v.HealPropVisible&&!v.HealBandVisible&&v.PresentedHealWeight==0,"exit removes use props and blend "+label);
        }
        static async Task HealSuite()
        {
            HealAnimationTools.Validate();foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            M1ToyLook.SetTrial(true,true);capture.Width=1280;capture.Height=720;capture.Side=false;capture.RemoteView=false;capture.FastJpeg=true;capture.AuditMeshes=false;capture.CompactArenaLabel=true;
            var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);
            var arena=new GameObject("TEST actual peer ball renderer");arena.layer=31;arena.SetActive(false);healPeerArena=arena.AddComponent<M0dArena>();healPeerArena.EditorViewManager=client;healPeerArena.Settings=M0dArena.Instance.Settings;arena.SetActive(true);
            capture.FrameAudit=AuditHealOrbit;
            await GymSourceHud();Check(right.GetComponent<M0aCapsule>().SetCharacterChoice(1),"female choice uses same shared heal clips");await Delay(.3);
            await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume after initial graphics warmup",16);
            Seed(left,0,new Vector3(-3,0,-6));Seed(right,1,new Vector3(3,0,-6));drive.FaceMovement=opponent.FaceMovement=false;drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;await Delay(.2);
            Mark("Heal_Male_Complete");await HealComplete(0,"MaleLoop");
            Mark("Heal_Female_Complete");await HealComplete(1,"FemaleLoop");
            Check(match.GetComponent<M4bState>().TestGrant(1,M4bKind.Heal),"female full HP fixture item");await Delay(.1);HealState(1).Request(0,M4bAction.Use);await Delay(.15);Check(!match.Snapshot.Utilities.Right.Healing&&!HealView(1).HealPropVisible,"female HP-full request never starts pose or prop");
            foreach(float when in new[]{.20f,.90f})
            {
                Mark(when<.5f?"Heal_MoveInterrupt_Enter":"Heal_MoveInterrupt_Loop");int n=HealView(0).HealSuccessCount;await BeginHeal(0);ulong item=match.Snapshot.Utilities.Left.HealItem;await Delay(when);
                HealState(0).Request(0,M4bAction.CancelHeal);drive.Input.Direction=Vector3.left;await Wait(()=>!match.Snapshot.Utilities.Left.Healing,"movement cancel accepted");await Delay(.20);drive.Input.Direction=default;
                Check(HealView(0).HealSuccessCount==n&&!HealView(0).HealPropVisible&&match.Snapshot.Utilities.Left.Q.Id==item,"cancel keeps item, no plus, releases animation");
            }
            foreach(float when in new[]{.20f,.90f}){
                Mark(when<.5f?"Heal_FemaleInterrupt_Enter":"Heal_FemaleInterrupt_Loop");int count=HealView(1).HealSuccessCount;await BeginHeal(1);ulong item=match.Snapshot.Utilities.Right.HealItem;await Delay(when);
                HealState(1).Request(0,M4bAction.CancelHeal);opponent.Input.Direction=Vector3.right;await Wait(()=>!match.Snapshot.Utilities.Right.Healing,"female movement cancellation");await Delay(.2);opponent.Input.Direction=default;
                Check(HealView(1).HealSuccessCount==count&&!HealView(1).HealPropVisible&&match.Snapshot.Utilities.Right.Q.Id==item,"female cancel keeps item without plus/leftover props");
            }
            Mark("Heal_Retry_After_Cancel");await HealComplete(0,"Retry");
            // Rebuild just the presentation against a current completed snapshot.
            int cached=HealView(0,true).HealSuccessCount;HealView(0,true).enabled=false;HealView(0,true).enabled=true;await Delay(.2);Check(HealView(0,true).HealSuccessCount==cached&&!HealView(0,true).HealPropVisible,"rebinding a completed snapshot never replays old success or creates a floor prop");
            Mark("Heal_HPFull_Rejected");Check(match.GetComponent<M4bState>().TestGrant(0,M4bKind.Heal),"full HP fixture item");var before=match.Snapshot.Utilities.Left.Q;int effects=HealView(0).HealSuccessCount;HealState(0).Request(0,M4bAction.Use);await Delay(.25);
            Check(!match.Snapshot.Utilities.Left.Healing&&match.Snapshot.Utilities.Left.Q.Id==before.Id&&!HealView(0).HealPropVisible&&HealView(0).HealSuccessCount==effects,"HP full rejection never animates or shows success");
            Mark("Heal_Airborne_Rejected");Check(match.GetComponent<M4bState>().TestHp(0),"airborne gate fixture HP2");drive.Input.JumpPressed=true;await Wait(()=>left.Snapshot.Jumping,"real jump before heal rejection");HealState(0).Request(0,M4bAction.Use);await Delay(.08);Check(!match.Snapshot.Utilities.Left.Healing&&!HealView(0).HealPropVisible&&match.Snapshot.Utilities.Left.Q.Id==before.Id,"airborne heal rejection keeps item and never animates");await Wait(()=>!left.Snapshot.Jumping&&left.Snapshot.Grounded,"land after rejection");
            Mark("Heal_Dash_Rejected");drive.Input.Direction=Vector3.left;drive.Input.DashPressed=true;await Wait(()=>left.Snapshot.Dashing,"real dash before heal rejection");HealState(0).Request(0,M4bAction.Use);await Delay(.06);Check(!match.Snapshot.Utilities.Left.Healing&&!HealView(0).HealPropVisible,"dash heal rejection never starts cosmetic kneel");drive.Input.Direction=default;await Wait(()=>!left.Snapshot.Dashing,"dash finishes");
            Mark("Heal_Pause_Resume");await BeginHeal(0);peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"actual heartbeat pause",5);float progress=HealView(0).PresentedHealProgress;var anchored=HealView(0).HealPropPosition;await Delay(.3);
            Check(Mathf.Abs(progress-HealView(0).PresentedHealProgress)<.0001f&&Vector3.Distance(anchored,HealView(0).HealPropPosition)<.0001f,"pause freezes heal clip/progress and floor prop");
            peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"actual resume",10);await Wait(()=>!match.Snapshot.Utilities.Left.Healing,"resume completes remaining heal",5);await Delay(.5);
            Mark("Heal_Crouch_Allowed");drive.Input.Crouch=true;await Delay(.3);await BeginHeal(0);await Delay(.7);Check(Mathf.Abs(left.GetComponent<CapsuleCollider>().height-.8f)<.001f&&left.Snapshot.Crouched,"heal does not change accepted crouch capsule");HealClose(0,"Crouch");HealState(0).Request(0,M4bAction.CancelHeal);await Delay(.2);drive.Input.Crouch=false;await Delay(.3);
            foreach(int slot in new[]{0,1}){
                Mark(slot==0?"Heal_Male_Held_Complete":"Heal_Female_Held_Complete");await Pickup(slot);(slot==0?drive:opponent).Input.Aim=Vector3.back;await Delay(.15);await HealComplete(slot,slot==0?"MaleHeld":"FemaleHeld");
                Mark("Heal_Held_MoveCancel_"+slot);await BeginHeal(slot);await Delay(.8);Check(!M0dArena.Instance.BallVisualVisible&&!healPeerArena.BallVisualVisible,"held hide on retry "+slot);HealState(slot).Request(0,M4bAction.CancelHeal);(slot==0?drive:opponent).Input.Direction=slot==0?Vector3.left:Vector3.right;await Delay(.25);(slot==0?drive:opponent).Input.Direction=default;await Wait(()=>M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible&&HealView(slot).GripActive,"cancel restores current held renderer and grip "+slot);
                Mark("Heal_FreeBall_NeverHidden_"+slot);await BeginHeal(slot);await Delay(.7);await Receiver(1-slot);Check(match.Snapshot.Ball.Mode!=M0dBallMode.Held&&M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible,"free ball not suppressed by heal "+slot);await Pickup(1-slot);Check(M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible&&match.Snapshot.Ball.Loop.HolderSlot==1-slot,"other player's held ball not suppressed by healer "+slot);HealState(slot).Request(0,M4bAction.CancelHeal);await Delay(.2);
            }
            Mark("Heal_Female_CrouchHeld");await Pickup(1);opponent.Input.Crouch=true;await Delay(.3);await BeginHeal(1);await Delay(.7);Check(Mathf.Abs(right.GetComponent<CapsuleCollider>().height-.8f)<.001f&&right.Snapshot.Crouched&&match.Snapshot.Ball.Mode==M0dBallMode.Held&&!HealView(1).GripActive&&!M0dArena.Instance.BallVisualVisible,"female crouch-heal keeps gameplay capsule/held identity but frees hands");HealClose(1,"FemaleCrouchHeld");HealState(1).Request(0,M4bAction.CancelHeal);await Delay(.3);opponent.Input.Crouch=false;await Delay(.3);
            await Receiver(1);Seed(left,0,new Vector3(-1,0,0));Seed(right,1,new Vector3(1,0,0));drive.Input.Aim=Vector3.back;opponent.Input.Aim=Vector3.left;
            Mark("Heal_HitInterrupt_Ragdoll_Respawn");await BeginHeal(0);await Delay(.75);effects=HealView(0).HealSuccessCount;
            // Reuse the current native hit/recover path; never synthesize a ragdoll pose.
            await HitShot(M0dShotKind.Low,false);Check(!HealView(0).HealPropVisible&&!HealView(0).HealBandVisible&&HealView(0).HealSuccessCount==effects,"hit/respawn retires props and cannot confirm interrupted heal");
            drive.Input=default;drive.Input.Aim=Vector3.back;Check(left.GetComponent<M0aCapsule>().SetCharacterChoice(1),"female appearance on actual owner for hit interrupt");await Delay(.25);
            Mark("Heal_Female_HitInterrupt");Seed(left,0,new Vector3(-1,0,0));Seed(right,1,new Vector3(1,0,0));await Delay(.15);await BeginHeal(0);await Delay(.65);effects=HealView(0).HealSuccessCount;await HitShot(M0dShotKind.Low,false);Check(!HealView(0).HealPropVisible&&HealView(0).HealSuccessCount==effects,"female hit/recovery removes props without success");
            Mark("Heal_PhaseRetire");await BeginHeal(1);await Delay(.35);Check(match.GetComponent<DodgeDislodge.M4a.M4aMatchLoop>().TestResult(0),"phase fixture end");await Delay(.15);Check(!HealView(1).HealPropVisible&&!HealView(1).HealBandVisible,"phase change removes prop");
            capture.RecordFrames=false;capture.FrameAudit=null;
            var orbit=healOrbitRows.Select(row=>JsonUtility.FromJson<OrbitRow>(row)).Where(row=>row.progress>.35f&&row.progress<.85f).ToArray();foreach(int slot in new[]{0,1}){var sample=orbit.Where(row=>row.slot==slot).ToArray();Check(sample.Min(row=>row.up)<-.07f&&sample.Max(row=>row.up)>.07f&&sample.Min(row=>row.front)<-.07f&&sample.Max(row=>row.front)>.07f,"whole palm crosses all four quadrants around left forearm "+slot);Check(sample.Max(row=>row.bodyIntrusion)<.005f,"wrapping palm clears inflated torso proxy throughout sampled loops "+slot);Debug.Log("HEAL_ORBIT_BODY_ENVELOPE slot="+slot+" maxIntrusion="+sample.Max(row=>row.bodyIntrusion));}
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"orbit.jsonl"),healOrbitRows);UnityEngine.Object.Destroy(healPeerArena.gameObject);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"heal_checks.txt"),results);Mark("Complete");
        }
    }
}
