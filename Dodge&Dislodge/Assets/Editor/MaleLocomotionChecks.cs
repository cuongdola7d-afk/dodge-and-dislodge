using System;
using System.Collections.Generic;
using System.IO;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class MaleLocomotionChecks
    {
        public static string Folder=>M1MaleIntegrationTools.Evidence;
        static readonly List<string> results=new List<string>();
        static void Check(bool ok,string why){if(!ok)throw new Exception("[Locomotion] "+why);results.Add("PASS "+why);}
        public static void Run(){
            results.Clear();Directory.CreateDirectory(Folder);
            var c=AssetDatabase.LoadAssetAtPath<M1MovementSettings>("Assets/M4c/MovementSettings.asset");
            Check(c.WalkSpeed==4.5f&&c.SprintSpeed==7&&c.CrouchSpeed==2.2f,"original speeds retained; crouch slower than walk");
            Check(Mathf.Abs(c.JumpSeconds-.7f)<.0001f&&c.JumpHeight==1.4f,"trial jump .7 s / original 1.4 m");
            M1MovementSnapshot Fresh()=>M1MovementRules.Create(c,"locomotion","A",0,0);
            foreach(float progress in new[]{0f,.25f,1f})foreach(bool ctrl in new[]{false,true}){
                var s=Fresh();if(progress>0)M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=true},c.EnterCrouchSeconds*progress,0,false);
                var before=s;M1MovementRules.Step(ref s,c,new M1MovementInput{Crouch=ctrl,DashPressed=true,Sprint=true,Direction=Vector3.forward},.01f,0,false);
                bool blocked=progress>0||ctrl;Check(s.Dashing!=blocked,"dash intent/progress gate "+progress+"/"+ctrl);
                if(blocked)Check(!s.Sprinting&&s.DashCooldown==0,"blocked dash consumes no cooldown and cannot sprint");
            }
            var exit=Fresh();M1MovementRules.Step(ref exit,c,new M1MovementInput{Crouch=true},.15f,0,false);
            for(int i=0;i<12;i++){bool held=i%2==0;M1MovementRules.Step(ref exit,c,new M1MovementInput{Crouch=held,DashPressed=true,Sprint=true,Direction=Vector3.forward},.005f,0,false);Check(!exit.Dashing&&!exit.Sprinting,"Ctrl rapid release/repress gate");}
            M1MovementRules.Step(ref exit,c,default,.2f,0,false);Check(exit.Crouch.Phase==M1CrouchPhase.Standing,"exit fully standing");
            M1MovementRules.Step(ref exit,c,new M1MovementInput{DashPressed=true,Direction=Vector3.forward},.01f,0,false);Check(exit.Dashing,"dash allowed after full exit");
            var dash=Fresh();M1MovementRules.Step(ref dash,c,new M1MovementInput{DashPressed=true,Direction=Vector3.forward},.05f,0,false);
            M1MovementRules.Step(ref dash,c,new M1MovementInput{Crouch=true},.05f,0,false);Check(dash.Dashing&&dash.Crouch.Progress==0,"Ctrl does not cancel active dash");
            var jump=Fresh();M1MovementRules.Step(ref jump,c,new M1MovementInput{Crouch=true},.15f,0,false);
            M1MovementRules.Step(ref jump,c,new M1MovementInput{Crouch=true,JumpPressed=true,Direction=Vector3.forward},.35f,0,false);
            Check(jump.Jumping&&jump.Crouch.Progress==0&&Mathf.Abs(jump.Feet.y-1.4f)<.0001f,"jump still allowed from crouch; apex .35s");
            var frozen=jump;M1MovementRules.Step(ref jump,c,default,3,0,true);Check(jump.Equals(frozen),"pause freezes jump gameplay");
            using(var w=new FastBufferWriter(4096,Allocator.Temp)){w.WriteValueSafe(jump);using(var r=new FastBufferReader(w,Allocator.Temp)){r.ReadValueSafe(out M1MovementSnapshot copy);Check(copy.Equals(jump),"jump snapshot roundtrip");jump=copy;}}
            M1MovementRules.Step(ref jump,c,new M1MovementInput{Direction=Vector3.forward},.35f,0,false);
            Check(jump.Grounded&&!jump.Jumping&&Mathf.Abs(jump.Feet.z-3.15f)<.001f,".7s landing / 3.15m horizontal at walk speed; no compensation");
            float lowClearFraction=Mathf.Sqrt(1-.6f/c.JumpHeight);
            results.Add($"LOW reference center y=.45 r=.15: clear window {lowClearFraction*.7f:F6}s (old {lowClearFraction:F6}s), aligned stationary ball; real LOW trajectory remains physical.");
            // Dash flags do not alter the capsule sweep or damage rules.
            Check(M0dBallRules.SweepCapsule(new Vector3(-1,.45f,0),Vector3.right*2,new Vector3(0,.9f,0),.35f,1.8f,.15f,out _,out _),"LOW sweep intersects standing/dash capsule");
            File.WriteAllLines(Path.Combine(Folder,"locomotion_gameplay_checks.txt"),results);
            M1RegressionChecks.Run();M1CrouchRegressionChecks.Run();M4bRegressionChecks.Run();HighFlightChecks.Run();
            Debug.Log("[Locomotion] gameplay gates, jump and prior HIGH regressions PASS");
        }
    }
}
