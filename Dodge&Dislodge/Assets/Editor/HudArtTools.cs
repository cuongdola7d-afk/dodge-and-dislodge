using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.Editor
{
    public static class HudArtTools
    {
        const string Folder = "Assets/Art/UI/GymHud_v003";
        // Run in the disposable validation project. Never opens/saves the user's current scene.
        public static void Generate() => Generate(false);
        public static void GeneratePortraits() => Generate(true);
        static void Generate(bool portraitsOnly)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var profile = AssetDatabase.LoadAssetAtPath<M6bHudStyle>("Assets/Resources/HudStyle.asset");
            if (!profile) { profile = ScriptableObject.CreateInstance<M6bHudStyle>(); AssetDatabase.CreateAsset(profile, "Assets/Resources/HudStyle.asset"); }
            var light = new GameObject("Portrait key").AddComponent<Light>(); light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(35,150,0); light.intensity = 1.35f; light.color = new Color(1,.96f,.89f);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.68f,.75f,.83f);
            RenderSettings.ambientEquatorColor = new Color(.55f,.56f,.57f); RenderSettings.ambientGroundColor = new Color(.4f,.35f,.28f);
            var camera = new GameObject("Static asset capture ONLY").AddComponent<Camera>(); camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = profile.Paper; camera.enabled = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(M1ProjectTools.PlayerPath).GetComponent<M1CharacterVisual>();
            for(int gender=0;gender<2;gender++)
            {
                var model = Object.Instantiate(gender==0 ? player.Character.gameObject : Resources.Load<GameObject>("FemaleCharacterVisual"));
                model.SetActive(true); model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity); model.transform.localScale=Vector3.one;
                if(player.FreeIdle)player.FreeIdle.SampleAnimation(model,0);
                var look = Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");
                foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    r.gameObject.SetActive(r.name.Contains("Body") || (gender==0 ? r.name.Contains("CurrentHair") : r.name=="DD_Female_Hair"));
                    r.updateWhenOffscreen=true; r.forceMatrixRecalculationPerRender=true;
                    r.sharedMaterials=r.sharedMaterials.Select(m=>{int index=System.Array.IndexOf(look.Originals,m);return index>=0?look.Trial[index]:m;}).ToArray();
                }
                camera.orthographicSize=.54f;var center=new Vector3(0,1.63f,0);
                camera.transform.position=center+Vector3.forward*5;camera.transform.LookAt(center);
                var texture=Save(camera,gender==0?"MalePortrait":"FemalePortrait",512);
                if(gender==0)profile.MalePortrait=texture;else profile.FemalePortrait=texture;
                Object.DestroyImmediate(model);
            }
            if(portraitsOnly){EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();Debug.Log("HUD_PORTRAITS_READY: original faces, no added brows or mouth");return;}
            if (!profile.HealIcon) foreach(var kind in new[]{M4bKind.Heal,M4bKind.Glove,M4bKind.Glue})
            {
                var model=Object.Instantiate(M4bPickupVisual.Prefab(kind));
                model.transform.rotation=Quaternion.Euler(0,180,0);
                var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                camera.orthographicSize=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*.68f;
                camera.transform.position=bounds.center+new Vector3(1.5f,.8f,5);camera.transform.LookAt(bounds.center);
                var texture=Save(camera,kind+"Icon",256);
                if(kind==M4bKind.Heal)profile.HealIcon=texture;else if(kind==M4bKind.Glove)profile.GloveIcon=texture;else profile.GlueIcon=texture;
                Object.DestroyImmediate(model);
            }
            profile.HeadingFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/Baloo2/Baloo2-ExtraBold.ttf");
            profile.BodyFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/Nunito/Nunito-Bold.ttf");
            profile.BlueHeart=Heart(camera,new Color32(20,145,255,255),"HeartBlue",false);
            profile.CoralHeart=Heart(camera,new Color32(255,91,66,255),"HeartCoral",false);
            profile.EmptyHeart=Heart(camera,new Color(.28f,.34f,.39f),"HeartEmpty",true);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();Debug.Log("HUD_ART_READY: portraits/items rendered from current player and pickup prefabs; no gameplay scene changes");
        }
        static Texture2D Heart(Camera camera,Color color,string name,bool empty)
        {
            // Smooth cubic outline, rasterized with a distance-based dome: no mesh facets or stretched glyph.
            var outline=new System.Collections.Generic.List<Vector2>();
            void Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d){for(int i=0;i<80;i++){float t=i/80f,u=1-t;outline.Add(u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d);}}
            Curve(new Vector2(0,.26f),new Vector2(-.18f,.55f),new Vector2(-.52f,.44f),new Vector2(-.48f,.15f));
            Curve(new Vector2(-.48f,.15f),new Vector2(-.46f,-.06f),new Vector2(-.15f,-.32f),new Vector2(0,-.46f));
            Curve(new Vector2(0,-.46f),new Vector2(.15f,-.32f),new Vector2(.46f,-.06f),new Vector2(.48f,.15f));
            Curve(new Vector2(.48f,.15f),new Vector2(.52f,.44f),new Vector2(.18f,.55f),new Vector2(0,.26f));
            const int size=256;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var q=new Vector2((x+.5f)/size-.5f,(y+.5f)/size-.5f)*1.10f;bool inside=false;float distance=10;
                for(int i=0,j=outline.Count-1;i<outline.Count;j=i++)
                {
                    var a=outline[i];var b=outline[j];var ab=b-a;float t=Mathf.Clamp01(Vector2.Dot(q-a,ab)/ab.sqrMagnitude);distance=Mathf.Min(distance,(q-a-t*ab).magnitude);
                    if((a.y>q.y)!=(b.y>q.y)&&q.x<(b.x-a.x)*(q.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                float signed=inside?distance:-distance,alpha=Mathf.Clamp01(signed*size/1.10f+.5f);
                if(empty)alpha*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.055f,distance));
                float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.065f,signed));
                float shade=.98f-.22f*edge+.06f*q.y-.04f*q.x;
                float highlight=.33f*Mathf.Exp(-((q.x+.27f)*(q.x+.27f)/.008f+(q.y-.27f)*(q.y-.27f)/.0025f));
                var result=Color.Lerp(color*shade,new Color(.91f,.96f,1),highlight);result.a=alpha;if(alpha==0)result=Color.clear;texture.SetPixel(x,y,result);
            }
            texture.Apply();string path=Folder+"/"+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D Save(Camera camera,string name,int size)
        {
            var target=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32){antiAliasing=4};target.Create();
            for(int frame=0;frame<3;frame++)RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            var previous=RenderTexture.active;RenderTexture.active=target;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,size,size),0,0);texture.Apply();
            string path=Folder+"/"+name+".png";File.WriteAllBytes(path,texture.EncodeToPNG());
            RenderTexture.active=previous;Object.DestroyImmediate(texture);target.Release();Object.DestroyImmediate(target);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
