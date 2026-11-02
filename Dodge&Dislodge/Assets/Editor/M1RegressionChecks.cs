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
 public static class M1RegressionChecks
 {
  static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("[M1 regression] "+why);}
  static bool Near(float a,float b,float tolerance=0.002f)=>Mathf.Abs(a-b)<tolerance;
  static M1MovementSnapshot Fresh(M1MovementSettings c,int slot=0)=>M1MovementRules.Create(c,"m1-test",slot==0?"auth-A":"auth-B",slot,7);
  public static void Run()
  {
   var c=ScriptableObject.CreateInstance<M1MovementSettings>();
   try
   {
    var s=Fresh(c);s.Feet=new Vector3(-5,0,-5);var before=s.Feet;
    M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.forward},1,0,false);
    float walkDistance=Vector3.Distance(s.Feet,before);Check(walkDistance>4.2f&&walkDistance<4.51f&&Near(s.Velocity.magnitude,4.5f),"Walk reaches 4.5m/s after acceleration");
    s=Fresh(c);s.Feet=new Vector3(-8,0,-4);before=s.Feet;
    M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=new Vector3(1,0,1)},1,0,false);
    Debug.Log("[M1] AxisDistance="+walkDistance+" diagonal="+Vector3.Distance(s.Feet,before)+" speed="+s.Velocity.magnitude);
    Check(Near(Vector3.Distance(s.Feet,before),walkDistance)&&Near(s.Velocity.magnitude,4.5f),"Diagonal normalized");
    s=Fresh(c);before=s.Feet;M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.forward,Sprint=true},0.1f,0,false);
    Check(Vector3.Distance(s.Feet,before)>.3f&&Vector3.Distance(s.Feet,before)<.45f&&Near(s.Velocity.magnitude,7f)&&Near(s.Stamina,2.9f),"Sprint acceleration/top speed/drain");
    M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.forward,Sprint=true},2.9f,0,false);
    Check(Near(s.Stamina,0)&&s.SprintExhausted,"3s stamina exhaustion");
    M1MovementRules.Step(ref s,c,default,0.99f,0,false);Check(Near(s.Stamina,0),"Refill delay");
    M1MovementRules.Step(ref s,c,default,6.01f,0,false);Check(Near(s.Stamina,3),"Full refill after delay +6s");
    s=Fresh(c);M1MovementRules.Step(ref s,c,new M1MovementInput{Sprint=true},1,0,false);Check(Near(s.Stamina,3)&&!s.Sprinting,"Idle Shift drains");
    s=Fresh(c);before=s.Feet;M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.forward,Crouch=true,Sprint=true},1,0,false);
    Check(Near(s.Height,0.8f)&&s.Feet.y==0&&Vector3.Distance(s.Feet,before)>2f&&Near(s.Velocity.magnitude,2.2f)&&!s.Sprinting&&s.CanThrow,"Crouch priority, feet, speed, throw");
    M1MovementRules.Step(ref s,c,default,0.01f,0,false);Check(s.Crouch.Phase==M1CrouchPhase.ExitingCrouch&&s.Height>0.8f&&s.Height<1.8f&&s.Feet.y==0,"Exit crouch starts from current height without moving feet");
    M1MovementRules.Step(ref s,c,default,c.ExitCrouchSeconds,0,false);Check(Near(s.Height,1.8f),"Exit crouch finishes standing");
    s=Fresh(c);M1MovementRules.Step(ref s,c,new M1MovementInput{JumpPressed=true,Crouch=true,Sprint=true},0.5f,0,false);
    Check(Near(s.Feet.y,1.4f)&&s.Jumping&&!s.Crouched&&!s.CanThrow,"Jump apex and action restrictions");
    var held=s;M1MovementRules.Step(ref s,c,new M1MovementInput{DashPressed=true,JumpPressed=true},3,0,true);Check(s.Equals(held),"Paused motion/timers/revision changed");
    M1MovementRules.Step(ref s,c,new M1MovementInput{JumpPressed=true,DashPressed=true},0.25f,0,false);
    Check(Near(s.JumpElapsed,0.75f)&&!s.Dashing,"Midair double jump/dash");
    M1MovementRules.Step(ref s,c,default,0.25f,0,false);Check(s.Grounded&&!s.Jumping&&s.Feet.y==0&&s.Velocity.y==0,"1s landing");
    M1MovementRules.Step(ref s,c,default,1,0,false);Check(s.Grounded&&!s.Jumping,"Held jump retriggered");
    s=Fresh(c);s.Feet=new Vector3(-7,0,0);before=s.Feet;
    M1MovementRules.Step(ref s,c,new M1MovementInput{DashPressed=true,JumpPressed=true,Direction=Vector3.right},0.075f,0,false);
    Check(s.Dashing&&!s.Jumping&&!s.CanThrow&&Near(Vector3.Distance(s.Feet,before),1.25f),"Dash priority/distance/throw");
    held=s;M1MovementRules.Step(ref s,c,default,10,0,true);Check(s.Equals(held),"Dash pause changed cooldown/stamina");
    M1MovementRules.Step(ref s,c,default,0.075f,0,false);
    Check(!s.Dashing&&Near(Vector3.Distance(s.Feet,before),2.5f)&&Near(s.DashCooldown,2.85f),"Dash exact 2.5m / .15s");
    M1MovementRules.Step(ref s,c,new M1MovementInput{DashPressed=true},0.1f,0,false);Check(!s.Dashing,"Cooldown ignored");
    M1MovementRules.Step(ref s,c,default,2.75f,0,false);Check(Near(s.DashCooldown,0),"3s dash cooldown");
    s=Fresh(c);s.Aim=Vector3.forward;before=s.Feet;M1MovementRules.Step(ref s,c,new M1MovementInput{DashPressed=true},0.15f,0,false);
    Check(Near(s.Feet.z-before.z,2.5f),"No movement dash uses aim");
    foreach(int slot in new[]{0,1})
    {
     s=Fresh(c,slot);s.Feet=new Vector3(slot==0?-0.4f:0.4f,0,5.6f);
     M1MovementRules.Step(ref s,c,new M1MovementInput{DashPressed=true,Direction=new Vector3(slot==0?1:-1,0,1)},0.15f,slot,false);
     Check((slot==0?s.Feet.x<=-0.35f:s.Feet.x>=0.35f)&&s.Feet.z<=5.65f,"Dash crossed slot/boundary");
     M1MovementRules.Step(ref s,c,new M1MovementInput{JumpPressed=true,Direction=new Vector3(slot==0?1:-1,0,1)},0.5f,slot,false);
     Check((slot==0?s.Feet.x<=-0.35f:s.Feet.x>=0.35f)&&s.Feet.z<=5.65f,"Jump crossed slot/boundary");
    }
    Check(M1MovementRules.Valid(held,"m1-test","auth-A",7)&&!M1MovementRules.Valid(held,"other","auth-A",7)&&!M1MovementRules.Valid(held,"m1-test","auth-B",7)&&!M1MovementRules.Valid(held,"m1-test","auth-A",8),"Auth/room/epoch scope");
    var recovery=new M0cRecoverySnapshot{RoomId=held.RoomId,Epoch=8,Revision=12,Armed=true,Stage=M0cRecoveryStage.Reconnecting,Deadline=115,
       Left=new M0cPeerLease{Motion=held,Position=held.Feet,HasPose=true},Right=new M0cPeerLease{Motion=Fresh(c,1)},WinnerSlot=-1};
    using(var w=new FastBufferWriter(4096,Allocator.Temp))
    {w.WriteValueSafe(recovery);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0cRecoverySnapshot copy);Check(copy.Equals(recovery)&&copy.Left.Motion.Equals(held),"Full recovery motion serialization");}}
    var takeover=recovery;M0cRecoveryRules.Tick(ref takeover,101,true);Check(takeover.Deadline==115&&takeover.Left.Motion.Equals(held),"Takeover reset held action or deadline");
    Geometry();
    var camera=new GameObject("M1 camera fixture").AddComponent<Camera>();
    try{
     camera.orthographic=true;camera.transform.SetPositionAndRotation(new Vector3(0,23.5f,-20/Mathf.Tan(60*Mathf.Deg2Rad)),Quaternion.Euler(60,0,0));
     foreach(float aspect in new[]{16f/9,4f/3,0.5f})
     {camera.aspect=aspect;camera.orthographicSize=M1Prototype.FrameSize(aspect,10,6,7,0.8f);
      foreach(float x in new[]{-10f,10f})foreach(float z in new[]{-6f,6f})foreach(float y in new[]{0f,7f})
      {var p=camera.WorldToViewportPoint(new Vector3(x,y,z));Check(p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1&&p.z>0,"Camera court + jump/ball volume clipped");}}
    }finally{UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    Debug.Log("[M1] Core PASS: walk/diagonal/sprint/drain/refill, crouch feet/geometry, 1.4m/1s jump edges, 2.5m/.15s dash/3s cooldown, both half bounds, throw action gates, full recovery serialization/scope/pause/takeover, moving capsule sweep and 16:9/4:3/portrait camera.");
   }finally{UnityEngine.Object.DestroyImmediate(c);}
  }
  static void Geometry()
  {
   var settings=ScriptableObject.CreateInstance<M0dBallSettings>();settings.CapsuleRadius=0.35f;settings.CapsuleHeight=1.8f;
   try
   {
    bool Hit(float height,float feet,float ballHeight,bool moving=false)
    {
     var m=M0bMatchRules.Create("geometry","auth-A",100);M0bMatchRules.Reconcile(ref m,new[]{"auth-A","auth-B"},"auth-A",true);
     M0bMatchRules.Debug(ref m,M0bDebugOperation.Phase,0,(int)M0bPhase.Playing,"auth-A",true,100);
     Check(M0dBallRules.Fire(ref m,settings,0,new Vector3(-2,0,0),Vector3.right,M0dShotKind.High,true,0,1,0,0,0),"Fixture fire");
     m.Ball.Position=new Vector3(-2,ballHeight,0);m.Ball.Gravity=0;m.Ball.PostFloorDrag=0;
     var target=new M0dTargetPose{Present=true,HasGeometry=true,Radius=0.35f,Height=height,
       Before=new Vector3(1,feet+height/2,moving?-1.25f:0),After=new Vector3(1,feet+height/2,moving?1.25f:0)};
     M0dBallRules.Step(ref m,settings,0.25f,default,target);
     Check(m.Ball.HitCount<=1&&m.Right.Hp>=2,"Duplicate moving/standing hit");
     return m.Ball.HitCount==1;
    }
    Check(Hit(1.8f,0,1.6f),"Standing high should hit");
    Check(!Hit(0.8f,0,1.6f),"High grazed crouch");
    Check(Hit(0.8f,0,0.45f),"Low should hit crouch");
    Check(!Hit(1.8f,1.4f,0.45f),"Low hit airborne capsule");
    Check(Hit(1.8f,1.4f,1.6f),"Jump added invulnerability");
    // Independent exact relative sweep for a dash crossing a 22m/s path:
    Check(M0dBallRules.SweepCapsule(new Vector3(-1.3f,0.45f,0),new Vector3(3.3f,0,-2.5f),
      new Vector3(0.35f,0.9f,-1.25f),0.35f,1.8f,0.15f,out var t,out _)&&t>=0&&t<=1,"Dash continuous relative sweep missed");
   }finally{UnityEngine.Object.DestroyImmediate(settings);}
  }
 }
}
