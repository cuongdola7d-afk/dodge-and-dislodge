using UnityEngine;
namespace DodgeDislodge.M4c {
 [CreateAssetMenu(menuName="DodgeDislodge/M4c danger zone settings")]
 public sealed class M4cSettings:ScriptableObject {
 public float CourtWidth=24,CourtDepth=16;
 public float FirstAt=60,SecondAt=90,ThirdAt=120,FourthAt=150,FinalAt=180,WarningSeconds=3;
 public float FirstArea=.8f,SecondArea=.6f,ThirdArea=.4f,FourthArea=.2f;
 [Min(1)] public float DamageInterval=1;
 public float FreeDangerSeconds=1,Gravity=9.81f,PublishSeconds=.05f;
 public M4cSnapshot Capture(float w=-1,float d=-1)=>new M4cSnapshot{Enabled=true,InitialWidth=w>0?w:CourtWidth*.5f,InitialDepth=d>0?d:CourtDepth*.5f,HalfWidth=w>0?w:CourtWidth*.5f,HalfDepth=d>0?d:CourtDepth*.5f,FirstAt=FirstAt,SecondAt=SecondAt,ThirdAt=ThirdAt,FourthAt=FourthAt,FinalAt=FinalAt,WarningSeconds=WarningSeconds,FirstArea=FirstArea,SecondArea=SecondArea,ThirdArea=ThirdArea,FourthArea=FourthArea,DamageInterval=DamageInterval,FreeDangerSeconds=FreeDangerSeconds,Gravity=Gravity,PublishSeconds=PublishSeconds,NextAt=FirstAt};
 }
}
