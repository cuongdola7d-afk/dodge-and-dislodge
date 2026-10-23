using System;
using System.IO;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
using UnityEditor;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class HighFlightChecks
    {
        public static string Evidence => Path.GetFullPath(DodgeDislodge.M0a.M0aLocalSettings.Argument(
            Environment.GetCommandLineArgs(),"-dd-male-evidence",
            Path.Combine(Application.dataPath,"../../_art_staging/HighFlight_v001")));
        public static M0dBallSettings Physics => AssetDatabase.LoadAssetAtPath<M0dBallSettings>("Assets/M4c/BallSettings.asset");
        public static M1MovementSettings Movement => AssetDatabase.LoadAssetAtPath<M1MovementSettings>("Assets/M4c/MovementSettings.asset");
        public static M0bMatchSnapshot Shot(float charge, Vector3 from, Vector3 aim, float height,
            Vector3 target, M0dShotKind kind = M0dShotKind.High, bool glove = false, float crouch = 0)
        {
            var m=M0bMatchRules.Create("high-flight","A",100);
            M0bMatchRules.Reconcile(ref m,new[]{"A","B"},"A",true);
            M0bMatchRules.Debug(ref m,M0bDebugOperation.Phase,0,(int)M0bPhase.Playing,"A",true,100);
            var bodySettings=ScriptableObject.CreateInstance<M3Settings>();
            M3Rules.Ensure(ref m,bodySettings,0);UnityEngine.Object.DestroyImmediate(bodySettings);
            var body=m.Bodies.Right;body.Motion=M1MovementRules.Create(Movement,"high-flight","B",1,0);
            body.Motion.Feet=target;body.Motion.Height=height;
            body.Motion.Crouched=height==Movement.CrouchingHeight;m.Bodies.Right=body;
            M2BallRules.Initialize(ref m,AssetDatabase.LoadAssetAtPath<M2BallSettings>("Assets/M2/BallLoopSettings.asset"),Physics,0,0);
            var motion=M1MovementRules.Create(Movement,"high-flight","A",0,0);
            motion.Feet=m.Ball.Position;motion.Feet.y=0;
            if(!M2BallRules.Pickup(ref m,0,motion.Feet,0,1,m.Ball.ShotId,m.Ball.ResetGeneration,0))throw new Exception("fixture pickup");
            motion.Feet=from;
            if(crouch>0){motion.Crouch.EnterSeconds=Movement.EnterCrouchSeconds;motion.Crouch.Progress=crouch;motion.Crouch.Held=true;motion.Crouch.Phase=crouch>=1?M1CrouchPhase.Crouched:M1CrouchPhase.EnteringCrouch;}
            if(glove){var c=AssetDatabase.LoadAssetAtPath<DodgeDislodge.M4b.M4bSettings>("Assets/M4b/UtilitySettings.asset");
                m.Utilities.Enabled=true;m.Utilities.Parameters=c.Capture(Physics.CourtHalfWidth,Physics.CourtHalfDepth);m.Utilities.Left.Glove=true;}
            if(!M2BallRules.Throw(ref m,Physics,0,motion,aim,kind,charge,0,2,m.Ball.ShotId,m.Ball.ResetGeneration,0))throw new Exception("fixture throw");
            return m;
        }
        public static M0dTargetPose Target(Vector3 feet,float height) => new M0dTargetPose {
            Present=true,HasGeometry=true,Height=height,Radius=Movement.Radius,
            Before=feet+Vector3.up*height*.5f,After=feet+Vector3.up*height*.5f };
        // Historical diagnostic, deliberately requires the pre-fix rules. Current behavior
        // is verified by Run; preserve before.txt rather than overwriting it after the fix.
        public static void ReproduceBeforeFix()
        {
            Directory.CreateDirectory(Evidence);
            var feet=new Vector3(5,0,0);var m=Shot(1,new Vector3(-5,0,0),Vector3.right,.8f,feet);
            var pose=Target(feet,.8f);var original=m;
            for(int i=0;i<1000&&m.Ball.HitCount==0;i++)M0dBallRules.Step(ref m,Physics,.001f,default,pose);
            if(m.Ball.HitCount!=1||m.Ball.WallBounces!=0)throw new Exception("Expected pre-fix max HIGH crouch hit before wall");
            var b=m.Bodies.Right;
            string text=$"PRE-FIX native rules reproduction\ncharge=1s launch={original.Ball.LaunchSpeed:R}\n"+
                $"origin={original.Ball.Position:F6} targetFeet={feet:F6}\nimpact={b.ImpactPosition:F6} velocity={b.ImpactVelocity:F6} t={b.HitAt:R}\n"+
                $"walls={m.Ball.WallBounces} floor={m.Ball.HasTouchedFloor} capsuleHeight={pose.Height} radius={pose.Radius} crouchProgress={original.Bodies.Right.Motion.Crouch.Progress}\n"+
                $"HP={original.Right.Hp}->{m.Right.Hp} ragdoll={b.Phase} shotKind={m.Ball.Kind}\n";
            File.WriteAllText(Path.Combine(Evidence,"before.txt"),text);Debug.Log(text);
        }
    }
}
