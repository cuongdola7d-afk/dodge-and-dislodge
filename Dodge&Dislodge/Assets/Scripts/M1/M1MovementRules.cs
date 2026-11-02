using UnityEngine;
using Unity.Collections;
namespace DodgeDislodge.M1
{
    public static class M1MovementRules
    {
        public static bool Valid(M1MovementSnapshot s, string room, string id, ulong epoch)
            => s.Enabled && s.RoomId.ToString()==room && s.AuthenticationId.ToString()==id && s.Epoch==epoch
            && M0d.M0dBallRules.Finite(s.Feet) && M0d.M0dBallRules.Finite(s.Velocity) && M0d.M0dBallRules.Finite(s.Aim)
            && s.Aim.sqrMagnitude>0.99f && s.Aim.sqrMagnitude<1.01f
            && float.IsFinite(s.Height) && float.IsFinite(s.Radius) && s.Radius>0 && s.Height>=2*s.Radius
            && float.IsFinite(s.Stamina) && s.Stamina>=0 && float.IsFinite(s.DashCooldown) && s.DashCooldown>=0
            && float.IsFinite(s.JumpElapsed) && float.IsFinite(s.DashElapsed) && float.IsFinite(s.StaminaWait)
            && M1CrouchRules.Valid(s.Crouch)
            && !(s.Jumping && s.Dashing) && !(s.Grounded && s.Jumping)
            && !(s.Crouch.Progress>0 && (!s.Grounded || s.Jumping || s.Dashing));
        public static M1MovementSnapshot Create(M1MovementSettings c,string room,string id,int slot,ulong epoch)
            => new M1MovementSnapshot { Enabled=true,RoomId=new FixedString64Bytes(room),AuthenticationId=new FixedString64Bytes(id),
                Epoch=epoch,Revision=1,Grounded=true,Feet=Clamp(new Vector3(slot==0?-c.InitialSpawnX:c.InitialSpawnX,0,0),slot,c),Aim=Vector3.forward,
                Height=c.StandingHeight,Radius=c.Radius,Stamina=c.StaminaCapacity };
        public static Vector3 Clamp(Vector3 feet,int slot,M1MovementSettings c)
        {
            feet.x=Mathf.Clamp(feet.x,slot==0?-c.CourtHalfWidth+c.Radius:c.Radius,
                slot==0?-c.Radius:c.CourtHalfWidth-c.Radius);
            feet.z=Mathf.Clamp(feet.z,-c.CourtHalfDepth+c.Radius,c.CourtHalfDepth-c.Radius);
            return feet;
        }
        // Edges are supplied once; held keys never queue a jump/dash. Pure gameplay clock,
        // no Time.time/timeScale/global gravity; pause returns without even a revision change.
        public static void Step(ref M1MovementSnapshot s,M1MovementSettings c,M1MovementInput input,float dt,int slot,bool paused,DodgeDislodge.M4b.M4bSnapshot utilities=default,double game=0,DodgeDislodge.M4c.M4cSnapshot arena=default)
        {
            if (paused || !s.Enabled || dt<=0) return;
            // `game` is the current match clock at the caller. Preserve an accumulated cursor for pure/offline steps.
            double crouchStart=game>0?System.Math.Max(s.Crouch.SampleSeconds,System.Math.Max(0,game-dt)):s.Crouch.SampleSeconds;
            if(arena.Enabled&&s.Grounded&&!DodgeDislodge.M4c.M4cFloor.Support(arena,s.Feet))s.Grounded=false;
            var move=input.Direction;move.y=0;move=Vector3.ClampMagnitude(move,1);
            var aim=input.Aim;aim.y=0;
            if(aim.sqrMagnitude>0.001f){
                aim.Normalize();
                float turnSpeed=s.Grounded?c.FacingDegreesPerSecond:c.AirFacingDegreesPerSecond;
                s.Aim=input.Charging||input.ImmediateAim?aim:Vector3.RotateTowards(s.Aim,aim,Mathf.Max(1,turnSpeed)*Mathf.Deg2Rad*dt,0).normalized;
            }
            if (!input.Sprint) s.SprintExhausted=false;
            // Intent is checked BEFORE dash can cancel crouch. A release edge cannot bypass
            // an unfinished exit; jump retains its existing independent gate below.
            bool crouchBlocksDash=input.Crouch||s.Crouch.Held||s.Crouch.Phase!=M1CrouchPhase.Standing||s.Crouch.Progress>0;
            if (input.DashPressed && !crouchBlocksDash && s.Grounded && !s.Dashing && s.DashCooldown<=0 && !DodgeDislodge.M4b.M4bRules.InGlue(utilities,s.Feet,game))
            {
                M1CrouchRules.Cancel(ref s.Crouch,crouchStart);
                s.Dashing=true;s.Jumping=false;s.Sprinting=false;s.DashElapsed=0;
                s.DashDirection=move.sqrMagnitude>0.001f?move.normalized:s.Aim;
                s.DashDistance=c.DashDistance;s.DashSeconds=c.DashSeconds;s.DashCooldown=c.DashCooldown;
            }
            else if (input.JumpPressed && s.Grounded && !s.Dashing && !DodgeDislodge.M4b.M4bRules.JumpLocked(utilities,s,game))
            {
                M1CrouchRules.Cancel(ref s.Crouch,crouchStart);
                s.Jumping=true;s.Grounded=false;s.Sprinting=false;s.JumpElapsed=0;
                s.JumpHeight=c.JumpHeight;s.JumpSeconds=c.JumpSeconds;
            }
            float time=0;
            // Equal bounded steps avoid a tiny final remainder whose quantized displacement
            // could corrupt the velocity that is replicated and used on the next frame.
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt/Mathf.Max(.001f,c.MaxStep)));
            float fixedStep=dt/steps;
            for(int iteration=0;iteration<steps;iteration++)
            {
                float step=fixedStep;
                Vector3 before=s.Feet;
                bool dashStep=s.Dashing;
                s.DashCooldown=Mathf.Max(0,s.DashCooldown-step);
                s.Sprinting=false;
                float sprintTime=0;
                if (s.Dashing)
                {
                    float dashTime=Mathf.Min(step,Mathf.Max(0,s.DashSeconds-s.DashElapsed));
                    var target=s.Feet+s.DashDirection*(s.DashDistance/s.DashSeconds*dashTime);
                    float entry=DodgeDislodge.M4b.M4bRules.GlueEntry(utilities,s.Feet,target,game+time);
                    s.Feet=Vector3.Lerp(s.Feet,target,entry);
                    s.DashElapsed+=dashTime*entry;
                    if(entry<1){s.Dashing=false;}
                    if (s.DashElapsed>=s.DashSeconds-1e-6f)
                    {s.Dashing=false;s.DashElapsed=s.DashSeconds;s.Feet=DodgeDislodge.M4b.M4bRules.Walk(utilities,s.Feet,move*c.WalkSpeed*(step-dashTime),game+time,s.Grounded);}
                    M1CrouchRules.Step(ref s.Crouch,c,false,false,step,crouchStart+time);
                }
                else
                {
                    M1CrouchRules.Step(ref s.Crouch,c,input.Crouch,s.Grounded&&!s.Jumping,step,crouchStart+time);
                    bool crouchIntent=s.Grounded&&(s.Crouch.Held||s.Crouch.Phase!=M1CrouchPhase.Standing||s.Crouch.Progress>0);
                    bool chargeMove=s.Grounded&&!s.Jumping&&(input.Charging||(utilities.Enabled&&slot>=0&&slot<2&&utilities.Peer(slot).Charging));
                    bool slow=crouchIntent||chargeMove;
                    bool sprint=s.Grounded && !slow && input.Sprint && !s.SprintExhausted && move.sqrMagnitude>0.001f && s.Stamina>0;
                    sprintTime=sprint?Mathf.Min(step,s.Stamina):0;
                    float speed=sprintTime>0?Mathf.Lerp(slow?c.CrouchSpeed:c.WalkSpeed,c.SprintSpeed,sprintTime/step):(slow?c.CrouchSpeed:c.WalkSpeed);
                    var horizontal=new Vector3(s.Velocity.x,0,s.Velocity.z);
                    // Velocity is the actual replicated displacement, including glue. Convert
                    // it back to the controller speed before the existing segment integrator.
                    if(s.Grounded&&DodgeDislodge.M4b.M4bRules.InGlue(utilities,s.Feet,game+time)){
                        horizontal/=Mathf.Max(.01f,utilities.Parameters.GlueSlow);
                        horizontal=Vector3.ClampMagnitude(horizontal,speed);
                    }
                    // Preserve takeoff and release momentum; immediately cap only explicit
                    // crouch/charge restrictions, then converge quickly for other changes.
                    if(s.Grounded&&slow)horizontal=Vector3.ClampMagnitude(horizontal,speed);
                    bool accelerating=move.sqrMagnitude>.001f;
                    float seconds=accelerating?(s.Grounded?c.GroundAccelerationSeconds:c.AirAccelerationSeconds):(s.Grounded?c.GroundBrakeSeconds:c.AirBrakeSeconds);
                    float rate=(accelerating?speed:Mathf.Max(c.WalkSpeed,horizontal.magnitude))/Mathf.Max(.001f,seconds);
                    horizontal=Vector3.MoveTowards(horizontal,move*speed,rate*step);
                    s.Feet=DodgeDislodge.M4b.M4bRules.Walk(utilities,s.Feet,horizontal*step,game+time,s.Grounded);
                    s.Stamina=Mathf.Max(0,s.Stamina-sprintTime);
                    s.Sprinting=sprintTime>0 && s.Stamina>1e-6f;
                    if (sprint && s.Stamina<=1e-6f) {s.Stamina=0;s.SprintExhausted=true;}
                }
                if (sprintTime>0) s.StaminaWait=c.StaminaDelay;
                else
                {
                    float waiting=Mathf.Min(step,s.StaminaWait);
                    s.StaminaWait=Mathf.Max(0,s.StaminaWait-step);
                    s.Stamina=Mathf.Min(c.StaminaCapacity,s.Stamina+(step-waiting)*c.StaminaCapacity/c.StaminaRefillSeconds);
                }
                if (s.Jumping)
                {
                    s.JumpElapsed=Mathf.Min(s.JumpSeconds,s.JumpElapsed+step);
                    float t=s.JumpElapsed/s.JumpSeconds;
                    s.Feet.y=4*s.JumpHeight*t*(1-t);
                    if (s.JumpElapsed>=s.JumpSeconds-1e-6f) {s.Jumping=false;s.Grounded=DodgeDislodge.M4c.M4cFloor.Physical(arena,s.Feet);s.Feet.y=0;if(!s.Grounded)s.Velocity.y=-4*s.JumpHeight/s.JumpSeconds;}
                }
                else if(!arena.Enabled)s.Feet.y=0;
                else {
                    bool support=DodgeDislodge.M4c.M4cFloor.Support(arena,s.Feet);
                    if(s.Grounded&&!support)s.Grounded=false;
                    if(s.Grounded){s.Feet.y=0;s.Velocity.y=0;}
                    else {
                        float falling=s.Velocity.y-arena.Gravity*step;s.Feet.y+=falling*step;
                        if(before.y>=-1e-5f&&s.Feet.y<=0&&DodgeDislodge.M4c.M4cFloor.Physical(arena,s.Feet)){s.Feet.y=0;s.Grounded=true;}
                    }
                }
                if(!s.Grounded)M1CrouchRules.Cancel(ref s.Crouch,crouchStart+time+step);
                s.Height=Mathf.Lerp(c.StandingHeight,c.CrouchingHeight,s.Crouch.Progress);s.Radius=c.Radius;
                s.Feet=Clamp(s.Feet,slot,c);
                s.Velocity=(s.Feet-before)/step;
                if(dashStep&&!s.Dashing){s.Velocity.x=0;s.Velocity.z=0;}
                if(s.Grounded)s.Velocity.y=0;
                if (s.Jumping) s.Velocity.y=4*s.JumpHeight/s.JumpSeconds*(1-2*s.JumpElapsed/s.JumpSeconds);
                time+=step;
            }
            s.Revision++;
        }
    }
}
