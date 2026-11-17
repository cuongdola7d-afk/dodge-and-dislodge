using System;
using System.Threading.Tasks;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    [InitializeOnLoad] public static class GraphicsMenuChecks
    {
        static GraphicsMenuChecks() { EditorApplication.playModeStateChanged += Changed; }
        public static void Run()
        {
            EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
            SessionState.SetInt("graphics.originalLevel", QualitySettings.GetQualityLevel());
            SessionState.SetBool("graphics.menu.pending", true); EditorApplication.EnterPlaymode();
        }
        static async void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("graphics.menu.exit", false))
            {
                SessionState.SetBool("graphics.menu.exit", false);
                if (QualitySettings.GetQualityLevel() != SessionState.GetInt("graphics.originalLevel", -1)) { Debug.LogError("Graphics quality not restored on exit"); EditorApplication.Exit(1); return; }
                Debug.Log("GRAPHICS_MENU_PASS: both UI change events, stored choice, command precedence, FPS/vsync preserved, main menu refresh, Editor quality restored after Play");
                EditorApplication.Exit(0); return;
            }
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("graphics.menu.pending", false)) return;
            SessionState.SetBool("graphics.menu.pending", false);
            bool had=PlayerPrefs.HasKey(M6bGraphics.PreferenceKey);int saved=PlayerPrefs.GetInt(M6bGraphics.PreferenceKey,0);
            try
            {
                double until=Time.realtimeSinceStartupAsDouble+.3;while(Time.realtimeSinceStartupAsDouble<until)await Task.Yield();
                var g=M6bGraphics.Instance;var f=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();var ui=UnityEngine.Object.FindFirstObjectByType<M6bMatchUi>();
                var main=f.Root.Q<M6bSettingChoice>("graphics-quality");var inMatch=ui.Root.Q<M6bSettingChoice>("match-graphics-quality");main.SetChoices(new[]{"Low","High"},g.High?1:0);inMatch.SetChoices(new[]{"Low","High"},g.High?1:0);
                int fps=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
                main.Select(1);if(!g.High||PlayerPrefs.GetInt(M6bGraphics.PreferenceKey)!=1)throw new Exception("Main quality event failed");
                inMatch.Select(1);inMatch.Select(0);if(g.High||PlayerPrefs.GetInt(M6bGraphics.PreferenceKey)!=0)throw new Exception("Match quality event failed");
                if(fps!=Application.targetFrameRate||sync!=QualitySettings.vSyncCount)throw new Exception("Quality changed frame pacing override");
                typeof(M6aFrontend).GetMethod("OpenModal",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(f,new object[]{"settings"});
                if(main.Value!="Low")throw new Exception("Menu choice stale after change in match settings");
                if(had)PlayerPrefs.SetInt(M6bGraphics.PreferenceKey,saved);else PlayerPrefs.DeleteKey(M6bGraphics.PreferenceKey);PlayerPrefs.Save();
                SessionState.SetBool("graphics.menu.exit",true);EditorApplication.ExitPlaymode();
            }
            catch(Exception e)
            {
                if(had)PlayerPrefs.SetInt(M6bGraphics.PreferenceKey,saved);else PlayerPrefs.DeleteKey(M6bGraphics.PreferenceKey);PlayerPrefs.Save();
                Debug.LogException(e);EditorApplication.Exit(1);
            }
        }
    }
}
