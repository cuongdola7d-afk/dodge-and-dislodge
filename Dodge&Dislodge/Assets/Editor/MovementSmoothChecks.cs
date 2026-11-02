using System;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using DodgeDislodge.M4b;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class MovementSmoothChecks
    {
        static void Check(bool condition,string why){if(!condition)throw new Exception("[Movement smooth] "+why);}
        static M1MovementSnapshot Fresh(M1MovementSettings c){var s=M1MovementRules.Create(c,"smooth","A",0,1);s.Feet=new Vector3(-6,0,0);return s;}
        static void Step(ref M1MovementSnapshot s,M1MovementSettings c,Vector3 direction,float seconds,bool sprint=false,bool crouch=false,bool jump=false,bool charge=false,M4bSnapshot utility=default)
        {M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=direction,Aim=direction.sqrMagnitude>.001f?direction:s.Aim,Sprint=sprint,Crouch=crouch,JumpPressed=jump,Charging=charge},seconds,0,false,utility);}
        public static void Run()
        {
            var c=ScriptableObject.CreateInstance<M1MovementSettings>();c.JumpSeconds=.58f;
            try
            {
                var s=Fresh(c);Step(ref s,c,Vector3.right,.05f);Check(s.Velocity.x>1.9f&&s.Velocity.x<2.7f,"ground start responds during first 50 ms");
                Step(ref s,c,Vector3.right,.05f);Check(Mathf.Abs(s.Velocity.x-c.WalkSpeed)<.02f,"ground reaches walk speed at 100 ms");
                var axis=s;var d=Fresh(c);Step(ref d,c,new Vector3(1,0,1),.1f);Check(Mathf.Abs(d.Velocity.magnitude-axis.Velocity.magnitude)<.02f,"diagonal normalized");
                Step(ref s,c,Vector3.zero,.07f);Check(new Vector2(s.Velocity.x,s.Velocity.z).magnitude<.02f,"walk release stops within 70 ms");
                s=Fresh(c);Step(ref s,c,Vector3.right,.2f);Step(ref s,c,Vector3.forward,.025f);Check(s.Velocity.x>0&&s.Velocity.z>0,"90 degree velocity changes continuously");
                s=Fresh(c);Step(ref s,c,Vector3.right,.2f);Step(ref s,c,Vector3.left,.025f);Check(s.Velocity.x>0&&s.Velocity.x<c.WalkSpeed,"180 degree reversal has no instant velocity flip");
                Step(ref s,c,Vector3.left,.19f);Check(s.Velocity.x<-.99f*c.WalkSpeed,"180 reversal completes promptly");
                s=Fresh(c);Step(ref s,c,Vector3.right,.2f,true);Check(Mathf.Abs(s.Velocity.magnitude-c.SprintSpeed)<.02f,"sprint max unchanged");
                Step(ref s,c,Vector3.right,.01f,true,true);Check(s.Velocity.magnitude<=c.CrouchSpeed+.02f,"crouch immediately caps residual speed");
                s=Fresh(c);Step(ref s,c,Vector3.right,.2f,true);Step(ref s,c,Vector3.right,.008f,jump:true);Check(s.Jumping&&s.Velocity.x>6,"takeoff keeps horizontal momentum");
                Step(ref s,c,Vector3.left,.04f);Check(s.Velocity.x>0,"air reversal is not instantaneous");
                Step(ref s,c,Vector3.zero,.10f);Check(Mathf.Abs(s.Velocity.x)<.05f,"air release stops promptly");
                s=Fresh(c);Step(ref s,c,Vector3.zero,.29f,jump:true);Check(s.Jumping&&Mathf.Abs(s.Feet.y-c.JumpHeight)<.01f,"jump apex remains 1.4 m at 0.29 s");
                Step(ref s,c,Vector3.forward,.29f);Check(s.Grounded&&!s.Jumping&&Mathf.Abs(s.Feet.y)<.001f&&s.Velocity.z>4.4f,"landing at 0.58 s preserves held horizontal input");
                var frozen=s;M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.left},1,0,true);Check(s.Equals(frozen),"pause freezes all movement state");
                s=Fresh(c);s.Feet=new Vector3(-c.Radius,0,0);Step(ref s,c,Vector3.right,.2f);Check(Mathf.Abs(s.Velocity.x)<.01f&&s.Feet.x<=-c.Radius,"wall clamp removes blocked velocity");
                s=Fresh(c);s.Aim=Vector3.forward;Step(ref s,c,Vector3.right,.025f);Check(Vector3.Angle(s.Aim,Vector3.right)>30&&Vector3.Angle(s.Aim,Vector3.forward)>1,"unheld facing turns smoothly");
                var last=s.Aim;Step(ref s,c,Vector3.zero,.1f);Check(Vector3.Angle(s.Aim,last)<.01f,"release keeps last facing");
                s=Fresh(c);Step(ref s,c,Vector3.right,.01f,charge:true);Check(Vector3.Angle(s.Aim,Vector3.right)<.01f&&s.Velocity.magnitude<=c.CrouchSpeed+.02f,"charge aim remains immediate and slow");
                var u=new M4bSnapshot{Enabled=true};u.Parameters.GlueRadius=2;u.Parameters.GlueSlow=.5f;u.Parameters.HalfWidth=10;u.Parameters.HalfDepth=6;
                u.SetZone(0,new M4bZone{Id=1,Center=new Vector3(-6,0,0),Released=true,ExpiresAt=10});s=Fresh(c);
                Step(ref s,c,Vector3.forward,.25f,utility:u);Check(Mathf.Abs(s.Velocity.z-c.WalkSpeed*.5f)<.03f,"glue remains half-speed without repeated velocity scaling");
                M3Rules.CancelActions(ref s);Check(s.Velocity==Vector3.zero,"new ragdoll/recovery body clears momentum");
                M1RegressionChecks.Run();Debug.Log("MOVEMENT_SMOOTH_PURE_PASS");
            }
            finally{UnityEngine.Object.DestroyImmediate(c);}
        }
    }
}
