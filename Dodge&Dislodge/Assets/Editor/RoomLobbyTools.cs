using System.IO;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace DodgeDislodge.Editor
{
    public static class RoomLobbyTools
    {
        const string Folder="Assets/Art/UI/RoomLobby_v001";
        public static void CheckOtherScreens()
        {
            M6aProjectTools.Validate();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            M6aUiChecks.Begin();
        }
        public static void PrepareAndRun(){Prepare();M1MaleGameplayChecks.RunRoomLobbyBatch();}
        public static void Prepare()
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);

            Directory.CreateDirectory(Folder);
            var settings=AssetDatabase.LoadAssetAtPath<M6aLobbyStyle>("Assets/Resources/RoomLobbyStyle.asset");
            if(!settings){settings=ScriptableObject.CreateInstance<M6aLobbyStyle>();AssetDatabase.CreateAsset(settings,"Assets/Resources/RoomLobbyStyle.asset");}
            settings.Background=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Gym_Background.png");
            var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Gym_Background.png");importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            Texture2D Gradient(string name,Color top,Color bottom)=>Make(name,4,128,(x,y)=>Color.Lerp(bottom,top,y/127f));
            settings.Shadow=Make("PaperShadow",192,192,(x,y)=>
            {
                Vector2 q=new Vector2(Mathf.Abs(x-95.5f),Mathf.Abs(y-95.5f))-new Vector2(43,43);
                float d=new Vector2(Mathf.Max(0,q.x),Mathf.Max(0,q.y)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-27;
                return new Color(.05f,.09f,.14f,.32f*(1-Mathf.SmoothStep(0,16,d)));
            });
            settings.Paper=Gradient("Paper",new Color(1,.995f,.972f),new Color(1,.969f,.91f));
            settings.BlueHeader=Gradient("HeaderBlue",new Color(.10f,.82f,1),new Color(.025f,.50f,.87f));
            settings.OrangeHeader=Gradient("HeaderOrange",new Color(1,.66f,.23f),new Color(.98f,.38f,.09f));
            settings.ReadyButton=Gradient("Ready",new Color(.10f,.79f,1),new Color(.025f,.52f,.91f));
            settings.Tick=Make("ReadyTick",64,64,(x,y)=>
            {
                Vector2 p=new Vector2(x/63f,y/63f);float a=Segment(p,new Vector2(.12f,.49f),new Vector2(.40f,.21f));float b=Segment(p,new Vector2(.40f,.21f),new Vector2(.9f,.83f));return new Color(.27f,.65f,.14f,Mathf.Clamp01((.12f-Mathf.Min(a,b))*64));
            });
            settings.Dot=Make("NotReadyDot",64,64,(x,y)=>new Color(1,.34f,.12f,Mathf.Clamp01((.43f-new Vector2(x/63f-.5f,y/63f-.5f).magnitude)*64)));
            settings.LeaveArrow=Make("LeaveArrow",96,96,(x,y)=>
            {
                var p=new Vector2(x/95f,y/95f);var a=new Vector2(.13f,.5f);var b=new Vector2(.79f,.94f);var c=new Vector2(.79f,.06f);
                float d=Mathf.Min(Segment(p,a,b),Mathf.Min(Segment(p,b,c),Segment(p,c,a)));
                float Side(Vector2 u,Vector2 v)=> (v.x-u.x)*(p.y-u.y)-(v.y-u.y)*(p.x-u.x);
                bool inside=Side(a,b)<=0&&Side(b,c)<=0&&Side(c,a)<=0;
                float alpha=Mathf.Clamp01(.5f+(inside?d:-d)*96);return new Color(1,.49f,.08f,alpha);
            });
            settings.HeadingFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/Baloo2/Baloo2-ExtraBold.ttf");
            settings.BodyFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/Nunito/Nunito-Bold.ttf");
            var player=AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath).GetComponent<M1CharacterVisual>();
            settings.Male=player.Character.gameObject;settings.Female=Resources.Load<GameObject>("FemaleCharacterVisual");settings.Idle=player.FreeIdle;
            settings.Look=Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");settings.MaleEyes=Resources.Load<M1ExpressionSettings>("MaleExpressionSettings");settings.FemaleEyes=Resources.Load<M1ExpressionSettings>("FemaleExpressionSettings");
            settings.EmptySlot=CaptureSilhouette(settings);
            EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();Debug.Log("ROOM_LOBBY_ASSETS_READY: current model-only references, approved free idle and expression meshes");
        }
        static float Segment(Vector2 p,Vector2 a,Vector2 b)=>Vector2.Distance(p,a+Mathf.Clamp01(Vector2.Dot(p-a,b-a)/(b-a).sqrMagnitude)*(b-a));
        static Texture2D CaptureSilhouette(M6aLobbyStyle settings)
        {
            // Run only in the disposable art-validation project. Geometry/pose come from the
            // actual current model; pale materials exist only for this static render.
            var model=Object.Instantiate(settings.Male);model.SetActive(true);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;
            settings.Idle.SampleAnimation(model,.5f);
            var materials=new System.Collections.Generic.Dictionary<Material,Material>();
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.gameObject.SetActive(renderer.name.Contains("Body")||renderer.name.Contains("CurrentHair"));
                renderer.updateWhenOffscreen=true;renderer.forceMatrixRecalculationPerRender=true;
                for(int i=0;i<renderer.sharedMesh.blendShapeCount;i++)renderer.SetBlendShapeWeight(i,0);
                var array=renderer.sharedMaterials;
                for(int i=0;i<array.Length;i++)
                {
                    if(!materials.TryGetValue(array[i],out var grey))
                    {
                        string name=array[i].name.ToLowerInvariant();float value=name.Contains("hair")?.66f:name.Contains("navy")||name.Contains("short")?.69f:name.Contains("eye")?.72f:name.Contains("band")?.74f:.77f;
                        grey=new Material(Shader.Find("Universal Render Pipeline/Lit"));grey.SetColor("_BaseColor",new Color(Mathf.Min(.9f,value+.1f),Mathf.Min(.9f,value+.1f)*.99f,Mathf.Min(.9f,value+.1f)*.94f));grey.SetFloat("_Smoothness",.15f);grey.SetFloat("_Metallic",0);grey.SetFloat("_SpecularHighlights",0);materials.Add(array[i],grey);
                    }
                    array[i]=grey;
                }
                renderer.sharedMaterials=array;
            }
            var key=new GameObject("Silhouette soft key").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.1f;key.color=new Color(1,.98f,.94f);key.transform.rotation=Quaternion.Euler(32,145,0);
            var fill=new GameObject("Silhouette fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.4f;fill.transform.rotation=Quaternion.Euler(10,-40,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.83f,.83f,.79f);RenderSettings.ambientEquatorColor=new Color(.68f,.68f,.64f);RenderSettings.ambientGroundColor=new Color(.55f,.54f,.50f);
            var camera=new GameObject("Static silhouette capture").AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=1.10f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.allowHDR=false;camera.allowMSAA=false;
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;
            var center=new Vector3(0,1.025f,0);camera.transform.position=center+new Vector3(.02f,.45f,5);camera.transform.LookAt(center);
            var target=new RenderTexture(768,960,24,RenderTextureFormat.ARGB32);target.Create();
            for(int i=0;i<3;i++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});
            var previous=RenderTexture.active;RenderTexture.active=target;var result=new Texture2D(768,960,TextureFormat.RGBA32,false);result.ReadPixels(new Rect(0,0,768,960),0,0);result.Apply();
            // Only the alpha contour survives. Discard every interior face/clothing/shading
            // pixel from the 3D render and fill one flat colour; the question mark stays UI text.
            var pixels=result.GetPixels();var flat=new Color(.84f,.83f,.79f,1);
            for(int i=0;i<pixels.Length;i++){float alpha=pixels[i].a;pixels[i]=alpha>0?new Color(flat.r,flat.g,flat.b,alpha):Color.clear;}
            result.SetPixels(pixels);result.Apply();string path=Folder+"/OpenSlotSilhouette.png";File.WriteAllBytes(path,result.EncodeToPNG());RenderTexture.active=previous;
            Object.DestroyImmediate(result);target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(model);Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(key.gameObject);Object.DestroyImmediate(fill.gameObject);foreach(var material in materials.Values)Object.DestroyImmediate(material);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D Make(string name,int width,int height,System.Func<int,int,Color> color)
        {
            var t=new Texture2D(width,height,TextureFormat.RGBA32,false);var p=new Color[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++)p[y*width+x]=color(x,y);t.SetPixels(p);t.Apply();
            string path=Folder+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
