using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool HairTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="hair";
  static int hairFrames,ragdollHairFrames;static string hairFailure;
  static readonly System.Collections.Generic.HashSet<string> hairMetrics=new();
  static void AuditHairFrame(){
   foreach(var h in UnityEngine.Object.FindObjectsByType<M1HairPresentation>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
    if(!h.gameObject.activeInHierarchy||h.ActiveId!=M1HairPresentation.IvyId||!h.ActiveRenderer||!h.ActiveRenderer.gameObject.activeInHierarchy)continue;
    if(h.ActiveChoiceCount!=1||h.ActiveRenderer.transform.parent!=h.Head||h.ActiveRenderer.transform.localPosition.sqrMagnitude>1e-10f||Quaternion.Angle(h.ActiveRenderer.transform.localRotation,Quaternion.identity)>.001f||h.ActiveRenderer.GetComponent<Collider>())hairFailure="invalid active hair attachment "+h.name;
    hairFrames++;if(h.name.StartsWith("Male visual ONLY"))ragdollHairFrames++;
    var mesh=h.ActiveRenderer.GetComponent<MeshFilter>().sharedMesh;
    if(Vector3.Distance(h.ActiveRenderer.bounds.center,h.Head.TransformPoint(mesh.bounds.center))>.002f)hairFailure="stale renderer bounds "+h.name;
    var body=h.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));
    if(!body.bones.Contains(h.Head))hairFailure="foreign skeleton "+h.name;
    var rs=h.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&(r is SkinnedMeshRenderer||r==h.ActiveRenderer)).ToArray();
    int triangles=rs.Sum(r=>r is SkinnedMeshRenderer s?s.sharedMesh.triangles.Length/3:r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
    hairMetrics.Add(body.name+" active renderers="+rs.Length+" materials="+rs.SelectMany(r=>r.sharedMaterials).Distinct().Count()+" slots="+rs.Sum(r=>r.sharedMaterials.Length)+" triangles="+triangles+" hair="+mesh.triangles.Length/3);
   }
  }
  static async Task HairSuite(){
   M1ToyLook.SetTrial(true,true);M1ExpressionSettings.SetTrial(true);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=false;capture.RemoteView=false;capture.CompactArenaLabel=true;capture.CompactTrialLabel="HAIR COSMETIC / local display trial";capture.FrameAudit=AuditHairFrame;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   var own=left.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();
   await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"shader warmup settled",20);
   foreach(byte sex in new byte[]{0,1}){
    left.GetComponent<M0aCapsule>().SetCharacterChoice(sex);right.GetComponent<M0aCapsule>().SetCharacterChoice((byte)(1-sex));
    await Wait(()=>own.PresentedCharacter==sex&&remote.PresentedCharacter==sex,"current character identity arrived");
    Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,0));drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;
    Mark("Default_"+sex);M1HairPresentation.OverrideId="hair.default";await Delay(.9);
    Check(own.VisibleHairCount==1&&remote.VisibleHairCount==1,"default hair restored for both reader instances");
    Mark("Ivy_"+sex);M1HairPresentation.OverrideId=M1HairPresentation.IvyId;await Delay(.9);
    Check(own.HairId==M1HairPresentation.IvyId&&remote.HairId==M1HairPresentation.IvyId,"local display applies to owner and peer model; NOT choice replication");
    Mark("Walk_Run_Turn_"+sex);drive.Input.Direction=Vector3.forward*.4f;await Delay(.6);drive.Input.Sprint=true;drive.Input.Direction=Vector3.back;await Delay(.7);drive.Input.Direction=Vector3.right;await Delay(.4);drive.Input=default;drive.Input.Aim=Vector3.back;
    Mark("Crouch_Toggle_"+sex);drive.Input.Crouch=true;await Delay(.5);own.SetHairVisible(false);await Delay(.1);own.SetHairVisible(true);await Delay(.2);drive.Input.Direction=Vector3.back;await Delay(.3);drive.Input=default;drive.Input.Aim=Vector3.back;await Delay(.3);
    Mark("Jump_Dash_"+sex);drive.Input.JumpPressed=true;await Delay(.95);drive.Input.Direction=Vector3.forward;drive.Input.DashPressed=true;await Delay(.45);drive.Input=default;drive.Input.Aim=Vector3.back;
    Mark("Charge_Throw_"+sex);await Pickup(0);AimStart(false);await AimHold(false,.7f);Check(own.GripActive,"grip preserved with cosmetic");
    var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);
    if(charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.forward,kind,seconds);ChargeFlag(false);await Delay(.5);
    Mark("Ragdoll_Recovery_"+sex);match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);
    Check(own.VisibleHairCount==1&&own.HairId==M1HairPresentation.IvyId&&remote.HairId==own.HairId,"cosmetic retained after body generation/recovery");
   }
   capture.RecordFrames=false;Mark("Pause_Resume");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"heartbeat pause");await Delay(.15);peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume",10);
   own.UseModel=false;await Delay(.1);own.UseModel=true;await Delay(.2);Check(own.VisibleHairCount==1,"model hide/show");
   Check(hairFrames>100&&ragdollHairFrames>0&&hairFailure==null,"frame audit attached hair includes actual ragdoll frames="+ragdollHairFrames);
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"hair_checks.txt"),results);
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"hair_metrics.txt"),hairMetrics);
  }
 }
}
