using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DodgeDislodge.M1;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.Editor
{
    public static class GraphicsQualityTools
    {
        public const string Folder = "Assets/Art/Graphics/LowHigh_v001";
        const string Gym = "Assets/Art/Arena/SchoolGym/Revision_v003/";
        public static void PreparePeerFixture()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            var source=UnityEngine.Object.FindFirstObjectByType<M0b.M0bMatchState>();
            var copy=UnityEngine.Object.Instantiate(source.gameObject);
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Editor/GraphicsPeerFixture.prefab");
            UnityEngine.Object.DestroyImmediate(copy);
        }
        [MenuItem("Dodge & Dislodge/Graphics/Create or update High assets")]
        public static void CreateAssets()
        {
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var pipeline = Copy<UniversalRenderPipelineAsset>(Gym + "Gym_PC_RPAsset.asset", Folder + "/High_Pipeline.asset");
            var renderer = Copy<UniversalRendererData>("Assets/Settings/PC_Renderer.asset", Folder + "/High_Renderer.asset");
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.FindProperty("m_MSAA").intValue = 4;
            so.FindProperty("m_RenderScale").floatValue = 1;
            // Original early cascades mostly cover space between the distant camera and court.
            so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.50f, .70f, .86f);
            so.FindProperty("m_CascadeBorder").floatValue = .10f;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var feature in renderer.rendererFeatures)
            {
                if (!(feature is ScreenSpaceAmbientOcclusion)) continue;
                var ao = new SerializedObject(feature);
                ao.FindProperty("m_Settings.Intensity").floatValue = .34f;
                ao.FindProperty("m_Settings.DirectLightingStrength").floatValue = .12f;
                ao.FindProperty("m_Settings.Radius").floatValue = .25f;
                ao.FindProperty("m_Settings.Samples").intValue = 0;
                ao.FindProperty("m_Settings.BlurQuality").intValue = 0;
                ao.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(feature);
            }
            var lighting = Copy<M1ToyLookSettings>(Gym + "Gym_Daylight.asset", Folder + "/High_Daylight.asset");
            lighting.KeyIntensity = 1.50f;
            lighting.ShadowStrength = .48f;
            lighting.Sky = new Color(.70f, .77f, .85f);
            lighting.Equator = new Color(.60f, .63f, .66f);
            lighting.Ground = new Color(.49f, .48f, .45f);
            lighting.ReflectionIntensity = 1;
            EditorUtility.SetDirty(lighting);

            var profile = AssetDatabase.LoadAssetAtPath<M6bGraphicsProfile>("Assets/Resources/M6bGraphicsProfile.asset");
            if (!profile) { profile = ScriptableObject.CreateInstance<M6bGraphicsProfile>(); AssetDatabase.CreateAsset(profile, "Assets/Resources/M6bGraphicsProfile.asset"); }
            profile.HighPipeline = pipeline; profile.HighLighting = lighting;
            var pairs = new List<M6bGraphicsProfile.MaterialPair>();
            var floor = Copy<Material>(Gym + "Maple_Satin_Clearcoat.mat", Folder + "/High_Maple.mat");
            floor.SetFloat("_BumpScale", .16f);
            var map = new Texture2D(512, 512, TextureFormat.RGBA32, true, true);
            for (int y = 0; y < 512; y++) for (int x = 0; x < 512; x++)
            {
                float smoothness = .46f + .02f * Mathf.Sin(y * Mathf.PI / 16) + .01f * Mathf.Sin(x * Mathf.PI / 128 + y * .2f);
                // Data map is linear. Match the original sRGB .17 specular color (~.025 linear),
                // rather than storing .17 linear and multiplying floor reflectance sevenfold.
                map.SetPixel(x, y, new Color(.025f, .025f, .025f, smoothness));
            }
            map.Apply(); string path = Folder + "/Maple_SpecSmoothness_512.png";
            File.WriteAllBytes(path, map.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(map); AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false; importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = false;
            importer.SaveAndReimport();
            floor.SetTexture("_SpecGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            floor.SetFloat("_Smoothness", 1); floor.EnableKeyword("_SPECGLOSSMAP"); EditorUtility.SetDirty(floor);
            pairs.Add(new M6bGraphicsProfile.MaterialPair { Low = AssetDatabase.LoadAssetAtPath<Material>(Gym + "Maple_Satin_Clearcoat.mat"), High = floor });
            foreach (var low in Resources.Load<M1ToyLookSettings>("MaleToyLookSettings").Trial.Distinct())
            {
                var high = Copy<Material>(AssetDatabase.GetAssetPath(low), Folder + "/High_" + low.name + ".mat");
                // Preserve every base color/texture and property block; only surface response changes.
                float smooth = low.name.Contains("Turquoise") ? .44f : low.name.Contains("Hair") ? .48f :
                    low.name.Contains("Face") || low.name.Contains("Nose") ? .38f : low.name.Contains("Eye") ? .70f : .18f;
                high.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(high);
                pairs.Add(new M6bGraphicsProfile.MaterialPair { Low = low, High = high });
            }
            profile.Materials = pairs.ToArray(); EditorUtility.SetDirty(profile);
            // Register both assets so URP build-time stripping retains the features used by
            // runtime quality switching. Keep the old PC/Mobile entries and platform defaults.
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            foreach (var name in new[] { "Low", "High" })
            {
                int index = -1;
                for (int i = 0; i < levels.arraySize; i++) if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) index = i;
                if (index < 0) { index = levels.arraySize; levels.InsertArrayElementAtIndex(index); }
                var entry = levels.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("name").stringValue = name;
                entry.FindPropertyRelative("customRenderPipeline").objectReferenceValue = name == "High" ? pipeline : AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Gym + "Gym_PC_RPAsset.asset");
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline); EditorUtility.SetDirty(renderer); AssetDatabase.SaveAssets();
            Debug.Log("GRAPHICS_ASSETS_READY " + pairs.Count + " separate material pairs; original Low assets unchanged");
        }
        static T Copy<T>(string source, string destination) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(destination);
            if (!asset) { if (!AssetDatabase.CopyAsset(source, destination)) throw new Exception("Copy failed: " + source); asset = AssetDatabase.LoadAssetAtPath<T>(destination); }
            return asset;
        }
    }
}
