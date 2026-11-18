using System;
using DodgeDislodge.M0a;
using DodgeDislodge.M6a;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor
{
    // Real runtime UI tree + scripted UI events. Explicitly NOT physical mouse/keyboard GUI evidence.
    public static class M6aUiChecks
    {
        static double until, next;
        static int step;
        static bool done;
        public static void Begin() { EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; step = 0; done = false; until = EditorApplication.timeSinceStartup + 40; next = 0; EditorApplication.update += Tick; EditorApplication.isPlaying = true; }
        static void Press(M6aFrontend ui, string name) { var button = ui.B(name); button.Focus(); using (var ev = NavigationSubmitEvent.GetPooled()) button.SendEvent(ev); }
        static void Tick()
        {
            if (done) return;
            try {
                if (EditorApplication.timeSinceStartup > until) throw new Exception("runtime UI fixture timeout");
                if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
                var ui = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();
                if (ui?.Root == null) return;
                var c = M0aSessionController.Instance;
                if (step == 0) {
                    M6aProjectTools.Check(ui.Current == M6aFrontend.View.Main && c.InputBlocked, "Main blocks gameplay");
                    M6aProjectTools.Check(c.Session == null && !c.Netcode.IsListening, "menu no implicit network");
                    ui.B("character").Focus();
                    step++; next = EditorApplication.timeSinceStartup + 1;
                } else if (step == 1) {
                    M6aProjectTools.Check(ui.B("character").ClassListContains("active"), "keyboard focus highlight");
                    M6aProjectTools.Check(Mathf.Abs(ui.B("character").resolvedStyle.scale.value.x - 1) < .001f, "focus keeps menu size stable");
                    ui.Show(M6aFrontend.View.Play); ui.Root.Q<TextField>("player-name").Focus(); step++; next = EditorApplication.timeSinceStartup + 1;
                } else if (step == 2) {
                    M6aProjectTools.Check(ui.Root.Q("main").resolvedStyle.display == DisplayStyle.None, "logo hidden in Play");
                    M6aProjectTools.Check(ui.Root.panel.focusController.focusedElement is TextElement || ui.Root.panel.focusController.focusedElement is TextField, "Play text focus");
                    ui.Root.Q<TextField>("player-name").value = "";
                    ui.B("join-action").Focus();
                    using(var ev = NavigationSubmitEvent.GetPooled()) ui.B("join-action").SendEvent(ev);
                    step++; next = EditorApplication.timeSinceStartup + 1;
                } else if (step == 3) {
                    M6aProjectTools.Check(ui.Root.Q<Label>("play-status").text == "Enter a player name." && !c.UiBusy && c.Session == null, "input validation does not start SDK: status=" + ui.Root.Q<Label>("play-status").text + " busy=" + c.UiBusy);
                    ui.Show(M6aFrontend.View.Character);
                    M6aProjectTools.Check(ui.Root.Q("main").resolvedStyle.display == DisplayStyle.None, "Character no logo");
                    ui.Show(M6aFrontend.View.Gameplay);
                    M6aProjectTools.Check(Camera.main.cullingMask != 0 && Camera.main.allowHDR, "gameplay camera render flags restored");
                    M6aProjectTools.Check(!c.FrontendVisible && !c.ExternalUiBlocksInput && ui.Root.style.display == DisplayStyle.None && ui.Root.pickingMode == PickingMode.Ignore, "hidden UI releases input/picking");
                    ui.Show(M6aFrontend.View.Main); step++; next = EditorApplication.timeSinceStartup + 1;
                } else if (step == 4) {
                    Press(ui, "settings");
                    M6aProjectTools.Check(ui.Root.Q("settings-view").style.display == DisplayStyle.Flex && !ui.Root.Q("main").enabledInHierarchy, "Settings screen traps underlying navigation");
                    M6aProjectTools.Check(ui.Root.Q("volume") is DodgeDislodge.M6b.M6bSettingSlider && ui.Root.Q("slideshow") is DodgeDislodge.M6b.M6bSettingToggle && ui.Root.Q("graphics-quality") is DodgeDislodge.M6b.M6bSettingChoice, "real settings controls");
                    Press(ui, "settings-back");
                    M6aProjectTools.Check(ui.Root.Q("main").enabledInHierarchy && ui.Root.Q("settings-view").style.display == DisplayStyle.None, "settings close restores controls");
                    Press(ui, "help");
                    M6aProjectTools.Check(ui.Root.Q<Label>("modal-title").text == "HOW TO PLAY", "info modal");
                    Press(ui, "modal-close");
                    Press(ui, "quit");
                    M6aProjectTools.Check(ui.Root.Q<Label>("modal-title").text == "Close Dodge & Dislodge?", "Quit confirmation (lần sửa 018 title)");
                    Press(ui, "modal-close");
                    M6aProjectTools.Check(Camera.main.cullingMask == 0 && !Camera.main.allowHDR, "opaque Main skips covered world while UI remains active");
                    M6aProjectTools.Check(ui.Current == M6aFrontend.View.Main && !c.UiBusy && c.Session == null, "cancel Quit has no networking side effect");
                    step++; next = EditorApplication.timeSinceStartup + .5;
                } else {
                    Debug.Log("[M6a] Runtime UI scripted PASS: real visual tree, keyboard focus/stable size, Play validation, screen/logo visibility, hidden picking/input release, Settings/info/Quit-cancel modal trap. NOT physical GUI clicks.");
                    done = true; EditorApplication.update -= Tick; EditorApplication.isPlaying = false;
                    EditorApplication.delayCall += () => { if (Application.isBatchMode) EditorApplication.Exit(0); };
                }
            } catch (Exception e) {
                done = true; EditorApplication.update -= Tick; Debug.LogException(e); EditorApplication.isPlaying = false;
                EditorApplication.delayCall += () => { if (Application.isBatchMode) EditorApplication.Exit(1); };
            }
        }
    }
}
