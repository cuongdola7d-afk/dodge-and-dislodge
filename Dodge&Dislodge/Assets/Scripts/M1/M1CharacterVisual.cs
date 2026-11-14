using System;
using System.Linq;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Unity.Collections;

namespace DodgeDislodge.M1
{
    // Trial presentation only: never writes movement, collider, ball, HP or network state.
    // The single graph owns this Animator. The old crouch-only adapter must not coexist with it.
    [DefaultExecutionOrder(250)]
    public sealed partial class M1CharacterVisual : MonoBehaviour
    {
        M1ShrinkDamageFlash shrinkFlash;
        public float ShrinkFlashSeconds=.18f,ShrinkFlashAttack=.018f;
        public Color ShrinkFlashTint=new Color(1,.055f,.075f,1);
        public float ShrinkFlashStrength=>shrinkFlash?.Strength??0;
        public int ShrinkFlashCount=>shrinkFlash?.PulseCount??0;
        M1WornGlove wornGlove;M1GloveVisualSettings wornSettings;public bool HasPowerGlove{get;private set;}public bool WornGloveVisible=>wornGlove!=null&&wornGlove.Visible;

        public M1Movement Movement;
        public Animator Character;
        public AnimationClip CrouchPoseSpace,WalkInPlace,NeutralToThrowReady;
        public AnimationClip FreeIdle;
        public float PresentedRunMix {get;private set;}
        // Order: forward, backward, left, right in aim space. No root-motion tracks.
        public AnimationClip[] WalkDirections,RunDirections,CrouchDirections,DashDirections;
        public AnimationClip[] HeldRunDirections;
        public AnimationClip JumpMotion;
        public float PresentedSpeed {get;private set;}
        public float PresentedCycleRate {get;private set;}
        public float PresentedJumpSample {get;private set;}
        public bool PresentedJumpPreview {get;private set;}
        public Material LeftTeamMaterial,RightTeamMaterial;
        public bool UseModel=true,ShowCapsuleWire;
        public bool HairVisible=true;
        public int HairIndex;
        public static readonly string[] HairNames={"CurrentHair","Mohawk","TwinBuns","Curls","IvyLeague"};
        public float HipDrop=.57f,ClothTuckStartsAtDrop=.45f,ClothTuckFullAtDrop=.57f;
        public float WalkPlaybackSpeed=1;
        public float PresentedCrouch {get;private set;}
        public float PresentedThrowProgress {get;private set;}
        public bool ModelVisible=>Character&&Character.gameObject.activeInHierarchy;
        M1HairPresentation hairPresentation;
        M1OutfitPresentation outfitPresentation;
        M1AccessoryPresentation accessoryPresentation;
        public string RequestedAccessoryId {
            get {var id=GetComponent<M0aCapsule>();var session=M0aSessionController.Instance;
                if(id&&id.IsSpawned)return id.AccessoryId;
                bool local=id&&id.IsOwner&&session!=null&&session.Netcode==id.NetworkManager&&id.AuthenticationId==session.PlayerId;
                return M1AccessoryPresentation.RequestedFor(PresentedCharacter,local);}
        }
        public string RequestedOutfitId {
            get {var id=GetComponent<M0aCapsule>();var session=M0aSessionController.Instance;
                if(id&&id.IsSpawned)return id.OutfitId;
                bool local=id&&id.IsOwner&&session!=null&&session.Netcode==id.NetworkManager&&id.AuthenticationId==session.PlayerId;
                return M1OutfitPresentation.RequestedFor(PresentedCharacter,local);}
        }
        public string HairId=>hairPresentation?hairPresentation.ActiveId:"hair.default";
        public string RequestedHairId {
            get {var id=GetComponent<M0aCapsule>();var session=M0aSessionController.Instance;
                bool local=id&&id.IsOwner&&session!=null&&session.Netcode==id.NetworkManager&&id.AuthenticationId==session.PlayerId;
                if(local&&(Application.isEditor||Debug.isDebugBuild)&&M1HairPresentation.DebugOverrideId!=null)return M1HairPresentation.DebugOverrideId;
                if(id&&id.IsSpawned)return id.HairId;
                return M1HairPresentation.RequestedFor(PresentedCharacter,local);}
        }
        public int VisibleHairCount=>hairPresentation?hairPresentation.ActiveChoiceCount:0;
        public bool GraphValid=>graph.IsValid();
        public int ActiveRendererCount=>(accessoryPresentation&&accessoryPresentation.Visual&&accessoryPresentation.VisibleCount>0&&!skins.Contains(accessoryPresentation.Visual)?1:0)+(outfitPresentation&&outfitPresentation.Shirt&&outfitPresentation.Shirt.gameObject.activeInHierarchy&&!skins.Contains(outfitPresentation.Shirt)?1:0)+(skins?.Count(r=>r.gameObject.activeInHierarchy&&r.enabled)??0)+(hairPresentation&&hairPresentation.ActiveRenderer is MeshRenderer extra&&extra.enabled&&extra.gameObject.activeInHierarchy?1:0);
        PlayableGraph graph;AnimationMixerPlayable mixer,locomotion;
        AnimationClipPlayable neutral,walk,ready,crouch;
        AnimationClipPlayable freeIdleClip;AnimationMixerPlayable neutralChoice;
        AnimationMixerPlayable groundMotion,crouchMotion,standingMotion,dashMotion,finalMotion;
        AnimationClipPlayable[] gaitClips,dashClips;
        AnimationClipPlayable[] heldRunClips;AnimationMixerPlayable[] runChoices;float heldRunWeight;
        AnimationClipPlayable jumpClip,chargeReady;
        AnimationClipPlayable throwLowPose,throwHighPose;
        AnimationMixerPlayable shotPoses;
        AnimationScriptPlayable movingCharge;
        NativeArray<TransformStreamHandle> chargeHandles;
        NativeArray<byte> chargeUpperBody;
        struct ChargePoseJob : IAnimationJob {
            public NativeArray<TransformStreamHandle> Handles;
            public NativeArray<byte> UpperBody;
            public float Weight,ShotWeight;
            public void ProcessRootMotion(AnimationStream stream){}
            public void ProcessAnimation(AnimationStream stream){
                var ground=stream.GetInputStream(0);var charge=stream.GetInputStream(1);
                var shot=ShotWeight>0?stream.GetInputStream(2):default;
                for(int i=0;i<Handles.Length;i++){
                    var h=Handles[i];if(!h.IsValid(stream))continue;float w=UpperBody[i]!=0?Weight:0;
                    var position=Vector3.Lerp(h.GetLocalPosition(ground),h.GetLocalPosition(charge),w);
                    var rotation=Quaternion.Slerp(h.GetLocalRotation(ground),h.GetLocalRotation(charge),w);
                    var scale=Vector3.Lerp(h.GetLocalScale(ground),h.GetLocalScale(charge),w);
                    if(UpperBody[i]!=0&&ShotWeight>0){position=Vector3.Lerp(position,h.GetLocalPosition(shot),ShotWeight);rotation=Quaternion.Slerp(rotation,h.GetLocalRotation(shot),ShotWeight);scale=Vector3.Lerp(scale,h.GetLocalScale(shot),ShotWeight);}
                    h.SetLocalPosition(stream,position);h.SetLocalRotation(stream,rotation);h.SetLocalScale(stream,scale);
                }
            }
        }
        bool extended;
        float cycle,jumpWeight,dashWeight,jumpPosePhase;bool jumpWasActive,jumpWasAirborne;
        SkinnedMeshRenderer[] skins;Renderer capsule,aim;
        LineRenderer[] wires;Material wireMaterial;
        double previousClock;float walkTime,walkWeight,remoteReadySeconds;
        ulong generation;string room="";bool clockValid;
        void Awake(){Movement=Movement?Movement:GetComponent<M1Movement>();aim=Movement&&Movement.AimVisual?Movement.AimVisual.GetComponent<Renderer>():null;if(aim)aim.enabled=false;ConfigureSkins();}
        void ConfigureSkins(){
            if(!Character)return;hairPresentation=M1HairPresentation.Ensure(Character.gameObject,PresentedCharacter);M1ToyLook.Attach(Character.gameObject);skins=Character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // Same fix verified in hair Play Mode v003: include inactive cosmetic choices.
            foreach(var r in skins){r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;}
            hairPresentation.Apply(RequestedHairId,HairVisible);
            outfitPresentation=M1OutfitPresentation.Ensure(Character.gameObject,PresentedCharacter);outfitPresentation.Apply(RequestedOutfitId);
            accessoryPresentation=M1AccessoryPresentation.Ensure(Character.gameObject,PresentedCharacter);accessoryPresentation.Apply(RequestedAccessoryId);
        }
        public void SelectHair(int index){
            M1HairPresentation.OverrideId=index==4?M1HairPresentation.IvyId:"hair.default";
            if(hairPresentation)hairPresentation.Apply(RequestedHairId,HairVisible);
            HairIndex=index==4?4:0;
        }
        public void SetHairVisible(bool value){HairVisible=value;if(hairPresentation)hairPresentation.Apply(RequestedHairId,value);}

        static AnimationClipPlayable Clip(PlayableGraph g,AnimationClip c){var p=AnimationClipPlayable.Create(g,c);p.SetApplyFootIK(false);p.SetApplyPlayableIK(false);p.SetSpeed(0);return p;}
        void BuildGraph(){
            if(graph.IsValid()||!Character||!CrouchPoseSpace||!WalkInPlace||!NeutralToThrowReady)return;
            if(Character.GetComponentInParent<M1CrouchVisual>()||Character.hasBoundPlayables){Debug.LogError("[Male trial] Animator already has another driver",this);return;}
            ConfigureSkins();Character.runtimeAnimatorController=null;Character.applyRootMotion=false;Character.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Male gameplay trial / single snapshot graph");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            neutral=Clip(graph,CrouchPoseSpace);walk=Clip(graph,WalkInPlace);ready=Clip(graph,NeutralToThrowReady);crouch=Clip(graph,CrouchPoseSpace);
            locomotion=AnimationMixerPlayable.Create(graph,2);graph.Connect(neutral,0,locomotion,0);graph.Connect(walk,0,locomotion,1);
            if(FreeIdle){graph.Disconnect(locomotion,0);freeIdleClip=Clip(graph,FreeIdle);neutralChoice=AnimationMixerPlayable.Create(graph,2);graph.Connect(neutral,0,neutralChoice,0);graph.Connect(freeIdleClip,0,neutralChoice,1);graph.Connect(neutralChoice,0,locomotion,0);}
            mixer=AnimationMixerPlayable.Create(graph,3);graph.Connect(locomotion,0,mixer,0);graph.Connect(ready,0,mixer,1);graph.Connect(crouch,0,mixer,2);
            extended=JumpMotion&&new[]{WalkDirections,RunDirections,CrouchDirections,DashDirections}.All(a=>a!=null&&a.Length==4&&a.All(c=>c));
            if(extended){
                groundMotion=AnimationMixerPlayable.Create(graph,8);crouchMotion=AnimationMixerPlayable.Create(graph,4);
                gaitClips=new AnimationClipPlayable[12];
                for(int i=0;i<12;i++){gaitClips[i]=Clip(graph,(i<4?WalkDirections:i<8?RunDirections:CrouchDirections)[i%4]);graph.Connect(gaitClips[i],0,i<8?groundMotion:crouchMotion,i<8?i:i-8);}
                if(HeldRunDirections!=null&&HeldRunDirections.Length==4&&HeldRunDirections.All(c=>c)){
                    heldRunClips=new AnimationClipPlayable[4];runChoices=new AnimationMixerPlayable[4];
                    for(int i=0;i<4;i++){graph.Disconnect(groundMotion,i+4);heldRunClips[i]=Clip(graph,HeldRunDirections[i]);runChoices[i]=AnimationMixerPlayable.Create(graph,2);graph.Connect(gaitClips[i+4],0,runChoices[i],0);graph.Connect(heldRunClips[i],0,runChoices[i],1);graph.Connect(runChoices[i],0,groundMotion,i+4);}
                }
                standingMotion=AnimationMixerPlayable.Create(graph,3);graph.Connect(mixer,0,standingMotion,0);graph.Connect(groundMotion,0,standingMotion,1);graph.Connect(crouchMotion,0,standingMotion,2);
                dashMotion=AnimationMixerPlayable.Create(graph,4);dashClips=new AnimationClipPlayable[4];
                for(int i=0;i<4;i++){dashClips[i]=Clip(graph,DashDirections[i]);graph.Connect(dashClips[i],0,dashMotion,i);}
                // Presentation root belongs to movement/smoothing, never to the pose compositor.
                var transforms=Character.GetComponentsInChildren<Transform>(true).Where(t=>t!=Character.transform&&!t.GetComponent<Renderer>()).ToArray();
                chargeHandles=new NativeArray<TransformStreamHandle>(transforms.Length,Allocator.Persistent);chargeUpperBody=new NativeArray<byte>(transforms.Length,Allocator.Persistent);
                for(int i=0;i<transforms.Length;i++){
                    var t=transforms[i];string name=t.name;chargeHandles[i]=Character.BindStreamTransform(t);
                    chargeUpperBody[i]=(byte)(name=="Spine"||name=="Head"||name.StartsWith("Clavicle.")||name.StartsWith("UpperArm.")||name.StartsWith("ForeArm.")||name.StartsWith("Hand.")?1:0);
                }
                bool shots=ThrowLow&&ThrowHigh;
                movingCharge=AnimationScriptPlayable.Create(graph,new ChargePoseJob{Handles=chargeHandles,UpperBody=chargeUpperBody},shots?3:2);
                // Custom mixer reads separate streams rather than the automatic merged input.
                movingCharge.SetProcessInputs(false);chargeReady=Clip(graph,NeutralToThrowReady);
                graph.Connect(standingMotion,0,movingCharge,0);graph.Connect(chargeReady,0,movingCharge,1);movingCharge.SetInputWeight(0,1);movingCharge.SetInputWeight(1,1);
                if(shots){shotPoses=AnimationMixerPlayable.Create(graph,2);throwLowPose=Clip(graph,ThrowLow);throwHighPose=Clip(graph,ThrowHigh);graph.Connect(throwLowPose,0,shotPoses,0);graph.Connect(throwHighPose,0,shotPoses,1);graph.Connect(shotPoses,0,movingCharge,2);movingCharge.SetInputWeight(2,1);}
                ConfigureGrip();
                jumpClip=Clip(graph,JumpMotion);finalMotion=AnimationMixerPlayable.Create(graph,3);graph.Connect(movingCharge,0,finalMotion,0);graph.Connect(jumpClip,0,finalMotion,1);graph.Connect(dashMotion,0,finalMotion,2);
            }
            AnimationPlayableOutput.Create(graph,"Character",Character).SetSourcePlayable(BuildGlueGraph(BuildHealGraph(extended?(Playable)finalMotion:mixer)));graph.Play();
        }
        void LateUpdate(){
            SyncAppearance();
            if(outfitPresentation)outfitPresentation.Apply(RequestedOutfitId);
            if(accessoryPresentation)accessoryPresentation.Apply(RequestedAccessoryId);
            if(hairPresentation){hairPresentation.Apply(RequestedHairId,HairVisible);HairIndex=hairPresentation.ActiveId==M1HairPresentation.IvyId?4:0;}
            if(!Movement||!Character)return;
            capsule??=Movement.BodyVisual?Movement.BodyVisual.GetComponent<Renderer>():null;
            aim??=Movement.AimVisual?Movement.AimVisual.GetComponent<Renderer>():null;
            var s=Movement.PresentationSnapshot;
            var match=Movement.IsSpawned?M0bMatchState.FindFor(Movement.NetworkManager):null;
            int slot=match?.Ready==true?match.FindSlot(s.AuthenticationId.ToString()):-1;
            bool visible=Movement.IsSpawned&&s.Enabled&&(!Movement.BodyVisual||Movement.BodyVisual.gameObject.activeInHierarchy);
            if(match?.Ready==true)visible &= slot>=0&&match.Snapshot.Slot(slot).Present;
            if(match?.Ready==true&&match.Snapshot.Bodies.Enabled&&slot>=0){var body=match.Snapshot.Bodies.Body(slot);visible &= body.Phase==M3Phase.Playing&&body.Generation==s.BodyGeneration;}
            Character.gameObject.SetActive(visible&&UseModel);
            if(capsule)capsule.enabled=visible&&!UseModel;
            // Retire the legacy capsule direction bar; charge aiming has its own local renderer.
            if(aim)aim.enabled=false;
            // Preserve every character material. Reuse the existing aim marker for replicated team colour.
            var team=slot==0?LeftTeamMaterial:slot==1?RightTeamMaterial:null;
            if(capsule&&team)capsule.sharedMaterial=team;
            if(aim&&capsule)aim.sharedMaterial=capsule.sharedMaterial;
            UpdateWire(visible);
            ObserveAcceptedThrow(match,s,slot,visible&&UseModel);
            HasPowerGlove=match?.Ready==true&&slot>=0&&match.Snapshot.Utilities.Enabled&&match.Snapshot.Utilities.Peer(slot).Glove;
            shrinkFlash??=new M1ShrinkDamageFlash();
            var shrinkRecovery=match?.GetComponent<M0cRecoveryState>();
            bool shrinkPaused=match?.Snapshot.GameplayPaused==true||shrinkRecovery?.GameplayPaused==true;
            double shrinkNow=match?match.Snapshot.PresentationElapsed(Math.Min(match.ClockNow,shrinkRecovery?.PredictedPauseAt??double.PositiveInfinity)):0;
            shrinkFlash.Observe(match?match.Snapshot:default,slot,s.BodyGeneration,shrinkNow,shrinkPaused,visible&&UseModel,ShrinkFlashSeconds,ShrinkFlashAttack,ShrinkFlashTint);
            if(!visible||!UseModel){if(wornGlove!=null)wornGlove.Draw(false,gameObject.layer);ResetGlueVisual();ResetHealVisual();ResetExpressionPose();clockValid=false;return;}
            Character.transform.SetPositionAndRotation(Movement.PresentationFeet,Quaternion.LookRotation(s.Aim.sqrMagnitude>.001f?s.Aim:Vector3.forward));
            Character.transform.localScale=Vector3.one;
            BuildGraph();if(!graph.IsValid())return;
            string currentRoom=s.RoomId.ToString();bool changedScope=room!=currentRoom||generation!=s.BodyGeneration;
            if(changedScope){room=currentRoom;generation=s.BodyGeneration;clockValid=false;walkTime=walkWeight=remoteReadySeconds=cycle=jumpWeight=dashWeight=jumpPosePhase=0;jumpWasActive=jumpWasAirborne=false;}
            double clock=s.Crouch.SampleSeconds;float dt=clockValid?(float)Math.Max(0,clock-previousClock):0;previousClock=clock;clockValid=true;
            // Nominal approved cycle: no 12x cadence compensation for the gameplay speed mismatch.
            bool moving=s.Grounded&&!s.Jumping&&!s.Dashing&&s.Velocity.sqrMagnitude>.01f&&s.Crouch.Progress==0;
            if(!extended)walkWeight=Mathf.MoveTowards(walkWeight,moving?1:0,dt/.12f);
            float length=Mathf.Max(.001f,WalkInPlace.length),direction=Vector3.Dot(s.Velocity,s.Aim)<-.1f?-1:1;
            walkTime=(walkTime+direction*dt*Mathf.Clamp(WalkPlaybackSpeed,.1f,2)+length)%length;
            bool paused=match?.Snapshot.GameplayPaused==true||match?.GetComponent<M0cRecoveryState>()?.GameplayPaused==true;
            bool held=match?.Ready==true&&slot>=0&&match.Snapshot.Ball.Mode==M0dBallMode.Held&&match.Snapshot.Ball.Loop.HolderSlot==slot;
            bool charging=held&&match.Snapshot.Utilities.Enabled&&match.Snapshot.Utilities.Peer(slot).Charging;
            heldRunWeight=changedScope?(held?1:0):Mathf.MoveTowards(heldRunWeight,held?1:0,dt/.12f);
            float throwProgress=0;
            var local=M0aSessionController.Instance;
            if(held&&local?.Netcode==Movement.NetworkManager&&Movement.IsOwner&&local.PlayerId==s.AuthenticationId.ToString()){
                var charge=M2Prototype.Instance?.Charge;if(charge?.Active==true)throwProgress=Mathf.Clamp01(charge.Seconds/Mathf.Max(.01f,DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,slot)));
            }else{
                // Remote state publishes a Charging flag, not precise charge time; presentation is approximate.
                if(!paused)remoteReadySeconds=charging?remoteReadySeconds+dt:0;
                throwProgress=charging?Mathf.Clamp01(remoteReadySeconds/Mathf.Max(.01f,held?DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,slot):1)):0;
            }
            PresentedThrowProgress=throwProgress;PresentedCrouch=Mathf.Clamp01(s.Crouch.Progress);
            neutral.SetTime(0);walk.SetTime(walkTime);ready.SetTime(throwProgress*NeutralToThrowReady.length);crouch.SetTime(PresentedCrouch*CrouchPoseSpace.length);
            if(neutralChoice.IsValid()){freeIdleClip.SetTime(0);bool free=!held&&!throwActive;neutralChoice.SetInputWeight(0,free?0:1);neutralChoice.SetInputWeight(1,free?1:0);}
            locomotion.SetInputWeight(0,1-walkWeight);locomotion.SetInputWeight(1,walkWeight);
            // Pose-space already contains the full crouch interpolation: never apply progress twice.
            bool crouching=PresentedCrouch>0||s.Crouch.Held;
            mixer.SetInputWeight(0,crouching?0:1-throwProgress);mixer.SetInputWeight(1,crouching?0:throwProgress);mixer.SetInputWeight(2,crouching?1:0);
            float preview=-1;var recovery=match?.GetComponent<M0cRecoveryState>();
            if(!paused&&s.Crouch.Progress==0&&local?.Netcode==Movement.NetworkManager&&Movement.IsOwner&&local.CanControl&&!local.InputBlocked&&recovery?.Ready==true
                &&Movement.JumpGate.TryPreview(match.Snapshot,recovery.Snapshot.Epoch,match.OwnerClientId,Time.realtimeSinceStartupAsDouble,s,true,match.Snapshot.MatchElapsed(match.ClockNow),out float age))
                preview=Mathf.Clamp(.04f+age/Mathf.Max(.001f,Movement.Settings.JumpSeconds),.04f,.08f);
            PresentedJumpPreview=preview>=0;
            if(extended)UpdateLocomotion(s,dt,throwProgress,preview);
            UpdateHeal(match,s,slot,paused,changedScope);
            UpdateGlue(match,s,slot,paused);
            wornGlove?.Restore();wornSettings??=Resources.Load<M1GloveVisualSettings>("GloveVisualSettings");
            RemoveExpressionOffsets();
            graph.Evaluate(0);
            ApplyExpressions(s,dt,paused,held,charging,changedScope);
            ApplyGripAndFollowThrough(match,s,slot,held);
            ApplyHealDetails(held);
            ApplyGlueDetails(s);
            float p=PresentedCrouch,drop=Mathf.Lerp(HipDrop*p*p*(3-2*p),.29f,PresentedHealWeight);float tuck=Mathf.InverseLerp(ClothTuckStartsAtDrop,ClothTuckFullAtDrop,drop)*100;
            foreach(var r in skins){int index=r.sharedMesh.GetBlendShapeIndex("CrouchClothTuck");if(index>=0)r.SetBlendShapeWeight(index,tuck);}
            BlendBodyReturn(match,s,paused,dt);
            accessoryPresentation?.AnimateCape(dt,Mathf.Clamp01(PresentedSpeed/4+PresentedReleaseWeight*.7f),paused,changedScope);
            if(wornGlove==null)wornGlove=new M1WornGlove(Character.transform,skins);wornGlove.Draw(HasPowerGlove,gameObject.layer);
            shrinkFlash.Targets(skins,wornGlove.Renderers);
            shrinkFlash.Apply();
        }
        static float DirectionWeight(Vector3 local,int index){float total=Mathf.Abs(local.x)+Mathf.Abs(local.z);if(total<.001f)return index==0?1:0;return Mathf.Max(0,index==0?local.z:index==1?-local.z:index==2?-local.x:local.x)/total;}
        // Speed the leg tuck at takeoff; keep apex and landing aligned to gameplay.
        public static float JumpClipPhase(float phase){phase=Mathf.Clamp01(phase);return phase<.12f?phase/.12f*.35f:phase<.5f?Mathf.Lerp(.35f,.5f,(phase-.12f)/.38f):phase;}
        void UpdateLocomotion(M1MovementSnapshot s,float dt,float throwing,float preview){
            chargeReady.SetTime(throwing*NeutralToThrowReady.length);
            Vector3 flat=s.Velocity;flat.y=0;PresentedSpeed=flat.magnitude;
            var facing=Quaternion.LookRotation(s.Aim.sqrMagnitude>.001f?s.Aim:Vector3.forward);
            Vector3 direction=Quaternion.Inverse(facing)*flat;
            float p=PresentedCrouch,ease=p*p*(3-2*p),run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,4.2f,PresentedSpeed));
            PresentedRunMix=run;
            bool grounded=s.Grounded&&!s.Jumping&&!s.Dashing;
            // The previous nominal walk is only a fallback for older prefabs.
            locomotion.SetInputWeight(0,1);locomotion.SetInputWeight(1,0);
            walkWeight=Mathf.MoveTowards(walkWeight,grounded&&PresentedSpeed>.05f?1:0,dt/.1f);
            float stride=0;
            for(int i=0;i<4;i++){
                float d=DirectionWeight(direction,i),runStride=i<2?2f:1.76f;
                stride+=d*Mathf.Lerp(Mathf.Lerp(.7666667f,runStride,run),.6666667f,ease);
                groundMotion.SetInputWeight(i,d*(1-run));groundMotion.SetInputWeight(i+4,d*run);crouchMotion.SetInputWeight(i,d);
            }
            PresentedCycleRate=grounded?PresentedSpeed/Mathf.Max(.01f,stride):0;
            cycle=Mathf.Repeat(cycle+dt*PresentedCycleRate,1);
            for(int i=0;i<12;i++)gaitClips[i].SetTime(cycle*gaitClips[i].GetAnimationClip().length);
            if(runChoices!=null&&runChoices.Length==4&&runChoices[0].IsValid())for(int i=0;i<4;i++){heldRunClips[i].SetTime(cycle*heldRunClips[i].GetAnimationClip().length);runChoices[i].SetInputWeight(0,1-heldRunWeight);runChoices[i].SetInputWeight(1,heldRunWeight);}
            float movingWeight=walkWeight;
            standingMotion.SetInputWeight(0,1-movingWeight);standingMotion.SetInputWeight(1,movingWeight*(1-ease));standingMotion.SetInputWeight(2,movingWeight*ease);
            var chargeJob=movingCharge.GetJobData<ChargePoseJob>();chargeJob.Weight=throwing*(1-ease);movingCharge.SetJobData(chargeJob);
            if(shotPoses.IsValid()){
                shotPoses.SetInputWeight(0,activeThrow.Kind==M0dShotKind.Low?1:0);shotPoses.SetInputWeight(1,activeThrow.Kind==M0dShotKind.High?1:0);
                throwLowPose.SetTime(PresentedReleaseProgress*ThrowLow.length);throwHighPose.SetTime(PresentedReleaseProgress*ThrowHigh.length);
                chargeJob.ShotWeight=PresentedReleaseWeight;movingCharge.SetJobData(chargeJob);
            }
            bool jumpActive=s.Jumping||preview>=0;
            jumpWeight=jumpActive?1:Mathf.MoveTowards(jumpWeight,0,dt/.09f);
            dashWeight=s.Dashing?1:Mathf.MoveTowards(dashWeight,0,dt/.07f);
            if(jumpActive){
                float target=JumpClipPhase(s.Jumping?s.JumpElapsed/Mathf.Max(.001f,s.JumpSeconds):preview);
                jumpPosePhase=jumpWasActive?Mathf.Max(target,jumpPosePhase-dt*2):target;
            }else if(jumpWasAirborne)jumpPosePhase=1;
            jumpWasActive=jumpActive;jumpWasAirborne=s.Jumping;PresentedJumpSample=jumpPosePhase;
            jumpClip.SetTime(jumpPosePhase*JumpMotion.length);
            Vector3 dashDirection=Quaternion.Inverse(facing)*s.DashDirection;
            for(int i=0;i<4;i++){dashMotion.SetInputWeight(i,DirectionWeight(dashDirection,i));dashClips[i].SetTime((s.Dashing?Mathf.Clamp01(s.DashElapsed/Mathf.Max(.001f,s.DashSeconds)):1)*DashDirections[i].length);}
            float j=jumpWeight*(1-dashWeight);finalMotion.SetInputWeight(0,1-j-dashWeight);finalMotion.SetInputWeight(1,j);finalMotion.SetInputWeight(2,dashWeight);
        }
        void UpdateWire(bool visible){
            if(!ShowCapsuleWire||!visible){if(wires!=null)foreach(var w in wires)w.enabled=false;return;}
            if(wires==null){
                var shader=Resources.Load<Shader>("MaleTrialCapsuleWire");if(!shader)return;
                wireMaterial=new Material(shader);wireMaterial.color=new Color(1,.85f,.05f,1);wires=new LineRenderer[4];
                for(int j=0;j<4;j++){var go=new GameObject("DEBUG_Capsule_Wire_No_Hitbox_"+j);go.layer=gameObject.layer;go.transform.SetParent(transform,false);wires[j]=go.AddComponent<LineRenderer>();wires[j].sharedMaterial=wireMaterial;wires[j].useWorldSpace=true;wires[j].startWidth=wires[j].endWidth=.012f;wires[j].positionCount=49;}
            }
            var c=Movement.GetComponent<CapsuleCollider>();var center=c.transform.TransformPoint(c.center);float radius=c.radius;float half=Mathf.Max(0,c.height/2-radius);
            for(int j=0;j<4;j++){
                var points=new Vector3[49];for(int i=0;i<49;i++){float a=i*Mathf.PI*2/48;
                    points[i]=center+(j<2?new Vector3(Mathf.Cos(a)*radius,j==0?-half:half,Mathf.Sin(a)*radius):j==2?new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+(Mathf.Sin(a)>=0?half:-half),0):new Vector3(0,Mathf.Sin(a)*radius+(Mathf.Sin(a)>=0?half:-half),Mathf.Cos(a)*radius));}
                wires[j].enabled=true;wires[j].SetPositions(points);
            }
        }
        void OnDisable(){shrinkFlash?.Dispose();shrinkFlash=null;wornGlove?.Dispose();wornGlove=null;ResetGlueVisual();ResetHealVisual();ResetExpressionPose();ClearBodyReturn();if(graph.IsValid())graph.Destroy();if(chargeHandles.IsCreated)chargeHandles.Dispose();if(chargeUpperBody.IsCreated)chargeUpperBody.Dispose();clockValid=false;throwScopeValid=throwActive=haveGrip=false;if(capsule)capsule.enabled=true;if(aim)aim.enabled=false;if(Character)Character.gameObject.SetActive(false);if(wires!=null)foreach(var w in wires)if(w)w.enabled=false;}
        void OnDestroy(){shrinkFlash?.Dispose();shrinkFlash=null;DisposeGlue();DisposeHealProps();if(wireMaterial)Destroy(wireMaterial);}
    }
}
