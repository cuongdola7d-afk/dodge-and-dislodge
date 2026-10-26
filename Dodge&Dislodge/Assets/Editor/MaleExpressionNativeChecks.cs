using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool Expressions=>new[]{"expressions","female-current","arena-current"}.Contains(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check",""));
  public static void RunExpressionBatch(){RunChargeAimBatch();}
  [Serializable]class ExpressionRow {public int frame;public string test;public bool enabled,visible,stun,jump,dash,paused;public float blink,peerBlink,otherBlink,gaze,idle,feetShift,clock,crouch,release,gripGap;public ulong generation;}
  static readonly List<ExpressionRow> expressionRows=new List<ExpressionRow>();static bool expressionBlinkPicture;
  static void ExpressionAudit(){
   var v=left.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();var other=right.GetComponent<M1CharacterVisual>();var model=match.GetComponent<M3State>().Model(0);
   expressionRows.Add(new ExpressionRow{frame=Time.frameCount,test=capture.Case,enabled=M1ExpressionSettings.TrialEnabled,visible=v.ModelVisible,stun=model?.StunnedEyesVisible==true&&model.Root.activeInHierarchy,jump=left.PresentationSnapshot.Jumping,dash=left.PresentationSnapshot.Dashing,paused=recovery.GameplayPaused,blink=v.PresentedBlink,peerBlink=remote.PresentedBlink,otherBlink=other.PresentedBlink,gaze=v.PresentedGaze,idle=v.PresentedIdle,feetShift=v.IdleFootShift,clock=v.ExpressionClock,crouch=left.PresentationSnapshot.Crouch.Progress,release=v.PresentedReleaseWeight,gripGap=v.GripSurfaceGapAfter,generation=left.Snapshot.BodyGeneration});
   if(!expressionBlinkPicture&&capture.Side&&v.PresentedBlink>.8f){expressionBlinkPicture=true;ToyRender(capture.SideCamera,Path.Combine(M1MaleIntegrationTools.Evidence,"Blink_Closed_Unity.png"));}
  }
  static async Task ExpressionSuite(){
   if(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="arena-current"){await GymArenaSuite();return;}
   if(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="female-current"){await FemaleCurrentSuite();return;}
   if(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-expression-audit","")=="grip"){await ExpressionGripAudit();return;}
   M1ToyLook.SetTrial(true,true);foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   capture.FrameAudit=ExpressionAudit;capture.CaptureEveryFrame=true;
   foreach(bool side in new[]{false,true}){
    capture.Side=side;drive.Input=default;drive.Input.Aim=new Vector3(.25f,0,-1).normalized;Seed(left,0,new Vector3(-3,0,0));await Delay(.2);
    Mark("Expression_OFF_Idle");M1ExpressionSettings.SetTrial(false);await Delay(1.2);var visual=left.GetComponent<M1CharacterVisual>();Check(visual.PresentedBlink==0&&visual.PresentedIdle==0,"disabled neutral expression");
    Mark("Expression_ON_IdleBlink");M1ExpressionSettings.SetTrial(true);int blinks=visual.BlinkCount;await Delay(6.3);Check(visual.BlinkCount>blinks,"natural scheduled blink in idle");
    Mark("Expression_WalkTurn");drive.Input.Direction=Vector3.forward;drive.Input.Aim=Vector3.forward;await Delay(.6);drive.Input.Direction=Vector3.back;drive.Input.Aim=Vector3.back;await Delay(.6);drive.Input.Direction=default;
    Mark("Expression_Crouch");drive.Input.Crouch=true;await Delay(.6);drive.Input.Crouch=false;await Delay(.3);
    await Pickup(0);await Delay(.2);Mark("Expression_HeldIdle");await Delay(.6);
    Mark("Expression_ChargeMove");AimStart(true);drive.Input.Direction=Vector3.forward;await AimHold(true,.8f);drive.Input.Direction=default;
    Mark("Expression_ChargeCrouch");drive.Input.Crouch=true;await AimHold(true,.4f);drive.Input.Crouch=false;await AimHold(true,.2f);
    Mark("Expression_Throw");var c=M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(drive.Input.Aim,kind,seconds);ChargeFlag(false);await Delay(.5);
    Mark("Expression_JumpDash");drive.Input.JumpPressed=true;await Delay(.85);drive.Input.Direction=Vector3.forward;drive.Input.DashPressed=true;await Delay(.25);drive.Input.Direction=default;
    Mark("Expression_Hit_Stun_Recover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.7);
   }
   Mark("Verification_Pause");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"pause expression clock");await Delay(.1);var v1=left.GetComponent<M1CharacterVisual>();float clock=v1.ExpressionClock,blink=v1.PresentedBlink;await Delay(.3);Check(v1.ExpressionClock==clock&&v1.PresentedBlink==blink,"pause freezes expression clock and eyes");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume",8);await Delay(.3);Check(v1.ExpressionClock>clock,"resume advances expression clock");
   Check(expressionRows.Any(r=>r.peerBlink>.7f),"remote player presentation blinks without local mouse input");
   Check(expressionRows.Any(r=>r.blink>.7f&&r.otherBlink<.1f),"different characters do not blink in lockstep");
   Check(expressionRows.All(r=>r.feetShift<.000001f),"idle overlay never moves foot bones");
   Check(expressionRows.All(r=>!r.stun||!r.visible),"stun eyes never overlap normal model");
   Check(expressionRows.Where(r=>r.jump||r.dash||r.release>0).All(r=>r.idle==0&&r.gaze==0),"idle and gaze yield to jump dash and release");
   Check(expressionRows.All(r=>Mathf.Abs(r.gaze)<=1&&r.blink>=0&&r.blink<=1),"bounded eye deformation");
   Check(expressionRows.Any(r=>Mathf.Abs(r.gaze)>.1f),"gaze reacts to presentation direction changes");
   Check(expressionBlinkPicture,"actual Unity closed-eye image captured");
   capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"expression_frames.jsonl"),expressionRows.Select(JsonUtility.ToJson));File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"expression_results.txt"),results);Mark("Complete");
  }
 }
}
