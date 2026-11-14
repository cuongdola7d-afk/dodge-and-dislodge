using System;
using System.Linq;
using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
  SkinnedMeshRenderer expressionSkin;Transform expressionHead,expressionShoulderL,expressionShoulderR,expressionFootL,expressionFootR;
  Animator expressionCharacter;int blinkShape=-1,gazeShape=-1;System.Random expressionRandom;
  float expressionTime,blinkAt,blinkAge=-1,idleBlend,expressionPhase;Vector3 gazeDirection;
  Vector3 expressionHeadOffset,expressionLeftOffset,expressionRightOffset;
  void RemoveExpressionOffsets(){if(expressionHead)expressionHead.localPosition-=expressionHeadOffset;if(expressionShoulderL)expressionShoulderL.localPosition-=expressionLeftOffset;if(expressionShoulderR)expressionShoulderR.localPosition-=expressionRightOffset;expressionHeadOffset=expressionLeftOffset=expressionRightOffset=Vector3.zero;}
  bool expressionScope;ulong expressionGeneration;string expressionId;
  public float PresentedBlink {get;private set;}
  public float PresentedGaze {get;private set;}
  public float PresentedIdle {get;private set;}
  public float ExpressionClock=>expressionTime;
  public float IdleFootShift {get;private set;}
  public int BlinkCount {get;private set;}
  void ResetExpressionPose(){RemoveExpressionOffsets();if(expressionSkin&&blinkShape>=0){expressionSkin.SetBlendShapeWeight(blinkShape,0);expressionSkin.SetBlendShapeWeight(gazeShape,0);}PresentedBlink=PresentedGaze=PresentedIdle=0;idleBlend=0;expressionScope=false;}
  void ApplyExpressions(M1MovementSnapshot s,float dt,bool paused,bool held,bool charging,bool changedScope){
   var settings=M1ExpressionSettings.ForCharacter(PresentedCharacter);
   bool enabled=settings&&M1ExpressionSettings.TrialEnabled;
   if(expressionCharacter!=Character){expressionCharacter=Character;expressionSkin=null;expressionScope=false;}
   if(!expressionSkin&&settings){
    expressionSkin=skins.FirstOrDefault(r=>M1OutfitPresentation.OriginalMesh(r.sharedMesh)==settings.OriginalBody||M1OutfitPresentation.OriginalMesh(r.sharedMesh)==settings.ExpressionBody);
    if(expressionSkin){expressionHead=expressionSkin.bones.First(t=>t.name=="Head");expressionShoulderL=expressionSkin.bones.First(t=>t.name=="Clavicle.L");expressionShoulderR=expressionSkin.bones.First(t=>t.name=="Clavicle.R");expressionFootL=expressionSkin.bones.First(t=>t.name=="Foot.L");expressionFootR=expressionSkin.bones.First(t=>t.name=="Foot.R");}
   }
   if(!expressionSkin||!settings)return;
   if(!enabled){ResetExpressionPose();expressionSkin.sharedMesh=outfitPresentation?outfitPresentation.BodyMesh(settings.OriginalBody):settings.OriginalBody;blinkShape=gazeShape=-1;return;}
   var expressionMesh=outfitPresentation?outfitPresentation.BodyMesh(settings.ExpressionBody):settings.ExpressionBody;
   if(expressionSkin.sharedMesh!=expressionMesh){expressionSkin.sharedMesh=expressionMesh;blinkShape=expressionSkin.sharedMesh.GetBlendShapeIndex("ExpressionBlink");gazeShape=expressionSkin.sharedMesh.GetBlendShapeIndex("ExpressionGazeHorizontal");expressionScope=false;}
   if(blinkShape<0||gazeShape<0)return;
   if(changedScope||!expressionScope||expressionGeneration!=s.BodyGeneration){
    expressionGeneration=s.BodyGeneration;expressionId=s.AuthenticationId.ToString();int seed=17;foreach(char c in expressionId)seed=unchecked(seed*31+c);seed=unchecked(seed*31+(int)s.BodyGeneration);
    expressionRandom=new System.Random(seed);expressionPhase=(float)expressionRandom.NextDouble()*6.283185f;expressionTime=0;blinkAge=-1;blinkAt=Rest();idleBlend=0;gazeDirection=s.Aim;expressionScope=true;
   }
   float Rest()=>Mathf.Lerp(Mathf.Max(.2f,settings.MinimumRest),Mathf.Max(settings.MinimumRest,settings.MaximumRest),(float)expressionRandom.NextDouble());
   float step=paused?0:Mathf.Min(.05f,Mathf.Max(0,dt));expressionTime+=step;
   bool yielding=PresentedGlueWeight>.001f||PresentedHealWeight>.001f||s.Jumping||s.Dashing||PresentedJumpPreview||PresentedReleaseWeight>0||ReturningFromBody;
   if(ReturningFromBody){blinkAge=-1;blinkAt=expressionTime+Rest();}
   else if(blinkAge<0&&expressionTime>=blinkAt){blinkAge=0;BlinkCount++;}
   if(blinkAge>=0){blinkAge+=step;float p=blinkAge/Mathf.Max(.08f,settings.BlinkSeconds);PresentedBlink=p<=.4f?Mathf.SmoothStep(0,1,p/.4f):Mathf.SmoothStep(1,0,(p-.4f)/.6f);if(p>=1){blinkAge=-1;blinkAt=expressionTime+Rest();PresentedBlink=0;}}else PresentedBlink=0;
   expressionSkin.SetBlendShapeWeight(blinkShape,PresentedBlink*100);
   // Head is the egg body, not an independently articulated neck: never rotate it to look.
   Vector3 desired=!charging&&s.Velocity.sqrMagnitude>.01f?Vector3.ProjectOnPlane(s.Velocity,Vector3.up).normalized:s.Aim;
   if(desired.sqrMagnitude<.001f)desired=s.Aim;
   gazeDirection=Vector3.Slerp(gazeDirection,desired,1-Mathf.Exp(-step/Mathf.Max(.02f,settings.GazeSmoothSeconds)));
   PresentedGaze=yielding?0:Mathf.Clamp(Vector3.SignedAngle(s.Aim,gazeDirection,Vector3.up)/Mathf.Max(1,settings.GazeDegrees),-1,1);
   expressionSkin.SetBlendShapeWeight(gazeShape,PresentedGaze*100);
   float target=yielding||s.Velocity.sqrMagnitude>.01f||charging?0:1;
   idleBlend=Mathf.MoveTowards(idleBlend,target,step/Mathf.Max(.02f,settings.IdleBlendSeconds));
   PresentedIdle=yielding?0:idleBlend*(held?.25f:1)*Mathf.Lerp(1,.3f,s.Crouch.Progress);
   float breathe=Mathf.Sin(expressionTime*6.283185f/Mathf.Max(2,settings.BreathPeriod)+expressionPhase)*settings.BreathMeters*PresentedIdle;
   float sway=Mathf.Sin(expressionTime*.7f+expressionPhase)*settings.SwayMeters*PresentedIdle;
   var offset=Vector3.up*breathe+Vector3.Cross(Vector3.up,s.Aim).normalized*sway;
   // Add once, after the one existing graph evaluates and before grip correction.
   var footL=expressionFootL.position;var footR=expressionFootR.position;
   var headBefore=expressionHead.localPosition;var leftBefore=expressionShoulderL.localPosition;var rightBefore=expressionShoulderR.localPosition;
   expressionHead.position+=offset;
   if(!held){expressionShoulderL.position+=offset*.4f;expressionShoulderR.position+=offset*.4f;}
   expressionHeadOffset=expressionHead.localPosition-headBefore;expressionLeftOffset=expressionShoulderL.localPosition-leftBefore;expressionRightOffset=expressionShoulderR.localPosition-rightBefore;
   IdleFootShift=Mathf.Max(Vector3.Distance(footL,expressionFootL.position),Vector3.Distance(footR,expressionFootR.position));
  }
 }
}
