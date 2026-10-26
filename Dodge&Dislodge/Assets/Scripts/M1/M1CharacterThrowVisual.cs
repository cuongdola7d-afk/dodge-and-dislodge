using System;
using System.Linq;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
  public AnimationClip ThrowLow,ThrowHigh;
  public bool GripEnabled=true;
  public Vector3 GripContactOffset=new Vector3(-.065f,0,0);
  // Female glove geometry uses a slightly nearer point on the same ball surface.
  // This changes only the hand target, never the ball position or launch rules.
  [Range(0,.5f)] public float FemaleGripBackFraction=.25f;
  public float PresentedReleaseProgress{get;private set;}
  public float PresentedReleaseWeight{get;private set;}
  public ulong PresentedReleaseShot=>activeThrow.ShotId;
  public int ReleaseStarts{get;private set;}
  public Vector3 PresentedReleaseAim=>activeThrow.Aim;
  public float GripSurfaceGapBefore{get;private set;}
  public float GripSurfaceGapAfter{get;private set;}
  public float GripReachError{get;private set;}
  public float GripGameplaySurfaceGap{get;private set;}
  public bool GripActive{get;private set;}
  public Vector3 GripContactPosition=>gripHand?gripHand.TransformPoint(HasPowerGlove&&wornSettings?wornSettings.BallContact:gripLocal):Vector3.zero;
  Transform gripClavicle,gripUpper,gripFore,gripHand,leftClavicle;
  Transform[] gripBones;
  readonly Quaternion[] healGripBlend=new Quaternion[4];
  Vector3 gripLocal,lastGripSocket;
  Quaternion[] lastGripRotations;
  bool haveGrip,throwScopeValid,throwActive;
  string throwScope="";ulong seenVisualShot;
  double throwGameTime,throwAge;
  M0dAcceptedThrowVisual activeThrow;
  void ConfigureGrip(){
   var transforms=Character.GetComponentsInChildren<Transform>(true);
   gripClavicle=transforms.First(t=>t.name=="Clavicle.R");gripUpper=transforms.First(t=>t.name=="UpperArm.R");gripFore=transforms.First(t=>t.name=="ForeArm.R");gripHand=transforms.First(t=>t.name=="Hand.R");
   leftClavicle=transforms.First(t=>t.name=="Clavicle.L");gripBones=new[]{gripClavicle,gripUpper,gripFore,gripHand};
   var body=skins.First(r=>r.name.Contains("Body"));int index=Array.IndexOf(body.bones,gripHand);
   var mesh=body.sharedMesh;var points=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes[index];Vector3 sum=Vector3.zero;int count=0;
   for(int i=0;i<points.Length;i++){var w=weights[i];if(w.boneIndex0==index&&w.weight0>.9f||w.boneIndex1==index&&w.weight1>.9f||w.boneIndex2==index&&w.weight2>.9f||w.boneIndex3==index&&w.weight3>.9f){sum+=bind.MultiplyPoint3x4(points[i]);count++;}}
   gripLocal=(count>0?sum/count:Vector3.up*.085f)+GripContactOffset;lastGripRotations=new Quaternion[4];ConfigureArmClearance();
  }
  public static float ReleaseDuration(float charge)=>Mathf.Lerp(.26f,.48f,Mathf.Clamp01(charge));
  void ObserveAcceptedThrow(M0bMatchState match,M1MovementSnapshot motion,int slot,bool available){
   PresentedReleaseWeight=0;GripActive=false;
   if(match?.Ready!=true||slot<0){throwScopeValid=false;throwActive=false;haveGrip=false;return;}
   var s=match.Snapshot;string scope=s.RoomId+"/"+s.Loop.MatchGeneration+"/"+s.Round+"/"+motion.BodyGeneration;
   if(!throwScopeValid||throwScope!=scope){throwScope=scope;throwScopeValid=true;seenVisualShot=s.Ball.ShotId;throwActive=false;haveGrip=false;}
   var recovery=match.GetComponent<M0cRecoveryState>();
   double game=s.MatchElapsed(Math.Min(match.ClockNow,recovery?.PredictedPauseAt??double.PositiveInfinity));
   bool paused=s.GameplayPaused||recovery?.GameplayPaused==true;
   if(!paused)throwGameTime=game;
   if(!available||motion.Jumping||motion.Dashing){throwActive=false;seenVisualShot=Math.Max(seenVisualShot,s.Ball.ShotId);haveGrip=false;return;}
   var engine=match.GetComponent<M0dBallState>();
   if(engine&&engine.TryAcceptedThrowVisual(slot,out var evt)&&evt.ShotId>seenVisualShot){
    seenVisualShot=evt.ShotId;double age=Math.Max(0,throwGameTime-evt.At);
    if(evt.ShotId==s.Ball.ShotId&&age<ReleaseDuration(evt.Charge01)){activeThrow=evt;throwActive=true;ReleaseStarts++;}
   }
   // A normal ground/wall impact may already change the ball to Free/None.
   // Complete this accepted follow-through independently of the ball's later flight phase.
   if(s.Ball.Mode==M0dBallMode.Absent||s.Ball.Mode==M0dBallMode.Held&&s.Ball.Loop.HolderSlot==slot)throwActive=false;
   if(!throwActive){PresentedReleaseProgress=0;return;}
   throwAge=Math.Max(0,throwGameTime-activeThrow.At);float duration=ReleaseDuration(activeThrow.Charge01);
   PresentedReleaseProgress=Mathf.Clamp01((float)throwAge/duration);
   if(throwAge>=duration){throwActive=false;haveGrip=false;return;}
   float enter=Mathf.SmoothStep(0,1,(float)throwAge/.045f),exit=Mathf.SmoothStep(0,1,(duration-(float)throwAge)/.12f);
   float turn=Mathf.Abs(Vector3.SignedAngle(motion.Aim,activeThrow.Aim,Vector3.up));
   PresentedReleaseWeight=enter*exit*(turn<=75?1:Mathf.Clamp01((180-turn)/105));
  }
  static void TurnBone(Transform bone,Vector3 current,Vector3 wanted){if(current.sqrMagnitude>.000001f&&wanted.sqrMagnitude>.000001f)bone.rotation=Quaternion.FromToRotation(current,wanted)*bone.rotation;}
  void ApplyGripAndFollowThrough(M0bMatchState match,M1MovementSnapshot motion,int slot,bool held){
   if(!gripHand||match?.Ready!=true)return;
   if(held){
    // Accepted heal frees both hands. Blend back into the existing grip before
    // the shared ball renderer becomes visible; gameplay holding is unchanged.
    if(Mathf.Max(PresentedHealWeight,PresentedGlueWeight)>=.999f)return;
    var healSocket=gripClavicle.localPosition;
    for(int i=0;i<4;i++)healGripBlend[i]=gripBones[i].localRotation;
    // Clavicles are children of Head. The wind-up clip also keys socket translation
    // behind the torso, separately from Spine yaw. Keep the right attachment at its
    // bind location during a front grip; this is a pose override, not a rest-pose edit.
    rightArm.clav.localPosition=rightArm.socket;
    // Outward + a little forward, rather than inward towards the ball centre.
    TurnBone(rightArm.clav,rightArm.upper.position-rightArm.clav.position,clearanceHead.right+clearanceHead.forward*.3f);
    ClearShoulder(rightArm);
    var settings=M0dArena.Instance.Settings;var displayMotion=motion;displayMotion.Feet=Movement.PresentationFeet;
    Vector3 ball=DodgeDislodge.M2.M2BallRules.HeldPosition(displayMotion,slot,match.Snapshot.Ball.Loop,settings.Radius,settings);
    float radius=settings.Radius;
    GripSurfaceGapBefore=Vector3.Distance(GripContactPosition,ball)-radius;
    if(!GripEnabled){GripSurfaceGapAfter=GripSurfaceGapBefore;GripReachError=0;return;}
    Vector3 up=Vector3.up,forward=motion.Aim.normalized;var right=Vector3.Cross(up,forward);
    var rotation=Quaternion.LookRotation(-up,forward);var contact=ball+(right-up*.15f-forward*(PresentedCharacter==1?FemaleGripBackFraction:0)).normalized*(radius+.024f);
    Vector3 wrist=contact-rotation*(HasPowerGlove&&wornSettings?wornSettings.BallContact:gripLocal);
    SolveClearArm(rightArm,wrist,rotation,true);if(PresentedHealWeight<=0)ClearFreeArm(leftArm);
    GripReachError=Vector3.Distance(gripHand.position,wrist);GripSurfaceGapAfter=Vector3.Distance(GripContactPosition,ball)-radius;GripGameplaySurfaceGap=Vector3.Distance(GripContactPosition,match.Snapshot.Ball.Position)-radius;GripActive=PresentedHealWeight<=0&&PresentedGlueWeight<=0;
    if(Mathf.Max(PresentedHealWeight,PresentedGlueWeight)>0){gripClavicle.localPosition=Vector3.Lerp(gripClavicle.localPosition,healSocket,Mathf.Max(PresentedHealWeight,PresentedGlueWeight));for(int i=0;i<4;i++)gripBones[i].localRotation=Quaternion.Slerp(gripBones[i].localRotation,healGripBlend[i],Mathf.Max(PresentedHealWeight,PresentedGlueWeight));}
    for(int i=0;i<4;i++)lastGripRotations[i]=gripBones[i].localRotation;lastGripSocket=gripClavicle.localPosition;haveGrip=true;
   }else if(throwActive){
    if(haveGrip&&throwAge<.06){float blend=Mathf.SmoothStep(0,1,(float)throwAge/.06f);gripClavicle.localPosition=Vector3.Lerp(lastGripSocket,gripClavicle.localPosition,blend);for(int i=0;i<4;i++)gripBones[i].localRotation=Quaternion.Slerp(lastGripRotations[i],gripBones[i].localRotation,blend);}
    float yaw=Mathf.Clamp(Vector3.SignedAngle(motion.Aim,activeThrow.Aim,Vector3.up),-75,75)*PresentedReleaseWeight;
    var turn=Quaternion.AngleAxis(yaw,Vector3.up);gripClavicle.rotation=turn*gripClavicle.rotation;leftClavicle.rotation=turn*leftClavicle.rotation;
   }
   if(!held&&PresentedHealWeight<=0&&PresentedGlueWeight<=0){
    compactPoleBias=FreeIdle?Mathf.Lerp(.35f,.15f,PresentedRunMix*walkWeight):.35f;
    float compact=CompactFreeRunArms&&!throwActive&&motion.Grounded&&!motion.Jumping&&!motion.Dashing?(FreeIdle?1:Mathf.SmoothStep(0,1,walkWeight))*(1-Mathf.SmoothStep(0,1,PresentedCrouch))*(1-jumpWeight)*(1-dashWeight):0;
    ClearLocomotionArm(rightArm,compact);ClearLocomotionArm(leftArm,compact);
   }
  }
 }
}
