using System;
using System.IO;
using System.Linq;
using DodgeDislodge.M6a;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor
{
    public static class M6aProjectTools
    {
        public const string ScenePath = "Assets/Scenes/M6aFrontend.unity";
        public const string ThemePath = "Assets/M6a/FrontendTheme.asset";
        public const string PanelPath = "Assets/M6a/FrontendPanel.asset";
        public const string TreePath = "Assets/M6a/UI/Frontend.uxml";
        [MenuItem("Dodge & Dislodge/M6a/Open frontend")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Prepare();
            EditorSceneManager.OpenScene(ScenePath);
        }
        public static void Prepare()
        {
            if (!File.Exists(M4cProjectTools.ScenePath)) M4cProjectTools.Prepare();
            else M4cProjectTools.Validate(); // Existing gameplay scenes/configuration are read-only for M6a.
            AssetDatabase.Refresh();
            var theme = AssetDatabase.LoadAssetAtPath<M6aTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<M6aTheme>();
                theme.Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                theme.Backgrounds = new[] { Art("court-day"), Art("court-evening") };
                theme.BluePortrait = Art("player-blue"); theme.OrangePortrait = Art("player-orange");
                theme.SettingsIcon = Art("settings"); theme.HelpIcon = Art("info");
                theme.BallIcon = Art("ball"); theme.CodeIcon = Art("code"); theme.CopyIcon = Art("copy"); theme.Connector = Art("connector");
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            if (theme.Backgrounds == null || theme.Backgrounds.Length < 2 || theme.Backgrounds.Any(x => x == null)) theme.Backgrounds = new[] { Art("court-day"), Art("court-evening") };
            if (theme.BluePortrait == null) theme.BluePortrait = Art("player-blue");
            if (theme.OrangePortrait == null) theme.OrangePortrait = Art("player-orange");
            if (theme.SettingsIcon == null) theme.SettingsIcon = Art("settings");
            if (theme.HelpIcon == null) theme.HelpIcon = Art("info");
            if (theme.BallIcon == null) theme.BallIcon = Art("ball");
            if (theme.CodeIcon == null) theme.CodeIcon = Art("code");
            if (theme.CopyIcon == null) theme.CopyIcon = Art("copy");
            if (theme.Connector == null) theme.Connector = Art("connector");
            if (theme.TriangleIcon == null) theme.TriangleIcon = Art("triangle");
            EditorUtility.SetDirty(theme);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = .5f;
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/M6a/UI/RuntimeTheme.tss");
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            if (panel.themeStyleSheet == null) { panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/M6a/UI/RuntimeTheme.tss"); EditorUtility.SetDirty(panel); }
            if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(M4cProjectTools.ScenePath, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            // Reload after OpenScene, which may unload a panel retained only by the previous document.
            var frontend = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<M6aFrontend>()).SingleOrDefault();
            if (frontend == null)
            {
                var go = new GameObject("M6a Main Menu Play Lobby");
                var document = go.AddComponent<UIDocument>();
                document.panelSettings = panel;
                document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreePath);
                frontend = go.AddComponent<M6aFrontend>();
                frontend.Theme = theme;
            }
            if (frontend.Theme == null) frontend.Theme = theme;
            var bound = frontend.GetComponent<UIDocument>();
            if (bound.panelSettings == null) bound.panelSettings = panel;
            if (bound.visualTreeAsset == null) bound.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreePath);
            var documentData = new SerializedObject(bound);
            documentData.FindProperty("m_PanelSettings").objectReferenceValue = panel;
            documentData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bound); EditorUtility.SetDirty(frontend);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(x => x.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
        }
        static Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/M6a/Art/" + name + ".png");
        [MenuItem("Dodge & Dislodge/M6a/Validate frontend")]
        public static void Validate()
        {
            var theme = AssetDatabase.LoadAssetAtPath<M6aTheme>(ThemePath);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TreePath);
            Check(theme != null && panel != null && tree != null, "theme/panel/tree");
            Check(theme.Backgrounds.Length >= 2 && theme.Backgrounds.All(x => x != null), "separate slideshow art");
            Check(theme.BluePortrait != null && theme.OrangePortrait != null && theme.SettingsIcon != null && theme.HelpIcon != null && theme.CopyIcon != null && theme.Connector != null && theme.TriangleIcon != null, "separate UI images");
            Check(theme.TargetFramesPerSecond >= 30 && theme.TargetFramesPerSecond <= 120 && theme.StatusRefreshSeconds > 0 && theme.LowQualityPipeline != null, "presentation budget configuration");
            Check(theme.HoverScale >= 1 && theme.FadeSeconds > 0 && theme.SlideSeconds >= theme.FadeSeconds, "animation settings");
            var instance = tree.CloneTree();
            foreach (string name in new[] { "main", "logo", "play-screen", "lobby", "character-screen", "modal" }) Check(instance.Q(name) != null, name);
            foreach (string name in new[] { "play", "character", "quit", "back", "leave", "copy", "settings", "help" }) Check(instance.Q<Button>(name) != null, "button " + name);
            foreach (string name in new[] { "create-action", "join-action", "ready-action", "modal-confirm" }) Check(instance.Q(name)?.Q<Button>() != null, "shared button template " + name);
            Check(instance.Q<TextField>("player-name") != null && instance.Q<TextField>("room-code") != null, "real editable fields");
            Check(instance.Q("main").Contains(instance.Q("logo")), "logo belongs only to Main");
            Check(instance.Query<Button>().ToList().All(x => !x.text.Contains("Quick") && !x.text.Contains("START")), "no Quick Match / Start");
            var scene = EditorSceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try {
                var roots = scene.GetRootGameObjects();
                Check(roots.SelectMany(x => x.GetComponentsInChildren<M6aFrontend>()).Count() == 1, "one frontend");
                Check(roots.SelectMany(x => x.GetComponentsInChildren<M0a.M0aSessionController>()).Count() == 1, "one network controller");
                Check(roots.SelectMany(x => x.GetComponentsInChildren<M4c.M4cPrototype>()).Count() == 1, "M4c retained");
                var view = roots.SelectMany(x => x.GetComponentsInChildren<M6aFrontend>()).Single();
                Check(view.Theme == theme && view.GetComponent<UIDocument>().panelSettings == panel && view.GetComponent<UIDocument>().visualTreeAsset == tree, "scene asset bindings: theme=" + (view.Theme == theme) + " panel=" + (view.GetComponent<UIDocument>().panelSettings == panel) + " tree=" + (view.GetComponent<UIDocument>().visualTreeAsset == tree));
            } finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("[M6a] Asset validation PASS: separate UXML/USS/template/theme/art; one M4c room controller; logo Main only.");
        }
        public static void RunChecks()
        {
            Prepare();
            Check(M6aRoomPresenter.Validate("", "", true).Length != 0, "empty name");
            Check(M6aRoomPresenter.Validate("\n\t", "", true).Length != 0, "control-only name");
            Check(M6aRoomPresenter.Validate("Player A", "", true) == "", "create without code");
            Check(M6aRoomPresenter.Validate("Player B", "", false).Length != 0, "missing code");
            Check(M6aRoomPresenter.Validate("Player B", " A7K9Q2 ", false) == "", "valid trimmed code");
            Check(M6aRoomPresenter.Validate("Player B", "A! X", false).Length != 0, "invalid code");
            M0cRegressionChecks.CheckSdkBridge();
            M6aSdkTiming.CheckProxy(Check);
            Check(M6aJoinDiagnostic.Parse("")==4000 && M6aJoinDiagnostic.Parse("4000")==4000 && M6aJoinDiagnostic.Parse("12000")==12000,"explicit lobby diagnostic / unchanged default");
            bool rejected=false;try { M6aJoinDiagnostic.Parse("30000"); } catch(System.ArgumentException) {rejected=true;}
            Check(rejected,"unsupported diagnostic timeout rejected before SDK");
            Check(M0c.M0cScopedNetworkHandler.FreshConnectAttempts("2") == 2 && M0c.M0cScopedNetworkHandler.FreshConnectAttempts("4") == 4
                && M0c.M0cScopedNetworkHandler.FreshConnectAttempts("999") == 4, "fresh A/B accepts only 2 or 4; bounded fallback");
            M4aRegressionChecks.Run();
            M4bRegressionChecks.Run();
            M4cRegressionChecks.Run();
            string failure = M6aConnectionMetrics.DescribeFailure(new Unity.Services.Core.RequestFailedException(45408, "private-message", new InvalidOperationException("secret-body")));
            Check(failure.Contains("45408") && failure.Contains("InvalidOperationException") && !failure.Contains("private-message") && !failure.Contains("secret-body"), "safe error kind/code only");
            Check(M6aConnectionMetrics.IsCurrentNetworkStep("transport-Connect/sourceAttempt=2/client=4", 2), "current timing callback");
            Check(!M6aConnectionMetrics.IsCurrentNetworkStep("transport-Connect/sourceAttempt=1/client=4", 2) && !M6aConnectionMetrics.IsCurrentNetworkStep("handler-start-completed/current=False", 2), "old timing callbacks ignored");
            Check(M6aPerformance.ChooseVSync(60, 60) == 1 && M6aPerformance.ChooseVSync(59.94, 60) == 1, "60Hz VSync policy");
            Check(M6aPerformance.ChooseVSync(120, 60) == 2 && M6aPerformance.ChooseVSync(240, 60) == 4, "VSync divisors");
            Check(M6aPerformance.ChooseVSync(144, 60) == 0 && M6aPerformance.ChooseVSync(75, 60) == 0 && M6aPerformance.ChooseVSync(360, 60) == 0, "fallback software60");
            Check(M6aPerformance.ChooseVSync(60, -1) == 0 && M6aPerformance.ChooseVSync(0, 60) == 0, "uncapped/unknown refresh policy");
            Debug.Log("[M6a] Offline regression PASS (not GUI / not Cloud).");
        }
        public static void Check(bool valid, string message) { if (!valid) throw new BuildFailedException("[M6a] " + message); }
        [MenuItem("Dodge & Dislodge/M6a/Build Windows")]
        public static void BuildVerified()
        {
            RunChecks();
            M0cRegressionChecks.CheckSdkBridge();
            PlayerSettings.enableFrameTimingStats = true;
            Directory.CreateDirectory("Builds/M6aWindows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, locationPathName = "Builds/M6aWindows/DodgeDislodge.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("M6a build " + report.summary.result);
            Debug.Log("[M6a] Windows build PASS " + report.summary.outputPath);
        }
        public static void RunCloudProbeEditor() { Prepare(); EditorSceneManager.OpenScene(ScenePath); EditorApplication.isPlaying = true; }
        public static void RunUiChecks() { RunChecks(); EditorSceneManager.OpenScene(ScenePath); M6aUiChecks.Begin(); }
    }
}
