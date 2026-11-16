using System;
using System.Collections.Generic;
using DodgeDislodge.M1;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.M6b
{
    // Local presentation only. Low/High share scene geometry and select material/lighting/grading assets.
    public sealed class M6bGraphics : MonoBehaviour
    {
        public const string PreferenceKey = "dd.m6b.graphics";
        public const string FillLightName = "Gym soft sky fill";
        public static M6bGraphics Instance { get; private set; }
        public static int Revision { get; private set; }
        public bool High { get; private set; }
        public M6bGraphicsProfile Profile { get; private set; }
        public M6bGraphicsRefinement Refinement {get;private set;}
        public bool RefinementEnabled {get;private set;}
        public static M6bGraphicsRefinement ActiveRefinement=>Instance&&Instance.RefinementEnabled?Instance.Refinement:null;
        ReflectionProbe[] probes;Texture[] originalReflections;
        public RenderPipelineAsset LowPipeline { get; private set; }
        RenderPipelineAsset previousPipeline;
        int previousQuality,lowQuality,highQuality;
        M1ArenaLayout layout;
        Camera camera;
        UniversalAdditionalCameraData cameraData;
        bool originalMSAA;
        AntialiasingMode originalAA;
        bool originalPostProcessing;
        Volume sceneGrading;
        Light skyFill;
        readonly Dictionary<Material, Material> highMaterials = new Dictionary<Material, Material>();
        readonly List<SceneMaterials> sceneMaterials = new List<SceneMaterials>();
        sealed class SceneMaterials { public Renderer Renderer; public Material[] Low, High; }

        public static M6bGraphics Install(GameObject owner)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "M6bFrontend") return null;
            if (Instance) return Instance;
            return owner.AddComponent<M6bGraphics>();
        }

        void Awake()
        {
            Profile = Resources.Load<M6bGraphicsProfile>("M6bGraphicsProfile");
            layout = FindFirstObjectByType<M1ArenaLayout>();
            if (!Profile || !Profile.HighPipeline || !Profile.HighLighting || !layout || !layout.PresentationPipeline)
            { Debug.LogWarning("[M6b Graphics] Profile unavailable; keeping scene presentation."); enabled = false; return; }
            Instance = this;
            Refinement=Resources.Load<M6bGraphicsRefinement>("GraphicsRefinement");
            string look=M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-graphics-look","");
            RefinementEnabled=Refinement&&(look=="refined"||(look!="previous"&&Refinement.Enabled));
            probes=layout.Gym?layout.Gym.GetComponentsInChildren<ReflectionProbe>(true):Array.Empty<ReflectionProbe>();
            originalReflections=new Texture[probes.Length];for(int i=0;i<probes.Length;i++)originalReflections[i]=probes[i].customBakedTexture;
            LowPipeline = layout.PresentationPipeline;
            previousPipeline = layout.PreviousPresentationPipeline;
            previousQuality = QualitySettings.GetQualityLevel();
            lowQuality = Array.IndexOf(QualitySettings.names, "Low"); highQuality = Array.IndexOf(QualitySettings.names, "High");
            foreach (var pair in Profile.Materials)
                if (pair.Low && pair.High) highMaterials[pair.Low] = pair.High;
            // The saved gym is static presentation; dynamic characters use their existing ToyLook binding.
            if (layout.Gym) foreach (var r in layout.Gym.GetComponentsInChildren<Renderer>(true))
            {
                var low = r.sharedMaterials; var high = (Material[])low.Clone(); bool changed = false;
                for (int i = 0; i < low.Length; i++)
                    if (low[i] && highMaterials.TryGetValue(low[i], out var material)) { high[i] = material; changed = true; }
                if(Refinement)foreach(var m in low)if(Refinement.Resolve(m,false))changed=true;
                if (changed) sceneMaterials.Add(new SceneMaterials { Renderer = r, Low = low, High = high });
            }
            camera = layout.Movement ? layout.Movement.CourtCamera : Camera.main;
            if (camera) { cameraData = camera.GetUniversalAdditionalCameraData(); originalMSAA = camera.allowMSAA; originalAA = cameraData.antialiasing; }
            if(cameraData)originalPostProcessing=cameraData.renderPostProcessing;
            if(Profile.LowGrading||Profile.HighGrading)
            {
                var gradingObject=new GameObject("Gym colour grading - local presentation");gradingObject.transform.SetParent(transform,false);
                sceneGrading=gradingObject.AddComponent<Volume>();sceneGrading.isGlobal=true;sceneGrading.priority=30;
            }
            if(Profile.FillIntensity>0)
            {
                var fillObject=new GameObject(FillLightName);fillObject.transform.SetParent(transform,false);
                skyFill=fillObject.AddComponent<Light>();skyFill.type=LightType.Directional;skyFill.shadows=LightShadows.None;
                skyFill.transform.rotation=Quaternion.Euler(Profile.FillEuler);skyFill.color=Profile.FillColor;skyFill.intensity=Profile.FillIntensity;
            }
            string argument = M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-quality", "");
            SetQuality(ChooseHigh(argument, PlayerPrefs.GetInt(PreferenceKey, 0) != 0), false);
        }

        public static bool ChooseHigh(string argument, bool savedHigh) =>
            string.Equals(argument, "high", StringComparison.OrdinalIgnoreCase) ? true :
            string.Equals(argument, "low", StringComparison.OrdinalIgnoreCase) ? false : savedHigh;

        public void SetQuality(bool high, bool save = true)
        {
            if (Instance != this || !Profile) return;
            High = high;
            int index = high ? highQuality : lowQuality;
            if (index >= 0 && QualitySettings.GetQualityLevel() != index)
            { int sync = QualitySettings.vSyncCount; QualitySettings.SetQualityLevel(index, true); QualitySettings.vSyncCount = sync; }
            QualitySettings.renderPipeline = high ? Profile.HighPipeline : LowPipeline;
            if (camera) { camera.allowMSAA = high || originalMSAA; cameraData.antialiasing = high ? AntialiasingMode.None : originalAA; }
            if(sceneGrading){sceneGrading.sharedProfile=RefinementEnabled?(high?Refinement.HighGrading:Refinement.LowGrading):(high?Profile.HighGrading:Profile.LowGrading);if(cameraData)cameraData.renderPostProcessing=sceneGrading.sharedProfile!=null||originalPostProcessing;}
            foreach (var entry in sceneMaterials) if (entry.Renderer) {
                if(RefinementEnabled){var materials=new Material[entry.Low.Length];for(int i=0;i<materials.Length;i++)materials[i]=Resolve(entry.Low[i]);entry.Renderer.sharedMaterials=materials;}
                else entry.Renderer.sharedMaterials = high ? entry.High : entry.Low;
            }
            if(skyFill){skyFill.color=RefinementEnabled?Refinement.FillColor:Profile.FillColor;skyFill.intensity=RefinementEnabled?Refinement.FillIntensity:Profile.FillIntensity;}
            for(int i=0;i<probes.Length;i++)if(probes[i])probes[i].customBakedTexture=RefinementEnabled&&Refinement.RoomReflection?Refinement.RoomReflection:originalReflections[i];
            Revision++;
            M1ToyLook.SetPresentationLighting(RefinementEnabled?(high?Refinement.HighLighting:Refinement.LowLighting):(high ? Profile.HighLighting : null));
            foreach (var binding in FindObjectsByType<M1ToyLookBinding>(FindObjectsInactive.Include, FindObjectsSortMode.None)) binding.Refresh();
            if (save) { PlayerPrefs.SetInt(PreferenceKey, high ? 1 : 0); PlayerPrefs.Save(); }
            Debug.Log("[M6b Graphics] " + (high ? "High" : "Low") + " / pipeline=" + QualitySettings.renderPipeline.name + " / local only");
        }

        public void SetRefinement(bool enabled){RefinementEnabled=enabled&&Refinement;SetQuality(High,false);}
        // Inverse of Resolve: the source material behind a Low/High replacement (any profile), or the material itself.
        public static Material Unresolve(Material material)
        {
            if(!Instance||!material)return material;
            if(Instance.Refinement)foreach(var s in Instance.Refinement.Surfaces)if(s.Original&&(s.Low==material||s.High==material))return s.Original;
            foreach(var pair in Instance.highMaterials)if(pair.Value==material)return pair.Key;
            return material;
        }
        public static Material Resolve(Material material) {
            if(!Instance||!material)return material;
            if(Instance.RefinementEnabled){var replacement=Instance.Refinement.Resolve(material,Instance.High);if(replacement)return replacement;}
            return Instance.High&&Instance.highMaterials.TryGetValue(material,out var variant)?variant:material;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            for(int i=0;i<probes.Length;i++)if(probes[i])probes[i].customBakedTexture=originalReflections[i];
            foreach (var entry in sceneMaterials) if (entry.Renderer) entry.Renderer.sharedMaterials = entry.Low;
            if (camera) { camera.allowMSAA = originalMSAA; cameraData.antialiasing = originalAA; }
            if(cameraData)cameraData.renderPostProcessing=originalPostProcessing;
            if(sceneGrading)Destroy(sceneGrading.gameObject);
            if(skyFill)Destroy(skyFill.gameObject);
            if (QualitySettings.GetQualityLevel() == lowQuality || QualitySettings.GetQualityLevel() == highQuality ||
                QualitySettings.renderPipeline == LowPipeline || QualitySettings.renderPipeline == Profile.HighPipeline)
            { int sync = QualitySettings.vSyncCount; QualitySettings.SetQualityLevel(previousQuality, true); QualitySettings.vSyncCount = sync; QualitySettings.renderPipeline = previousPipeline; }
            Instance = null; Revision++;
            M1ToyLook.SetPresentationLighting(null);
            foreach (var binding in FindObjectsByType<M1ToyLookBinding>(FindObjectsInactive.Include, FindObjectsSortMode.None)) binding.Refresh();
        }
    }
}
