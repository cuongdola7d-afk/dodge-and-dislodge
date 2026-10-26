using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M4b;

namespace DodgeDislodge.Editor
{
    public static class SupportItemsTools
    {
        public const string Folder="Assets/Art/Items/Support_v001";
        public static readonly string[] Names={"DD_Healpack","DD_PowerGlove","DD_GlueGrenade"};
        [Serializable] public class ItemAudit {public string name;public int triangles,vertices,renderers,materials,submeshes,uvChannels;public Vector3 size,center;public bool noPhysics,noRig;}
        public static void PrepareAndCheck(){Prepare();Inspect();M4bRegressionChecks.RunPriority();M1MaleGameplayChecks.RunJumpResponseBatch();}
        public static void FinalizeAssets(){Validate();Inspect();M6bProjectTools.Validate();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/DD_Items_Palette_v001.png");Debug.Log("SUPPORT_ITEMS_FINAL_PASS texture="+texture.width+"x"+texture.height+" format="+texture.format+" mipmaps="+texture.mipmapCount+" memory="+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture)+"; current M6b scene; no build");}
        public static void Inspect()
        {
            // Temporary close inspection under the actual v003 room light. Never a delivery render.
            EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            var layout=UnityEngine.Object.FindFirstObjectByType<DodgeDislodge.M1.M1ArenaLayout>();
            var previous=QualitySettings.renderPipeline;QualitySettings.renderPipeline=layout.PresentationPipeline;
            DodgeDislodge.M1.M1ToyLook.ApplyEnvironment(layout.LightingOverride,RenderSettings.sun);
            var group=new GameObject("TEMP item inspection");var camera=new GameObject("TEMP item inspection camera").AddComponent<Camera>();
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            try{
                for(int i=0;i<Names.Length;i++){var item=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/SupportItems/"+Names[i]+".prefab"),group.transform);item.transform.position=new Vector3((i-1)*.92f,.012f,0);}
                camera.enabled=false;camera.transform.position=new Vector3(1.25f,1.3f,-3.4f);camera.transform.LookAt(new Vector3(0,.35f,0));camera.fieldOfView=42;camera.aspect=16f/9;
                for(int i=0;i<5;i++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});
                var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,"TEMP_Unity_Items.png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=old;
                var nearCoral=new Vector3(0,0,-13.2f);group.transform.position=nearCoral;camera.transform.position+=nearCoral;
                for(int i=0;i<5;i++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});
                RenderTexture.active=target;image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,"TEMP_Unity_Items_Coral.png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=old;
            }finally{RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(group);UnityEngine.Object.DestroyImmediate(camera.gameObject);QualitySettings.renderPipeline=previous;}
        }
        [MenuItem("Dodge & Dislodge/Items/Import support pickup models")]
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Resources/SupportItems");AssetDatabase.Refresh();
            var texture=(TextureImporter)AssetImporter.GetAtPath(Folder+"/DD_Items_Palette_v001.png");
            texture.textureType=TextureImporterType.Default;texture.sRGBTexture=true;texture.maxTextureSize=128;
            texture.mipmapEnabled=true;texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
            texture.textureCompression=TextureImporterCompression.Uncompressed;texture.SaveAndReimport();
            for(int index=0;index<Names.Length;index++)
            {
                string name=Names[index],path=Folder+"/"+name+"_v001.fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType=ModelImporterAnimationType.None;importer.importAnimation=false;
                importer.importCameras=importer.importLights=false;importer.addCollider=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.globalScale=1;
                importer.useFileScale=true;importer.bakeAxisConversion=true;importer.isReadable=false;
                importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
                importer.meshCompression=ModelImporterMeshCompression.Off;importer.SaveAndReimport();
                string matPath=Folder+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,matPath);}
                mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/DD_Items_Palette_v001.png"));
                mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",index==1?.36f:.43f);
                mat.SetFloat("_ReceiveShadows",1);mat.SetFloat("_SpecularHighlights",1);mat.SetFloat("_EnvironmentReflections",1);
                EditorUtility.SetDirty(mat);
                var mesh=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Single();
                var root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                root.GetComponent<MeshFilter>().sharedMesh=mesh;root.GetComponent<MeshRenderer>().sharedMaterial=mat;
                // Imported mesh front is -Z, verified in the actual v003 scene. Keep applied identity transforms.
                root.transform.localRotation=Quaternion.identity;
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/SupportItems/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();Validate();
        }
        public static ItemAudit[] Validate()
        {
            var audits=Names.Select(name=>{
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/SupportItems/"+name+".prefab");
                var mesh=prefab.GetComponent<MeshFilter>().sharedMesh;var renderers=prefab.GetComponentsInChildren<Renderer>(true);
                return new ItemAudit{name=name,triangles=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i)/3),vertices=mesh.vertexCount,
                    renderers=renderers.Length,materials=renderers.Sum(r=>r.sharedMaterials.Length),submeshes=mesh.subMeshCount,
                    uvChannels=Enumerable.Range(0,8).Count(i=>mesh.HasVertexAttribute((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0+i))),size=mesh.bounds.size,center=mesh.bounds.center,noPhysics=prefab.GetComponentsInChildren<Collider>(true).Length==0&&prefab.GetComponentsInChildren<Rigidbody>(true).Length==0&&prefab.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length==0,
                    noRig=prefab.GetComponentsInChildren<Animator>(true).Length==0};
            }).ToArray();
            foreach(var a in audits)if(a.triangles<1000||a.triangles>3000||a.renderers!=1||a.materials!=1||a.submeshes!=1||a.uvChannels!=1||!a.noPhysics||!a.noRig||Mathf.Abs(a.center.y-a.size.y*.5f)>.001f||a.size.y>.9f||a.size.y<.5f)
                throw new Exception("Support item invariant: "+JsonUtility.ToJson(a));
            Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"items_import.jsonl"),audits.Select(JsonUtility.ToJson));
            Debug.Log("SUPPORT_ITEMS_IMPORT_PASS "+string.Join("; ",audits.Select(a=>a.name+" "+a.triangles+"tri "+a.size)));
            return audits;
        }
    }
}
