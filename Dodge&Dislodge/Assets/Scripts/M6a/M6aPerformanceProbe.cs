using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    public sealed class M6aPerformanceProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool host; string folder; double deadline;
        M0aSessionController c; M6aFrontend ui;
        M0bMatchState Match => M0bMatchState.FindFor(c.Netcode);
        string Role => host ? "host" : "guest";
        string Peer => host ? "guest" : "host";
        string FileFor(string name) => Path.Combine(folder, name);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install()
        {
            var args = Environment.GetCommandLineArgs(); var role = M0aLocalSettings.Argument(args, "-dd-perf-probe", "");
            if (role != "host" && role != "guest") return;
            var p = new GameObject("Opt-in performance Cloud scripted probe").AddComponent<M6aPerformanceProbe>(); p.host = role == "host";
            p.folder = M0aLocalSettings.Argument(args, "-dd-perf-evidence", Application.temporaryCachePath + "/m6a-performance"); p.Run();
        }
        void Signal(string key, string value = "ok") { Directory.CreateDirectory(folder); string temp = FileFor(key + "." + Role + ".tmp"); File.WriteAllText(temp, value); File.Move(temp, FileFor(key)); }
        void Record(string text) { Directory.CreateDirectory(folder); File.AppendAllText(FileFor(Role + ".txt"), DateTime.UtcNow.ToString("O") + " " + text + "\n"); Debug.Log("[M6a performance scripted] " + text); }
        async Task Wait(Func<bool> condition, string reason)
        { while (!condition()) { if (M6aPerformance.Now > deadline || File.Exists(FileFor(Peer + "-FAIL"))) throw new TimeoutException(reason); await Task.Yield(); } }
        async Task Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            string path = FileFor(name + ".png"); ScreenCapture.CaptureScreenshot(path);
            await Wait(() => File.Exists(path) && new FileInfo(path).Length > 1000, "render capture " + name);
        }
        async Task Hold(double seconds) { double end = M6aPerformance.Now + seconds; await Wait(() => M6aPerformance.Now >= end, "sample window"); }
        void Press(string name) { var b = ui.B(name); if (!b.enabledInHierarchy) throw new Exception("Disabled button: " + name); b.Focus(); using (var e = NavigationSubmitEvent.GetPooled()) b.SendEvent(e); }
        async Task Connect(bool create, string code = "")
        {
            ui.Show(M6aFrontend.View.Play); ui.Root.Q<TextField>("player-name").value = host ? "PlayerA" : "PlayerB"; ui.Root.Q<TextField>("room-code").value = code;
            await Wait(() => ui.B(create ? "create-action" : "join-action").enabledInHierarchy, "frontend state refreshed");
            Press(create ? "create-action" : "join-action"); await Wait(() => !c.UiBusy && !c.UiConnectPending, "connect/cleanup");
            if (c.Session == null) throw new Exception(c.UiStatus);
            await Wait(() => Match?.Ready == true && c.GameReadyCount > 0 && ui.Current == M6aFrontend.View.Lobby, "local snapshot ready");
        }
        async Task LeaveLobby() { Press("leave"); Press("modal-confirm"); await Wait(() => !c.UiBusy && c.Session == null && !c.Netcode.IsListening && ui.Current == M6aFrontend.View.Play, "Leave cleanup"); }
        async void Run()
        {
            int exit = 1;
            try {
                deadline = M6aPerformance.Now + 240;
                await Wait(() => (c = M0aSessionController.Instance) != null && (ui = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>())?.Root != null, "startup");
                Record("Main Menu sample, no service sign-in/allocation"); await Hold(12); await Capture("main");
                ui.Show(M6aFrontend.View.Play); await Hold(12); await Capture("play");
                for (int round = 0; round < 2; round++)
                {
                    if (host) { await Connect(true); Signal("code-" + round, c.Session.Code); }
                    else { await Wait(() => File.Exists(FileFor("code-" + round)), "Create code"); await Connect(false, File.ReadAllText(FileFor("code-" + round)).Trim()); }
                    await Wait(() => c.GameReadyCount == 2, "both NGO/snapshot ready");
                    Record("Lobby sample " + round); await Hold(round == 0 ? 12 : 6); if (round == 0) await Capture("lobby");
                    Signal(Role + "-lobby-" + round); await Wait(() => File.Exists(FileFor(Peer + "-lobby-" + round)), "Lobby barrier");
                    if (round == 1) { if (!host) { await LeaveLobby(); Signal("guest-left"); } else { await Wait(() => File.Exists(FileFor("guest-left")), "guest Leave"); await LeaveLobby(); } break; }
                    Press("ready-action"); await Wait(() => Match.Snapshot.Phase == M0bPhase.Playing, "Ready ->3s countdown ->Playing");
                    Record("Playing sample"); await Hold(15); await Capture("playing"); Signal(Role + "-played"); await Wait(() => File.Exists(FileFor(Peer + "-played")), "Playing barrier");
                    if (!host) { await c.RequestUiLeaveAsync(); Signal("guest-forfeit"); }
                    else { await Wait(() => File.Exists(FileFor("guest-forfeit")) && Match.Snapshot.Phase == M0bPhase.MatchEnd, "forfeit result"); await c.RequestUiLeaveAsync(); }
                    await Wait(() => c.Session == null && !c.UiBusy && !c.Netcode.IsListening, "terminal cleanup");
                    Signal(Role + "-clean"); await Wait(() => File.Exists(FileFor(Peer + "-clean")), "new-room barrier");
                }
                Record("PASS samples and two creates; real Cloud one PC, scripted UI, NOT physical GUI/laptop/temperature proof."); exit = 0;
            } catch (Exception e) { Record("FAIL " + e); Signal(Role + "-FAIL"); }
            finally { if (c?.Session != null) await c.RequestUiLeaveAsync(); M6aPerformance.Instance?.SetMeasurement(false);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(exit);
#else
                Application.Quit(exit);
#endif
            }
        }
#endif
    }
}
