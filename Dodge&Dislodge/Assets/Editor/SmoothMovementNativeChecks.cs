using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static async Task SmoothMovementSuite()
        {
            capture.Width=1280;capture.Height=720;capture.Side=false;capture.FastJpeg=true;capture.AuditMeshes=false;
            capture.CompactArenaLabel=true;capture.CompactTrialLabel="SMOOTH MOVEMENT v001";
            var f=M1Prototype.Instance;f.enabled=false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,f.Settings.CourtHalfWidth,f.Settings.CourtHalfDepth,f.BroadcastActionHeight,f.BroadcastPitch,f.BroadcastFov,f.CameraMargin,f.BroadcastHorizontalFill,f.BroadcastVerticalFill,f.BroadcastTargetHeight);
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            await GymSourceHud();await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"movement fixture ready",16);
            drive.FaceMovement=true;drive.UseJumpGate=true;drive.Input=default;opponent.Input=default;
            Seed(left,0,new Vector3(-7,0,-2));await Delay(.2);
            Check(Mathf.Abs(left.Settings.JumpSeconds-.58f)<.001f&&Mathf.Abs(left.Settings.JumpHeight-1.4f)<.001f,"current gameplay jump .58 seconds and 1.4 m");
            Mark("Movement_QuickTap");drive.Input.Direction=Vector3.right;await Delay(.05);drive.Input.Direction=Vector3.zero;await Delay(.15);
            Check(new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<.1f,"short release stops");
            Mark("Movement_Turn_And_Reverse");drive.Input.Direction=Vector3.right;await Delay(.65);
            drive.Input.Direction=Vector3.forward;await Delay(.55);drive.Input.Direction=Vector3.back;await Delay(.55);
            drive.Input.Direction=new Vector3(-1,0,-1);await Delay(.55);drive.Input.Direction=Vector3.zero;await Delay(.18);
            Check(left.GetComponent<M1CharacterVisual>().PresentedSpeed<.15f,"locomotion follows stopped velocity");
            Mark("Movement_Run_Crouch");drive.Input.Direction=Vector3.right;drive.Input.Sprint=true;await Delay(.6);
            Check(left.Snapshot.Velocity.magnitude>6.8f,"sprint reaches existing maximum");
            drive.Input.Crouch=true;await Delay(.2);Check(!left.Snapshot.Sprinting&&new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<=2.23f,"crouch speed cap");
            drive.Input.Crouch=false;drive.Input.Sprint=false;drive.Input.Direction=Vector3.zero;await Delay(.25);
            Mark("Movement_Jump_Stand");drive.Input.JumpPressed=true;
            await Wait(()=>left.Snapshot.Jumping,"standing jump approved");await Wait(()=>left.Snapshot.Grounded&&!left.Snapshot.Jumping,"standing jump lands",3);
            Mark("Movement_Jump_Turn_Land");Seed(left,0,new Vector3(-7,0,0));drive.Input.Direction=Vector3.right;await Delay(.3);drive.Input.JumpPressed=true;
            await Wait(()=>left.Snapshot.Jumping,"moving jump approved");float startSpeed=left.Snapshot.Velocity.x;drive.Input.Direction=Vector3.forward;await Delay(.09);
            Check(left.Snapshot.Jumping&&left.Snapshot.Velocity.z>0,"air control changes velocity while airborne");
            drive.Input.Direction=Vector3.left;await Delay(.11);drive.Input.Direction=Vector3.zero;await Delay(.09);
            Check(left.Snapshot.Jumping&&new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<.4f,"air release brakes");
            drive.Input.Direction=Vector3.forward;await Wait(()=>left.Snapshot.Grounded&&!left.Snapshot.Jumping,"moving jump lands",3);
            Check(left.Snapshot.Velocity.z>0&&startSpeed>0,"landing keeps horizontal control");await Delay(.2);drive.Input.Direction=Vector3.zero;await Delay(.15);
            Mark("Movement_Charge");await Pickup(0);Seed(left,0,new Vector3(-7,0,-1));drive.FaceMovement=false;drive.Input.Aim=Vector3.right;drive.Input.Charging=true;drive.Input.Direction=Vector3.forward;
            match.GetComponent<M4bState>().Request(0,M4bAction.ChargeStart);await Delay(.35);
            Check(new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<=2.23f&&Vector3.Dot(left.Snapshot.Aim,Vector3.right)>.999f,"charge keeps immediate aim and existing speed");
            match.GetComponent<M4bState>().Request(0,M4bAction.ChargeStop);drive.Input.Charging=false;drive.Input.Direction=Vector3.zero;await Delay(.2);
            Mark("Movement_Pause");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"native pause",12);await Delay(.12);var frozen=left.Snapshot;await Delay(.2);var paused=left.Snapshot;
            Check(Vector3.Distance(paused.Feet,frozen.Feet)<.0001f&&paused.JumpElapsed==frozen.JumpElapsed&&paused.DashElapsed==frozen.DashElapsed&&paused.Stamina==frozen.Stamina,"pause freezes movement position and timers");
            peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"native resume",12);await Delay(.2);
            Mark("Movement_Female_Run_Jump");Check(left.GetComponent<M0aCapsule>().SetCharacterChoice(1),"select female fixture");
            await Wait(()=>left.GetComponent<M1CharacterVisual>().PresentedCharacter==1,"female model visible");drive.Input=default;drive.FaceMovement=true;Seed(left,0,new Vector3(-7,0,0));
            drive.Input.Direction=Vector3.right;drive.Input.Sprint=true;await Delay(.5);drive.Input.JumpPressed=true;
            await Wait(()=>left.Snapshot.Jumping,"female running jump");await Wait(()=>left.Snapshot.Grounded&&!left.Snapshot.Jumping,"female landing",3);drive.Input.Direction=Vector3.zero;drive.Input.Sprint=false;await Delay(.2);
            await Wait(()=>Vector3.Distance(reader.Snapshot.Feet,left.Snapshot.Feet)<.15f,"remote receives movement");
            Check(reader.GetComponent<M1CharacterVisual>().GraphValid,"remote shares working animation graph");
            Mark("Movement_Hit_Recovery");await HitShot(M0dShotKind.Low,false);Check(new Vector2(left.Snapshot.Velocity.x,left.Snapshot.Velocity.z).magnitude<.1f,"recovery does not carry old horizontal speed");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"smooth_results.txt"),results);Debug.Log("MOVEMENT_SMOOTH_NATIVE_PASS "+results.Count);
        }
    }
}
