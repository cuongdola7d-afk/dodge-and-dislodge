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
  static bool RunArms=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="run-arms"||CompactRunArms||RunIdleArms;
  static bool CompactRunArms=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="compact-run-arms";
  public static void RunArmsBatch(){RunChargeAimBatch();}
  [Serializable]class ArmRow {public int frame;public string test;public float phase,bendL,bendR,idle,grip,release;public Vector3 shoulderL,elbowL,wristL,shoulderR,elbowR,wristR;}
  static async Task RunArmsSuite(){
   if(RunIdleArms){await RunIdleArmsSuite();return;}
   M1ToyLook.SetTrial(true,true);M1ExpressionSettings.SetTrial(true);foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   if(CompactRunArms){capture.RecordFrames=false;CompactArmPoseEvidence();capture.RecordFrames=true;}
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   var cam=capture.gameObject.AddComponent<RunArmsCamera>();cam.Capture=capture;capture.CaptureEveryFrame=true;var rows=new List<ArmRow>();
   var visual=left.GetComponent<M1CharacterVisual>();var ts=visual.Character.GetComponentsInChildren<Transform>(true);Transform Bone(string n)=>ts.First(t=>t.name==n);
   capture.FrameAudit=()=>{var l=Bone("UpperArm.L");var le=Bone("ForeArm.L");var lh=Bone("Hand.L");var r=Bone("UpperArm.R");var re=Bone("ForeArm.R");var rh=Bone("Hand.R");var root=visual.Character.transform;
    rows.Add(new ArmRow{frame=Time.frameCount,test=capture.Case,phase=(float)typeof(M1CharacterVisual).GetField("cycle",F).GetValue(visual),bendL=Vector3.Angle(le.position-l.position,lh.position-le.position),bendR=Vector3.Angle(re.position-r.position,rh.position-re.position),shoulderL=root.InverseTransformPoint(l.position),elbowL=root.InverseTransformPoint(le.position),wristL=root.InverseTransformPoint(lh.position),shoulderR=root.InverseTransformPoint(r.position),elbowR=root.InverseTransformPoint(re.position),wristR=root.InverseTransformPoint(rh.position),idle=visual.PresentedIdle,grip=visual.GripSurfaceGapAfter,release=visual.PresentedReleaseWeight});};
   foreach(bool before in new[]{true,false}){
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>()){v.enabled=false;v.RunDirections=CompactRunArms?CompactRunArmsTools.Clips(before):RunArmsTools.Clips(before);v.CompactFreeRunArms=CompactRunArms&&!before;v.enabled=true;}
    string version=before?"Before":"After";
    foreach(string view in new[]{"Side","Front","Back","Gameplay"}){
     capture.Side=view!="Gameplay";cam.Front=view=="Front";cam.Back=view=="Back";drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-10,0,0));Mark(version+"_"+view+"_Idle");await Delay(.25);
     Mark(version+"_"+view+"_Jog");drive.Input.Direction=Vector3.right;await Delay(.35);
     Mark(version+"_"+view+"_Run");drive.Input.Sprint=true;await Delay(1.05);
     Mark(version+"_"+view+"_Stop");drive.Input.Direction=default;drive.Input.Sprint=false;await Delay(.3);
     Check(visual.GraphValid&&!visual.Character.applyRootMotion,version+" single graph and no root motion "+view);
    }
   }
   capture.Side=true;cam.Front=false;
   foreach(var dir in new[]{Vector3.left,Vector3.forward,Vector3.back}){
    drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));await Delay(.15);Mark("After_Direction_"+dir);drive.Input.Direction=dir;drive.Input.Sprint=true;await Delay(.55);drive.Input.Aim=dir;await Delay(.35);drive.Input.Direction=default;drive.Input.Sprint=false;await Delay(.15);
   }
   Mark("After_HeldMove");await Pickup(0);drive.Input.Direction=Vector3.forward;await Delay(.5);Check(visual.GripActive,"held running retains grip solver");
   Mark("After_ChargeMove");AimStart(true);await AimHold(true,.65f);drive.Input.Crouch=true;Mark("After_ChargeCrouch");await AimHold(true,.35f);drive.Input.Crouch=false;drive.Input.Direction=default;await AimHold(true,.25f);
   Mark("After_Release");var c=M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(drive.Input.Aim,kind,seconds);ChargeFlag(false);await Delay(.65);
   Seed(left,0,new Vector3(-6,0,0));Mark("After_CrouchJumpDash");drive.Input.Direction=Vector3.right;drive.Input.Crouch=true;await Delay(.4);drive.Input.Crouch=false;await Delay(.3);drive.Input.JumpPressed=true;await Delay(.85);drive.Input.DashPressed=true;await Delay(.3);drive.Input.Direction=default;
   Mark("After_RagdollRecover");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.3);
   Check(rows.Any(r=>r.test.Contains("After_")&&r.release>.5f),"release layer still plays");Check(rows.Where(r=>r.test.EndsWith("_Run")).All(r=>r.idle<.01f),"idle does not add shoulder motion during run");
   capture.FrameAudit=null;Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"run_arms_frames.jsonl"),rows.Select(JsonUtility.ToJson));File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"run_arms_results.txt"),results);Mark("Complete");
  }
 }
}
