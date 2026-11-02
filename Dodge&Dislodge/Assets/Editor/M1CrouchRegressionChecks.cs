using System;
using DodgeDislodge.M1;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
namespace DodgeDislodge.Editor
{
    public static class M1CrouchRegressionChecks
    {
        static void Check(bool ok,string why) { if(!ok) throw new InvalidOperationException("[Crouch] "+why); }
        static bool Near(float a,float b) => Mathf.Abs(a-b)<0.0001f;
        public static void Run()
        {
            var c=ScriptableObject.CreateInstance<M1MovementSettings>();
            var balls=ScriptableObject.CreateInstance<M0dBallSettings>();
            var physics=ScriptableObject.CreateInstance<DodgeDislodge.M3.M3Settings>();
            try {
                var s=M1MovementRules.Create(c,"crouch-test","auth-A",0,7);
                void Step(bool held,float seconds,bool pause=false) => M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=held},seconds,0,pause);
                Step(true,.06f);
                Check(s.Crouch.Phase==M1CrouchPhase.EnteringCrouch&&Near(s.Crouch.Progress,.4f)&&Near(s.Height,1.4f),"partial entry geometry");
                var held=s; Step(false,10,true); Check(s.Equals(held),"pause progressed state or geometry");
                Step(false,.015f);Check(s.Crouch.Phase==M1CrouchPhase.ExitingCrouch&&Near(s.Crouch.Progress,.3f),"early release continuity");
                Step(true,.015f);Check(Near(s.Crouch.Progress,.4f)&&s.Crouch.Phase==M1CrouchPhase.EnteringCrouch,"repress reset pose");
                for(int i=0;i<30;i++){Step(false,.005f);Step(true,.005f);Check(Near(s.Crouch.Progress,.4f),"spam drift");}
                Step(true,.09f);Check(s.Crouched&&Near(s.Height,.8f)&&s.Feet.y==0,"full entry");
                Check(Math.Abs(s.Crouch.CompletedAt-s.Crouch.SampleSeconds)<.00001,"completion clock");
                Step(false,.015f);Check(!s.Crouched&&Near(s.Crouch.Progress,.9f)&&Near(s.Height,.9f),"exit geometry");
                held=s;
                var recovery=new M0cRecoverySnapshot{RoomId=s.RoomId,Epoch=8,Revision=1,Left=new M0cPeerLease{Motion=s,HasPose=true,Position=s.Feet}};
                using(var writer=new FastBufferWriter(4096,Allocator.Temp)) {
                    writer.WriteValueSafe(recovery);
                    using(var reader=new FastBufferReader(writer,Allocator.Temp)) {reader.ReadValueSafe(out M0cRecoverySnapshot copy);Check(copy.Equals(recovery)&&copy.Left.Motion.Crouch.Equals(s.Crouch),"recovery round trip");s=copy.Left.Motion;}
                }
                Step(false,.015f);Check(Near(s.Crouch.Progress,.8f),"restore restarted exit");
                s=held;M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=true,JumpPressed=true},.01f,0,false);
                Check(s.Jumping&&s.Crouch.Phase==M1CrouchPhase.Standing&&Near(s.Height,1.8f),"jump restrictions");
                s=held;M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=true,DashPressed=true},.01f,0,false);
                Check(!s.Dashing&&s.Crouch.Progress>0,"crouch blocks dash instead of cancelling crouch");
                s=M1MovementRules.Create(c,"crouch-test","auth-A",0,7);
                var start=s.Feet;
                M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=true,Direction=Vector3.forward},.3f,0,false);
                // Movement now accelerates from rest; crouch still reaches its configured cap.
                Check(s.Feet.z-start.z>.5f&&s.Feet.z-start.z<.66f&&s.Crouched&&Near(s.Velocity.z,c.CrouchSpeed),"crouch acceleration and speed cap");
                start=s.Feet;
                M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=true,Direction=Vector3.forward},.1f,0,false);
                Check(Near(s.Feet.z-start.z,c.CrouchSpeed*.1f),"steady crouch movement");
                c.EnterCrouchSeconds=.3f; s=M1MovementRules.Create(c,"crouch-test","auth-A",0,7);Step(true,.15f);
                Check(Near(s.Crouch.Progress,.5f),"editable duration");
                c.EnterCrouchSeconds=.15f;Step(true,.15f);Check(s.Crouched,"in-flight duration was changed");
                // Exercise the unchanged complete ball contact/damage pipeline, not just a HIGH boolean filter.
                bool Hit(float capsuleHeight,float ballY,M0dShotKind kind,bool damaging=true) {
                    var match=M0bMatchRules.Create("crouch-hit","auth-A",100);
                    M0bMatchRules.Reconcile(ref match,new[]{"auth-A","auth-B"},"auth-A",true);
                    M0bMatchRules.Debug(ref match,M0bDebugOperation.Phase,0,(int)M0bPhase.Playing,"auth-A",true,100);
                    DodgeDislodge.M3.M3Rules.Ensure(ref match,physics,0);
                    var body=match.Bodies.Body(1);body.Motion=M1MovementRules.Create(c,"crouch-hit","auth-B",1,7);
                    body.Motion.Feet=new Vector3(1,0,0);body.Motion.Height=capsuleHeight;
                    if(capsuleHeight==c.CrouchingHeight)body.Motion.Crouched=true;
                    match.Bodies.Set(1,body);
                    Check(M0dBallRules.Fire(ref match,balls,0,new Vector3(-2,0,0),Vector3.right,kind,true,0,1,0,0,0),"fire fixture");
                    match.Ball.Position=new Vector3(-2,ballY,0);match.Ball.Gravity=0;match.Ball.PostFloorDrag=0;match.Ball.CanDamage=damaging;
                    var target=new M0dTargetPose{Present=true,HasGeometry=true,Radius=c.Radius,Height=capsuleHeight,Before=new Vector3(1,capsuleHeight/2,0),After=new Vector3(1,capsuleHeight/2,0)};
                    M0dBallRules.Step(ref match,balls,.25f,default,target);
                    if(match.Ball.HitCount>0)Check(match.Right.Hp==2&&!match.Ball.CanDamage&&match.Ball.HitCount==1&&match.Bodies.Body(1).Phase==DodgeDislodge.M3.M3Phase.Ragdoll,"hit side effects/ragdoll/duplicate");
                    else Check(match.Right.Hp==3&&match.Bodies.Body(1).Phase==DodgeDislodge.M3.M3Phase.Playing,"damage or ragdoll without hit");
                    return match.Ball.HitCount==1;
                }
                Check(Hit(1.8f,1.6f,M0dShotKind.High),"standing HIGH");
                Check(Hit(1.7f,1.6f,M0dShotKind.High),"early entry HIGH");
                Check(!Hit(.8f,1.6f,M0dShotKind.High),"reference HIGH must pass above low capsule");
                Check(Hit(.8f,.6f,M0dShotKind.High),"fallen HIGH must hit fully crouched capsule");
                Check(!Hit(.8f,.6f,M0dShotKind.High,false),"spent HIGH must obey existing damage gate");
                Check(Hit(.8f,.45f,M0dShotKind.Low),"LOW must hit crouch");
                Check(!Hit(.9f,1.6f,M0dShotKind.High)&&Hit(1.7f,1.6f,M0dShotKind.High),"exit must use actual geometry");
                Debug.Log("[Crouch] PASS: entry/exit, early release/repress/spam, pause, configured captured timing, recovery round trip, jump/dash gates, crouch movement, HIGH geometry including fallen/spent HIGH, LOW and damage side effects. No HIGH immunity.");
            } finally {UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(balls);UnityEngine.Object.DestroyImmediate(physics);}
        }
    }
}
