using UnityEngine;
namespace DodgeDislodge.M3 {
 // Version 2: torso/head, two upper arms, thighs, forearms and shins. Metres, +Z forward.
 // Calibrated to the approved male neutral skeleton, not the old six cube centres.
 public static class M3RigDefinition {
  public const int Count=10;
  public static readonly string[] Names={"torso","head","upper arm L","upper arm R","thigh L","thigh R","forearm L","forearm R","shin L","shin R"};
  public static int Parent(int i)=>i==6?2:i==7?3:i==8?4:i==9?5:0;
  public static Vector3 Start(int i){float side=(i%2==0?-1:1);return i<4?new Vector3(side*.53070f,1.231f,-.01040f):i<6?new Vector3(side*.2028f,.5989f,-.0109f):i<8?new Vector3(side*.59460f,.97019f,.02734f):new Vector3(side*.238f,.3247f,-.0041f);}
  public static Vector3 End(int i){float side=(i%2==0?-1:1);return i<4?new Vector3(side*.59460f,.97019f,.02734f):i<6?new Vector3(side*.238f,.3247f,-.0041f):i<8?new Vector3(side*.62738f,.71739f,.04729f):new Vector3(side*.29223f,.04175f,.00485f);}
  public static Vector3 Center(int i)=>i==0?new Vector3(0,1.16f,.02f):i==1?new Vector3(0,1.67f,.02f):(Start(i)+End(i))*.5f;
  public static Quaternion RestRotation(int i)=>i<2?Quaternion.identity:Quaternion.FromToRotation(Vector3.up,(End(i)-Start(i)).normalized);
  public static Vector3 Anchor(int i)=>i==1?new Vector3(0,1.48f,.02f):Start(i);
  public static float Length(int i)=>Vector3.Distance(Start(i),End(i));
  public static Vector3 Size(int i)=>i==0?new Vector3(.96f,1.24f,.96f):i==1?Vector3.one*.56f:new Vector3(i<4?.085f:.095f,Length(i),i<4?.085f:.095f);
  public static float Mass(int i)=>i==0?4:i==1?.8f:i<4?.25f:i<6?.42f:i<8?.22f:.34f;
 }
}
