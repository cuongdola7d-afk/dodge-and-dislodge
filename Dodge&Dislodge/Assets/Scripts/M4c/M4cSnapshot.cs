using System;using Unity.Netcode;using UnityEngine;
namespace DodgeDislodge.M4c {
 public enum M4cOutReason:byte {None,Danger,FinalShrink}
 public struct M4cSnapshot:INetworkSerializable,IEquatable<M4cSnapshot> {
 public bool Enabled,Warning;public int Stage,Round;public ulong MatchGeneration,Transitions,LeftDamageCount,RightDamageCount;
 public float InitialWidth,InitialDepth,HalfWidth,HalfDepth,FirstAt,SecondAt,ThirdAt,FourthAt,FinalAt,WarningSeconds,FirstArea,SecondArea,ThirdArea,FourthArea,DamageInterval,FreeDangerSeconds,Gravity,PublishSeconds;
 public double Clock,NextAt,LeftDamageAt,RightDamageAt;public M4cOutReason LeftOut,RightOut;
 public bool Out(int slot)=>(slot==0?LeftOut:RightOut)!=M4cOutReason.None;
 public double DamageAt(int slot)=>slot==0?LeftDamageAt:RightDamageAt;
 public double Milestone(int i)=>i==0?FirstAt:i==1?SecondAt:i==2?ThirdAt:i==3?FourthAt:FinalAt;
 public float Area(int stage)=>stage==0?1:stage==1?FirstArea:stage==2?SecondArea:stage==3?ThirdArea:stage==4?FourthArea:0;
 public int StageAt(double clock)=>clock>=FinalAt?5:clock>=FourthAt?4:clock>=ThirdAt?3:clock>=SecondAt?2:clock>=FirstAt?1:0;
 public void NetworkSerialize<T>(BufferSerializer<T>s)where T:IReaderWriter {
 s.SerializeValue(ref Enabled); s.SerializeValue(ref Warning); s.SerializeValue(ref Stage); s.SerializeValue(ref Round); s.SerializeValue(ref MatchGeneration); s.SerializeValue(ref Transitions); s.SerializeValue(ref LeftDamageCount); s.SerializeValue(ref RightDamageCount); s.SerializeValue(ref InitialWidth); s.SerializeValue(ref InitialDepth); s.SerializeValue(ref HalfWidth); s.SerializeValue(ref HalfDepth); s.SerializeValue(ref FirstAt); s.SerializeValue(ref SecondAt); s.SerializeValue(ref ThirdAt); s.SerializeValue(ref FourthAt); s.SerializeValue(ref FinalAt); s.SerializeValue(ref WarningSeconds); s.SerializeValue(ref FirstArea); s.SerializeValue(ref SecondArea); s.SerializeValue(ref ThirdArea); s.SerializeValue(ref FourthArea); s.SerializeValue(ref DamageInterval); s.SerializeValue(ref FreeDangerSeconds); s.SerializeValue(ref Gravity); s.SerializeValue(ref PublishSeconds); s.SerializeValue(ref Clock); s.SerializeValue(ref NextAt); s.SerializeValue(ref LeftDamageAt); s.SerializeValue(ref RightDamageAt); s.SerializeValue(ref LeftOut); s.SerializeValue(ref RightOut);
 }
 public bool Equals(M4cSnapshot b)=>Enabled==b.Enabled&&Warning==b.Warning&&Stage==b.Stage&&Round==b.Round&&MatchGeneration==b.MatchGeneration&&Transitions==b.Transitions&&LeftDamageCount==b.LeftDamageCount&&RightDamageCount==b.RightDamageCount&&InitialWidth==b.InitialWidth&&InitialDepth==b.InitialDepth&&HalfWidth==b.HalfWidth&&HalfDepth==b.HalfDepth&&FirstAt==b.FirstAt&&SecondAt==b.SecondAt&&ThirdAt==b.ThirdAt&&FourthAt==b.FourthAt&&FinalAt==b.FinalAt&&WarningSeconds==b.WarningSeconds&&FirstArea==b.FirstArea&&SecondArea==b.SecondArea&&ThirdArea==b.ThirdArea&&FourthArea==b.FourthArea&&DamageInterval==b.DamageInterval&&FreeDangerSeconds==b.FreeDangerSeconds&&Gravity==b.Gravity&&PublishSeconds==b.PublishSeconds&&Clock==b.Clock&&NextAt==b.NextAt&&LeftDamageAt==b.LeftDamageAt&&RightDamageAt==b.RightDamageAt&&LeftOut==b.LeftOut&&RightOut==b.RightOut;
 }
 // Physical support is independent of the shrinking safe rectangle.
 public static class M4cFloor {
 public static bool Rect(float w,float d,Vector3 p,float inset=0)=>w>inset&&d>inset&&Mathf.Abs(p.x)<=w-inset+1e-6f&&Mathf.Abs(p.z)<=d-inset+1e-6f;
 // Clip a horizontal ray segment to safe bounds; shared by glue queries.
  public static bool Clip(float w,float d,Vector3 from,Vector3 direction,float length,out float lo,out float hi){
   lo=0;hi=length;for(int axis=0;axis<2;axis++){float origin=axis==0?from.x:from.z,delta=axis==0?direction.x:direction.z,extent=axis==0?w:d;
    if(Mathf.Abs(delta)<1e-8f){if(Mathf.Abs(origin)>extent)return false;continue;}
    float a=(-extent-origin)/delta,b=(extent-origin)/delta;if(a>b){float swap=a;a=b;b=swap;}lo=Mathf.Max(lo,a);hi=Mathf.Min(hi,b);if(hi<lo)return false;
   }return w>0&&d>0&&hi>=lo;
  }
  public static bool Contains(M4cSnapshot s,Vector3 p,float inset=0)=>!s.Enabled||s.Stage<5&&Rect(s.HalfWidth,s.HalfDepth,p,inset);
 public static bool Physical(M4cSnapshot s,Vector3 p,float inset=0)=>!s.Enabled||Rect(s.InitialWidth,s.InitialDepth,p,inset);
 public static bool Danger(M4cSnapshot s,Vector3 p)=>s.Enabled&&Physical(s,p)&&!Contains(s,p);
 public static Vector3 BallReturn(M4cSnapshot s,int side,float distance,float radius)=>M2.M2BallRules.SafePoint(side,s.HalfWidth,s.HalfDepth,distance,radius);
 public static Vector3 Safe(M4cSnapshot s,int side,float inset=1)=>new Vector3((side==0?-1:1)*s.HalfWidth*.5f,0,0);
 public static bool Support(M4cSnapshot s,Vector3 feet)=>!s.Enabled||Mathf.Abs(feet.y)<.01f&&Physical(s,feet);
 }
}