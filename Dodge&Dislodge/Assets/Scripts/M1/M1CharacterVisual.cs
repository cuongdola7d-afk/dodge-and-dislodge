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

namespace DodgeDislodge.M1
{
    // Trial presentation only: never writes movement, collider, ball, HP or network state.
    // The single graph owns this Animator. The old crouch-only adapter must not coexist with it.
    [DefaultExecutionOrder(250)]
    public sealed class M1CharacterVisual : MonoBehaviour
    {
        public M1Movement Movement;
        public Animator Character;
        public AnimationClip CrouchPoseSpace,WalkInPlace,NeutralToThrowReady;
        // Order: forward, backward, left, right in aim space. No root-motion tracks.
        public AnimationClip[] WalkDirections,RunDirections,CrouchDirections,DashDirections;
        public AnimationClip JumpMotion;
        public float PresentedSpeed {get;private set;}
        public float PresentedCycleRate {get;private set;}
        public Material LeftTeamMaterial,RightTeamMaterial;
        public bool UseModel=true,ShowCapsuleWire;
        public bool HairVisible=true;
        public int HairIndex;
        public static readonly string[] HairNames={"CurrentHair","Mohawk","TwinBuns","Curls"};
        public float HipDrop=.57f,ClothTuckStartsAtDrop=.45f,ClothTuckFullAtDrop=.57f;
        public float WalkPlaybackSpeed=1;
        public float PresentedCrouch {get;private set;}
        public float PresentedThrowProgress {get;private set;}
        public bool ModelVisible=>Character&&Character.gameObject.activeInHierarchy;
        public int VisibleHairCount=>skins?.Count(r=>!r.name.Contains("Body")&&r.gameObject.activeInHierarchy)??0;
        public bool GraphValid=>graph.IsValid();
        public int ActiveRendererCount=>skins?.Count(r=>r.gameObject.activeInHierarchy&&r.enabled)??0;
        PlayableGraph graph;AnimationMixerPlayable mixer,locomotion;
        AnimationClipPlayable neutral,walk,ready,crouch;
        AnimationMixerPlayable groundMotion,crouchMotion,standingMotion,dashMotion,finalMotion;
        AnimationClipPlayable[] gaitClips,dashClips;
        AnimationClipPlayable jumpClip;
        bool extended;
        float cycle,jumpWeight,dashWeight;
        SkinnedMeshRenderer[] skins;Renderer capsule,aim;
        LineRenderer[] wires;Material wireMaterial;
        double previousClock;float walkTime,walkWeight,remoteReadySeconds;
        ulong generation;string room="";bool clockValid;
        void Awake(){Movement=Movement?Movement:GetComponent<M1Movement>();ConfigureSkins();}
        void ConfigureSkins(){
            if(!Character)return;skins=Character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // Same fix verified in hair Play Mode v003: include inactive cosmetic choices.
            foreach(var r in skins){r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;}
            SelectHair(HairIndex);
        }
        public void SelectHair(int index){
            HairIndex=Mathf.Clamp(index,0,HairNames.Length-1);if(skins==null)return;
            foreach(var r in skins)r.gameObject.SetActive(r.name.Contains("Body")||(HairVisible&&r.name=="DD_"+HairNames[HairIndex]+"_Crouch_v011"));
        }
        public void SetHairVisible(bool value){HairVisible=value;SelectHair(HairIndex);}
        static AnimationClipPlayable Clip(PlayableGraph g,AnimationClip c){var p=AnimationClipPlayable.Create(g,c);p.SetApplyFootIK(false);p.SetApplyPlayableIK(false);p.SetSpeed(0);return p;}
        void BuildGraph(){
            if(graph.IsValid()||!Character||!CrouchPoseSpace||!WalkInPlace||!NeutralToThrowReady)return;
            if(Character.GetComponentInParent<M1CrouchVisual>()||Character.hasBoundPlayables){Debug.LogError("[Male trial] Animator already has another driver",this);return;}
            ConfigureSkins();Character.runtimeAnimatorController=null;Character.applyRootMotion=false;Character.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Male gameplay trial / single snapshot graph");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            neutral=Clip(graph,CrouchPoseSpace);walk=Clip(graph,WalkInPlace);ready=Clip(graph,NeutralToThrowReady);crouch=Clip(graph,CrouchPoseSpace);
            locomotion=AnimationMixerPlayable.Create(graph,2);graph.Connect(neutral,0,locomotion,0);graph.Connect(walk,0,locomotion,1);
            mixer=AnimationMixerPlayable.Create(graph,3);graph.Connect(locomotion,0,mixer,0);graph.Connect(ready,0,mixer,1);graph.Connect(crouch,0,mixer,2);
            extended=JumpMotion&&new[]{WalkDirections,RunDirections,CrouchDirections,DashDirections}.All(a=>a!=null&&a.Length==4&&a.All(c=>c));
            if(extended){
                groundMotion=AnimationMixerPlayable.Create(graph,8);crouchMotion=AnimationMixerPlayable.Create(graph,4);
                gaitClips=new AnimationClipPlayable[12];
                for(int i=0;i<12;i++){gaitClips[i]=Clip(graph,(i<4?WalkDirections:i<8?RunDirections:CrouchDirections)[i%4]);graph.Connect(gaitClips[i],0,i<8?groundMotion:crouchMotion,i<8?i:i-8);}
                standingMotion=AnimationMixerPlayable.Create(graph,3);graph.Connect(mixer,0,standingMotion,0);graph.Connect(groundMotion,0,standingMotion,1);graph.Connect(crouchMotion,0,standingMotion,2);
                dashMotion=AnimationMixerPlayable.Create(graph,4);dashClips=new AnimationClipPlayable[4];
                for(int i=0;i<4;i++){dashClips[i]=Clip(graph,DashDirections[i]);graph.Connect(dashClips[i],0,dashMotion,i);}
                jumpClip=Clip(graph,JumpMotion);finalMotion=AnimationMixerPlayable.Create(graph,3);graph.Connect(standingMotion,0,finalMotion,0);graph.Connect(jumpClip,0,finalMotion,1);graph.Connect(dashMotion,0,finalMotion,2);
            }
            AnimationPlayableOutput.Create(graph,"Character",Character).SetSourcePlayable(extended?(Playable)finalMotion:mixer);graph.Play();
        }
        void LateUpdate(){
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
            if(aim)aim.enabled=visible;
            // Preserve every character material. Reuse the existing aim marker for replicated team colour.
            var team=slot==0?LeftTeamMaterial:slot==1?RightTeamMaterial:null;
            if(capsule&&team)capsule.sharedMaterial=team;
            if(aim&&capsule)aim.sharedMaterial=capsule.sharedMaterial;
            UpdateWire(visible);
            if(!visible||!UseModel){clockValid=false;return;}
            Character.transform.SetPositionAndRotation(Movement.PresentationFeet,Quaternion.LookRotation(s.Aim.sqrMagnitude>.001f?s.Aim:Vector3.forward));
            Character.transform.localScale=Vector3.one;
            BuildGraph();if(!graph.IsValid())return;
            string currentRoom=s.RoomId.ToString();bool changedScope=room!=currentRoom||generation!=s.BodyGeneration;
            if(changedScope){room=currentRoom;generation=s.BodyGeneration;clockValid=false;walkTime=walkWeight=remoteReadySeconds=cycle=jumpWeight=dashWeight=0;}
            double clock=s.Crouch.SampleSeconds;float dt=clockValid?(float)Math.Max(0,clock-previousClock):0;previousClock=clock;clockValid=true;
            // Nominal approved cycle: no 12x cadence compensation for the gameplay speed mismatch.
            bool moving=s.Grounded&&!s.Jumping&&!s.Dashing&&s.Velocity.sqrMagnitude>.01f&&s.Crouch.Progress==0;
            if(!extended)walkWeight=Mathf.MoveTowards(walkWeight,moving?1:0,dt/.12f);
            float length=Mathf.Max(.001f,WalkInPlace.length),direction=Vector3.Dot(s.Velocity,s.Aim)<-.1f?-1:1;
            walkTime=(walkTime+direction*dt*Mathf.Clamp(WalkPlaybackSpeed,.1f,2)+length)%length;
            bool paused=match?.Snapshot.GameplayPaused==true||match?.GetComponent<M0cRecoveryState>()?.GameplayPaused==true;
            bool held=match?.Ready==true&&slot>=0&&match.Snapshot.Ball.Mode==M0dBallMode.Held&&match.Snapshot.Ball.Loop.HolderSlot==slot;
            bool charging=held&&match.Snapshot.Utilities.Enabled&&match.Snapshot.Utilities.Peer(slot).Charging;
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
            locomotion.SetInputWeight(0,1-walkWeight);locomotion.SetInputWeight(1,walkWeight);
            // Pose-space already contains the full crouch interpolation: never apply progress twice.
            bool crouching=PresentedCrouch>0||s.Crouch.Held;
            mixer.SetInputWeight(0,crouching?0:1-throwProgress);mixer.SetInputWeight(1,crouching?0:throwProgress);mixer.SetInputWeight(2,crouching?1:0);
            if(extended)UpdateLocomotion(s,dt,throwProgress);
            graph.Evaluate(0);
            float p=PresentedCrouch,drop=HipDrop*p*p*(3-2*p);float tuck=Mathf.InverseLerp(ClothTuckStartsAtDrop,ClothTuckFullAtDrop,drop)*100;
            foreach(var r in skins){int index=r.sharedMesh.GetBlendShapeIndex("CrouchClothTuck");if(index>=0)r.SetBlendShapeWeight(index,tuck);}
        }
        static float DirectionWeight(Vector3 local,int index){float total=Mathf.Abs(local.x)+Mathf.Abs(local.z);if(total<.001f)return index==0?1:0;return Mathf.Max(0,index==0?local.z:index==1?-local.z:index==2?-local.x:local.x)/total;}
        void UpdateLocomotion(M1MovementSnapshot s,float dt,float throwing){
            Vector3 flat=s.Velocity;flat.y=0;PresentedSpeed=flat.magnitude;
            var facing=Quaternion.LookRotation(s.Aim.sqrMagnitude>.001f?s.Aim:Vector3.forward);
            Vector3 direction=Quaternion.Inverse(facing)*flat;
            float p=PresentedCrouch,ease=p*p*(3-2*p),run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,4.2f,PresentedSpeed));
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
            float movingWeight=walkWeight*(1-throwing);
            standingMotion.SetInputWeight(0,1-movingWeight);standingMotion.SetInputWeight(1,movingWeight*(1-ease));standingMotion.SetInputWeight(2,movingWeight*ease);
            jumpWeight=s.Jumping?1:Mathf.MoveTowards(jumpWeight,0,dt/.09f);
            dashWeight=s.Dashing?1:Mathf.MoveTowards(dashWeight,0,dt/.07f);
            jumpClip.SetTime((s.Jumping?Mathf.Clamp01(s.JumpElapsed/Mathf.Max(.001f,s.JumpSeconds)):1)*JumpMotion.length);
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
        void OnDisable(){if(graph.IsValid())graph.Destroy();clockValid=false;if(capsule)capsule.enabled=true;if(aim)aim.enabled=true;if(Character)Character.gameObject.SetActive(false);if(wires!=null)foreach(var w in wires)if(w)w.enabled=false;}
        void OnDestroy(){if(wireMaterial)Destroy(wireMaterial);}
    }
}
