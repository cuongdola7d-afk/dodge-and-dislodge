using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool FemaleTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-female","")=="true";
  static async Task FemalePrelude(){
   await Wait(()=>left.GetComponent<M1CharacterVisual>().PresentedCharacter==1&&reader.GetComponent<M1CharacterVisual>().PresentedCharacter==1,"replicated female choice on owner and peer");
   Check(right.GetComponent<M0aCapsule>().CharacterChoice==0,"mixed female/male match");
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   for(int view=0;view<2;view++){
    capture.Side=view==1;capture.RemoteView=view==1;
    foreach(string gait in new[]{"Walk","Run","Crouch"})foreach(var dir in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){
     drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));await Delay(.1);Mark("Female_"+gait+"_"+dir);
     drive.Input.Direction=dir;drive.Input.Sprint=gait=="Run";drive.Input.Crouch=gait=="Crouch";await Delay(.7);drive.Input.Direction=default;await Delay(.15);
     Check(left.GetComponent<M1CharacterVisual>().GraphValid&&reader.GetComponent<M1CharacterVisual>().GraphValid,"female shared Generic graph "+gait);
    }
    drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-6,0,0));await Delay(.2);
    Mark("Female_Jump");drive.Input.JumpPressed=true;await Delay(1);
    Mark("Female_Dash");drive.Input.Direction=Vector3.forward;drive.Input.DashPressed=true;await Delay(.5);drive.Input=default;drive.Input.Aim=Vector3.right;
    Mark("Female_Crouch_Reversal");for(int i=0;i<3;i++){drive.Input.Crouch=true;await Delay(.12);drive.Input.Crouch=false;await Delay(.12);}drive.Input.Crouch=true;await Delay(.6);drive.Input.Crouch=false;await Delay(.5);
    foreach(var r in left.GetComponent<M1CharacterVisual>().Character.GetComponentsInChildren<SkinnedMeshRenderer>()){
     int k=r.sharedMesh.GetBlendShapeIndex("CrouchClothTuck");if(k>=0)Check(r.GetBlendShapeWeight(k)<.01f,"female skirt corrective clears on stand");
    }
    foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High})foreach(var state in new[]{"Stand","Crouch","Strafe"})await ThrowCase(kind,1,state,view==1,view==1);
   }
   capture.Side=false;capture.RemoteView=false;drive.Input=default;drive.Input.Aim=Vector3.right;
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"female_motion_results.txt"),results);
  }
 }
}
