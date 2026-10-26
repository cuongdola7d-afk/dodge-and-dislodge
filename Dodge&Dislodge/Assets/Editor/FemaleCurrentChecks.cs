using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static async Task FemaleCurrentSuite(){
   M1ToyLook.SetTrial(true,true);M1ExpressionSettings.SetTrial(true);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   capture.Side=false;capture.RemoteView=false;
   var v1=left.GetComponent<M1CharacterVisual>();var v2=right.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();
   await Wait(()=>v1.PresentedCharacter==1&&remote.PresentedCharacter==1,"female appearance replicates");
   Check(v1.RunDirections.SequenceEqual(v2.RunDirections)&&v1.WalkDirections.SequenceEqual(v2.WalkDirections)&&v1.FreeIdle==v2.FreeIdle,"male/female reference identical current shared clips");
   void Both(Vector3 direction,bool sprint=false,bool crouch=false){drive.Input.Direction=direction;drive.Input.Sprint=sprint;drive.Input.Crouch=crouch;opponent.Input.Direction=direction;opponent.Input.Sprint=sprint;opponent.Input.Crouch=crouch;}
   Seed(left,0,new Vector3(-5,0,0));Seed(right,1,new Vector3(3,0,0));drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.forward;
   await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"warm shader pause settles",15);
   int blinks=v1.BlinkCount;Mark("MaleFemale_Idle_Blink");await Wait(()=>v1.BlinkCount>blinks&&remote.BlinkCount>0,"female owner and remote blink scheduler active",25);Check(v1.BlinkCount>blinks&&remote.BlinkCount>0,"female owner and remote blink scheduler active");
   Mark("MaleFemale_Walk");Both(Vector3.back*.4f);await Delay(1);Mark("MaleFemale_Run");Both(Vector3.forward,true);await Delay(1);Mark("MaleFemale_Walk_Stop");Both(Vector3.back*.4f);await Delay(.5);Both(default);await Delay(.5);
   Mark("MaleFemale_Crouch_Move_Reversal");Both(default,false,true);await Delay(.4);Both(Vector3.back,false,true);await Delay(.4);Both(default);await Delay(.06);Both(default,false,true);await Delay(.12);Both(default);await Delay(.35);
   v1.SetHairVisible(false);await Delay(.08);v1.SetHairVisible(true);v1.UseModel=false;await Delay(.08);v1.UseModel=true;await Delay(.15);Check(v1.VisibleHairCount==1&&remote.VisibleHairCount==1,"hair toggle rebinds on current skeleton");
   foreach(var skin in v1.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true)){int shape=skin.sharedMesh.GetBlendShapeIndex("CrouchClothTuck");if(shape>=0)Check(skin.GetBlendShapeWeight(shape)<.01f,"female cloth corrective resets on stand");}
   Mark("MaleFemale_Jump_Dash");drive.Input.JumpPressed=opponent.Input.JumpPressed=true;await Delay(.85);Both(Vector3.forward);drive.Input.DashPressed=opponent.Input.DashPressed=true;await Delay(.3);Both(default);
   foreach(int slot in new[]{0,1})foreach(bool high in new[]{false,true}){
    await Pickup(slot);var input=slot==0?drive:opponent;var state=slot==0?match:peer;
    Mark((slot==0?"Female":"Male")+"_ChargeMove_"+(high?"HIGH":"LOW"));input.Input.Aim=Vector3.forward;input.Input.Direction=Vector3.forward;
    // Use existing charge controller; fixture owner is slot zero. Peer uses replicated valid charge state.
    if(slot==0){AimStart(high);await AimHold(high,.4f);input.Input.Crouch=true;await AimHold(high,.25f);input.Input.Crouch=false;await AimHold(high,.15f);Check(v1.GripActive,"female charge grip active");var c=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);if(c.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))state.GetComponent<M0dBallState>().RequestThrow(input.Input.Aim,kind,seconds);ChargeFlag(false);}else{var snap=match.Snapshot;snap.Utilities.Right.Charging=true;Check(match.TryCommitLoop(snap,match.Snapshot.Revision),"peer male charge presentation");input.Input.Charging=true;await Delay(.8);state.GetComponent<M0dBallState>().RequestThrow(input.Input.Aim,high?M0dShotKind.High:M0dShotKind.Low,.8f);input.Input.Charging=false;snap=match.Snapshot;snap.Utilities.Right.Charging=false;match.TryCommitLoop(snap,match.Snapshot.Revision);}
    input.Input.Direction=default;await Delay(.5);
   }
   Mark("Female_Hit_Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);Check(v1.PresentedCharacter==1&&remote.PresentedCharacter==1,"female retained after respawn");
   left.GetComponent<M0aCapsule>().SetCharacterChoice(0);right.GetComponent<M0aCapsule>().SetCharacterChoice(1);await Wait(()=>v1.PresentedCharacter==0&&remote.PresentedCharacter==0&&v2.PresentedCharacter==1,"swapped appearances replicate without replacing clips");
   Mark("Male_Hit_Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);
   left.GetComponent<M0aCapsule>().SetCharacterChoice(1);right.GetComponent<M0aCapsule>().SetCharacterChoice(0);await Wait(()=>v1.PresentedCharacter==1&&remote.PresentedCharacter==1,"female appearance restored on current generation");
   Mark("Pause_Resume");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"pause");float clock=v1.ExpressionClock;await Delay(.25);Check(v1.ExpressionClock==clock,"female expression clock freezes on pause");peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume",8);await Delay(.3);
   Check(v1.GraphValid&&remote.GraphValid,"female graph valid after recovery and pause");
   capture.RecordFrames=false;
   var observer=new GameObject("TEST late character observer",typeof(Unity.Netcode.NetworkManager),typeof(Unity.Netcode.Transports.UTP.UnityTransport)).GetComponent<Unity.Netcode.NetworkManager>();
   var transport=observer.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();observer.NetworkConfig=Config(transport);transport.SetConnectionData("127.0.0.1",host.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>().GetLocalEndpoint().Port);
   Check(observer.StartClient(),"late observer transport starts");await Wait(()=>observer.IsConnectedClient&&M0bMatchState.FindFor(observer)!=null,"late observer receives match");
   var observedMatch=M0bMatchState.FindFor(observer);var context=new Context{Manager=observer,AuthenticationId="observer",A=host.LocalClientId,B=client.LocalClientId};observedMatch.Context=context;observedMatch.GetComponent<DodgeDislodge.M0c.M0cRecoveryState>().Context=context;
   await Wait(()=>observer.SpawnManager.SpawnedObjects.Values.Any(o=>o.IsPlayerObject&&o.GetComponent<M0aCapsule>().CharacterChoice==1),"late observer receives replicated female choice");
   await M0aNetworkShutdown.StopAsync(observer,null);UnityEngine.Object.Destroy(observer.gameObject);
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"checks.txt"),results);Mark("Complete");
  }
 }
}
