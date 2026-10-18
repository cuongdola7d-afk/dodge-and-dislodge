using System;
using DodgeDislodge.M0a;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    // Batch-only check of scene startup. It deliberately performs no Authentication or session requests.
    public static class M0aOfflinePlayCheck
    {
        private static double _deadline;
        private static int _frames;
        private static bool _finished;
        private static bool _checksRunning;
        private static int _exitCode;
        private static int _errors;
        private static double _startAt;

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use batchmode for this offline Play check.");
            M0aProjectTools.Generate();
            M0aProjectTools.Validate();
            EditorSceneManager.OpenScene(M0aProjectTools.ScenePath);
            // This entry point runs only in an isolated batch project; allow clean SDK/domain startup.
            EditorSettings.enterPlayModeOptionsEnabled = false;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(M0aProjectTools.ScenePath, true) };
            _startAt = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += BeginPlay;
        }

        private static void BeginPlay()
        {
            if (EditorApplication.timeSinceStartup < _startAt) return;
            EditorApplication.update -= BeginPlay;
            SessionState.SetBool("dd.m0a.offline-check", true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void ResumeAfterDomainReload()
        {
            if (SessionState.GetBool("dd.m0a.offline-complete", false))
            {
                var result = SessionState.GetInt("dd.m0a.offline-result", 1);
                SessionState.SetBool("dd.m0a.offline-complete", false);
                EditorApplication.delayCall += () => EditorApplication.Exit(result);
                return;
            }
            if (!SessionState.GetBool("dd.m0a.offline-check", false)) return;
            SessionState.SetBool("dd.m0a.offline-check", false);
            _deadline = EditorApplication.timeSinceStartup + 240; // Batch suite budget; gameplay reconnect remains15 seconds.
            Application.logMessageReceived += ObserveLog;
            EditorApplication.update += Tick;
        }

        private static void ObserveLog(string condition, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
        }

        private static async void Tick()
        {
            if (_finished)
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.Exit(_exitCode);
                return;
            }
            if (EditorApplication.timeSinceStartup > _deadline)
            {
                Finish(1, "Offline Play check timed out.");
                return;
            }
            if (_checksRunning || !EditorApplication.isPlaying || ++_frames < 60) return;
            _checksRunning = true;
            try
            {
                var session = M0aSessionController.Instance;
                Require(session != null, "Session controller did not start.");
                Require(session.Session == null && session.PlayerId == "", "Offline startup must not contact UGS.");
                Require(!session.Netcode.IsListening && !session.CanControl, "Offline previews must not be playable network objects.");
                Require(session.Netcode.NetworkConfig.NetworkTopology == NetworkTopologyTypes.DistributedAuthority, "Expected DA topology.");
                var preview = GameObject.Find("Offline preview - hidden while connected");
                Require(preview != null && preview.activeInHierarchy && preview.transform.childCount == 2, "Expected two preview capsules.");
                Require(UnityEngine.Object.FindObjectsByType<M0aCapsule>(FindObjectsSortMode.None).Length == 0, "No network player should exist before joining.");
                Require(Camera.main != null && Camera.main.orthographic, "Expected fixed orthographic camera.");
                foreach (var corner in new[] { new Vector3(-10, 0, -6), new Vector3(-10, 0, 6), new Vector3(10, 0, -6), new Vector3(10, 0, 6) })
                {
                    var point = Camera.main.WorldToViewportPoint(corner);
                    Require(point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1 && point.z > 0, "Camera cropped the court.");
                }
                Require(M0aLocalSettings.ClampToHalf(new Vector3(30, 10, -30), 0) == new Vector3(-0.5f, 1, -5.5f), "Left half center/south boundary failed.");
                Require(M0aLocalSettings.ClampToHalf(new Vector3(-30, -10, 30), 1) == new Vector3(0.5f, 1, 5.5f), "Right half center/north boundary failed.");
                Require(M0aLocalSettings.ClampToHalf(new Vector3(-30, 1, 0), 0).x == -9.5f, "Left outer boundary failed.");
                Require(M0aLocalSettings.ClampToHalf(new Vector3(30, 1, 0), 1).x == 9.5f, "Right outer boundary failed.");
                Require(M0aLocalSettings.ValidProfile("m0a_editor") && M0aLocalSettings.ValidProfile("m0a_windows"), "Default profiles invalid.");
                Require(!M0aLocalSettings.ValidProfile("name with spaces") && !M0aLocalSettings.ValidProfile(new string('a', 31)), "Invalid profiles accepted.");
                await M0aRoomRegressionChecks.RunAsync(session.Netcode);
                if (System.IO.File.Exists(M3ProjectTools.SettingsPath)) M3RegressionChecks.Run();
                if (System.IO.File.Exists(M4cProjectTools.SettingsPath)) M4cNativeChecks.Run();
                if (System.IO.File.Exists(M0bProjectTools.PrefabPath))
                    await M0bRegressionChecks.RunAsync(session.Netcode);
                if (System.IO.File.Exists("Assets/Scripts/M0c/M0cRecoveryState.cs"))
                    await M0cRegressionChecks.RunAsync(session.Netcode);
                if (System.IO.File.Exists(M1ProjectTools.PlayerPath)) await M1NetworkChecks.RunAsync(session.Netcode);
                if (System.IO.File.Exists(M1ProjectTools.PlayerPath)) await M1CrouchNetworkChecks.RunAsync(session.Netcode);
                Require(_errors == 0, $"Observed {_errors} runtime errors.");
                Finish(0, "Offline Play check passed: scene startup, two previews, no automatic UGS/network start, camera, bounds, profiles and 9 room lifecycle regression groups. Online behavior NOT tested.");
            }
            catch (Exception exception) { Finish(1, exception.Message); }
        }

        private static void Finish(int code, string message)
        {
            _finished = true;
            _exitCode = code;
            if (code == 0) Debug.Log("[M0a] " + message);
            else Debug.LogError("[M0a] " + message);
            SessionState.SetInt("dd.m0a.offline-result", code);
            SessionState.SetBool("dd.m0a.offline-complete", true);
            EditorApplication.playModeStateChanged += ExitAfterStop;
            EditorApplication.ExitPlaymode();
        }

        private static void ExitAfterStop(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.Exit(_exitCode);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
