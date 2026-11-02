using System;
using System.Collections.Generic;
using System.IO;
using DodgeDislodge.M0b;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class AirShrinkChecks
    {
        static void Check(bool ok,string why){if(!ok)throw new Exception("[Air/shrink pure] "+why);}
        static M1MovementSnapshot Air(M1MovementSettings c,float elapsed=.04f)
        {var s=M1MovementRules.Create(c,"air-check","A",0,1);s.Feet=new Vector3(-7,1,0);s.Velocity=Vector3.right*c.WalkSpeed;s.Aim=Vector3.right;s.Jumping=true;s.Grounded=false;s.JumpHeight=c.JumpHeight;s.JumpSeconds=c.JumpSeconds;s.JumpElapsed=elapsed;return s;}
        static void Step(ref M1MovementSnapshot s,M1MovementSettings c,Vector3 direction,float dt=.001f)
        {M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=direction,Aim=M1CameraControls.Facing(s.Aim,direction,false,false)},dt,0,false);}
        static string Measure(M1MovementSettings c,string name,float elapsed,Vector3 direction)
        {
            var s=Air(c,elapsed);int settled=-1,facing=-1;float initial=s.Velocity.magnitude;
            for(int i=1;i<=240;i++)
            {
                Step(ref s,c,direction);
                var flat=new Vector3(s.Velocity.x,0,s.Velocity.z);
                if(settled<0&&(direction==Vector3.zero?flat.magnitude<.02f:Vector3.Distance(flat,direction.normalized*c.WalkSpeed)<.05f))settled=i;
                if(facing<0&&direction!=Vector3.zero&&Vector3.Angle(s.Aim,direction)<1)facing=i;
                Check(flat.magnitude<=initial+.002f,"direction changes cannot add speed");
            }
            return $"{name}: inputAt=0; target={direction}; horizontalSettledMs={settled}; facingWithin1DegreeMs={facing}; phaseAtInput={elapsed/c.JumpSeconds:F3}";
        }
        public static void Run()
        {
            var config=AssetDatabase.LoadAssetAtPath<M1MovementSettings>("Assets/M4c/MovementSettings.asset");var c=UnityEngine.Object.Instantiate(config);
            try
            {
                Check(c.JumpSeconds==.58f&&c.JumpHeight==1.4f&&c.WalkSpeed==4.5f&&c.SprintSpeed==7,"approved dimensions, jump and max speeds unchanged");
                var rows=new List<string>();
                foreach(bool before in new[]{true,false})
                {
                    c.AirAccelerationSeconds=before ? .10f : config.AirAccelerationSeconds;c.AirBrakeSeconds=before ? .055f : config.AirBrakeSeconds;c.AirFacingDegreesPerSecond=before ? 1080 : config.AirFacingDegreesPerSecond;
                    foreach(float elapsed in new[]{.04f,.31f})foreach(var pair in new[]{("90",Vector3.forward),("180",Vector3.left),("release",Vector3.zero)})
                        rows.Add(Measure(c,(before?"Before":"After")+"_"+pair.Item1,elapsed,pair.Item2));
                }
                var s=Air(c);Step(ref s,c,Vector3.forward,.008f);Check(s.Velocity.z>.60f&&s.Velocity.x<4,"air responds in first 8 ms simulation step");
                s=Air(c);Step(ref s,c,Vector3.left,.09f);Check(s.Velocity.x< -4.4f,"180 degree reversal completes within 90 ms from walk speed");
                Step(ref s,c,Vector3.zero,.035f);Check(new Vector2(s.Velocity.x,s.Velocity.z).magnitude<.02f,"air release brakes within 35 ms");
                s=Air(c);Step(ref s,c,new Vector3(1,0,1),.1f);Check(Mathf.Abs(new Vector2(s.Velocity.x,s.Velocity.z).magnitude-4.5f)<.01f,"air diagonal normalized");
                s=Air(c);M1MovementRules.Step(ref s,c,new M1MovementInput{Direction=Vector3.left,Aim=Vector3.forward,Charging=true},.001f,0,false);Check(Vector3.Angle(s.Aim,Vector3.forward)<.01f,"charge still uses immediate aim rather than smoothed movement-facing");
                s=Air(c,.579f);s.Velocity=Vector3.forward*4.5f;Step(ref s,c,Vector3.forward,.002f);Check(s.Grounded&&!s.Jumping&&Mathf.Abs(s.Velocity.z-4.5f)<.01f,"landing does not zero horizontal velocity or wait for animation");
                for(int jump=0;jump<5;jump++)
                {
                    M1MovementRules.Step(ref s,c,new M1MovementInput{JumpPressed=true,Direction=Vector3.forward,Aim=Vector3.forward},.001f,0,false);
                    for(int i=0;i<580;i++){Step(ref s,c,i<280?Vector3.forward:new Vector3(-1,0,1));Check(new Vector2(s.Velocity.x,s.Velocity.z).magnitude<=4.51f,"repeated jumping adds no speed");}
                    Check(s.Grounded&&!s.Jumping,"repeated jump returns to ground");
                }
                var observer=new M1ShrinkDamageObserver();var m=M0bMatchRules.Create("shrink-flash","A",0);m.Round=1;m.Loop.MatchGeneration=1;m.Arena.Enabled=true;m.Arena.Round=1;m.Arena.MatchGeneration=1;m.Left.AuthenticationId="A";m.Left.Hp=3;m.Arena.LeftDamageCount=7;
                Check(!observer.Observe(m,0,1),"late join with historic shrink counter is silent");
                m.Left.Hp=2;m.Ball.HitCount++;Check(!observer.Observe(m,0,1),"ball hit/HP loss is not shrink");
                m.Arena.LeftDamageCount++;Check(observer.Observe(m,0,1)&&!observer.Observe(m,0,1),"one confirmed shrink counter increment produces one pulse");
                m.WriterAuthenticationId="B";Check(!observer.Observe(m,0,1),"authority takeover does not replay damage");
                m.Arena.LeftDamageCount--;Check(!observer.Observe(m,0,1),"rollback cannot restart a pulse");m.Arena.LeftDamageCount++;Check(!observer.Observe(m,0,1),"replayed reconciled counter remains silent");
                m.Left.Hp=3;Check(!observer.Observe(m,0,1),"heal does not trigger flash");
                Check(!observer.Observe(m,0,2),"new body baselines old damage");
                m.Round++;m.Arena.Round++;m.Arena.LeftDamageCount=0;Check(!observer.Observe(m,0,2),"new round clears old counter");
                m.Arena.RightDamageCount=1;Check(!observer.Observe(m,1,2),"switching character slot baselines new counter");m.Arena.RightDamageCount++;Check(observer.Observe(m,1,2),"right player has independent shrink counter");
                Check(M1ShrinkDamageFlash.Envelope(0)==0&&M1ShrinkDamageFlash.Envelope(.018f)>.999f&&M1ShrinkDamageFlash.Envelope(.18f)==0,"flash attacks quickly and ends at 0.18 seconds");
                Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"air_before_after.txt"),rows);
                Debug.Log("AIR_SHRINK_PURE_PASS\n"+string.Join("\n",rows));
            }
            finally{UnityEngine.Object.DestroyImmediate(c);}
        }
    }
}
