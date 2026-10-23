using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M1;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static async Task ExpressionGripAudit(){
   M1ToyLook.SetTrial(true,true);capture.RecordFrames=false;
   var lines=new List<string>{"Same gameplay source, same pose setup; values are metres. Frame audit sampled after presentation."};
   foreach(int scenario in new[]{0,1,2,3,4}){
    bool charging=scenario>0,high=scenario>=3,crouch=scenario==2||scenario==4;
    float[] gaps=new float[2],reaches=new float[2];
    for(int trial=0;trial<2;trial++){
     AimStop();drive.Input=default;drive.Input.Aim=Vector3.right;M1ExpressionSettings.SetTrial(trial==1);await Pickup(0);Seed(left,0,new Vector3(-6,0,-3));drive.Input.Crouch=crouch;await Delay(.35);
     if(charging){AimStart(high);await AimHold(high,1.2f);}
     var v=left.GetComponent<M1CharacterVisual>();Check(v.GripActive,"actual grip active scenario="+scenario+" trial="+trial);
     float maxGap=0,maxReach=0;double until=Time.realtimeSinceStartupAsDouble+.35;
     while(Time.realtimeSinceStartupAsDouble<until){if(charging)AimAdvance(high,Time.deltaTime);await Task.Yield();maxGap=Mathf.Max(maxGap,v.GripSurfaceGapAfter);maxReach=Mathf.Max(maxReach,v.GripReachError);}
     gaps[trial]=maxGap;reaches[trial]=maxReach;lines.Add($"scenario={scenario} held={!charging} HIGH={high} crouch={crouch} expression={trial==1} surfaceGap={maxGap:R} reachError={maxReach:R} idle={v.PresentedIdle:R} gaze={v.PresentedGaze:R}");
     if(charging)Check(v.PresentedIdle<.0001f,"LOW/HIGH charge suppresses idle identically");
    }
    Check(Mathf.Abs(gaps[1]-gaps[0])<.002f&&Mathf.Abs(reaches[1]-reaches[0])<.002f,"expression grip delta below 2mm scenario="+scenario);
   }
   AimStop();File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"grip_comparison.txt"),lines);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"expression_grip_results.txt"),results);
  }
 }
}
