#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    // Opt-in real Cloud API test driven through the frontend. NOT physical mouse/keyboard GUI evidence.
    public sealed class M6aCreateTimingProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-create-timing-probe", "0") != "1") return;
            new GameObject("Opt-in bounded Create timing Cloud scripted probe").AddComponent<M6aCreateTimingProbe>().Run();
        }
        M0aSessionController controller; M6aFrontend ui; string evidence;
        void Record(string value)
        {
            Directory.CreateDirectory(evidence);
            File.AppendAllText(Path.Combine(evidence, "results.txt"), DateTime.UtcNow.ToString("O") + " " + value + "\n");
            Debug.Log("[M6a Create Cloud scripted] " + value);
        }
        static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
        async Task Wait(Func<bool> condition, string why)
        {
            double until = Time.realtimeSinceStartupAsDouble + 400; // Harness budget; never an SDK/recovery timeout.
            while (!condition()) { if (Time.realtimeSinceStartupAsDouble > until) throw new TimeoutException(why); await Task.Yield(); }
        }
        void Press(string button)
        {
            Check(ui.B(button).enabledInHierarchy, "UI disabled " + button);
            ui.B(button).Focus(); using (var ev = NavigationSubmitEvent.GetPooled()) ui.B(button).SendEvent(ev);
        }
        async Task BeginCreate(string label)
        {
            ui.Show(M6aFrontend.View.Play); ui.Root.Q<TextField>("player-name").value = "Create timing test";
            await Wait(() => ui.B("create-action").enabledInHierarchy, "Create control");
            Record(label + " press Create"); Press("create-action");
            Check(controller.UiConnectPending, "Create pending");
        }
        async Task Ready(string label)
        {
            await Wait(() => !controller.UiBusy && !controller.UiConnectPending, label);
            Check(controller.Session != null, label + ": " + controller.UiStatus);
            await Wait(() => M0bMatchState.FindFor(controller.Netcode)?.Ready == true && ui.Current == M6aFrontend.View.Lobby, "snapshot/Lobby");
            Record(label + " PASS NGO connected, snapshot ready");
        }
        async Task Empty(string label)
        {
            await Wait(() => !controller.UiBusy && !controller.UiConnectPending && controller.Session == null && !controller.Netcode.IsListening && !controller.Netcode.ShutdownInProgress, label + " local drain");
            Check((await Unity.Services.Multiplayer.MultiplayerService.Instance.GetJoinedSessionIdsAsync()).Count == 0, label + " orphan service membership");
            Record(label + " PASS local stopped + GetJoinedSessionIds count=0");
        }
        async Task Leave()
        {
            await Wait(() => ui.B("leave").enabledInHierarchy, "Leave enabled");
            Press("leave"); Press("modal-confirm"); await Empty("Leave");
        }
        async void Run()
        {
            int exit = 1;
            evidence = M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-create-evidence", Application.temporaryCachePath + "/m6a-create");
            try {
                await Wait(() => (controller = M0aSessionController.Instance) != null && (ui = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>())?.Root != null, "startup");
                await BeginCreate("first after launch"); await Ready("first after launch"); await Leave();
                await BeginCreate("after Leave"); await Ready("after Leave"); await Leave();
                bool cancelPolling = M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-cancel-poll-probe", "0") == "1";
                M6aSdkTiming.TestHideRelayMetadata = cancelPolling;
                bool cancelTransport = M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-cancel-transport-probe", "0") == "1";
                if (cancelTransport) DodgeDislodge.M0c.M0cScopedNetworkHandler.TestBeforeSdkConfigure = configuration => {
                    var data = configuration.RelayServerData;
                    data.Endpoint = Unity.Networking.Transport.NetworkEndpoint.LoopbackIpv4.WithPort(1);
                    typeof(Unity.Services.Multiplayer.NetworkConfiguration).GetField("<RelayServerData>k__BackingField",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(configuration, data);
                    Record("FIXTURE startup endpoint diverted; not natural packet loss");
                };
                await BeginCreate(cancelTransport ? "cancel during extended transport startup" : cancelPolling ? "cancel missing-code polling fixture" : "cancel in actual DA HTTP");
                if (cancelTransport) {
                    await Wait(() => controller.Netcode.IsListening && !controller.Netcode.IsConnectedClient, "transport startup before Cancel");
                    double cancelAfter = Time.realtimeSinceStartupAsDouble + 2.5;
                    await Wait(() => Time.realtimeSinceStartupAsDouble >= cancelAfter, "B startup remains pending beyond old 2s limit");
                    Check(controller.UiConnectPending && controller.Netcode.IsListening, "4-attempt startup stopped before controlled Cancel");
                } else if (cancelPolling) {
                    await Wait(() => M6aSdkTiming.PollResponses >= 3 || !controller.UiConnectPending, "three real Lobby reads with hidden metadata fixture");
                    Check(controller.UiConnectPending && M6aSdkTiming.PollResponses >= 3, "missing-code adapter not active; Create ended before three poll responses");
                }
                else await Wait(() => controller.UiConnectPending && M6aSdkTiming.LastStep == "DA-HTTP/create", "real DA request begun before Cancel");
                await Wait(() => ui.B("back").enabledInHierarchy, "Cancel control");
                double cancelAt = Time.realtimeSinceStartupAsDouble;
                Press("back");
                await Wait(() => controller.UiConnectCancellationPending || !controller.UiConnectPending, "immediate Cancel acknowledgement");
                double acknowledgeMs = (Time.realtimeSinceStartupAsDouble - cancelAt) * 1000;
                Check(acknowledgeMs < 1000, "Cancel UI acknowledgement took " + acknowledgeMs.ToString("F0") + "ms");
                Check(!ui.B("create-action").enabledInHierarchy && !ui.B("join-action").enabledInHierarchy,
                    "Create/Join unlocked while cancelled SDK task was still tracked");
                Record("Cancel during " + (cancelTransport ? "extended transport startup" : cancelPolling ? "missing-code polling fixture" : "real DA HTTP") + " acknowledged in " + acknowledgeMs.ToString("F0") + "ms; SDK drain remains tracked");
                await Empty("Cancel SDK drain");
                Record("Cancel-to-clean SDK drain ms=" + ((Time.realtimeSinceStartupAsDouble - cancelAt) * 1000).ToString("F0"));
                M6aSdkTiming.TestHideRelayMetadata = false;
                DodgeDislodge.M0c.M0cScopedNetworkHandler.TestBeforeSdkConfigure = null;
                Check(ui.Current == M6aFrontend.View.Main, "Cancel returned Main");
                double quiet = Time.realtimeSinceStartupAsDouble + 1;
                await Wait(() => Time.realtimeSinceStartupAsDouble >= quiet, "late callback check");
                Check(controller.Session == null && !controller.Netcode.IsListening, "late callback revived cancelled room");
                await BeginCreate("cancel cleanup failure fixture");
                await Wait(() => controller.UiConnectPending && M6aSdkTiming.LastStep == "DA-HTTP/create", "cleanup failure fixture DA request");
                bool injected = false;
                M0aSessionController.TestBeforeCancelledConnectCleanup = () => {
                    if (injected) return Task.CompletedTask;
                    injected = true;
                    M0aSessionController.TestBeforeCancelledConnectCleanup = null;
                    return Task.FromException(new InvalidOperationException("expected bounded cleanup fixture failure"));
                };
                Press("back");
                await Wait(() => !controller.UiConnectPending && controller.UiConnectCleanupFailed, "cleanup failure must lock lifecycle");
                Check(!ui.B("create-action").enabledInHierarchy && !ui.B("join-action").enabledInHierarchy,
                    "cleanup failure unlocked a new operation");
                Check(ui.B("back").text == "RETRY CLEANUP" && ui.B("back").enabledInHierarchy,
                    "cleanup failure did not offer explicit retry");
                Record("Injected cleanup failure stayed locked and exposed Retry cleanup");
                Press("back");
                await Empty("explicit cleanup retry");
                Check(ui.Current == M6aFrontend.View.Main, "cleanup retry did not return Main");
                await BeginCreate("after Cancel"); await Ready("after Cancel"); await Leave();
                Record("PASS 5 Create attempts: 3 success, 2 cancelled/drained (one injected cleanup failure + retry); real Cloud, one PC, scripted UI (not GUI/laptop PASS)"); exit = 0;
            } catch (Exception e) { Record("FAIL " + M6aConnectionMetrics.DescribeFailure(e) + ": " + e.Message); }
            finally {
                M6aSdkTiming.TestHideRelayMetadata = false;
                DodgeDislodge.M0c.M0cScopedNetworkHandler.TestBeforeSdkConfigure = null;
                M0aSessionController.TestBeforeCancelledConnectCleanup = null;
                try { if (controller?.Session != null) await controller.RequestUiLeaveAsync(); }
                catch (Exception e) { Record("cleanup FAIL " + M6aConnectionMetrics.DescribeFailure(e)); exit = 1; }
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(exit);
#else
                Application.Quit(exit);
#endif
            }
        }
    }
}
#endif
