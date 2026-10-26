using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor
{
    public static class HealAnimationTools
    {
        public const string Clips="Assets/Art/Characters/Shared/Animations/Heal";
        public const string Props="Assets/Art/Items/HealUse_v001";
        public static readonly string[] Names={"Heal_Enter","Heal_Loop","Heal_Exit"};
        public static void PrepareAndCheck(){Prepare();M4bRegressionChecks.RunPriority();M1MaleGameplayChecks.RunJumpResponseBatch();}
        [MenuItem("Dodge & Dislodge/Heal/Import shared clips and use prop")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();BakeSharedClips();
            string path=Props+"/DD_Healpack_Use_v001.fbx";var model=(ModelImporter)AssetImporter.GetAtPath(path);
            model.animationType=ModelImporterAnimationType.None;model.importAnimation=false;model.importCameras=model.importLights=model.addCollider=false;
            model.materialImportMode=ModelImporterMaterialImportMode.None;model.globalScale=1;model.useFileScale=true;model.bakeAxisConversion=true;model.preserveHierarchy=true;model.importNormals=ModelImporterNormals.Import;model.SaveAndReimport();
            var prop=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var approved=AssetDatabase.LoadAssetAtPath<Material>(SupportItemsTools.Folder+"/DD_Healpack.mat");
            foreach(var r in prop.GetComponentsInChildren<Renderer>())r.sharedMaterial=approved;
            PrefabUtility.SaveAsPrefabAsset(prop,Props+"/DD_Healpack_Use.prefab");UnityEngine.Object.DestroyImmediate(prop);
            var cream=AssetDatabase.LoadAssetAtPath<Material>(Props+"/BandageCream.mat");if(!cream){cream=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(cream,Props+"/BandageCream.mat");}
            cream.color=new Color(.97f,.95f,.85f);cream.SetFloat("_Metallic",0);cream.SetFloat("_Smoothness",.32f);EditorUtility.SetDirty(cream);
            Mesh Save(Mesh mesh,string name){string asset=Props+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}AssetDatabase.CreateAsset(mesh,asset);return mesh;}
            var settings=AssetDatabase.LoadAssetAtPath<M1HealVisualSettings>("Assets/Resources/HealVisualSettings.asset");if(!settings){settings=ScriptableObject.CreateInstance<M1HealVisualSettings>();AssetDatabase.CreateAsset(settings,"Assets/Resources/HealVisualSettings.asset");}
            settings.Enter=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/Heal_Enter.anim");settings.Loop=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/Heal_Loop.anim");settings.Exit=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/Heal_Exit.anim");
            var green=AssetDatabase.LoadAssetAtPath<Material>(Props+"/ConfirmedHealGreen.mat");if(!green){green=new Material(Shader.Find("DodgeDislodge/HealSuccess"));AssetDatabase.CreateAsset(green,Props+"/ConfirmedHealGreen.mat");}
            settings.SuccessMaterial=green;settings.SuccessRing=Save(Ring(),"ConfirmedHealRing");
            settings.UseProp=AssetDatabase.LoadAssetAtPath<GameObject>(Props+"/DD_Healpack_Use.prefab");settings.Cream=cream;settings.Bandage=Save(Bandage(),"Bandage");settings.SuccessPlus=Save(Plus(),"ConfirmedHealPlus");EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();Validate();
        }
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
            var data=JsonUtility.FromJson<PoseData>(File.ReadAllText(Clips+"/HealPoseData_v002.json"));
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
                    clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=action.name=="Heal_Loop";settings.loopBlend=false;settings.keepOriginalOrientation=settings.keepOriginalPositionY=settings.keepOriginalPositionXZ=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
                    string asset=Clips+"/"+action.name+".anim";var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);if(old){EditorUtility.CopySerialized(clip,old);UnityEngine.Object.DestroyImmediate(clip);}else AssetDatabase.CreateAsset(clip,asset);
                }
            }finally{PrefabUtility.UnloadPrefabContents(player);}
        }
        static Mesh Bandage()
        {
            var v=new List<Vector3>();var tris=new List<int>();const int n=20;
            foreach(var ring in new[]{new Vector2(-.045f,.029f),new Vector2(-.045f,.035f),new Vector2(.045f,.035f),new Vector2(.045f,.029f)})
                for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;v.Add(new Vector3(Mathf.Cos(a)*ring.y,ring.x,Mathf.Sin(a)*ring.y));}
            for(int row=0;row<4;row++)for(int i=0;i<n;i++){int a=row*n+i,b=row*n+(i+1)%n,c=((row+1)%4)*n+(i+1)%n,d=((row+1)%4)*n+i;tris.AddRange(new[]{a,c,b,a,d,c});}
            var m=new Mesh{name="Heal bandage - hollow sleeve"};m.SetVertices(v);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static Mesh Ring(){
            const int n=64;var v=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
            float[] radius={.84f,.89f,.96f,1f};float[] alpha={0,1,1,0};
            for(int row=0;row<4;row++)for(int i=0;i<=n;i++){float a=i*2*Mathf.PI/n;v.Add(new Vector3(Mathf.Cos(a)*radius[row],0,Mathf.Sin(a)*radius[row]));colors.Add(new Color(1,1,1,alpha[row]));}
            for(int row=0;row<3;row++)for(int i=0;i<n;i++){int a=row*(n+1)+i,b=a+1,c=b+n+1,d=a+n+1;indices.AddRange(new[]{a,b,c,a,c,d});}
            var mesh=new Mesh{name="Confirmed heal soft hollow floor ring"};mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
        static Mesh Plus()
        {
            var v=new List<Vector3>();var triangles=new List<int>();
            void Box(Vector3 size){int at=v.Count;var points=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};foreach(var p in points)v.Add(Vector3.Scale(p,size)*.5f);foreach(int i in new[]{0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5})triangles.Add(at+i);}
            Box(new Vector3(.09f,.028f,.008f));Box(new Vector3(.028f,.09f,.008f));var m=new Mesh{name="Confirmed heal plus"};m.SetVertices(v);m.SetTriangles(triangles,0);m.SetColors(Enumerable.Repeat(Color.white,v.Count).ToArray());m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public static void Validate()
        {
            var settings=Resources.Load<M1HealVisualSettings>("HealVisualSettings");if(!settings||!settings.Enter||!settings.Loop||!settings.Exit)throw new Exception("Heal clips missing");
            var prop=settings.UseProp;if(prop.GetComponentsInChildren<Renderer>(true).Length!=2||!prop.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="HealLid")||prop.GetComponentsInChildren<Collider>(true).Length>0||prop.GetComponentsInChildren<Rigidbody>(true).Length>0||prop.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length>0)throw new Exception("Use prop must have base/lid and no physics/network identity");
            var player=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
            try{var a=player.GetComponent<M1CharacterVisual>().Character;a.gameObject.SetActive(true);var hips=a.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Hips");settings.Enter.SampleAnimation(a.gameObject,0);var hipBefore=hips.localPosition;settings.Enter.SampleAnimation(a.gameObject,settings.Enter.length);if(Vector3.Distance(hipBefore,hips.localPosition)<.25f)throw new Exception("Heal curve path is not bound to the actual skeleton");var root=a.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Root");player.GetComponent<M1CharacterVisual>().FreeIdle.SampleAnimation(a.gameObject,0);var approvedRoot=root.localRotation;
                foreach(var clip in new[]{settings.Enter,settings.Loop,settings.Exit}){Vector3 pos=default;Quaternion rot=default;for(int f=0;f<=20;f++){clip.SampleAnimation(a.gameObject,clip.length*f/20);if(f==0){pos=root.localPosition;rot=root.localRotation;if(Quaternion.Angle(rot,approvedRoot)>.01f)throw new Exception("Heal root axes differ from approved Idle");}if(Vector3.Distance(root.localPosition,pos)>.00001f||Quaternion.Angle(rot,root.localRotation)>.01f||Vector3.Distance(root.localScale,Vector3.one)>.00001f)throw new Exception("Heal exported root moves: "+clip.name);}}
            }finally{PrefabUtility.UnloadPrefabContents(player);}
            Debug.Log("HEAL_PROP_METRICS tri="+prop.GetComponentsInChildren<MeshFilter>(true).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(long)f.sharedMesh.GetIndexCount(i))/3)+" vertices="+prop.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh.vertexCount));
            Debug.Log("HEAL_IMPORT_PASS clips="+settings.Enter.length+"/"+settings.Loop.length+"/"+settings.Exit.length+" Generic shared, root fixed; prop 2 renderers, no physics; band160tri plus24tri");
        }
    }
}
