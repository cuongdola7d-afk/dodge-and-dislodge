using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0dProjectTools
    {
        public const string ScenePath = "Assets/Scenes/M0dBallSpike.unity";
        public const string SettingsPath = "Assets/M0d/BallSettings.asset";
        [MenuItem("Dodge & Dislodge/M0d/Open ball spike")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Prepare();
            EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Dodge & Dislodge/M0d/Prepare missing ball assets")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Current M0a/c assets already exist. Validate without rewriting their scene.
            M0cProjectTools.Validate();
            Directory.CreateDirectory("Assets/M0d");
            AssetDatabase.Refresh();
            var settings = AssetDatabase.LoadAssetAtPath<M0dBallSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<M0dBallSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            if (settings.BallMaterial == null) settings.BallMaterial = MaterialAsset("Ball", "Universal Render Pipeline/Lit", Color.yellow);
            if (settings.ShadowMaterial == null) settings.ShadowMaterial = MaterialAsset("BallShadow", "Universal Render Pipeline/Unlit", new Color(0.03f, 0.03f, 0.03f));
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            var prefab = PrefabUtility.LoadPrefabContents(M0bProjectTools.PrefabPath);
            try
            {
                if (prefab.GetComponent<M0dBallState>() == null) prefab.AddComponent<M0dBallState>();
                PrefabUtility.SaveAsPrefabAsset(prefab, M0bProjectTools.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(M0bProjectTools.ScenePath, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            settings = AssetDatabase.LoadAssetAtPath<M0dBallSettings>(SettingsPath);
            if (!scene.GetRootGameObjects().Any(o => o.GetComponent<M0dArena>() != null))
            {
                var arena = new GameObject("M0d ball presentation and EXPERIMENTAL controls").AddComponent<M0dArena>();
                arena.Settings = settings;
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/M0a/Lines.mat");
                Wall("M0d West wall", new Vector3(-10.1f, 1.25f, 0), new Vector3(0.2f, 2.5f, 12.4f), mat);
                Wall("M0d East wall", new Vector3(10.1f, 1.25f, 0), new Vector3(0.2f, 2.5f, 12.4f), mat);
                Wall("M0d North wall", new Vector3(0, 1.25f, 6.1f), new Vector3(20, 2.5f, 0.2f), mat);
                Wall("M0d South wall (low, inner contact plane z=-6)", new Vector3(0, 0.075f, -6.1f), new Vector3(20, 0.15f, 0.2f), mat);
            }
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); Validate();
            Debug.Log("[M0d] Assets prepared: one persistent match/ball authority and one local visual per process.");
        }
        private static Material MaterialAsset(string name, string shader, Color color)
        {
            string path = "Assets/M0d/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader)) { color = color };
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }
        private static void Wall(string name, Vector3 position, Vector3 scale, Material mat)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = name;
            wall.transform.position = position; wall.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(wall.GetComponent<Collider>()); // Contact planes are evaluated only by the ball authority.
            if (mat != null) wall.GetComponent<Renderer>().sharedMaterial = mat;
        }
        [MenuItem("Dodge & Dislodge/M0d/Validate ball assets")]
        public static void Validate()
        {
            M0cProjectTools.Validate();
            var scene = EditorSceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var matches = roots.SelectMany(o => o.GetComponentsInChildren<M0bMatchState>(true)).ToArray();
                if (matches.Length != 1 || matches[0].GetComponent<M0dBallState>() == null || matches[0].GetComponent<M0cRecoveryState>() == null)
                    throw new BuildFailedException("M0d requires exactly one persistent MatchState + ball + recovery.");
                var n = matches[0].NetworkObject;
                if (!n.DontDestroyWithOwner || new SerializedObject(n).FindProperty("Ownership").intValue != (int)NetworkObject.OwnershipStatus.SessionOwner)
                    throw new BuildFailedException("M0d authority must persist and follow session owner.");
                var arena = roots.Select(o => o.GetComponent<M0dArena>()).Where(o => o != null).ToArray();
                if (arena.Length != 1 || arena[0].Settings == null || arena[0].Settings.BallMaterial == null || arena[0].Settings.ShadowMaterial == null) throw new BuildFailedException("M0d presentation/settings missing: count=" + arena.Length + ", settings=" + (arena.Length == 1 ? arena[0].Settings != null : false));
                var s = arena[0].Settings;
                if (s.Diameter != 0.3f || s.LowHeight != 0.45f || s.HighHeight != 1.6f || s.SlowSpeed != 12 || s.FastSpeed != 22
                    || !float.IsFinite(s.Gravity) || s.Gravity < 0
                    || !float.IsFinite(s.Restitution) || s.Restitution < 0 || s.Restitution > 1
                    || !float.IsFinite(s.DamageCutoffSpeed) || s.DamageCutoffSpeed < 0
                    || !float.IsFinite(s.FloorDrag) || s.FloorDrag < 0
                    || !float.IsFinite(s.WallRestitution) || s.WallRestitution < 0 || s.WallRestitution > 1
                    || s.MaxStep <= 0 || s.MaxStep > 0.02f || s.CapsuleRadius != 0.5f || s.CapsuleHeight != 2)
                    throw new BuildFailedException("M0d parameters disagree with spike geometry.");
                if (roots.SelectMany(o => o.GetComponentsInChildren<NetworkObject>()).Count() != 1)
                    throw new BuildFailedException("No independent ball NetworkObject should be present in scene.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("[M0d] Asset validation passed: geometry, authority, single snapshot, single local presentation.");
        }
        [MenuItem("Dodge & Dislodge/M0d/Build Windows test")]
        public static void BuildWindows()
        {
            Prepare();
            Directory.CreateDirectory("Builds/M0dWindows");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath },
                locationPathName = "Builds/M0dWindows/DodgeDislodge.exe", target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development });
            if (r.summary.result != BuildResult.Succeeded) throw new BuildFailedException("M0d Windows build failed: " + r.summary.result);
            Debug.Log("[M0d] Windows build succeeded: " + r.summary.outputPath);
        }
        public static void RunOfflineChecks()
        {
            Prepare(); M0dRegressionChecks.Run(); M0aOfflinePlayCheck.Run();
        }
    }
}
