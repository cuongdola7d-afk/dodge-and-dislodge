using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace DodgeDislodge.Editor
{
    public static class RoomLobbyMotionTools
    {
        public const string Folder="Assets/Art/UI/RoomLobby_v001/Animations";
        public const float IdleSeconds=3.6f, IdleDrop=.016f, ScratchSeconds=3.1f, LookSeconds=3.8f;
        public static void PrepareAndRun(){RoomLobbyTools.Prepare();Generate();Audit();M1MaleGameplayChecks.RunRoomLobbyBatch();}
        public static void Prepare(){RoomLobbyTools.Prepare();Generate();Audit();}
        static void Audit()
        {
            var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");var output=new List<string>();
            foreach(bool female in new[]{false,true})
            {
                var model=UnityEngine.Object.Instantiate(female?style.Female:style.Male);model.SetActive(true);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;style.Idle.SampleAnimation(model,0);
                var transforms=model.GetComponentsInChildren<Transform>(true);Transform Bone(string name)=>transforms.First(t=>t.name==name);
                var l=Bone("Foot.L");var r=Bone("Foot.R");var anchorL=l.position;var anchorR=r.position;
                var joints=new[]{("UpperArm.R","ForeArm.R"),("ForeArm.R","Hand.R"),("Thigh.L","Shin.L"),("Shin.L","Foot.L"),("Thigh.R","Shin.R"),("Shin.R","Foot.R")};
                var lengths=joints.Select(pair=>Vector3.Distance(Bone(pair.Item1).position,Bone(pair.Item2).position)).ToArray();
                foreach(var clip in new[]{style.LobbyIdleSoft,style.LobbyScratchHead,style.LobbyLookAround})
                {
                    var bindings=AnimationUtility.GetCurveBindings(clip);
                    if(bindings.Any(b=>b.path==""||b.path.EndsWith("/Root")||b.propertyName.ToLowerInvariant().Contains("scale")))throw new Exception("Lobby clip has root/scale curves "+clip.name);
                    float footError=0,lengthError=0,minHip=10,maxHip=-10;
                    for(int f=0;f<=Mathf.CeilToInt(clip.length*60);f++)
                    {
                        clip.SampleAnimation(model,Mathf.Min(clip.length,f/60f));footError=Mathf.Max(footError,Vector3.Distance(l.position,anchorL),Vector3.Distance(r.position,anchorR));
                        for(int j=0;j<joints.Length;j++)lengthError=Mathf.Max(lengthError,Mathf.Abs(lengths[j]-Vector3.Distance(Bone(joints[j].Item1).position,Bone(joints[j].Item2).position)));
                        float hip=Bone("Hips").position.y;minHip=Mathf.Min(minHip,hip);maxHip=Mathf.Max(maxHip,hip);
                    }
                    if(footError>.0002f||lengthError>.00001f)throw new Exception($"Lobby bake drift {clip.name} female={female} foot={footError} length={lengthError}");
                    if(clip==style.LobbyIdleSoft&&maxHip-minHip<.01f)throw new Exception("Lobby idle keys did not drive Hips");
                    if(clip==style.LobbyIdleSoft)foreach(var b in bindings)
                    {var c=AnimationUtility.GetEditorCurve(clip,b);if(Mathf.Abs(c.Evaluate(0)-c.Evaluate(clip.length))>.00001f||Mathf.Abs(c.keys[0].outTangent-c.keys[c.length-1].inTangent)>.0001f)throw new Exception("Lobby loop C0/C1 mismatch "+b.path+" "+b.propertyName);}
                    output.Add($"{clip.name} female={female} duration={clip.length} feetError={footError} segmentLengthError={lengthError} hipRange={maxHip-minHip}");
                }
                UnityEngine.Object.DestroyImmediate(model);
            }
            Directory.CreateDirectory("../Evidence");File.WriteAllLines("../Evidence/clip_audit.txt",output);Debug.Log("LOBBY_CLIP_AUDIT_PASS: both rigs, C0/C1 idle, fixed feet/lengths and no root/scale bindings");
        }
        static void Generate()
        {
            Directory.CreateDirectory(Folder);var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");
            var model=UnityEngine.Object.Instantiate(style.Male);model.SetActive(true);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;style.Idle.SampleAnimation(model,0);
            var transforms=model.GetComponentsInChildren<Transform>(true);Transform Bone(string name)=>transforms.First(t=>t.name==name);
            var root=Bone("Root");var bones=root.GetComponentsInChildren<Transform>().Where(t=>t!=root).ToArray();
            var positions=bones.Select(t=>t.localPosition).ToArray();var rotations=bones.Select(t=>t.localRotation).ToArray();
            var hips=Bone("Hips");var spine=Bone("Spine");var head=Bone("Head");var upper=Bone("UpperArm.R");var fore=Bone("ForeArm.R");var hand=Bone("Hand.R");
            var footL=Bone("Foot.L");var footR=Bone("Foot.R");var anchorL=footL.position;var anchorR=footR.position;var rotationL=footL.rotation;var rotationR=footR.rotation;
            var handRest=hand.position;var handRotation=hand.rotation;
            var body=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));int handIndex=Array.IndexOf(body.bones,hand),palmCount=0;Vector3 palmLocal=Vector3.zero;var mesh=body.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;
            for(int i=0;i<vertices.Length;i++){var w=weights[i];if(w.boneIndex0==handIndex&&w.weight0>.9f||w.boneIndex1==handIndex&&w.weight1>.9f){palmLocal+=mesh.bindposes[handIndex].MultiplyPoint3x4(vertices[i]);palmCount++;}}
            palmLocal=palmCount>0?palmLocal/palmCount:Vector3.up*.08f;
            var upRotation=Quaternion.FromToRotation(handRotation*palmLocal,Vector3.up)*handRotation;
            void Reset(){for(int i=0;i<bones.Length;i++){bones[i].localPosition=positions[i];bones[i].localRotation=rotations[i];}}
            void Feet()
            {
                M6aLobbyKinematics.Solve(Bone("Thigh.L"),Bone("Shin.L"),footL,anchorL,new Vector3(-.30f,.3f,.5f));footL.rotation=rotationL;
                M6aLobbyKinematics.Solve(Bone("Thigh.R"),Bone("Shin.R"),footR,anchorR,new Vector3(.30f,.3f,.5f));footR.rotation=rotationR;
            }
            void Pose(int kind,float time,float duration)
            {
                Reset();float phase=time/duration;float angle=phase*Mathf.PI*2;
                float drop=kind==0?IdleDrop*.5f*(1-Mathf.Cos(angle)):.003f*Mathf.Pow(Mathf.Sin(phase*Mathf.PI),2);
                hips.position+=new Vector3(kind==0?.0015f*Mathf.Sin(angle):0,-drop,0);
                if(kind==0)
                {
                    head.rotation=Quaternion.AngleAxis(.20f*Mathf.Sin(angle),Vector3.forward)*head.rotation;
                    foreach(string side in new[]{"L","R"})
                    {var arm=Bone("UpperArm."+side);float sign=side=="L"?-1:1;arm.rotation=Quaternion.AngleAxis(.8f*Mathf.Sin(angle-.35f)*sign,Vector3.right)*arm.rotation;}
                }
                else if(kind==1)
                {
                    float reach=time<.9f?Smooth(time/.9f):time>2.2f?Smooth((duration-time)/.9f):1;
                    head.rotation=Quaternion.AngleAxis(-1.2f*reach,Vector3.forward)*head.rotation;
                    // Raise outside the egg first, then approach the temple above the ear.
                    var destination=head.TransformPoint(new Vector3(.47f,.46f,.20f))-upRotation*palmLocal;
                    var b=new Vector3(.84f,.95f,.20f);var c=new Vector3(.85f,1.65f,.12f);
                    float u=reach,v=1-u;var target=v*v*v*handRest+3*v*v*u*b+3*v*u*u*c+u*u*u*destination;
                    float scratch=time>=.9f&&time<=2.2f?Mathf.Sin((time-.9f)/1.3f*6*Mathf.PI):0;
                    target+=Vector3.up*(scratch*.006f);
                    M6aLobbyKinematics.Solve(upper,fore,hand,target,new Vector3(1.05f,1.30f,.30f));
                    var up=upRotation;
                    hand.rotation=Quaternion.Slerp(handRotation,up,reach)*Quaternion.AngleAxis(scratch*2.5f,Vector3.forward);
                }
                else
                {
                    float yaw=LookYaw(time);
                    spine.rotation=Quaternion.AngleAxis(yaw*.25f,Vector3.up)*spine.rotation;
                    head.rotation=Quaternion.AngleAxis(yaw*.75f,Vector3.up)*head.rotation;
                }
                Feet();
            }
            AnimationClip Bake(string name,int kind,float duration)
            {
                const int rate=30;int frames=Mathf.RoundToInt(duration*rate);float step=duration/frames;
                var data=new float[bones.Length,7,frames+1];var previous=new Quaternion[bones.Length];
                for(int f=0;f<=frames;f++)
                {
                    Pose(kind,f*step,duration);
                    for(int i=0;i<bones.Length;i++)
                    {
                        var p=bones[i].localPosition;var q=bones[i].localRotation;if(f>0&&Quaternion.Dot(previous[i],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);previous[i]=q;
                        data[i,0,f]=p.x;data[i,1,f]=p.y;data[i,2,f]=p.z;data[i,3,f]=q.x;data[i,4,f]=q.y;data[i,5,f]=q.z;data[i,6,f]=q.w;
                    }
                }
                var clip=new AnimationClip {name=name,frameRate=rate};string[] fields={"localPosition.x","localPosition.y","localPosition.z","localRotation.x","localRotation.y","localRotation.z","localRotation.w"};
                for(int i=0;i<bones.Length;i++)for(int c=0;c<7;c++)
                {
                    bool constant=true;for(int f=1;f<=frames;f++)if(Mathf.Abs(data[i,c,f]-data[i,c,0])>.0000001f){constant=false;break;}
                    if(constant)
                    {
                        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(bones[i],model.transform),typeof(Transform),fields[c]),new AnimationCurve(new Keyframe(0,data[i,c,0]),new Keyframe(duration,data[i,c,0])));continue;
                    }
                    var keys=new Keyframe[frames+1];
                    for(int f=0;f<=frames;f++)
                    {
                        float tangent=f>0&&f<frames?(data[i,c,f+1]-data[i,c,f-1])/(2*step):kind==0?(data[i,c,1]-data[i,c,frames-1])/(2*step):0;
                        keys[f]=new Keyframe(f*step,data[i,c,f],tangent,tangent);
                    }
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(bones[i],model.transform),typeof(Transform),fields[c]),new AnimationCurve(keys));
                }
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=kind==0;settings.loopBlend=false;AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
                string path=Folder+"/"+name+".anim";var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(existing){EditorUtility.CopySerialized(clip,existing);UnityEngine.Object.DestroyImmediate(clip);clip=existing;EditorUtility.SetDirty(clip);}else AssetDatabase.CreateAsset(clip,path);
                return clip;
            }
            style.LobbyIdleSoft=Bake("Lobby_IdleSoft",0,IdleSeconds);style.LobbyScratchHead=Bake("Lobby_ScratchHead",1,ScratchSeconds);style.LobbyLookAround=Bake("Lobby_LookAround",2,LookSeconds);
            style.GestureMinimumRest=12;style.GestureMaximumRest=22;EditorUtility.SetDirty(style);AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(model);Debug.Log("LOBBY_MOTION_BAKED: three separate editable Generic lobby clips, no root/scale curves");
        }
        static float Smooth(float value){float t=Mathf.Clamp01(value);return t*t*t*(10+t*(-15+6*t));}
        public static float LookYaw(float time)
        {
            if(time<.9f)return 6*Smooth(time/.9f);if(time<1.5f)return 6;if(time<2.35f)return Mathf.Lerp(6,-4.5f,Smooth((time-1.5f)/.85f));if(time<2.8f)return -4.5f;return Mathf.Lerp(-4.5f,0,Smooth((time-2.8f)/1f));
        }
        public static void Inspect()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");var model=UnityEngine.Object.Instantiate(style.Male);model.SetActive(true);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;style.Idle.SampleAnimation(model,0);
            var lines=model.GetComponentsInChildren<Transform>(true).Select(t=>$"{AnimationUtility.CalculateTransformPath(t,model.transform)} | p={t.localPosition:F6} q={t.localRotation:F6} world={t.position:F6}");
            Directory.CreateDirectory("../Evidence");File.WriteAllLines("../Evidence/bones.txt",lines);Debug.Log("LOBBY_BONES_INSPECTED");
        }
    }
}
