using System;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M4b;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
 M4bGlueVisualSettings glueSettings;AnimationLayerMixerPlayable glueOutput;AnimationMixerPlayable gluePoses;AnimationClipPlayable glueAimClip,glueThrowClip;AvatarMask glueMask;
 GameObject glueProp;Transform[] gluePropTransforms;float glueWeight;double glueClock;string glueScope="";M4bZone glueAction;bool glueAiming,gluePreparing;readonly Quaternion[] glueBlend=new Quaternion[8];readonly Vector3[] gluePositions=new Vector3[8];
 public float PresentedGlueWeight=>glueWeight;
 public bool GluePropVisible=>glueProp&&glueProp.activeSelf;
 public Vector3 GluePropPosition=>glueProp?glueProp.transform.position+glueProp.transform.up*(.378f*glueSettings.PropScale):Vector3.zero;
 public bool HidesHeldBallForGlue(M0bMatchSnapshot s,ulong body)=>isActiveAndEnabled&&glueScope==s.RoomId+"/"+s.Loop.MatchGeneration+"/"+s.Round+"/"+body&&glueWeight>0;
 Playable BuildGlueGraph(Playable previous){
 glueSettings=Resources.Load<M4bGlueVisualSettings>("GlueVisualSettings");if(!glueSettings||!glueSettings.Aim||!glueSettings.Throw)return previous;
 glueAimClip=Clip(graph,glueSettings.Aim);glueThrowClip=Clip(graph,glueSettings.Throw);gluePoses=AnimationMixerPlayable.Create(graph,2);graph.Connect(glueAimClip,0,gluePoses,0);graph.Connect(glueThrowClip,0,gluePoses,1);
 glueOutput=AnimationLayerMixerPlayable.Create(graph,2);graph.Connect(previous,0,glueOutput,0);graph.Connect(gluePoses,0,glueOutput,1);glueOutput.SetInputWeight(0,1);
 if(glueMask)Destroy(glueMask);glueMask=new AvatarMask();glueMask.AddTransformPath(Character.transform,true);for(int i=0;i<glueMask.transformCount;i++){string p=glueMask.GetTransformPath(i);glueMask.SetTransformActive(i,p.Contains("Clavicle.")||p.Contains("UpperArm.")||p.Contains("ForeArm.")||p.Contains("Hand."));}glueOutput.SetLayerMaskFromAvatarMask(1,glueMask);return glueOutput;
 }
 void ResetGlueVisual(){glueWeight=0;glueAiming=gluePreparing=false;glueScope="";glueAction=default;if(glueProp)glueProp.SetActive(false);if(glueOutput.IsValid())glueOutput.SetInputWeight(1,0);}
 void UpdateGlue(M0bMatchState match,M1MovementSnapshot motion,int slot,bool paused){
 if(!glueOutput.IsValid()||match?.Ready!=true||slot<0)return;var s=match.Snapshot;
 string key=s.RoomId+"/"+s.Loop.MatchGeneration+"/"+s.Round+"/"+motion.BodyGeneration;double now=s.MatchElapsed(Math.Min(match.ClockNow,match.GetComponent<M0cRecoveryState>()?.PredictedPauseAt??double.PositiveInfinity));
 if(key!=glueScope){ResetGlueVisual();glueScope=key;glueClock=now;}float dt=paused?0:(float)Math.Max(0,now-glueClock);if(!paused)glueClock=now;
 var p=s.Utilities.Peer(slot);bool valid=s.Phase==M0bPhase.Playing&&DodgeDislodge.M3.M3Rules.Allows(s,slot)&&PresentedHealWeight==0;
 glueAiming=valid&&p.GlueAiming&&p.GlueBody==motion.BodyGeneration&&p.Item(p.GlueCell).Id==p.GlueItem;
 glueAction=default;for(int i=0;i<16;i++){var z=s.Utilities.Zone(i);if(z.Id!=0&&z.Placer==slot&&z.Body==motion.BodyGeneration&&z.Id>glueAction.Id&&glueClock<z.ReleaseAt+.42)glueAction=z;}
 bool throwing=valid&&glueAction.Id!=0;gluePreparing=throwing&&glueClock<glueAction.ReleaseAt;
 bool priority=motion.Jumping||motion.Dashing||PresentedReleaseWeight>0||ReturningFromBody;
 float target=valid&&!priority&&(glueAiming||throwing)?1:0;
 if(throwing&&glueClock>glueAction.ReleaseAt+.20)target*=1-Mathf.SmoothStep(0,1,(float)(glueClock-glueAction.ReleaseAt-.20)/.22f);
 glueWeight=Mathf.MoveTowards(glueWeight,target,dt/Mathf.Max(.02f,glueSettings.BlendSeconds));
 glueAimClip.SetTime(0);glueThrowClip.SetTime(throwing?Math.Max(0,glueClock-glueAction.ReleaseAt+.18):0);gluePoses.SetInputWeight(0,throwing?0:1);gluePoses.SetInputWeight(1,throwing?1:0);glueOutput.SetInputWeight(1,glueWeight);
 }
 void ApplyGlueDetails(M1MovementSnapshot motion){
 if(!glueSettings||rightArm==null)return;bool prop=(glueAiming||gluePreparing)&&glueWeight>0;
 if(prop&&!glueProp){glueProp=Instantiate(glueSettings.Grenade);glueProp.name="Glue held prop ONLY";glueProp.transform.localScale=Vector3.one*glueSettings.PropScale;gluePropTransforms=glueProp.GetComponentsInChildren<Transform>(true);}
 if(glueProp)glueProp.SetActive(prop);if(glueWeight<=0)return;
 // Preserve the authored overhand action; pin the palm only while it holds the prop.
 if(prop){for(int i=0;i<4;i++){glueBlend[i]=gripBones[i].localRotation;gluePositions[i]=gripBones[i].localPosition;}
 var view=motion;view.Feet=Movement.PresentationFeet;Vector3 center=M4bGlueTrajectory.Start(view,HasPowerGlove);var facing=Quaternion.LookRotation(motion.Aim);var handRot=facing*Quaternion.Euler(-20,0,0);var support=HasPowerGlove&&wornSettings?wornSettings.GlueSupport:new Vector3(0,.11f,.035f);var palm=center-facing*support;var wrist=palm-handRot*rightArm.palm;
 SolveClearArm(rightArm,wrist,handRot,true,false,false,true);
 // Use the compact lower/front pole of the authored upper arm rather than changing socket/rest/length.
 for(int i=0;i<4;i++)gripBones[i].localRotation=Quaternion.Slerp(glueBlend[i],gripBones[i].localRotation,glueWeight);
 foreach(var t in gluePropTransforms)t.gameObject.layer=gameObject.layer;
 var actualCenter=rightArm.hand.TransformPoint(rightArm.palm)+facing*support;var propRotation=M4bGlueTrajectory.Rotation(motion.Aim);glueProp.transform.SetPositionAndRotation(actualCenter-propRotation*Vector3.up*(.378f*glueSettings.PropScale),propRotation);
 }
 }
 void DisposeGlue(){if(glueProp)Destroy(glueProp);if(glueMask)Destroy(glueMask);}
 }
}
