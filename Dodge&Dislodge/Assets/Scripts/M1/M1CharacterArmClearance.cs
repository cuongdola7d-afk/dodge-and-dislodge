using System.Linq;
using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed partial class M1CharacterVisual {
  // Cosmetic pose envelope calibrated against the approved torso, in Head space.
  // This is neither a Collider nor a damage/hit proxy. No bone positions/scales are changed.
  public bool ArmBodyClearance=true;
  public bool CompactFreeRunArms=true;
  float compactPoleBias=.35f;
  sealed class ClearArm {public Transform clav,upper,fore,hand;public float side;public Vector3 palm,socket;}
  ClearArm rightArm,leftArm;Transform clearanceHead;
  static readonly float[] BodyY={-.67f,-.4f,-.3f,-.1f,.1f,.3f,.5f,.65f,.71f};
  static readonly float[] BodyX={.40f,.515f,.535f,.551f,.541f,.492f,.395f,.18f,0};
  static readonly float[] BodyZ={.40f,.475f,.495f,.515f,.515f,.493f,.40f,.18f,0};
  void ConfigureArmClearance(){
   var ts=Character.GetComponentsInChildren<Transform>(true);clearanceHead=ts.First(t=>t.name=="Head");
   var skin=skins.First(r=>r.name.Contains("Body"));var mesh=skin.sharedMesh;var points=mesh.vertices;var weights=mesh.boneWeights;
   ClearArm Make(string suffix,float side){var arm=new ClearArm{clav=ts.First(t=>t.name=="Clavicle."+suffix),upper=ts.First(t=>t.name=="UpperArm."+suffix),fore=ts.First(t=>t.name=="ForeArm."+suffix),hand=ts.First(t=>t.name=="Hand."+suffix),side=side};int index=System.Array.IndexOf(skin.bones,arm.hand),count=0;Vector3 sum=Vector3.zero;var bind=mesh.bindposes[index];
    for(int i=0;i<points.Length;i++){var w=weights[i];if(w.boneIndex0==index&&w.weight0>.9f||w.boneIndex1==index&&w.weight1>.9f){sum+=bind.MultiplyPoint3x4(points[i]);count++;}}arm.palm=count>0?sum/count:Vector3.up*.085f;
    int parent=System.Array.IndexOf(skin.bones,arm.clav.parent),clav=System.Array.IndexOf(skin.bones,arm.clav);arm.socket=parent>=0&&clav>=0?(Vector3)(mesh.bindposes[parent]*mesh.bindposes[clav].inverse).GetColumn(3):arm.clav.localPosition;return arm;}
   rightArm=Make("R",1);leftArm=Make("L",-1);
  }
  Vector2 BodyRadii(float y){
   if(y<BodyY[0]||y>BodyY[BodyY.Length-1])return Vector2.zero;
   for(int i=1;i<BodyY.Length;i++)if(y<=BodyY[i]){float t=Mathf.InverseLerp(BodyY[i-1],BodyY[i],y);return new Vector2(Mathf.Lerp(BodyX[i-1],BodyX[i],t),Mathf.Lerp(BodyZ[i-1],BodyZ[i],t));}return Vector2.zero;
  }
  Vector3 ClearPoint(Vector3 world,float margin,float side){
   var p=clearanceHead.InverseTransformPoint(world);var r=BodyRadii(p.y);if(r==Vector2.zero)return world;
   r+=Vector2.one*margin;float distance=Mathf.Sqrt(p.x*p.x/(r.x*r.x)+p.z*p.z/(r.y*r.y));if(distance>=1)return world;
   if(distance<.001f){p.x=side*r.x;p.z=0;}else{p.x/=distance;p.z/=distance;}
   return clearanceHead.TransformPoint(p);
  }
  float Intrusion(Vector3 point,float margin,float side)=>Vector3.Distance(point,ClearPoint(point,margin,side));
  void ClearShoulder(ClearArm a){
   if(!ArmBodyClearance)return;
   var direction=clearanceHead.InverseTransformDirection(a.upper.position-a.clav.position);
   // The old held solver aimed the clavicle inward towards a central ball, burying
   // the shoulder. Keep the attachment on its own side; retain modest animated swing.
   float outward=Mathf.Max(.001f,direction.x*a.side);
   direction=new Vector3(a.side,Mathf.Clamp(direction.y/outward,-.25f,.25f),Mathf.Clamp(direction.z/outward,-.35f,.35f)).normalized;
   TurnBone(a.clav,a.upper.position-a.clav.position,clearanceHead.TransformDirection(direction));
  }
  void SolveClearArm(ClearArm a,Vector3 wantedWrist,Quaternion handRotation,bool pinHand,bool compact=false,bool heal=false,bool glue=false){
   var shoulder=a.upper.position;float upper=Vector3.Distance(shoulder,a.fore.position),fore=Vector3.Distance(a.fore.position,a.hand.position);
   var preferredElbow=a.fore.position;var localHand=a.hand.localRotation;
   int passes=pinHand||compact?1:3;
   for(int pass=0;pass<passes;pass++){
    if(ArmBodyClearance&&!pinHand){
     wantedWrist=ClearPoint(wantedWrist,heal?.025f:compact?.035f:.065f,a.side);
     var palm=wantedWrist+handRotation*a.palm;wantedWrist+=ClearPoint(palm,heal?.075f:compact?.09f:.125f,a.side)-palm;
    }
    Vector3 delta=wantedWrist-shoulder;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-fore)+.0001f,upper+fore-.0001f);
    var direction=delta.sqrMagnitude>.000001f?delta.normalized:clearanceHead.right*a.side;var target=shoulder+direction*distance;
    float along=(upper*upper-fore*fore+distance*distance)/(2*distance),radial=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));var center=shoulder+direction*along;
    Vector3 pole=Vector3.ProjectOnPlane(preferredElbow-center,direction);
    if(compact)pole=Vector3.ProjectOnPlane(-Character.transform.forward+Character.transform.right*(a.side*compactPoleBias),direction);
    if(pinHand)pole=Vector3.ProjectOnPlane(glue?Character.transform.forward-Vector3.up:clearanceHead.right*a.side-Vector3.up*.2f,direction);
    if(pole.sqrMagnitude<.00001f)pole=Vector3.ProjectOnPlane(clearanceHead.forward,direction);pole.Normalize();var tangent=Vector3.Cross(direction,pole);
    Vector3 elbow=center+pole*radial;float best=float.PositiveInfinity,bestPenalty=0;
    int candidates=ArmBodyClearance?48:1;
    for(int i=0;i<candidates;i++){
     // Free running keeps the authored sagittal bend. Do not swivel the elbow
     // around a full circle to resolve the intentional proximal socket overlap.
     float angle=compact?(i==0?0:Mathf.Lerp(-.25f,.25f,(i-1f)/(candidates-2))):2*Mathf.PI*i/candidates;var candidate=center+(pole*Mathf.Cos(angle)+tangent*Mathf.Sin(angle))*radial;
     float penalty=0;
     if(ArmBodyClearance){
      for(int j=0;j<=5;j++){float t=j/5f;float p=Intrusion(Vector3.Lerp(candidate,target,t),heal?.025f:compact?.025f:.047f,a.side);penalty+=p*p;
       // The proximal arm attaches to the torso; exclude the intentional socket seam.
       p=Intrusion(Vector3.Lerp(shoulder,candidate,compact?.6f+.4f*t:.3f+.7f*t),heal?.025f:compact?.025f:.04f,a.side);penalty+=p*p;}
     }
     float score=penalty*10000+(candidate-(center+pole*radial)).sqrMagnitude;
     if(score<best){best=score;elbow=candidate;bestPenalty=penalty;}
    }
    TurnBone(a.upper,a.fore.position-shoulder,elbow-shoulder);TurnBone(a.fore,a.hand.position-a.fore.position,target-a.fore.position);
    if(pinHand)a.hand.rotation=handRotation;else{a.hand.localRotation=localHand;handRotation=a.hand.rotation;wantedWrist=bestPenalty>.00002f?Vector3.Lerp(a.hand.position,shoulder,.08f):a.hand.position;}
   }
  }
  void ClearFreeArm(ClearArm a){if(!ArmBodyClearance||a==null)return;ClearShoulder(a);SolveClearArm(a,a.hand.position,a.hand.rotation,false);}
  void ClearLocomotionArm(ClearArm a,float compact){
   if(!ArmBodyClearance||a==null)return;
   if(compact<=0){ClearFreeArm(a);return;}
   var clav=a.clav.localRotation;var upper=a.upper.localRotation;var fore=a.fore.localRotation;var hand=a.hand.localRotation;
   // Keep shoulder attachment and authored downwards upper-arm direction.
   SolveClearArm(a,a.hand.position,a.hand.rotation,false,true);
   if(compact>=1)return;
   var cu=a.upper.localRotation;var cf=a.fore.localRotation;var ch=a.hand.localRotation;
   a.clav.localRotation=clav;a.upper.localRotation=upper;a.fore.localRotation=fore;a.hand.localRotation=hand;
   ClearFreeArm(a);
   a.clav.localRotation=Quaternion.Slerp(a.clav.localRotation,clav,compact);a.upper.localRotation=Quaternion.Slerp(a.upper.localRotation,cu,compact);a.fore.localRotation=Quaternion.Slerp(a.fore.localRotation,cf,compact);a.hand.localRotation=Quaternion.Slerp(a.hand.localRotation,ch,compact);
  }
 }
}
