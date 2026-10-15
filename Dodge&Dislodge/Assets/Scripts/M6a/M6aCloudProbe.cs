using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M4a;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    // Explicit development-only opt-in. Uses UI navigation events, not physical GUI input.
    public sealed class M6aCloudProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool host;
        string evidence;
        double until;
        M0aSessionController c;
        M6aFrontend ui;
        M0bMatchState Match => M0bMatchState.FindFor(c.Netcode);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            string role = M0aLocalSettings.Argument(args, "-dd-m6a-probe", "");
            if (role != "host" && role != "guest") return;
            var probe = new GameObject("Opt-in M6a UI Cloud scripted probe").AddComponent<M6aCloudProbe>();
            probe.host = role == "host";
            probe.evidence = M0aLocalSettings.Argument(args, "-dd-m6a-evidence", Application.temporaryCachePath + "/m6a-ui");
            probe.Run();
        }
        string Role => host ? "host" : "guest";
        string FileFor(string name) => Path.Combine(evidence, name);
        void Record(string text) { Directory.CreateDirectory(evidence); File.AppendAllText(FileFor(Role + ".txt"), DateTime.UtcNow.ToString("O") + " " + text + "\n"); Debug.Log("[M6a Cloud scripted] " + text); }
        void Signal(string name, string value = "ok") { Directory.CreateDirectory(evidence); File.WriteAllText(FileFor(name), value); }
        async Task Wait(Func<bool> condition, string reason)
        {
            while (!condition()) { if (Time.realtimeSinceStartupAsDouble > until || File.Exists(FileFor("CANCEL"))) throw new TimeoutException(reason); await Task.Yield(); }
        }
        void Check(bool valid, string reason) { if (!valid) throw new Exception(reason); }
        void Press(string button) { ui.B(button).Focus(); using (var ev = NavigationSubmitEvent.GetPooled()) ui.B(button).SendEvent(ev); }
        async Task Connect(bool create, string code = "")
        {
            ui.Show(M6aFrontend.View.Play);
            ui.Root.Q<TextField>("player-name").value = host ? "PlayerA" : "PlayerB";
            ui.Root.Q<TextField>("room-code").value = code;
            Press(create ? "create-action" : "join-action");
            await Wait(() => !c.UiBusy && !c.UiConnectPending, "connection operation");
            Check(c.Session != null, "UI connect failed: " + c.UiStatus);
            await Wait(() => Match?.Ready == true && c.GameReadyCount > 0 && ui.Current == M6aFrontend.View.Lobby, "Lobby snapshot");
        }
        async Task CaptureLobby()
        {
            if (host || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var panel = ui.GetComponent<UIDocument>().panelSettings;
            var previous = panel.targetTexture;
            var target = new RenderTexture(1920, 1080, 24); target.Create(); panel.targetTexture = target;
            double settle = Time.realtimeSinceStartupAsDouble + .7;
            await Wait(() => Time.realtimeSinceStartupAsDouble >= settle, "Lobby rendering");
            var active = RenderTexture.active; RenderTexture.active = target;
            var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
            File.WriteAllBytes(FileFor("lobby.png"), texture.EncodeToPNG());
            Destroy(texture); RenderTexture.active = active; panel.targetTexture = previous;
            target.Release(); Destroy(target);
            Record("Actual Windows Lobby render captured with real two-peer snapshot; NOT physical GUI clicks.");
        }
        async Task LeaveLobby()
        {
            Press("leave"); Press("modal-confirm");
            await Wait(() => !c.UiBusy && c.Session == null && !c.Netcode.IsListening && !c.Netcode.ShutdownInProgress && ui.Current == M6aFrontend.View.Play, "Leave cleanup/navigation");
        }
        async void Run()
        {
            int exit = 1;
            try {
                until = Time.realtimeSinceStartupAsDouble + 180; // Probe budget only; recovery15s unchanged.
                await Wait(() => (c = M0aSessionController.Instance) != null && (ui = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>())?.Root != null, "UI startup");
                if (host)
                {
                    if (M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-m6a-skip-cancel", "0") != "1") {
                    // Cancel an in-flight initial Create, including authentication/SDK completion guards.
                    ui.Show(M6aFrontend.View.Play);
                    ui.Root.Q<TextField>("player-name").value = "PlayerA";
                    Press("create-action");
                    Check(c.UiConnectPending, "Create not pending for Cancel");
                    await Wait(() => c.UiConnectPending && ui.B("back").enabledInHierarchy, "Cancel button enabled after starting operation");
                    Press("back");
                    await Wait(() => !c.UiBusy && !c.UiConnectPending && ui.Current == M6aFrontend.View.Main, "cancel old attempt before navigating");
                    Check(c.Session == null && !c.Netcode.IsListening && !c.Netcode.ShutdownInProgress, "Cancel left networking alive");
                    Record("Cancel pending Create -> cleanup -> Main; no attached room/NGO.");
                    // Second Cancel happens after auth, while Create's service mutation is actually in flight.
                    ui.Show(M6aFrontend.View.Play);
                    Press("create-action");
                    await Wait(() => c.UiConnectPending && c.UiStatus.StartsWith("Creating"), "SDK Create pending");
                    await Wait(() => c.UiConnectPending && ui.B("back").enabledInHierarchy, "Cancel button enabled after starting operation");
                    double cancelAt = Time.realtimeSinceStartupAsDouble;
                    Press("back");
                    await Wait(() => c.UiConnectCancellationPending || !c.UiConnectPending, "immediate SDK Cancel acknowledgement");
                    Check((Time.realtimeSinceStartupAsDouble - cancelAt) < 1, "Cancel UI waited for SDK drain");
                    Check(!ui.B("create-action").enabledInHierarchy && !ui.B("join-action").enabledInHierarchy,
                        "new connection enabled before cancelled attempt cleanup");
                    await Wait(() => !c.UiBusy && !c.UiConnectPending && ui.Current == M6aFrontend.View.Main, "SDK cancel/drain");
                    Check(c.Session == null && !c.Netcode.IsListening && !c.Netcode.ShutdownInProgress, "late Create revived session");
                    Record("Cancel pending SDK Create -> late handle cleanup -> Main; no revived room.");
                    }
                    await Connect(true);
                    Check(c.GameReadyCount == 1, "solo ready count");
                    Record("UI Create -> real NGO/snapshot -> Lobby; empty opponent slot");
                    Check(new M6aRoomPresenter(c).Player(1).Empty, "ghost opponent");
                    Signal("code.txt", c.Session.Code);
                }
                else
                {
                    await Wait(() => File.Exists(FileFor("code.txt")), "host code");
                    await Connect(false, File.ReadAllText(FileFor("code.txt")).Trim());
                }
                await Wait(() => c.GameReadyCount == 2 && ui.Current == M6aFrontend.View.Lobby, "two Lobby peers");
                var rooms = new M6aRoomPresenter(c);
                Check(rooms.Player(c.LocalSide).You && !rooms.Player(1 - c.LocalSide).Empty, "slot identity/roster");
                Press("copy"); Check(GUIUtility.systemCopyBuffer == c.Session.Code, "Copy code");
                Record("UI Lobby cards/YOU + Copy; ready2 requires NGO/snapshot.");
                await CaptureLobby();
                Signal(Role + "-lobby");
                await Wait(() => File.Exists(FileFor((host ? "guest" : "host") + "-lobby")), "peer Lobby observed");
                bool rejoin = M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-m6a-probe-flow", "full") != "ready";
                if (rejoin) {
                if (!host) { await LeaveLobby(); Record("Guest Leave -> clean Play screen."); Signal("guest-left"); }
                else
                {
                    await Wait(() => File.Exists(FileFor("guest-left")) && c.GameReadyCount == 1 && rooms.Player(1).Empty, "host remains after guest Leave");
                    Check(c.Session != null && Match.Snapshot.Phase == M0bPhase.Waiting, "guest closed room");
                    Record("Creator remains Waiting with empty opponent; rejoin allowed."); Signal("host-alone");
                }
                if (!host) {
                    await Wait(() => File.Exists(FileFor("host-alone")), "host alone");
                    string code = File.ReadAllText(FileFor("code.txt")).Trim();
                    try { await Connect(false, code); }
                    catch (Exception error) {
                        Record("First immediate rejoin failed (retained evidence): " + error.Message);
                        Check(c.Session == null && !c.Netcode.IsListening && !c.Netcode.ShutdownInProgress && !c.UiBusy, "failed Join not clean");
                        Record("Explicit scripted user Retry through UI after failed Join cleanup; no timeout/transport change.");
                        await Connect(false, code);
                    }
                }
                }
                await Wait(() => c.GameReadyCount == 2 && rooms.CanReady, "two-peer snapshot permits Ready");
                if (host)
                {
                    Press("ready-action"); await Wait(() => Match.Snapshot.Loop.LeftReady, "first Ready");
                    Check(Match.Snapshot.Phase == M0bPhase.Waiting, "solo Ready starts match");
                    Signal("host-ready");
                }
                else { await Wait(() => File.Exists(FileFor("host-ready")), "host Ready"); Press("ready-action"); }
                await Wait(() => Match.Snapshot.Phase == M0bPhase.Preparing && ui.Current == M6aFrontend.View.Gameplay, "auto preparation");
                Check(!c.ExternalUiBlocksInput && !c.FrontendVisible, "hidden UI blocks gameplay");
                Record("Both UI Ready -> existing Preparing countdown; logo/UI hidden; input flags released.");
                await Wait(() => Match.Snapshot.Phase == M0bPhase.Playing, "Playing after3s");
                Record("Playing reached through existing authority loop.");
                Signal(Role + "-playing");
                await Wait(() => File.Exists(FileFor((host ? "guest" : "host") + "-playing")), "both Playing");
                if (!host) { await c.RequestUiLeaveAsync(); Record("Playing Leave uses existing whole-match forfeit cleanup."); Signal("guest-forfeit"); }
                else
                {
                    await Wait(() => File.Exists(FileFor("guest-forfeit")) && Match.Snapshot.Phase == M0bPhase.MatchEnd, "forfeit result");
                    Check(Match.Snapshot.Loop.Reason == M4aEndReason.VoluntaryLeave, "forfeit law changed");
                    await c.RequestUiLeaveAsync(); Record("Creator terminal Leave cleans session.");
                }
                Record("PASS (same-PC real Auth/MPS/NGO/DA, scripted UI events; NOT physical GUI / hotspot recovery).");
                exit = 0;
            }
            catch (Exception error) { Record("FAIL " + error); }
            finally {
                if (c?.Session != null) await c.RequestUiLeaveAsync();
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
