using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M0b;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0bProjectTools
    {
        public const string PrefabPath = "Assets/M0b/M0bMatchState.prefab";
        public const string ScenePath = M0aProjectTools.ScenePath;

        [MenuItem("Dodge & Dislodge/M0b/Prepare state assets")]
        public static void PrepareAssets()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before preparing M0b assets.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            M0aProjectTools.Generate();
            Directory.CreateDirectory("Assets/M0b");
            AssetDatabase.Refresh();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                var temporary = new GameObject("M0b MatchState", typeof(NetworkObject), typeof(M0bMatchState));
                var net = temporary.GetComponent<NetworkObject>();
                net.DontDestroyWithOwner = true;
                var settings = new SerializedObject(net);
                settings.FindProperty("Ownership").intValue = (int)NetworkObject.OwnershipStatus.SessionOwner;
                settings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath);
                UnityEngine.Object.DestroyImmediate(temporary);
                AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                EditorUtility.SetDirty(prefab.GetComponent<NetworkObject>());
                PrefabUtility.SavePrefabAsset(prefab);
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (!scene.GetRootGameObjects().Any(root => root.GetComponent<M0bMatchState>() != null))
                PrefabUtility.InstantiatePrefab(prefab, scene);
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M0a/NetworkPrefabs.asset");
            if (!list.PrefabList.Any(p => p.Prefab == prefab))
            {
                list.Add(new NetworkPrefab { Prefab = prefab });
                EditorUtility.SetDirty(list);
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("[M0b] State assets prepared; existing M0a court/player configuration retained.");
        }

        [MenuItem("Dodge & Dislodge/M0b/Validate state assets")]
        public static void Validate()
        {
            M0aProjectTools.Validate();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Require(prefab != null && prefab.GetComponent<M0bMatchState>() != null, "MatchState prefab missing.");
            ValidateObject(prefab.GetComponent<NetworkObject>());
            var scene = EditorSceneManager.GetSceneByPath(ScenePath);
            bool loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var matches = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<M0bMatchState>(true)).ToArray();
                Require(matches.Length == 1, "Scene must contain exactly one persistent MatchState.");
                ValidateObject(matches[0].GetComponent<NetworkObject>());
                Require(matches[0].GetComponent<DodgeDislodge.M0a.M0aCapsule>() == null, "MatchState must be separate from the capsule.");
                var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M0a/NetworkPrefabs.asset");
                Require(list.PrefabList.Any(p => p.Prefab == prefab), "MatchState prefab needs network registration.");
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("[M0b] State asset validation passed: one scene object, SessionOwner, persist with owner, valid hashes/prefab.");
        }

        private static void ValidateObject(NetworkObject net)
        {
            var serialized = new SerializedObject(net);
            Require(serialized.FindProperty("Ownership").intValue == (int)NetworkObject.OwnershipStatus.SessionOwner, "MatchState ownership must be SessionOwner.");
            Require(net.DontDestroyWithOwner, "MatchState must survive its old owner disconnecting.");
            Require(serialized.FindProperty("GlobalObjectIdHash").longValue != 0, "MatchState object hash missing.");
        }

        [MenuItem("Dodge & Dislodge/M0b/Build Windows test")]
        public static void BuildWindows()
        {
            PrepareAssets();
            Directory.CreateDirectory("Builds/M0bWindows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/M0bWindows/DodgeDislodge.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"M0b Windows build: {report.summary.result}, errors={report.summary.totalErrors}");
            Debug.Log($"[M0b] Windows build passed: {report.summary.outputPath}");
        }
        public static void ValidateAndBuild() => BuildWindows();
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new BuildFailedException(message);
        }
    }
}
