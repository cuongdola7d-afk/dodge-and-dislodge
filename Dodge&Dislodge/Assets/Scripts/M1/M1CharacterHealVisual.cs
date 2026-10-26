using System;
using System.Linq;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DodgeDislodge.M1
{
    public enum M1HealVisualPhase { None,Enter,Loop,Exit,Interrupted }
    public sealed partial class M1CharacterVisual
    {
        M1HealVisualSettings healSettings;
        AnimationMixerPlayable healOutput,healPoses;
        AnimationClipPlayable healEnter,healLoop,healExit;
        GameObject healUseProp,healBand;Transform[] healPropTransforms;
        Transform healLid;Quaternion healClosed;
        GameObject[] healPluses;GameObject healRing;
        Renderer[] healPlusRenderers;Renderer healRingRenderer;MaterialPropertyBlock healVfxBlock;
        static readonly int HealVfxColor=Shader.PropertyToID("_Color");
        Vector3 healSuccessFeet;Quaternion healSuccessFacing;
        readonly Quaternion[] healExitArmPose=new Quaternion[8];readonly Vector3[] healExitArmPosition=new Vector3[8];
        bool healHaveArmPose;
        Transform HealArm(int i){var a=i<4?leftArm:rightArm;switch(i%4){case 0:return a.clav;case 1:return a.upper;case 2:return a.fore;default:return a.hand;}}
        FixedString64Bytes healRoom;ulong healMatch,healBody;int healRound;byte healAppearance;
        bool healBaseline,healWasActive,healFinishing;
        ulong healToken,healItem,healConfirmedToken;double healDeadline,healClock,healPreviousClock;
        float healExitAge,healActionAge,healEnterDuration,healPlusAge=10;int healPreviousHp;
        Vector3 healFloorAnchor;Quaternion healFloorRotation;
        public M1HealVisualPhase PresentedHealPhase {get;private set;}
        public float PresentedHealWeight {get;private set;}
        public float PresentedHealProgress {get;private set;}
        public int HealSuccessCount {get;private set;}
        public bool HealSuccessVisible=>healRing&&healRing.activeSelf;
        public Vector3 HealRingPosition=>healRing?healRing.transform.position:Vector3.zero;
        public int HealVisiblePlusCount{get{int n=0;if(healPluses!=null)foreach(var p in healPluses)if(p&&p.activeSelf)n++;return n;}}
        // Scope is checked on every read; no cached ball ownership or restore flag.
        public bool HidesHeldBallForHeal(M0bMatchSnapshot s,ulong body)=>isActiveAndEnabled&&healBaseline&&healRoom.Equals(s.RoomId)&&healMatch==s.Loop.MatchGeneration&&healRound==s.Round&&healBody==body&&PresentedHealWeight>0;
        public Vector3 HealWrappingPalm=>rightArm!=null?rightArm.hand.TransformPoint(rightArm.palm):Vector3.zero;
        public Vector3 HealBandPosition=>healBand?healBand.transform.position:Vector3.zero;
        public Vector3 HealSuccessPosition=>HealSuccessVisible?healPluses[0].transform.position:Vector3.zero;
        public bool HealPropVisible=>healUseProp&&healUseProp.activeSelf;
        public bool HealBandVisible=>healBand&&healBand.activeSelf;
        public Vector3 HealPropPosition=>healUseProp?healUseProp.transform.position:Vector3.zero;

        Playable BuildHealGraph(Playable ground)
        {
            healSettings=Resources.Load<M1HealVisualSettings>("HealVisualSettings");
            if(!healSettings||!healSettings.Enter||!healSettings.Loop||!healSettings.Exit)return ground;
            healEnter=Clip(graph,healSettings.Enter);healLoop=Clip(graph,healSettings.Loop);healExit=Clip(graph,healSettings.Exit);
            healPoses=AnimationMixerPlayable.Create(graph,3);graph.Connect(healEnter,0,healPoses,0);graph.Connect(healLoop,0,healPoses,1);graph.Connect(healExit,0,healPoses,2);
            healOutput=AnimationMixerPlayable.Create(graph,2);graph.Connect(ground,0,healOutput,0);graph.Connect(healPoses,0,healOutput,1);healOutput.SetInputWeight(0,1);
            return healOutput;
        }
        void ResetHealVisual()
        {
            if(healUseProp)healUseProp.SetActive(false);if(healBand)healBand.SetActive(false);
            if(healPluses!=null)foreach(var p in healPluses)if(p)p.SetActive(false);if(healRing)healRing.SetActive(false);
            PresentedHealWeight=PresentedHealProgress=0;PresentedHealPhase=M1HealVisualPhase.None;
            healBaseline=healWasActive=healFinishing=healHaveArmPose=false;healPlusAge=10;
        }
        void UpdateHeal(M0bMatchState match,M1MovementSnapshot motion,int slot,bool paused,bool changedScope)
        {
            if(!healOutput.IsValid()||!healSettings)return;
            if(match?.Ready!=true||slot<0||match.Snapshot.Phase!=M0bPhase.Playing){ResetHealVisual();healOutput.SetInputWeight(0,1);healOutput.SetInputWeight(1,0);return;}
            var s=match.Snapshot;var p=s.Utilities.Peer(slot);var recovery=match.GetComponent<M0cRecoveryState>();
            double game=s.MatchElapsed(Math.Min(match.ClockNow,recovery?.PredictedPauseAt??double.PositiveInfinity));
            bool first=!healBaseline||!healRoom.Equals(s.RoomId)||healMatch!=s.Loop.MatchGeneration||healRound!=s.Round||healBody!=motion.BodyGeneration||healAppearance!=PresentedCharacter||changedScope;
            if(first){if(!healRoom.Equals(s.RoomId)||healMatch!=s.Loop.MatchGeneration||healRound!=s.Round||healBody!=motion.BodyGeneration)healConfirmedToken=0;ResetHealVisual();healRoom=s.RoomId;healMatch=s.Loop.MatchGeneration;healRound=s.Round;healBody=motion.BodyGeneration;healAppearance=PresentedCharacter;healBaseline=true;healPreviousClock=healClock=game;healPreviousHp=s.Slot(slot).Hp;}
            if(!paused)healClock=game;
            float dt=(float)Math.Max(0,healClock-healPreviousClock);healPreviousClock=healClock;
            bool priority=motion.Jumping||motion.Dashing||PresentedJumpPreview||PresentedReleaseWeight>0||ReturningFromBody;
            bool active=s.Utilities.Enabled&&p.Healing&&p.HealBody==motion.BodyGeneration&&p.Item(p.HealCell).Id==p.HealItem&&!priority;
            if(active)
            {
                if(!healWasActive||healToken!=p.HealStopId)
                {
                    healToken=p.HealStopId;healItem=p.HealItem;healDeadline=p.HealDeadline;healFinishing=false;
                    var aim=p.HealStopMotion.Aim;aim.y=0;if(aim.sqrMagnitude<.001f)aim=motion.Aim;
                    healFloorRotation=Quaternion.LookRotation(aim.normalized);
                    healFloorAnchor=p.HealStopMotion.Feet+healFloorRotation*healSettings.PropOffset;
                }
                float duration=Mathf.Max(.05f,s.Utilities.Parameters.HealSeconds);
                healActionAge=Mathf.Clamp((float)(healClock-(p.HealDeadline-duration)),0,duration);
                PresentedHealProgress=Mathf.Clamp01(healActionAge/duration);healEnterDuration=Mathf.Min(healSettings.EnterSeconds,duration*.4f);
                float transition=Mathf.SmoothStep(0,1,Mathf.Clamp01((healActionAge-healEnterDuration+.07f)/.07f));
                healEnter.SetTime(Mathf.Clamp01(healActionAge/Mathf.Max(.01f,healEnterDuration))*healSettings.Enter.length);
                healLoop.SetTime(Mathf.Max(0,healActionAge-healEnterDuration)%healSettings.Loop.length);
                healPoses.SetInputWeight(0,1-transition);healPoses.SetInputWeight(1,transition);healPoses.SetInputWeight(2,0);
                PresentedHealWeight=Mathf.SmoothStep(0,1,healActionAge/.10f);PresentedHealPhase=healActionAge<healEnterDuration?M1HealVisualPhase.Enter:M1HealVisualPhase.Loop;
            }
            else
            {
                if(healWasActive)
                {
                    // Observe the accepted transition; never infer success from clip time or HP alone.
                    bool consumed=p.Q.Id!=healItem&&p.E.Id!=healItem;
                    bool success=!first&&healToken>healConfirmedToken&&consumed&&s.Slot(slot).Hp==healPreviousHp+1&&p.LastReason.ToString()=="Heal completed: +1 HP"&&healClock>=healDeadline-.05;
                    healFinishing=success;healExitAge=0;
                    if(success){healConfirmedToken=healToken;HealSuccessCount++;healPlusAge=0;healSuccessFeet=Movement.PresentationFeet;healSuccessFacing=Character.transform.rotation;}
                    else {if(healUseProp)healUseProp.SetActive(false);if(healBand)healBand.SetActive(false);}
                }
                bool moving=motion.Velocity.sqrMagnitude>.01f;
                if(priority){PresentedHealWeight=0;healFinishing=false;}
                else if(PresentedHealWeight>0)
                {
                    healExitAge+=dt;float seconds=healFinishing&&!moving?Mathf.Max(.05f,healSettings.ExitSeconds):Mathf.Max(.02f,healSettings.CancelBlendSeconds);
                    if(healFinishing&&!moving){healExit.SetTime(Mathf.Clamp01(healExitAge/seconds)*healSettings.Exit.length);healPoses.SetInputWeight(0,0);healPoses.SetInputWeight(1,0);healPoses.SetInputWeight(2,1);}
                    PresentedHealWeight=healFinishing&&!moving?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((healExitAge/seconds-.75f)/.25f)):Mathf.MoveTowards(PresentedHealWeight,0,dt/seconds);
                }
                PresentedHealPhase=PresentedHealWeight<=0?M1HealVisualPhase.None:healFinishing?M1HealVisualPhase.Exit:M1HealVisualPhase.Interrupted;
            }
            healWasActive=active;healPreviousHp=s.Slot(slot).Hp;
            if(!paused)healPlusAge+=dt;
            healOutput.SetInputWeight(0,1-PresentedHealWeight);healOutput.SetInputWeight(1,PresentedHealWeight);
        }
        void EnsureHealProps()
        {
            if(!healUseProp&&healSettings.UseProp)
            {
                healUseProp=Instantiate(healSettings.UseProp);healUseProp.name="HealUse visual ONLY";healUseProp.transform.localScale=Vector3.one*healSettings.PropScale;
                healPropTransforms=healUseProp.GetComponentsInChildren<Transform>(true);healLid=healPropTransforms.First(t=>t.name=="HealLid");healClosed=healLid.localRotation;healUseProp.SetActive(false);
            }
            if(!healBand&&healSettings.Bandage)healBand=HealMesh("Heal bandage ONLY",healSettings.Bandage);
            if(!healRing&&healSettings.SuccessRing){healRing=HealMesh("Heal confirmed floor ring ONLY",healSettings.SuccessRing);healRingRenderer=healRing.GetComponent<Renderer>();}
            if(healPluses==null&&healSettings.SuccessPlus){healPluses=new GameObject[Mathf.Clamp(healSettings.SuccessPlusCount,6,10)];healPlusRenderers=new Renderer[healPluses.Length];for(int i=0;i<healPluses.Length;i++){healPluses[i]=HealMesh("Heal confirmed green + ONLY",healSettings.SuccessPlus);healPlusRenderers[i]=healPluses[i].GetComponent<Renderer>();}}
            healVfxBlock??=new MaterialPropertyBlock();
        }
        GameObject HealMesh(string name,Mesh mesh)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=o.GetComponent<MeshRenderer>();renderer.sharedMaterial=mesh==healSettings.Bandage?healSettings.Cream:healSettings.SuccessMaterial;if(mesh!=healSettings.Bandage){renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;}o.SetActive(false);return o;
        }
        void ApplyHealDetails(bool held)
        {
            if(!healSettings)return;
            if(PresentedHealWeight>0||healPlusAge<healSettings.SuccessSeconds)EnsureHealProps();
            bool use=PresentedHealWeight>0&&(!healWasActive||healActionAge>=healEnterDuration*.48f)&&(healWasActive||healFinishing&&healExitAge<healSettings.ExitSeconds*.95f);
            if(healUseProp){healUseProp.SetActive(use);if(use){healUseProp.transform.SetPositionAndRotation(healFloorAnchor,healFloorRotation*Quaternion.Euler(0,180,0));foreach(var t in healPropTransforms)t.gameObject.layer=gameObject.layer;healUseProp.transform.localScale=Vector3.one*healSettings.PropScale*(healFinishing?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((healExitAge/Mathf.Max(.01f,healSettings.ExitSeconds)-.7f)/.25f)):1);
                float open=healFinishing?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((healExitAge/Mathf.Max(.01f,healSettings.ExitSeconds)-.3f)/.4f)):Mathf.SmoothStep(0,1,Mathf.Clamp01((healActionAge/Mathf.Max(.01f,healEnterDuration)-.48f)/.4f));
                healLid.localRotation=healClosed*Quaternion.AngleAxis(105*open,Vector3.right);}}
            // The authored loop is a reachable palm orbit, not forearm axial twist.
            // The generic clearance solver used to reorient the hand after solving,
            // flattening that orbit. Keep the audited full-weight loop intact.
            if(PresentedHealWeight>0&&leftArm!=null){
                if(healFinishing&&healHaveArmPose&&healExitAge<.10f){float t=Mathf.SmoothStep(0,1,healExitAge/.10f);for(int i=0;i<8;i++){var b=HealArm(i);b.localPosition=Vector3.Lerp(healExitArmPosition[i],b.localPosition,t);b.localRotation=Quaternion.Slerp(healExitArmPose[i],b.localRotation,t);}}
                if(PresentedHealWeight<.999f){SolveClearArm(leftArm,leftArm.hand.position,leftArm.hand.rotation,false,false,true);if(!held)SolveClearArm(rightArm,rightArm.hand.position,rightArm.hand.rotation,false,false,true);}
                if(healWasActive){for(int i=0;i<8;i++){var b=HealArm(i);healExitArmPose[i]=b.localRotation;healExitArmPosition[i]=b.localPosition;}healHaveArmPose=true;}
            }
            bool band=use&&(PresentedHealPhase!=M1HealVisualPhase.Enter||healActionAge>healEnterDuration*.85f);
            if(healBand&&leftArm!=null){healBand.SetActive(band);if(band){var vector=leftArm.hand.position-leftArm.fore.position;healBand.transform.SetPositionAndRotation(Vector3.Lerp(leftArm.fore.position,leftArm.hand.position,.68f),Quaternion.FromToRotation(Vector3.up,vector));healBand.layer=gameObject.layer;}}
            float duration=Mathf.Clamp(healSettings.SuccessSeconds,.8f,1.2f),age=healPlusAge/duration;
            if(healRing){bool show=age<1;healRing.SetActive(show);if(show){healRing.layer=gameObject.layer;healRing.transform.SetPositionAndRotation(healSuccessFeet+Vector3.up*healSettings.SuccessFloorLift,Quaternion.identity);healRing.transform.localScale=Vector3.one*(healSettings.SuccessRingRadius*Mathf.Lerp(.88f,1.1f,Mathf.SmoothStep(0,1,age)));SetHealColor(healRingRenderer,Mathf.Min(1,age/.07f)*(1-Mathf.SmoothStep(.30f,1,age)));}}
            if(healPluses!=null)for(int i=0;i<healPluses.Length;i++){
                var p=healPluses[i];float t=(age-(i%4)*.035f)/.86f;bool show=t>=0&&t<1;p.SetActive(show);if(show){
                    p.layer=gameObject.layer;float angle=2*Mathf.PI*i/healPluses.Length;var offset=new Vector3(Mathf.Cos(angle)*(.53f+.04f*(i%2)),.20f+.07f*(i%3)+Mathf.SmoothStep(0,1,t)*healSettings.SuccessRise,Mathf.Sin(angle)*.50f);
                    p.transform.position=healSuccessFeet+healSuccessFacing*offset;p.transform.rotation=Camera.main?Camera.main.transform.rotation:healSuccessFacing;p.transform.localScale=Vector3.one*(1.15f+.12f*(i%3))*Mathf.Lerp(1,.55f,t)*Mathf.SmoothStep(0,1,t/.07f);SetHealColor(healPlusRenderers[i],1-Mathf.SmoothStep(.40f,1,t));
                }
            }
        }
        void SetHealColor(Renderer renderer,float alpha){var c=healSettings.SuccessColor;c.a*=Mathf.Clamp01(alpha);healVfxBlock.SetColor(HealVfxColor,c);renderer.SetPropertyBlock(healVfxBlock);}
        void DisposeHealProps(){if(healRing)Destroy(healRing);if(healUseProp)Destroy(healUseProp);if(healBand)Destroy(healBand);if(healPluses!=null)foreach(var p in healPluses)if(p)Destroy(p);}
    }
}
