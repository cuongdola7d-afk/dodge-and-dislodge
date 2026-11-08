using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using DodgeDislodge.M6a;

namespace DodgeDislodge.Editor
{
    // Opt-in smoke check in the open project. Never opens or saves a scene.
    [InitializeOnLoad]
    public static class MainMenuLiveCheck
    {
        const string Request = "Temp/MainMenuLiveCheck.request";
        const string Result = "Temp/MainMenuLiveCheck.txt";
        const string Pending = "dd.main.livecheck.pending";
        static double began;
        static bool captured;
        static MainMenuLiveCheck() { EditorApplication.update += Tick; }
        [MenuItem("Dodge & Dislodge/Checks/Current Main Menu")]
        public static void Run() { Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "run"); }
        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (SessionState.GetBool(Pending, false) && !EditorApplication.isPlayingOrWillChangePlaymode)
            { SessionState.SetBool(Pending, false); began = 0; captured = false; }
            if (!SessionState.GetBool(Pending, false))
            {
                if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(Request);
                if (SceneManager.GetActiveScene().name != "M6bFrontend")
                { File.WriteAllText(Result, "SKIP: open M6bFrontend first; scene untouched."); return; }
                SessionState.SetBool(Pending, true);
                EditorApplication.EnterPlaymode();
                return;
            }
            if (!EditorApplication.isPlaying) return;
            if (began == 0) began = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - began < 3) return;
            if (captured)
            {
                SessionState.SetBool(Pending, false); captured = false; began = 0;
                EditorApplication.ExitPlaymode(); return;
            }
            try
            {
                var ui = UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();
                if (!ui || ui.Current != M6aFrontend.View.Main || ui.Root == null) throw new Exception("Frontend not at Main: ui=" + (ui ? ui.Current.ToString() : "missing") + "; root=" + (ui && ui.Root != null));
                var main = ui.Root.Q("main");
                var image = ui.Root.Q<Image>("lobby-model-0");
                if (main == null || main.resolvedStyle.display == DisplayStyle.None || main.worldBound.width < 100) throw new Exception("Main panel not visible");
                if (ui.Root.Q(className: "main-soft-backdrop") == null || image == null || !image.image) throw new Exception("New layout or model render texture missing");
                var renders = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (renders.Length == 0) throw new Exception("No character skin in live scene");
                ScreenCapture.CaptureScreenshot("Temp/MainMenuLiveCheck.png");
                File.WriteAllText(Result, "PASS: actual open M6bFrontend; Main visible; new UI layout; model RenderTexture assigned; character skins=" + renders.Length + ". Screenshot queued. No scene save or network connection.");
                Debug.Log("[MainMenuLiveCheck] PASS in open project");
            }
            catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); Debug.LogException(e); }
            captured = true; began = EditorApplication.timeSinceStartup - 1;
        }
    }
}
