using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M1MaleIntegrationTools
    {
        public const string Assets="Assets/Art/Characters/RoundAthleteMale";
        public const string AnimationRoot="Assets/Art/Characters/Shared/Animations";
        public const string Model=Assets+"/DD_Male_Crouch_Model_v011.fbx";
        public const string Crouch=AnimationRoot+"/Crouch/DD_Male@Crouch_PoseSpace_v011.fbx";
        public const string Walk=AnimationRoot+"/Locomotion/DD_Male@Walk_InPlace.fbx";
        public const string Throw=AnimationRoot+"/Throw/DD_Male@NeutralToThrowReady.fbx";
        public static string EvidenceOverride;
        public static string Evidence=>EvidenceOverride??Path.GetFullPath(DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-evidence",Path.Combine(Application.dataPath,"../../_art_staging/MaleGameplayTrial_v001")));
        static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException("[Male integration] "+text);}
        public static AnimationClip Animation(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__preview__"));
        static void Import(string path,bool animation,Avatar avatar=null){
            var i=(ModelImporter)AssetImporter.GetAtPath(path);Check(i!=null,"importer "+path);
            i.animationType=ModelImporterAnimationType.Generic;i.avatarSetup=avatar?ModelImporterAvatarSetup.CopyFromOther:ModelImporterAvatarSetup.CreateFromThisModel;if(avatar)i.sourceAvatar=avatar;
            i.motionNodeName="Root";i.globalScale=1;i.useFileScale=true;i.bakeAxisConversion=true;i.preserveHierarchy=true;i.optimizeGameObjects=false;
            i.importAnimation=animation;i.importBlendShapes=true;i.importCameras=false;i.importLights=false;i.isReadable=true;i.meshCompression=ModelImporterMeshCompression.Off;
            i.animationCompression=ModelImporterAnimationCompression.Off;i.resampleCurves=false;i.skinWeights=ModelImporterSkinWeights.Custom;i.maxBonesPerVertex=4;i.minBoneWeight=.00001f;
            foreach(var file in Directory.GetFiles(Assets+"/Materials","DD*.mat")){
                var m=AssetDatabase.LoadAssetAtPath<Material>(file);i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),m);
            }
            if(animation){var clips=i.defaultClipAnimations;Check(clips.Length==1,"one explicit clip: "+path);var c=clips[0];c.loopTime=path==Walk;
                c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;i.clipAnimations=clips;}
            i.SaveAndReimport();
        }
        [MenuItem("Dodge & Dislodge/Male trial/Prepare main player visual")]
        public static void Prepare(){
            Check(!EditorApplication.isPlaying,"stop Play before preparing prefab");Directory.CreateDirectory(Evidence);
            string sceneBefore=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;bool dirtyBefore=UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
            AssetDatabase.Refresh();Import(Model,false);var avatar=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single();Import(Crouch,true,avatar);Import(Walk,true,avatar);Import(Throw,true,avatar);
            var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
            try{
                var movement=root.GetComponent<M1Movement>();var collider=root.GetComponent<CapsuleCollider>();var network=root.GetComponent<NetworkObject>();
                Check(movement&&collider&&network,"main player components");var height=collider.height;var radius=collider.radius;var center=collider.center;var hash=new SerializedObject(network).FindProperty("GlobalObjectIdHash").longValue;
                Check(!root.GetComponent<M1CrouchVisual>(),"do not stack crouch-only graph");
                var visual=root.GetComponent<M1CharacterVisual>()??root.AddComponent<M1CharacterVisual>();
                var holder=root.transform.Find("CharacterVisual");if(!holder){holder=new GameObject("CharacterVisual").transform;holder.SetParent(root.transform,false);}
                holder.localPosition=Vector3.zero;holder.localRotation=Quaternion.identity;holder.localScale=Vector3.one;
                if(!visual.Character){var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model),holder);model.name="DD_Male_CrouchFlow_v011";visual.Character=model.GetComponent<Animator>();}
                visual.Movement=movement;visual.CrouchPoseSpace=Animation(Crouch);visual.WalkInPlace=Animation(Walk);visual.NeutralToThrowReady=Animation(Throw);
                var identity=new SerializedObject(root.GetComponent<DodgeDislodge.M0a.M0aCapsule>());
                visual.LeftTeamMaterial=(Material)identity.FindProperty("leftMaterial").objectReferenceValue;visual.RightTeamMaterial=(Material)identity.FindProperty("rightMaterial").objectReferenceValue;
                visual.UseModel=true;visual.ShowCapsuleWire=false;visual.HairVisible=true;visual.HairIndex=0;visual.WalkPlaybackSpeed=1;
                visual.Character.runtimeAnimatorController=null;visual.Character.applyRootMotion=false;visual.Character.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                visual.Character.transform.localPosition=Vector3.zero;visual.Character.transform.localRotation=Quaternion.identity;visual.Character.transform.localScale=Vector3.one;
                foreach(var r in visual.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                    r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;r.gameObject.SetActive(r.name.Contains("Body")||r.name=="DD_CurrentHair_Crouch_v011");
                }
                visual.Character.gameObject.SetActive(false); // no model ghost before a valid gameplay body snapshot
                Check(visual.Character.GetComponentsInChildren<Collider>(true).Length==0,"cosmetics have no collider");
                Check(visual.Character.GetComponentsInChildren<NetworkObject>(true).Length==0,"no nested NGO identity");
                Check(collider.height==height&&collider.radius==radius&&collider.center==center&&new SerializedObject(network).FindProperty("GlobalObjectIdHash").longValue==hash,"collider and NGO identity unchanged");
                PrefabUtility.SaveAsPrefabAsset(root,M1ProjectTools.PlayerPath);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            Check(sceneBefore==UnityEngine.SceneManagement.SceneManager.GetActiveScene().path&&dirtyBefore==UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,"working scene preserved");
            Validate();Debug.Log("[Male integration] Prepared main M1Player prefab; working scene preserved.");
        }
        [Serializable]class Audit{public string player,workingScene,unity,pipeline;public int bones,triangles,materials,submeshes,renderers,hairOptions,maxInfluences,unweighted;public bool noCosmeticCollider,rootMotionOff;public float height,radius;public Vector3 center,holderScale;}
        [MenuItem("Dodge & Dislodge/Male trial/Validate main player visual")]
        public static void Validate(){
            var root=PrefabUtility.LoadPrefabContents(M1ProjectTools.PlayerPath);
            try{
                var v=root.GetComponent<M1CharacterVisual>();Check(v&&v.Character,"bound main model");var skins=v.Character.GetComponentsInChildren<SkinnedMeshRenderer>(true);var active=skins.Where(r=>r.gameObject.activeSelf).ToArray();
                var a=new Audit{player=M1ProjectTools.PlayerPath,workingScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,unity=Application.unityVersion,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.GetType().Name??"Built-in",
                    renderers=active.Length,hairOptions=skins.Length-1,bones=active.SelectMany(r=>r.bones).Distinct().Count(),triangles=active.Sum(r=>r.sharedMesh.triangles.Length/3),materials=active.SelectMany(r=>r.sharedMaterials).Distinct().Count(),submeshes=active.Sum(r=>r.sharedMesh.subMeshCount),
                    noCosmeticCollider=v.Character.GetComponentsInChildren<Collider>(true).Length==0,rootMotionOff=!v.Character.applyRootMotion,height=root.GetComponent<CapsuleCollider>().height,radius=root.GetComponent<CapsuleCollider>().radius,center=root.GetComponent<CapsuleCollider>().center,holderScale=root.transform.Find("CharacterVisual").localScale};
                foreach(var r in active)foreach(var w in r.sharedMesh.boneWeights){int count=(w.weight0>0?1:0)+(w.weight1>0?1:0)+(w.weight2>0?1:0)+(w.weight3>0?1:0);a.maxInfluences=Math.Max(a.maxInfluences,count);if(count==0)a.unweighted++;}
                Check(a.renderers==2&&a.hairOptions==4&&a.bones==20&&a.triangles==89608&&a.maxInfluences<=4&&a.unweighted==0,"import geometry/skinning counts");
                Check(a.noCosmeticCollider&&a.rootMotionOff&&a.holderScale==Vector3.one&&a.height==1.8f&&a.radius==.35f,"transform and collider invariants");
                Directory.CreateDirectory(Evidence);File.WriteAllText(Path.Combine(Evidence,"import_audit.json"),JsonUtility.ToJson(a,true));
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
