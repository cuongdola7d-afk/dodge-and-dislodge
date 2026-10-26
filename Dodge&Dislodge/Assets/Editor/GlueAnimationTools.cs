using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;using DodgeDislodge.M1;using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor {public static class GlueAnimationTools {
 public const string Clips="Assets/Art/Characters/Shared/Animations/Glue";
 public static void PrepareAndCheck(){Prepare();M1MaleGameplayChecks.RunJumpResponseBatch();}
 public static void Prepare(){AssetDatabase.Refresh();BakeSharedClips();
 var s=AssetDatabase.LoadAssetAtPath<M4bGlueVisualSettings>("Assets/Resources/GlueVisualSettings.asset");if(!s){s=ScriptableObject.CreateInstance<M4bGlueVisualSettings>();AssetDatabase.CreateAsset(s,"Assets/Resources/GlueVisualSettings.asset");}
 s.Aim=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/Glue_Aim.anim");s.Throw=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/Glue_Throw.anim");s.Grenade=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/SupportItems/DD_GlueGrenade.prefab");
 var line=AssetDatabase.LoadAssetAtPath<Material>(Clips+"/GlueLine.mat");if(!line){line=new Material(Shader.Find("DodgeDislodge/HealSuccess"));AssetDatabase.CreateAsset(line,Clips+"/GlueLine.mat");}line.SetColor("_Color",Color.white);s.Line=line;
 var puddle=AssetDatabase.LoadAssetAtPath<Material>(Clips+"/GlueMilk.mat");if(!puddle){puddle=new Material(Shader.Find("DodgeDislodge/GlueMilk"));AssetDatabase.CreateAsset(puddle,Clips+"/GlueMilk.mat");}s.Puddle=puddle;
 Mesh Save(Mesh mesh,string name){string path=Clips+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;}
 s.PuddleMesh=Save(PuddleMesh(),"GluePuddle");s.Droplet=Save(DropMesh(),"GlueDrop");
 EditorUtility.SetDirty(s);EditorUtility.SetDirty(line);EditorUtility.SetDirty(puddle);AssetDatabase.SaveAssets();Debug.Log("GLUE_IMPORT_OK shared20 bone rig; 2 arm-only masked clips");
 }
 static Mesh DropMesh(){var v=new List<Vector3>();var ids=new List<int>();for(int row=0;row<=4;row++)for(int i=0;i<8;i++){float lat=Mathf.PI*row/4,a=i*2*Mathf.PI/8;v.Add(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a))*.5f);}for(int row=0;row<4;row++)for(int i=0;i<8;i++){int a=row*8+i,b=row*8+(i+1)%8,c=b+8,d=a+8;if(row>0)ids.AddRange(new[]{a,b,d});if(row<3)ids.AddRange(new[]{b,c,d});}var m=new Mesh{name="Glue pooled droplet 48 triangles"};m.SetVertices(v);m.SetTriangles(ids,0);m.SetColors(Enumerable.Repeat(Color.white,v.Count).ToArray());m.RecalculateNormals();m.RecalculateBounds();return m;}
 static Mesh PuddleMesh(){const int n=80;var v=new List<Vector3>();var c=new List<Color>();var uv=new List<Vector2>();var ids=new List<int>();float[] rings={0,.6f,.94f,1f};
 for(int row=0;row<4;row++)for(int i=0;i<=n;i++){float a=i*2*Mathf.PI/n;float radius=rings[row]*(1+.022f*Mathf.Sin(5*a)+.012f*Mathf.Cos(9*a));v.Add(new Vector3(Mathf.Cos(a)*radius,row==2?.009f:0,Mathf.Sin(a)*radius));uv.Add(new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius));c.Add(new Color(1,1,1,row==3?0:row==2?.72f:.63f));}
 for(int row=0;row<3;row++)for(int i=0;i<n;i++){int a=row*(n+1)+i,b=a+1,d=a+n+1;ids.AddRange(new[]{a,d,b,b,d,d+1});}var m=new Mesh{name="Glue filled puddle +/-3.4 percent cosmetic edge"};m.SetVertices(v);m.SetColors(c);m.SetUVs(0,uv);m.SetTriangles(ids,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
        [Serializable] sealed class PoseData{public BoneData[] bones;public ActionData[] actions;}
        [Serializable] sealed class BoneData{public string name,parent;public float[] rest;}
        [Serializable] sealed class ActionData{public string name;public FrameData[] frames;}
        [Serializable] sealed class FrameData{public MatrixData[] matrices;}
        [Serializable] sealed class MatrixData{public float[] values;}
        static Matrix4x4 Matrix(float[] values){var m=new Matrix4x4();for(int i=0;i<16;i++)m[i/4,i%4]=values[i];return m;}
        static void BakeSharedClips()
        {
            // Transfer pose deltas to the actual bind axes, rather than relying on
            // FBX's armature pre-rotations or changing the approved skeleton.
            var data=JsonUtility.FromJson<PoseData>(File.ReadAllText(Clips+"/GluePoseData_v001.json"));
            var player=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
            try{
                var animator=player.GetComponent<M1CharacterVisual>().Character;
                var skin=animator.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));
                var bones=skin.bones.ToDictionary(t=>t.name);var targetRest=new Dictionary<string,Matrix4x4>();
                for(int i=0;i<skin.bones.Length;i++)targetRest[skin.bones[i].name]=animator.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix*skin.sharedMesh.bindposes[i].inverse;
                var convert=new Matrix4x4();convert[0,0]=-1;convert[1,2]=1;convert[2,1]=-1;convert[3,3]=1;
                foreach(var action in data.actions){
                    var clip=new AnimationClip{name=action.name,frameRate=60};var curves=data.bones.Select(b=>Enumerable.Range(0,10).Select(_=>new AnimationCurve()).ToArray()).ToArray();
                    for(int f=0;f<action.frames.Length;f++){
                        var poses=new Dictionary<string,Matrix4x4>();
                        for(int i=0;i<data.bones.Length;i++){var b=data.bones[i];poses[b.name]=convert*Matrix(action.frames[f].matrices[i].values)*Matrix(b.rest).inverse*convert.inverse*targetRest[b.name];}
                        for(int i=0;i<data.bones.Length;i++){
                            var b=data.bones[i];var t=bones[b.name];var parent=!string.IsNullOrEmpty(b.parent)?poses[b.parent]:animator.transform.worldToLocalMatrix*t.parent.localToWorldMatrix;
                            var local=parent.inverse*poses[b.name];var pos=local.GetColumn(3);var rot=local.rotation;
                            var values=new[]{pos.x,pos.y,pos.z,rot.x,rot.y,rot.z,rot.w,1f,1f,1f};
                            for(int c=0;c<10;c++)curves[i][c].AddKey(f/60f,values[c]);
                        }
                    }
                    string[] properties={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w","m_LocalScale.x","m_LocalScale.y","m_LocalScale.z"};
                    for(int i=0;i<data.bones.Length;i++){string path=AnimationUtility.CalculateTransformPath(bones[data.bones[i].name],animator.transform);for(int c=0;c<10;c++){var curve=curves[i][c];if(curve.keys.Max(k=>k.value)-curve.keys.Min(k=>k.value)<.000001f)curve=new AnimationCurve(new Keyframe(0,curve[0].value),new Keyframe(clip.frameRate>0?(action.frames.Length-1)/60f:0,curve[0].value));for(int k=0;k<curve.length;k++){AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);}clip.SetCurve(path,typeof(Transform),properties[c],curve);}}
                    clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=action.name=="Glue_Aim";settings.loopBlend=false;settings.keepOriginalOrientation=settings.keepOriginalPositionY=settings.keepOriginalPositionXZ=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
                    string asset=Clips+"/"+action.name+".anim";var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);if(old){EditorUtility.CopySerialized(clip,old);UnityEngine.Object.DestroyImmediate(clip);}else AssetDatabase.CreateAsset(clip,asset);
                }
            }finally{PrefabUtility.UnloadPrefabContents(player);}
        }
}}
