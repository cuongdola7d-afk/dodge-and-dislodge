using System;
using System.Collections.Generic;
using System.IO;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M3;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class HighFlightChecks
    {
        static readonly List<string> Results=new List<string>();
        static void Check(bool ok,string message){if(!ok)throw new Exception("[HIGH] "+message);Results.Add("PASS "+message);}
        static bool Near(float a,float b,float tolerance=.0002f)=>Mathf.Abs(a-b)<tolerance;
        static M0bMatchSnapshot Copy(M0bMatchSnapshot m){
            using(var w=new FastBufferWriter(65536,Allocator.Temp)){w.WriteValueSafe(m);
                using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M0bMatchSnapshot copy);Check(copy.Equals(m),"full match serialization");return copy;}}
        }
        public static void Run()
        {
            Results.Clear();Directory.CreateDirectory(Evidence);
            var p=Physics;var move=Movement;
            Check(p.HighHeight-p.Radius>move.CrouchingHeight,"current config HIGH bottom clears full crouch (no immunity)");
            foreach(bool glove in new[]{false,true})foreach(float fraction in new[]{0f,.5f,1f})
            foreach(float distance in new[]{2f,10f})foreach(Vector3 aim in new[]{Vector3.right,new Vector3(1,0,.35f).normalized}){
                float full=glove?.5f:1f;var start=new Vector3(-5,0,-2);var feet=start+aim*distance;
                var m=Shot(fraction*full,start,aim,move.CrouchingHeight,feet,M0dShotKind.High,glove);
                float speed=Mathf.Lerp(m.Ball.Loop.MinimumSpeed,m.Ball.Loop.MaximumSpeed,fraction)*(glove?m.Ball.ShotSpeedMultiplier:1);
                Check(Near(m.Ball.LaunchSpeed,speed)&&Near(m.Ball.Position.y,p.HighHeight)&&m.Ball.Velocity.y==0,"charge/glove changes launch speed only "+fraction+"/"+glove);
                float time=(distance+.1f)/speed;var pose=Target(feet,move.CrouchingHeight);
                for(float t=0;t<time;t+=.01f){M0dBallRules.Step(ref m,p,Mathf.Min(.01f,time-t),default,pose);
                    Check(m.Ball.HoldsHighHeight&&Near(m.Ball.Position.y,p.HighHeight)&&m.Ball.Velocity.y==0,"level HIGH before wall");}
                Check(m.Right.Hp==3&&m.Ball.HitCount==0,"near/far straight/diagonal full crouch clears HIGH");
            }
            // Static geometry for entry and exit: identical capsule heights must give identical hits.
            foreach(float h in new[]{1.8f,1.7f,.9f,.8f}){
                var feet=new Vector3(1,0,0);var m=Shot(1,new Vector3(-2,0,0),Vector3.right,h,feet);
                M0dBallRules.Step(ref m,p,.2f,default,Target(feet,h));
                Check((m.Right.Hp==2)==(h>=1.7f),"standing/partial entry/exit real capsule height "+h);
                if(h>=1.7f){Check(m.Bodies.Right.Phase==M3Phase.Ragdoll&&m.Ball.HitCount==1&&!m.Ball.CanDamage,"one HP and ragdoll");
                    var consumed=m;M0dBallRules.Hit(ref m,1);Check(m.Equals(consumed),"spent attack cannot damage again");
                    Check(!m.Ball.HoldsHighHeight,"Free preserves physical capsule deflection");}
            }
            // Exact first-wall time, including the remaining substep; no accumulated hidden gravity.
            foreach(float outer in new[]{.25f,.02f,1f/60,1f/120}){
                var m=Shot(1,new Vector3(11,0,0),Vector3.right,.8f,new Vector3(-4,0,0));
                float first=(p.CourtHalfWidth-p.Radius-m.Ball.Position.x)/m.Ball.LaunchSpeed;
                float t=0;while(t<.25f-1e-6f){float dt=Mathf.Min(outer,.25f-t);M0dBallRules.Step(ref m,p,dt,default,default);t+=dt;}
                float falling=.25f-first;
                Check(m.Ball.WallBounces==1&&!m.Ball.HoldsHighHeight&&Near(m.Ball.Position.y,p.HighHeight-.5f*p.Gravity*falling*falling,.001f)
                    &&Near(m.Ball.Velocity.y,-p.Gravity*falling,.001f),"first wall remainder/gravity dt="+outer);
                var saved=Copy(m);saved.GameplayPaused=true;var held=saved.Ball;M0dBallRules.Step(ref saved,p,5,default,default);
                M0bMatchRules.TakeOver(ref saved,"B",true);Check(saved.Ball.Equals(held),"paused post-wall takeover unchanged");
                saved.GameplayPaused=false;M0dBallRules.Step(ref saved,p,.02f,default,default);
                Check(!saved.Ball.HoldsHighHeight&&saved.Ball.Position.y<held.Position.y,"restore does not re-enable HIGH hold");
            }
            var level=Shot(1,new Vector3(-5,0,0),Vector3.right,.8f,new Vector3(5,0,0));
            level=Copy(level);level.GameplayPaused=true;var levelBall=level.Ball;M0bMatchRules.TakeOver(ref level,"B",true);
            M0dBallRules.Step(ref level,p,10,default,default);Check(level.Ball.Equals(levelBall)&&level.Ball.HoldsHighHeight,"pre-wall pause/takeover preserves phase");
            level.GameplayPaused=false;M0dBallRules.Step(ref level,p,.1f,default,default);Check(level.Ball.HoldsHighHeight&&level.Ball.Velocity.y==0,"pre-wall resume stays horizontal");
            // Real wall, then gravity brings the still-HIGH ball down onto crouch.
            var target=new Vector3(-4,0,0);var fallen=Shot(1,new Vector3(5,0,0),Vector3.right,.8f,target);
            for(int i=0;i<250&&fallen.Right.Hp==3;i++)M0dBallRules.Step(ref fallen,p,.01f,default,Target(target,.8f));
            Check(fallen.Ball.WallBounces>=1&&fallen.Right.Hp==2&&fallen.Ball.Kind==M0dShotKind.High&&fallen.Bodies.Right.Phase==M3Phase.Ragdoll,"actual wall/fall HIGH hits crouch with one HP/ragdoll");
            Results.Add($"FALLEN impact={fallen.Bodies.Right.ImpactPosition:F6} vel={fallen.Bodies.Right.ImpactVelocity:F6} walls={fallen.Ball.WallBounces}");
            var above=Shot(1,new Vector3(10,0,0),Vector3.right,.8f,new Vector3(9,0,0));
            M0dBallRules.Step(ref above,p,.2f,default,Target(new Vector3(9,0,0),.8f));
            Check(above.Ball.WallBounces==1&&above.Right.Hp==3,"post-wall still above crouch does not force hit");
            var many=Shot(1,Vector3.zero,Vector3.right,.8f,Vector3.zero);many.Ball.Velocity=Vector3.right*400;
            M0dBallRules.Step(ref many,p,.2f,default,default);
            Check(many.Ball.WallBounces>=3&&many.Ball.Position.y<p.HighHeight&&!many.Ball.HoldsHighHeight,"many walls never restore height; high-speed sweep contained");
            Check(Mathf.Abs(many.Ball.Position.x)<=p.CourtHalfWidth-p.Radius+.001f,"no high-speed wall tunneling");
            foreach(bool before in new[]{true,false}){
                var feet=new Vector3(before?11:10,0,0);var m=Shot(1,new Vector3(before?9:11,0,0),Vector3.right,1.8f,feet);
                M0dBallRules.Step(ref m,p,.25f,default,Target(feet,1.8f));
                Check(m.Right.Hp==2&&m.Ball.HitCount==1&&(before?m.Ball.WallBounces==0:m.Ball.WallBounces>=1),"wall/player ordering same outer step "+before);
            }
            foreach(float charge in new[]{0f,.5f,1f}){
                var low=Shot(charge,new Vector3(-5,0,0),Vector3.right,.8f,new Vector3(5,0,0),M0dShotKind.Low);
                float y=low.Ball.Position.y;M0dBallRules.Step(ref low,p,.1f,default,default);
                Check(!low.Ball.HoldsHighHeight&&Near(low.Ball.Position.y,y-.5f*p.Gravity*.01f)&&Near(low.Ball.Velocity.y,-p.Gravity*.1f),"LOW immediate gravity charge="+charge);
            }
            var reset=many;Check(M0dBallRules.Reset(ref reset,0,0,3,reset.Ball.ShotId,reset.Ball.ResetGeneration),"reset accepted");
            Check(!reset.Ball.HoldsHighHeight,"absent has no high phase");
            Check(M0dBallRules.Fire(ref reset,p,0,Vector3.zero,Vector3.right,M0dShotKind.High,true,0,4,reset.Ball.ShotId,reset.Ball.ResetGeneration,0)
                &&reset.Ball.HoldsHighHeight&&reset.Ball.WallBounces==0,"new shot resets wall history");
            File.WriteAllLines(Path.Combine(Evidence,"regression.txt"),Results);
            Debug.Log("[HIGH] Regression PASS "+Results.Count+" assertions. "+Evidence);
        }
    }
}
