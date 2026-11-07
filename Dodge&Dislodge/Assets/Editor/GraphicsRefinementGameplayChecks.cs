using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool RefinementTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="refinement";
  static async Task RefinementSuite(){
   if(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-lookdev","")!=""){await LookdevGameplayFrame();return;}
   bool after=M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-refine","before")=="after";
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   right.GetComponent<M0aCapsule>().SetCharacterChoice(1);await Wait(()=>right.GetComponent<M1CharacterVisual>().PresentedCharacter==1,"female present");
   capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=false;capture.RemoteView=false;
   capture.CompactArenaLabel=true;capture.CompactTrialLabel=(after?"AFTER":"BEFORE")+" / Graphics refinement";
   await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"warmup settled",20);
   M1HairPresentation.OverrideId="hair.default";
   foreach(bool high in new[]{false,true}){
    capture.RecordFrames=false;M6bGraphics.Instance.SetQuality(high,false);
    drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;
    Seed(left,0,new Vector3(-4,0,-1));Seed(right,1,new Vector3(4,0,1));await Delay(1);
    Mark((high?"High":"Low")+"_Still");capture.RecordFrames=true;await Delay(1.5);
   }
   if(after){
    Mark("Run_Turn");drive.Input.Direction=Vector3.forward;drive.Input.Sprint=true;opponent.Input.Direction=Vector3.back;opponent.Input.Sprint=true;await Delay(.8);drive.Input.Direction=Vector3.back;opponent.Input.Direction=Vector3.forward;await Delay(.8);drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;
    Mark("Crouch_Default_Ivy");drive.Input.Crouch=opponent.Input.Crouch=true;await Delay(.6);M1HairPresentation.OverrideId=M1HairPresentation.IvyId;await Delay(.6);drive.Input.Crouch=opponent.Input.Crouch=false;await Delay(.4);
    Mark("Jump_Dash");drive.Input.JumpPressed=opponent.Input.JumpPressed=true;await Delay(.9);drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;await Delay(.35);drive.Input=default;drive.Input.Aim=Vector3.back;
    Mark("Charge_Throw");await Pickup(0);AimStart(false);await AimHold(false,.8f);var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;
    if(charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0),out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.forward,kind,seconds);ChargeFlag(false);await Delay(.6);
    Mark("Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);await Delay(.4);
    var v=left.GetComponent<M1CharacterVisual>();Check(v.HairId==M1HairPresentation.IvyId&&v.GraphValid,"cosmetic/graph survive recovery");
    capture.RecordFrames=false;
    for(int i=0;i<8;i++){M6bGraphics.Instance.SetQuality(i%2==0,false);await Delay(.1);Check(v.ActiveRendererCount==2,"no duplicate character renderer on quality switch");}
    Check(v.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>r.sharedMesh.blendShapeCount>0),"expression mesh preserved");
   }
   capture.RecordFrames=false;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"refinement_checks.txt"),results);
  }
 }
}
