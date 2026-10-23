using System;
using DodgeDislodge.M0d;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class CrouchHighChecks {
  public static void Run(){
   var settings=HighFlightChecks.Physics;
   foreach(float progress in new[]{0f,.5f,1f})foreach(bool glove in new[]{false,true}){
    var feet=new Vector3(-5,0,0);
    float expected=settings.HighHeight-settings.HighCrouchDrop*progress*progress*(3-2*progress);
    var shot=HighFlightChecks.Shot(.5f,feet,Vector3.right,1.8f,new Vector3(5,0,5),M0dShotKind.High,glove,progress);
    if(Mathf.Abs(shot.Ball.Position.y-expected)>.0001f)throw new Exception("Actual M2 throw crouch launch height mismatch");
    if(Vector3.Distance(shot.Ball.Position,M0dBallRules.LaunchPosition(settings,feet,Vector3.right,M0dShotKind.High,progress))>.0001f)throw new Exception("Indicator/throw launch mismatch");
    for(int i=0;i<20;i++)M0dBallRules.Step(ref shot,settings,.001f,default,default);
    if(Mathf.Abs(shot.Ball.Position.y-expected)>.0001f)throw new Exception("HIGH does not retain captured height");
    var low=HighFlightChecks.Shot(.5f,feet,Vector3.right,1.8f,new Vector3(5,0,5),M0dShotKind.Low,glove,progress);
    if(Mathf.Abs(low.Ball.Position.y-settings.LowHeight)>.0001f)throw new Exception("LOW height changed");
   }
   Debug.Log("CROUCH_HIGH_LAUNCH_PASS: standing/mid/full, normal/glove, actual M2 throw, shared indicator origin, level flight, unchanged LOW");
  }
 }
}
