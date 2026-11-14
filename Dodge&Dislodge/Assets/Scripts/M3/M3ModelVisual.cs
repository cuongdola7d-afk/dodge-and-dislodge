using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.M3 {
 // Pure presentation; never writes M3Body, physics, network or gameplay transforms.
 public sealed class M3VisualPose {
  public Vector3 Position;public Quaternion Rotation;
  public string[] Names;public Vector3[] LocalPositions;public Quaternion[] LocalRotations;
  public static M3VisualPose Capture(Transform root,Transform[] bones){
   return new M3VisualPose{Position=root.position,Rotation=root.rotation,Names=bones.Select(t=>t.name).ToArray(),LocalPositions=bones.Select(t=>t.localPosition).ToArray(),LocalRotations=bones.Select(t=>t.localRotation).ToArray()};
  }
  public void Apply(Transform root,Transform[] bones,float fraction){
   root.SetPositionAndRotation(Vector3.Lerp(Position,root.position,fraction),Quaternion.Slerp(Rotation,root.rotation,fraction));
   for(int i=0;i<bones.Length;i++){bones[i].localPosition=Vector3.Lerp(LocalPositions[i],bones[i].localPosition,fraction);bones[i].localRotation=Quaternion.Slerp(LocalRotations[i],bones[i].localRotation,fraction);}
  }
 }
 public sealed class M3ModelVisual:IDisposable {
  public bool WornGloveVisible=>worn!=null&&worn.Visible;M1WornGlove worn;bool glove;public void SetGlove(bool value){glove=value;}
  public readonly GameObject Root;public readonly ulong Generation;public readonly string AuthenticationId;
  public float FloorLift{get;private set;}public float LowestSample{get;private set;}
  public float MaximumLengthError{get;private set;}public M3Phase Phase{get;private set;}
  public int ActiveRenderers=>skins.Count(s=>s.enabled&&s.gameObject.activeInHierarchy)+(hairPresentation&&hairPresentation.ActiveRenderer is MeshRenderer extra&&extra.enabled&&extra.gameObject.activeInHierarchy?1:0);
  public Transform Head=>head;
  public Transform[] Bones=>bones;
  public M3ModelSettings Settings=>settings;
  readonly M1HairPresentation hairPresentation;
  readonly M1OutfitPresentation outfitPresentation;
  readonly M1AccessoryPresentation accessoryPresentation;
  string requestedHair="hair.default";
  readonly M3ModelSettings settings;readonly Transform[] bones;readonly SkinnedMeshRenderer[] skins;
  readonly Vector3[] restP,restScale;readonly Quaternion[] restR;readonly float[] lengths;
  readonly List<SurfacePoint> surface=new List<SurfacePoint>();
  readonly Transform head,hips,halo,stunEyes;readonly Limb[] limbs;
  public bool StunnedEyesVisible=>stunEyes&&stunEyes.gameObject.activeInHierarchy;
  public bool HaloVisible=>halo&&halo.gameObject.activeInHierarchy;
  public Vector3 HaloPosition=>halo?halo.position:Vector3.zero;
  public float HaloAngle=>halo?halo.eulerAngles.y:0;
  readonly Vector3 haloAnchorLocal;
  M3VisualPose entry;double blendAt;float blendSeconds;int hair=-1;bool hairVisible;
  struct SurfacePoint {public Transform Bone;public SkinnedMeshRenderer Skin;public Vector3 Local;}
  sealed class Limb {public Transform Upper,Lower,End;public Vector3 RestDirection;public int Part;public float Side;public bool Arm;public Quaternion RestUpperRotation,RestLowerRotation;}
  public M3ModelVisual(M3ModelSettings config,M3Body body,M1CharacterVisual source){
   settings=config;Generation=body.Generation;AuthenticationId=body.AuthenticationId.ToString();
   Root=UnityEngine.Object.Instantiate(config.Prefab);Root.name="Male visual ONLY / "+AuthenticationId+" / generation "+Generation;
   hairPresentation=M1HairPresentation.Ensure(Root,source?source.PresentedCharacter:(byte)(config.Prefab.name.Contains("Female")?1:0));
   outfitPresentation=M1OutfitPresentation.Ensure(Root,source?source.PresentedCharacter:(byte)(config.Prefab.name.Contains("Female")?1:0));
   outfitPresentation.Apply(source?source.RequestedOutfitId:"");
   accessoryPresentation=M1AccessoryPresentation.Ensure(Root,source?source.PresentedCharacter:(byte)(config.Prefab.name.Contains("Female")?1:0));accessoryPresentation.Apply(source?source.RequestedAccessoryId:M1AccessoryCatalog.None);
   M1ToyLook.Attach(Root);
   var animator=Root.GetComponent<Animator>();if(animator){animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.enabled=false;}
   skins=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);bones=skins.First(s=>s.name.Contains("Body")).bones;
   restP=bones.Select(t=>t.localPosition).ToArray();restR=bones.Select(t=>t.localRotation).ToArray();restScale=bones.Select(t=>t.localScale).ToArray();lengths=restP.Select(p=>p.magnitude).ToArray();
   Transform Find(string n)=>bones.First(t=>t.name==n);head=Find("Head");hips=Find("Hips");halo=Root.transform.Find("StunHalo");stunEyes=head.Find("StunEyes");haloAnchorLocal=head.InverseTransformPoint(Root.transform.TransformPoint(new Vector3(0,1.80f,0)));
   Limb Make(string suffix,int part,bool arm){var upper=Find((arm?"UpperArm.":"Thigh.")+suffix);var lower=Find((arm?"ForeArm.":"Shin.")+suffix);return new Limb{Upper=upper,Lower=lower,End=Find((arm?"Hand.":"Foot.")+suffix),RestDirection=Root.transform.InverseTransformDirection(lower.position-upper.position).normalized,Part=part,Side=suffix=="L"?-1:1,Arm=arm,RestUpperRotation=upper.rotation,RestLowerRotation=lower.rotation};}
   limbs=new[]{Make("L",2,true),Make("R",3,true),Make("L",4,false),Make("R",5,false)};
   foreach(var skin in skins){skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;for(int i=0;i<skin.sharedMesh.blendShapeCount;i++)skin.SetBlendShapeWeight(i,0);if(!skin.name.StartsWith("Accessory /"))CacheSurface(skin);}
   requestedHair=source?source.RequestedHairId:"hair.default";SelectHair(source?source.HairIndex:0,source?source.HairVisible:true);
   worn=new M1WornGlove(Root.transform,skins);Phase=body.Phase;blendAt=body.SimulatedSeconds;
   // Only a newly accepted hit can blend from a live animation. Late join/restore samples current pose directly.
   if(source&&source.ModelVisible&&(body.Phase==M3Phase.Ragdoll||body.Phase==M3Phase.Eliminated)&&body.SimulatedSeconds-body.PhaseAt<.15){
    var live=source.Character.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
    var ts=bones.Select(t=>live[t.name]).ToArray();entry=M3VisualPose.Capture(source.Character.transform,ts);blendSeconds=settings.HitBlendSeconds;
   }
  }
  void CacheSurface(SkinnedMeshRenderer skin){
   // 26 support directions per dominant bone. Cached once; no BakeMesh/vertex arrays per frame.
   var mesh=skin.sharedMesh;if(!mesh.isReadable)return;var vertices=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes;
   var directions=new List<Vector3>();for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(x!=0||y!=0||z!=0)directions.Add(new Vector3(x,y,z).normalized);
   var visibleVertices=new HashSet<int>(Enumerable.Range(0,mesh.subMeshCount).SelectMany(i=>mesh.GetIndices(i)));
   int count=skin.bones.Length*26;var scores=Enumerable.Repeat(float.NegativeInfinity,count).ToArray();var points=new Vector3[count];
   for(int v=0;v<vertices.Length;v++){if(!visibleVertices.Contains(v))continue;var w=weights[v];int index=w.boneIndex0;float weight=w.weight0;if(w.weight1>weight){index=w.boneIndex1;weight=w.weight1;}if(w.weight2>weight){index=w.boneIndex2;weight=w.weight2;}if(w.weight3>weight)index=w.boneIndex3;if(index>=bind.Length)continue;
    var p=bind[index].MultiplyPoint3x4(vertices[v]);for(int d=0;d<26;d++){int i=index*26+d;float score=Vector3.Dot(p,directions[d]);if(score>scores[i]){scores[i]=score;points[i]=p;}}
   }
   for(int i=0;i<count;i++)if(float.IsFinite(scores[i]))surface.Add(new SurfacePoint{Bone=skin.bones[i/26],Skin=skin,Local=points[i]});
  }
  public void SelectHair(int index,bool visible){
   hair=index;hairVisible=visible;hairPresentation.Apply(requestedHair,visible);
  }

  static Quaternion Limited(Quaternion q,float degrees)=>Quaternion.RotateTowards(Quaternion.identity,q,degrees);
  static void Turn(Transform bone,Vector3 current,Vector3 desired){if(current.sqrMagnitude>.000001f&&desired.sqrMagnitude>.000001f)bone.rotation=Quaternion.FromToRotation(current,desired)*bone.rotation;}
  void PoseLimb(Limb l,M3Body b,Quaternion torso,Quaternion physicsTorso,float getUp){
   if(b.Phase!=M3Phase.GettingUp){
    // Full rotation from each independent physical segment. Preserve local bone lengths.
    l.Upper.rotation=b.Bone(l.Part).Rotation*Quaternion.Inverse(M3RigDefinition.RestRotation(l.Part))*l.RestUpperRotation;
    l.Lower.rotation=b.Bone(l.Part+4).Rotation*Quaternion.Inverse(M3RigDefinition.RestRotation(l.Part+4))*l.RestLowerRotation;return;
   }
   var relative=Quaternion.Inverse(physicsTorso)*b.Bone(l.Part).Rotation*Quaternion.Inverse(M3RigDefinition.RestRotation(l.Part));relative=Limited(relative,l.Arm?settings.ArmSwingDegrees:settings.LegSwingDegrees);
   var direction=relative*l.RestDirection;
   if(l.Arm){direction.x=l.Side*Mathf.Max(.15f,l.Side*direction.x);direction.y=Mathf.Min(-.12f,direction.y);}else direction.y=Mathf.Min(-.5f,direction.y);
   direction.Normalize();
   float bend=(l.Arm?settings.ElbowBendDegrees:b.Phase==M3Phase.GettingUp?settings.RecoverKneeDegrees:settings.KneeBendDegrees)*(1-getUp);
   var axis=Vector3.right;
   var upperDirection=Quaternion.AngleAxis(-bend*(l.Arm ? .25f : .4f),axis)*direction;
   var lowerDirection=Quaternion.AngleAxis(bend*(l.Arm ? -.75f : .6f),axis)*direction;
   if(l.Arm){lowerDirection.x=l.Side*Mathf.Max(.12f,l.Side*lowerDirection.x);lowerDirection.Normalize();}
   Turn(l.Upper,l.Lower.position-l.Upper.position,torso*upperDirection);
   Turn(l.Lower,l.End.position-l.Lower.position,torso*lowerDirection);
   // End local orientation remains calibrated; no extra wrist/ankle physics or length changes.
  }
  public void Present(M3Body body,float width,float depth,M1CharacterVisual source,bool visible){
   if(body.Generation!=Generation||body.AuthenticationId.ToString()!=AuthenticationId)return;
   if(Phase!=body.Phase){entry=Capture();blendAt=body.SimulatedSeconds;blendSeconds=settings.PhaseBlendSeconds;Phase=body.Phase;}
   if(source){outfitPresentation.Apply(source.RequestedOutfitId);accessoryPresentation.Apply(source.RequestedAccessoryId);requestedHair=source.RequestedHairId;SelectHair(source.HairIndex,source.HairVisible);}
   for(int i=0;i<bones.Length;i++){bones[i].localPosition=restP[i];bones[i].localRotation=restR[i];bones[i].localScale=restScale[i];}
   Quaternion physicsRotation=body.Torso.Rotation;if(Quaternion.Dot(physicsRotation,physicsRotation)<.5f)physicsRotation=Quaternion.identity;
   Quaternion rotation=physicsRotation;Vector3 position=body.Torso.Position-rotation*M3Rules.Offset(0);
   float up=body.Phase==M3Phase.GettingUp?Mathf.SmoothStep(0,1,Mathf.Clamp01((float)((body.SimulatedSeconds-body.PhaseAt)/Math.Max(.01,body.Deadline-body.PhaseAt)))):0;
   if(body.Phase==M3Phase.GettingUp){
    // Replacement landing -> small squat -> stand, deterministic from synced fields.
    // Do not copy the legacy blocks' artificial 80-degree get-up roll into the egg model.
    var aim=Vector3.ProjectOnPlane(body.Motion.Aim,Vector3.up);rotation=Quaternion.LookRotation(aim.sqrMagnitude>.001f?aim:Vector3.forward);position=body.SafeFeet;
    hips.localPosition-=Vector3.up*settings.RecoverHipDrop*(1-up);
   }
   Root.transform.SetPositionAndRotation(position,rotation);
   // Head is part of the egg torso. Clamp relative tilt rather than translating it to the head cube centre.
   var headTilt=Limited(Quaternion.Inverse(physicsRotation)*body.Head.Rotation,settings.HeadTiltDegrees);head.rotation=rotation*headTilt*Quaternion.Inverse(rotation)*head.rotation;
   foreach(var limb in limbs)PoseLimb(limb,body,rotation,physicsRotation,up);
   if(entry!=null){float fraction=blendSeconds<=0?1:Mathf.Clamp01((float)((body.SimulatedSeconds-blendAt)/blendSeconds));entry.Apply(Root.transform,bones,Mathf.SmoothStep(0,1,fraction));if(fraction>=1)entry=null;}
   float min=float.PositiveInfinity,headTop=float.NegativeInfinity;foreach(var p in surface)if(p.Skin.gameObject.activeSelf){float y=p.Bone.TransformPoint(p.Local).y;min=Mathf.Min(min,y);if(p.Bone==head||p.Bone.name=="Spine")headTop=Mathf.Max(headTop,y);}
   hairPresentation.ExtendVisualBounds(ref min,ref headTop);
   FloorLift=0;if(float.IsFinite(min)&&Mathf.Abs(body.Torso.Position.x)<=width&&Mathf.Abs(body.Torso.Position.z)<=depth){FloorLift=Mathf.Max(0,settings.GroundClearance-min);Root.transform.position+=Vector3.up*FloorLift;}
   if(halo){float top=float.IsFinite(headTop)?headTop+FloorLift:head.position.y+.65f;var anchor=head.TransformPoint(haloAnchorLocal);halo.SetPositionAndRotation(new Vector3(anchor.x,Mathf.Max(top,anchor.y)+settings.StunHaloLift,anchor.z),Quaternion.Euler(0,(float)(body.SimulatedSeconds*settings.StunOrbitDegreesPerSecond%360),0));}
   LowestSample=min+FloorLift;MaximumLengthError=0;
   for(int i=0;i<bones.Length;i++)if(bones[i].name.StartsWith("ForeArm.")||bones[i].name.StartsWith("Hand.")||bones[i].name.StartsWith("Shin.")||bones[i].name.StartsWith("Foot."))MaximumLengthError=Mathf.Max(MaximumLengthError,Mathf.Abs(bones[i].localPosition.magnitude-lengths[i]));
   worn.Draw(glove,Root.layer);Root.SetActive(visible);
  }
  public M3VisualPose Capture()=>M3VisualPose.Capture(Root.transform,bones);
  public void Dispose(){worn?.Dispose();if(!Root)return;Root.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(Root);else UnityEngine.Object.DestroyImmediate(Root);}
 }
}
