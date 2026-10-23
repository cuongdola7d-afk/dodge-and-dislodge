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
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool RunIdleArms=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="run-idle-arms";
  [Serializable]class RunIdleRow {public string test;public int frame;public float phase,runMix,moveWeight,bendL,bendR,outL,outR,dropL,dropR,idle,grip;}
  static async Task RunIdleArmsSuite(){
   M1ToyLook.SetTrial(true,true);M1ExpressionSettings.SetTrial(true);foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   capture.RecordFrames=false;CompactArmPoseEvidence();capture.RecordFrames=true;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   var cam=capture.gameObject.AddComponent<RunArmsCamera>();cam.Capture=capture;capture.CaptureEveryFrame=true;var rows=new List<RunIdleRow>();var visual=left.GetComponent<M1CharacterVisual>();var bones=visual.Character.GetComponentsInChildren<Transform>(true);Transform B(string n)=>bones.First(t=>t.name==n);
   capture.FrameAudit=()=>{var l=B("UpperArm.L");var le=B("ForeArm.L");var lh=B("Hand.L");var r=B("UpperArm.R");var re=B("ForeArm.R");var rh=B("Hand.R");var x=visual.Character.transform.right;
    rows.Add(new RunIdleRow{test=capture.Case,frame=Time.frameCount,phase=(float)typeof(M1CharacterVisual).GetField("cycle",F).GetValue(visual),runMix=visual.PresentedRunMix,moveWeight=(float)typeof(M1CharacterVisual).GetField("walkWeight",F).GetValue(visual),bendL=Vector3.Angle(le.position-l.position,lh.position-le.position),bendR=Vector3.Angle(re.position-r.position,rh.position-re.position),outL=Mathf.Abs(Vector3.Dot(le.position-l.position,x)),outR=Mathf.Abs(Vector3.Dot(re.position-r.position,x)),dropL=l.position.y-le.position.y,dropR=r.position.y-re.position.y,idle=visual.PresentedIdle,grip=visual.GripSurfaceGapAfter});};
   foreach(bool before in new[]{true,false}){
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>()){v.enabled=false;v.RunDirections=RunIdleArmsTools.Clips(before);v.FreeIdle=before?null:M1MaleIntegrationTools.Animation(RunIdleArmsTools.Folder+"/DD_FreeIdle_v016.fbx");v.HeldRunDirections=before?null:RunIdleArmsTools.Clips(true);v.CompactFreeRunArms=true;v.enabled=true;}
    string version=before?"Before":"After";
    foreach(string view in new[]{"Front","Side","Gameplay"}){
     capture.Side=view!="Gameplay";cam.Front=view=="Front";cam.Back=false;drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-10,0,0));Mark(version+"_"+view+"_Idle");await Delay(.65);
     // Fractional input exercises the existing true Walk blend, without changing speed settings.
     Mark(version+"_"+view+"_Walk");drive.Input.Direction=Vector3.right*.4f;await Delay(.65);Check(visual.PresentedRunMix==0,version+" true walk mix "+view);
     Mark(version+"_"+view+"_Run");drive.Input.Direction=Vector3.right;drive.Input.Sprint=true;await Delay(.8);
     Mark(version+"_"+view+"_WalkReturn");drive.Input.Sprint=false;drive.Input.Direction=Vector3.right*.4f;await Delay(.65);
     Mark(version+"_"+view+"_IdleReturn");drive.Input.Direction=default;await Delay(.6);
     Mark(version+"_"+view+"_RunDirectStop");drive.Input.Direction=Vector3.left;drive.Input.Aim=Vector3.left;drive.Input.Sprint=true;await Delay(.8);
     Mark(version+"_"+view+"_Stop");drive.Input.Direction=default;drive.Input.Sprint=false;await Delay(.7);
    }
   }
   capture.Side=true;cam.Front=false;await Pickup(0);Mark("After_HeldMove");drive.Input.Direction=Vector3.forward;await Delay(.55);Check(visual.GripActive,"held grip active with preserved v015 run streams");
   Mark("After_ChargeMove");AimStart(true);await AimHold(true,.7f);drive.Input.Crouch=true;Mark("After_ChargeCrouch");await AimHold(true,.35f);drive.Input.Direction=default;drive.Input.Crouch=false;await AimHold(true,.3f);
   Mark("After_Release");var charge=M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);if(charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(drive.Input.Aim,kind,seconds);ChargeFlag(false);await Delay(.6);
   Seed(left,0,new Vector3(-6,0,0));Mark("After_CrouchJumpDash");drive.Input.Direction=Vector3.right;drive.Input.Aim=Vector3.right;drive.Input.Crouch=true;await Delay(.4);drive.Input.Crouch=false;await Delay(.3);drive.Input.JumpPressed=true;await Delay(.85);drive.Input.DashPressed=true;await Delay(.3);drive.Input.Direction=default;
   Mark("After_RagdollRecover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.4);
   capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"run_idle_frames.jsonl"),rows.Select(JsonUtility.ToJson));File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"run_idle_results.txt"),results);Mark("Complete");
  }
 }
}
