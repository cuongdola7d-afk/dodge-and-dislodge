using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    public static class M6bProjectTools
    {
        public const string ScenePath = "Assets/Scenes/M6bFrontend.unity";
        public const string TreePath = "Assets/M6b/UI/Match.uxml";
        public const string ReferencePath = "docs/art-reference/m6b";
        // SINGLE SOURCE for NetworkConfig.ProtocolVersion of ScenePath. Bump it for ANY wire change
        // (NetworkVariable, RPC, INetworkSerializable snapshot, network prefab), then run
        // scripts/Validate-M6bSource.py. Every Editor tool that writes or reports the protocol reads this.
        public const ushort ProtocolVersion = 5;
        static void Check(bool value, string message) { if (!value) throw new BuildFailedException("[M6b] " + message); }

        [MenuItem("Dodge & Dislodge/M6b/Prepare scene")]
        public static void Prepare()
        {
            // Use Unity's copy/import/serialization, never hand-edit scene YAML or guess references.
            AssetDatabase.Refresh();
            if (!File.Exists(M6aProjectTools.ScenePath)) M6aProjectTools.Prepare();
            else M6aProjectTools.Validate();
            if (!File.Exists(ScenePath)) Check(AssetDatabase.CopyAsset(M6aProjectTools.ScenePath, ScenePath), "copy M6a scene");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var frontend = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<M6aFrontend>(true)).Single();
            var ui = frontend.GetComponent<M6bMatchUi>() ?? frontend.gameObject.AddComponent<M6bMatchUi>();
            ui.MatchTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreePath);
            scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Unity.Netcode.NetworkManager>(true)).Single().NetworkConfig.ProtocolVersion=ProtocolVersion;
            Check(ui.MatchTree != null, "import Match.uxml before scene binding");
            EditorUtility.SetDirty(ui); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(x => x.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets(); Validate();
        }

        [MenuItem("Dodge & Dislodge/M6b/Validate assets")]
        public static void Validate()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreePath);
            Check(asset != null, "Match visual tree imported");
            var tree = asset.CloneTree();
            foreach (string id in new[] { "match-ui", "hud", "left-hp", "right-hp", "scoreboard", "local-kit", "charge", "overlay", "result-score", "match-settings", "recovery-meter", "resume-dots" })
                Check(tree.Q(id) != null, "element " + id);
            foreach (string id in new[] { "primary", "secondary", "tertiary", "match-menu" }) Check(tree.Q<Button>(id) != null, "button " + id);
            Check(tree.Q("match-settings") != null && Resources.Load<StyleSheet>("UI/SettingsView") != null, "Settings screen host and stylesheet (controls are built by M6bSettingsView)");
            Check(tree.Query<TextField>().ToList().Count == 0, "no in-match text entry focus");
            var scene = EditorSceneManager.GetSceneByPath(ScenePath); bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var ui = roots.SelectMany(x => x.GetComponentsInChildren<M6bMatchUi>(true)).Single();
                Check(ui.MatchTree == asset, "scene tree binding");
                Check(roots.SelectMany(x => x.GetComponentsInChildren<M0a.M0aSessionController>(true)).Count() == 1, "single lifecycle owner");
                ushort sceneProtocol = roots.SelectMany(x => x.GetComponentsInChildren<Unity.Netcode.NetworkManager>(true)).Single().NetworkConfig.ProtocolVersion;
                Check(sceneProtocol == ProtocolVersion, "scene NetworkConfig.ProtocolVersion " + sceneProtocol + " != M6bProjectTools.ProtocolVersion " + ProtocolVersion);
                Check(roots.SelectMany(x => x.GetComponentsInChildren<M6aFrontend>(true)).Count() == 1, "one frontend");
                Check(ui.GetComponent<UIDocument>().panelSettings.referenceResolution == new Vector2Int(1920, 1080), "shared responsive reference resolution");
                Check(ui.GetComponent<M6aFrontend>().Theme.TargetFramesPerSecond == 60, "60 FPS presentation default");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("[M6b] Asset validation PASS. Not a render/layout or GUI test.");
        }

        [MenuItem("Dodge & Dislodge/M6b/Run offline checks")]
        public static void RunChecks()
        {
            M6aProjectTools.RunChecks(); // Existing frontend, M4a/b/c and SDK compatibility checks.
            // M0b asynchronous network checks run separately via M0aOfflinePlayCheck.Run.
            M1RegressionChecks.Run(); M2RegressionChecks.Run(); // M3 native physics requires the separate Play Mode suite.
            M6bPresentationChecks.Run();
            Prepare();
            Debug.Log("[M6b] Offline checks PASS. No Cloud, two-PC GUI or real network-loss claim.");
        }

        [MenuItem("Dodge & Dislodge/M6b/Build Windows")]
        public static void BuildVerified()
        {
            Check(!M6aJoinDiagnostic.Enabled, "Build M6b without the Join diagnostic command-line flag.");
            RunChecks(); PlayerSettings.enableFrameTimingStats = true;
            const string output = "Builds/M6bWindows/DodgeDislodge.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, locationPathName = output,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            Check(report.summary.result == BuildResult.Succeeded, "Windows build " + report.summary.result);
            // Written only AFTER a successful build: helps distinguish an old player from this artifact.
            using (var hash = System.Security.Cryptography.SHA256.Create())
            using (var stream = File.OpenRead(output))
                File.WriteAllText("Builds/M6bWindows/M6b-build.txt", "M6b\nUTC=" + DateTime.UtcNow.ToString("O") + "\nScene=" + ScenePath +
                    "\nBuildGUID=" + report.summary.guid + "\nExeSHA256=" + BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant() +
                    "\nDefaultDisconnectMS=4000\nJoinDiagnosticDefault=off\nGUI acceptance remains separate.\n");
            Debug.Log("[M6b] Windows build PASS " + output);
        }
    }
}
