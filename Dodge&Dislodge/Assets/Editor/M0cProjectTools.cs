using System;
using System.IO;
using DodgeDislodge.M0c;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0cProjectTools
    {
        [MenuItem("Dodge & Dislodge/M0c/Prepare recovery assets")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            M0bProjectTools.PrepareAssets();
            var prefab = PrefabUtility.LoadPrefabContents(M0bProjectTools.PrefabPath);
            try
            {
                if (prefab.GetComponent<M0cRecoveryState>() == null) prefab.AddComponent<M0cRecoveryState>();
                PrefabUtility.SaveAsPrefabAsset(prefab, M0bProjectTools.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(M0bProjectTools.ScenePath);
            // SDK's DA transport is internal; adding its installed component in Editor avoids using its
            // default 30s disconnect timeout on the FIRST connection (longer than the reconnect window).
            var daType = typeof(Unity.Services.Multiplayer.ISession).Assembly.GetType("Unity.Services.DistributedAuthority.DistributedAuthorityTransport", true);
            foreach (var root in scene.GetRootGameObjects())
            {
                var manager = root.GetComponent<NetworkManager>();
                if (manager == null) continue;
                if (root.GetComponent(daType) == null) root.AddComponent(daType);
                foreach (var transport in root.GetComponents<Unity.Netcode.Transports.UTP.UnityTransport>())
                { transport.DisconnectTimeoutMS = 4000; transport.ConnectTimeoutMS = 1000; transport.MaxConnectAttempts = 2; EditorUtility.SetDirty(transport); }
            }
            EditorSceneManager.SaveScene(scene);
            Validate();
        }
        [MenuItem("Dodge & Dislodge/M0c/Validate recovery assets")]
        public static void Validate()
        {
            M0bProjectTools.Validate();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath);
            if (prefab.GetComponent<M0cRecoveryState>() == null) throw new BuildFailedException("M0c RecoveryState missing on MatchState prefab.");
            var scene = EditorSceneManager.GetSceneByPath(M0bProjectTools.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(M0bProjectTools.ScenePath, OpenSceneMode.Additive);
            try
            {
                int count = 0;
                foreach (var root in scene.GetRootGameObjects()) count += root.GetComponentsInChildren<M0cRecoveryState>(true).Length;
                if (count != 1) throw new BuildFailedException("Scene requires exactly one recovery state on the persistent MatchState.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            M0cRegressionChecks.CheckSdkBridge();
            Debug.Log("[M0c] Recovery assets validated: one persistent MatchState/RecoveryState, version-specific SDK bridge present.");
        }
        [MenuItem("Dodge & Dislodge/M0c/Build Windows test")]
        public static void BuildWindows()
        {
            Prepare();
            Directory.CreateDirectory("Builds/M0cWindows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { M0bProjectTools.ScenePath }, target = BuildTarget.StandaloneWindows64,
                locationPathName = "Builds/M0cWindows/DodgeDislodge.exe", options = BuildOptions.Development });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("M0c Windows build failed: " + report.summary.result);
            Debug.Log("[M0c] Windows build succeeded: " + report.summary.outputPath);
        }
        public static void RunOfflineChecks()
        {
            Prepare();
            M0aOfflinePlayCheck.Run();
        }
    }
}
