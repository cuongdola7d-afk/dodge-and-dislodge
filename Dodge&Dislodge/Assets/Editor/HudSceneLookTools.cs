using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.Editor
{
    // Authoring only; run against the disposable project, copy back only reviewed presentation assets.
    public static class HudSceneLookTools
    {
        const string Gym="Assets/Art/Arena/SchoolGym/Revision_v003/";
        const string High="Assets/Art/Graphics/LowHigh_v001/";
        const string Look="Assets/Art/Graphics/GymColour_v002";
        static void Material(string name,Color color,float smoothness)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(Gym+name+".mat");
            if(!material)throw new Exception("Missing active gym material "+name);
            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smoothness);EditorUtility.SetDirty(material);
        }
        static void Lighting(M1ToyLookSettings lighting,bool high)
        {
            // Neutral upper fill keeps cream/skin clean; warm direct light supplies the sunlight.
            lighting.KeyColor=new Color(1,.965f,.90f);lighting.KeyIntensity=high?1.90f:1.85f;
            lighting.Sky=new Color(.68f,.77f,.90f);lighting.Equator=new Color(.53f,.56f,.62f);lighting.Ground=new Color(.43f,.42f,.39f);
            lighting.ShadowStrength=high?.50f:.42f;lighting.ReflectionIntensity=1.05f;
            // Rebuild the existing window cookie with proper threshold interpolation.
            // Mathf.SmoothStep(a,b,t) interpolates VALUES a..b, not edges as in shader smoothstep.
            var rotation=Quaternion.Euler(lighting.KeyEuler);var windows=new System.Collections.Generic.List<Vector2>();
            for(int bay=-4;bay<=4;bay++){var local=Quaternion.Inverse(rotation)*(new Vector3(bay*4.1f,8.1f,20.9f)-lighting.CookieOrigin);windows.Add(new Vector2(local.x,local.y));}
            var cookie=new Texture2D(512,512,TextureFormat.RGBA32,false,true);
            for(int y=0;y<512;y++)for(int x=0;x<512;x++)
            {
                var point=new Vector2((x/511f-.5f)*lighting.CookieSize.x,(y/511f-.5f)*lighting.CookieSize.y);float value=.42f;
                foreach(var window in windows)
                {
                    float dx=Mathf.Abs(point.x-window.x),dy=Mathf.Abs(point.y-window.y);
                    float edgeX=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.40f,1.85f,dx));
                    float edgeY=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,2.15f,dy));
                    float bars=dx<.07f||dy<.065f?.80f:1;
                    value=Mathf.Max(value,.42f+.56f*edgeX*edgeY*bars);
                }
                cookie.SetPixel(x,y,new Color(value,value,value,1));
            }
            cookie.Apply();string cookiePath=AssetDatabase.GetAssetPath(lighting.WindowCookie);
            File.WriteAllBytes(cookiePath,cookie.EncodeToPNG());UnityEngine.Object.DestroyImmediate(cookie);AssetDatabase.ImportAsset(cookiePath);
            // Existing window direction and cookie coordinate system remain aligned with the architecture.
            EditorUtility.SetDirty(lighting);
        }
        static VolumeProfile Grade(string name)
        {
            string path=Look+"/"+name+".asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
            T Component<T>() where T:VolumeComponent
            {
                if(profile.TryGet<T>(out var component))return component;
                component=profile.Add<T>(true);AssetDatabase.AddObjectToAsset(component,profile);return component;
            }
            var adjustments=Component<ColorAdjustments>();adjustments.postExposure.Override(.10f);adjustments.contrast.Override(10);adjustments.saturation.Override(6);adjustments.colorFilter.Override(Color.white);
            var balance=Component<WhiteBalance>();balance.temperature.Override(0);balance.tint.Override(0);
            var tone=Component<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
            // No bloom, vignette, depth of field, blur, or colour wash.
            foreach(var component in profile.components)EditorUtility.SetDirty(component);EditorUtility.SetDirty(profile);return profile;
        }
        public static void Generate()
        {
            Directory.CreateDirectory(Look);AssetDatabase.Refresh();
            HudArtTools.Generate();
            EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
            var graphics=Resources.Load<M6bGraphicsProfile>("M6bGraphicsProfile");
            graphics.FillColor=new Color(.86f,.93f,1);graphics.FillEuler=new Vector3(22,-55,0);graphics.FillIntensity=.28f;
            Lighting(layout.LightingOverride,false);Lighting(graphics.HighLighting,true);
            Material("Warm_Ivory_Plaster",new Color(.93f,.88f,.76f),.23f);
            Material("Ivory_Sills",new Color(.98f,.95f,.85f),.27f);
            Material("School_Navy_Padding",new Color(.055f,.16f,.31f),.25f);
            Material("School_Banner_Blue",new Color(.045f,.27f,.65f),.23f);
            Material("School_Banner_Orange",new Color(.96f,.30f,.12f),.23f);
            Material("Court_Blue",new Color(.035f,.27f,.67f),.28f);
            Material("Court_Orange",new Color(.88f,.25f,.10f),.28f);
            Material("Flat_Coral_Border",new Color(.91f,.25f,.19f),.33f);
            Material("Blue_Seats",new Color(.045f,.24f,.52f),.26f);
            Material("Blue_Steel_Rails",new Color(.055f,.14f,.28f),.32f);
            Material("Bleacher_Oak",new Color(.55f,.32f,.135f),.30f);
            // Same plank UVs/joints. Strengthen honey albedo without a full-screen yellow filter.
            const int size=1024;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int row=y/64,offset=(row*101+row/3*47)%256,xx=(x+offset)%size,col=xx/256;
                float variation=((row*31+col*17)%23-11)*.003f;
                float grain=Mathf.Sin(x*.10f+Mathf.Sin(y*.11f)*1.8f)*.0025f+Mathf.Sin(x*.029f+y*.18f)*.002f;
                var c=new Color(.78f+variation+grain,.535f+variation+grain,.30f+variation+grain);
                texture.SetPixel(x,y,y%64<2||xx%256<3?c*.84f:c);
            }
            texture.Apply();string texturePath=Look+"/HoneyMaple_1024.png";File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=8;importer.mipmapEnabled=true;importer.sRGBTexture=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            foreach(string path in new[]{Gym+"Maple_Satin_Clearcoat.mat",High+"High_Maple.mat"})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
                material.SetColor("_BaseColor",Color.white);material.SetColor("_SpecColor",new Color(.18f,.18f,.18f));
                if(path.Contains("High_Maple"))material.SetFloat("_GlossMapScale",1);else material.SetFloat("_Smoothness",.45f);
                EditorUtility.SetDirty(material);
            }
            graphics.LowGrading=Grade("Low_Colour");graphics.HighGrading=Grade("High_Colour");EditorUtility.SetDirty(graphics);AssetDatabase.SaveAssets();
            // Re-bake the existing probe after albedo/light changes, preserving its GUID and all scene geometry.
            var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(x=>x.type==LightType.Directional);
            QualitySettings.renderPipeline=layout.PresentationPipeline;M1ToyLook.ApplyEnvironment(layout.LightingOverride,sun);
            var fillObject=new GameObject(M6bGraphics.FillLightName);var fill=fillObject.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            fill.transform.rotation=Quaternion.Euler(graphics.FillEuler);fill.color=graphics.FillColor;fill.intensity=graphics.FillIntensity;
            var probe=layout.Gym.GetComponentInChildren<ReflectionProbe>();var reflectionPath=AssetDatabase.GetAssetPath(probe.customBakedTexture);
            var preview=GameObject.Find("Offline preview - hidden while connected");if(preview)preview.SetActive(false);
            if(!Lightmapping.BakeReflectionProbe(probe,reflectionPath))throw new Exception("Room reflection bake failed");AssetDatabase.ImportAsset(reflectionPath);
            UnityEngine.Object.DestroyImmediate(fillObject);
            Debug.Log("HUD_SCENE_LOOK_READY: reviewed assets only; original scene, camera, geometry and gameplay not saved");
        }
    }
}
