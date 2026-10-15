using System;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    // Offline regressions use the same lifecycle as production, with controllable backend callbacks.
    public static class M0aRoomRegressionChecks
    {
        private sealed class FakeRoom : IM0aRoomSession
        {
            public ISession Session => null;
            public bool IsMember => true;
            public bool IsHost { get; set; }
            public SessionState State { get; set; } = SessionState.Connected;
            public event Action Deleted;
            public event Action Removed;
            public event Action<SessionState> StateChanged;
            public event Action<string> HostChanged;
            public event Action NetworkDisconnected;
            public int Leaves, Deletes, Stops;
            public Func<Task> Backend = () => Task.CompletedTask;
            public Func<Task> Stop = () => Task.CompletedTask;
            public Task LeaveAsync() { Leaves++; return Backend(); }
            public Task DeleteAsync() { Deletes++; return Backend(); }
            public Task StopNetworkAsync() { Stops++; return Stop(); }
            public Action CaptureDeleted() => Deleted;
            public Action CaptureRemoved() => Removed;
            public Action<SessionState> CaptureState() => StateChanged;
            public Action<string> CaptureHost() => HostChanged;
            public Action CaptureDisconnect() => NetworkDisconnected;
            public int Subscribers => (Deleted?.GetInvocationList().Length ?? 0)
                + (Removed?.GetInvocationList().Length ?? 0) + (StateChanged?.GetInvocationList().Length ?? 0)
                + (HostChanged?.GetInvocationList().Length ?? 0) + (NetworkDisconnected?.GetInvocationList().Length ?? 0);
            public void DeleteEvent() => Deleted?.Invoke();
            public void Disconnect() { NetworkDisconnected?.Invoke(); StateChanged?.Invoke(SessionState.Disconnected); }
            public void ElectHost() { IsHost = true; HostChanged?.Invoke("new-owner"); }
        }

        private sealed class BrokenNetworkHandler : INetworkHandler
        {
            public Task StartAsync(NetworkConfiguration configuration) => Task.CompletedTask;
            public Task StopAsync() => Task.FromException(new InvalidOperationException("expected offline SDK stop failure"));
        }

        public static async Task RunAsync(NetworkManager manager)
        {
            string status = "";
            int resets = 0, warnings = 0;
            var life = new M0aRoomLifetime(message => status = message, () => resets++, _ => warnings++);
            var gate = new TaskCompletionSource<bool>();
            var deleted = new FakeRoom { Stop = () => gate.Task };
            life.Attach(deleted, false);
            var staleDeleted = deleted.CaptureDeleted();
            var staleRemoved = deleted.CaptureRemoved();
            var staleState = deleted.CaptureState();
            var staleHost = deleted.CaptureHost();
            var staleDisconnect = deleted.CaptureDisconnect();
            deleted.DeleteEvent();
            Require(life.Current == null && life.IsCleaning && life.HasRoom, "Deleted must hide the room immediately and serialize cleanup.");
            Require(status == "Ch\u1ee7 ph\u00f2ng \u0111\u00e3 \u0111\u00f3ng ph\u00f2ng", "Exact room-closed message is missing.");
            Require(deleted.Leaves == 0 && deleted.Deletes == 0 && deleted.Stops == 1, "Deleted with cached Connected/IsMember must skip backend removal.");
            Require(deleted.Subscribers == 0, "All room callbacks must be detached at retirement.");
            var exit = life.ExitAsync();
            Require(ReferenceEquals(exit, life.ExitAsync()), "Concurrent exits must share one task.");
            staleDeleted(); staleRemoved(); staleState(SessionState.Disconnected); staleHost("late"); staleDisconnect();
            Require(deleted.Stops == 1 && status == M0aRoomLifetime.RoomClosedMessage, "Duplicate terminal callbacks changed cleanup/message.");
            bool blocked = false;
            try { life.Attach(new FakeRoom(), true); } catch (InvalidOperationException) { blocked = true; }
            Require(blocked, "New rooms must wait until old network cleanup completes.");
            gate.SetResult(true);
            await exit;
            Require(!life.HasRoom && !life.IsCleaning && resets == 2, "Terminal cleanup did not reset UI/session.");
            Debug.Log("[M0a] Regression passed: cached Deleted state, concurrent cleanup, detached callbacks.");

            var creator = new FakeRoom { IsHost = true };
            life.Attach(creator, true);
            string before = status;
            int resetBefore = resets;
            staleDeleted(); staleRemoved(); staleState(SessionState.Deleted); staleHost("late"); staleDisconnect();
            Require(ReferenceEquals(life.Current, creator) && status == before && resets == resetBefore && creator.Stops == 0,
                "Callbacks from an old room mutated the new room.");
            await life.ExitAsync();
            Require(creator.Deletes == 1 && creator.Leaves == 0 && creator.Stops == 1, "Creator must delete instead of leave.");
            Debug.Log("[M0a] Regression passed: stale room isolation and creator deletion.");

            var guest = new FakeRoom();
            life.Attach(guest, false);
            guest.Disconnect(); guest.ElectHost();
            Require(life.HasRoom && !life.IsCleaning && !life.IsCreator && guest.Stops == 0, "Disconnect/election must not imply intentional close.");
            await life.ExitAsync();
            Require(guest.Leaves == 1 && guest.Deletes == 0 && guest.Stops == 1, "A promoted guest must only leave, never delete.");
            Debug.Log("[M0a] Regression passed: disconnect/election and guest leave semantics.");

            var remaining = new FakeRoom { IsHost = true };
            var remainingLife = new M0aRoomLifetime(null, null, null);
            remainingLife.Attach(remaining, true);
            var anotherGuest = new FakeRoom();
            life.Attach(anotherGuest, false);
            await life.ExitAsync();
            Require(remainingLife.Current == remaining && remaining.Stops == 0 && remaining.Deletes == 0, "Guest exit must not touch creator lifetime.");
            life.Attach(new FakeRoom(), false);
            Require(life.Current != null, "Replacement guest could not attach after leave.");
            await life.ExitAsync(); await remainingLife.ExitAsync();
            Debug.Log("[M0a] Regression passed: creator remains and replacement guest is allowed.");

            var notFound = new FakeRoom { Backend = () => Task.FromException(new SessionException("lobby not found", SessionError.SessionNotFound, null)) };
            life.Attach(notFound, false);
            await life.ExitAsync();
            Require(!life.HasRoom && notFound.Stops == 1 && status != M0aRoomLifetime.RoomClosedMessage, "404 must still clean up without inventing intentional closure.");
            Debug.Log("[M0a] Regression passed: backend 404 still completes local cleanup.");

            int warningBefore = warnings;
            var failed = new FakeRoom
            {
                Backend = () => Task.FromException(new InvalidOperationException("offline backend failure")),
                Stop = () => Task.FromException(new InvalidOperationException("offline network failure"))
            };
            life.Attach(failed, false);
            await life.ExitAsync();
            Require(!life.HasRoom && failed.Stops == 1 && warnings == warningBefore + 2, "Failures bypassed cleanup finally.");
            Debug.Log("[M0a] Regression passed: backend/network exceptions do not retain room state.");

            var closeGate = new TaskCompletionSource<bool>();
            var racing = new FakeRoom { Backend = () => closeGate.Task };
            life.Attach(racing, false);
            var closeDuringLeave = racing.CaptureDeleted();
            var leaving = life.ExitAsync();
            closeDuringLeave();
            closeGate.SetResult(true);
            await leaving;
            Require(status == M0aRoomLifetime.RoomClosedMessage && racing.Leaves == 1 && racing.Stops == 1, "Queued delete did not upgrade in-flight leave safely.");
            Debug.Log("[M0a] Regression passed: explicit close racing local leave.");

            var disposalGate = new TaskCompletionSource<bool>();
            life.Attach(new FakeRoom { Stop = () => disposalGate.Task }, false);
            var pending = life.ExitAsync();
            before = status; resetBefore = resets;
            Require(ReferenceEquals(pending, life.DisposeAsync()), "Destroy must share existing cleanup.");
            disposalGate.SetResult(true);
            await pending;
            Require(status == before && resets == resetBefore && !life.HasRoom, "Disposed controller received UI callbacks.");
            Debug.Log("[M0a] Regression passed: destroy shares cleanup and suppresses retired UI writes.");

            // Real NGO/UTP offline shutdown: no Authentication, Lobby, DA allocation or remote player.
            // Use host-only direct transport just for destroying a network object and restarting the manager.
            var oldConfig = manager.NetworkConfig;
            var transport = manager.GetComponent<UnityTransport>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport, NetworkTopology = NetworkTopologyTypes.ClientServer,
                EnableSceneManagement = false, PlayerPrefab = null
            };
            transport.SetConnectionData("127.0.0.1", 0, "127.0.0.1");
            try
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    Require(manager.StartHost(), "Offline NGO manager could not start/restart.");
                    var instance = UnityEngine.Object.Instantiate(oldConfig.PlayerPrefab);
                    // Retain the registered prefab hash, omit DA-only gameplay initialization in this direct host fixture.
                    UnityEngine.Object.DestroyImmediate(instance.GetComponent<M0aCapsule>());
                    var body = instance.GetComponent<NetworkObject>();
                    body.SpawnAsPlayerObject(manager.LocalClientId);
                    Require(body.IsSpawned, "Offline player object did not spawn.");
                    // Reproduce the exact installed NGO delayed-disconnect coroutine from the Cloud stack.
                    // Hold FixedUpdate while shutdown disposes the old receive queue, then resume physics.
                    bool staleDisconnectRan=false;
                    float savedTimeScale=Time.timeScale;
                    var disconnectType=typeof(NetworkManager).Assembly.GetType("Unity.Netcode.DisconnectReasonMessage",true);
                    var callback=(System.Collections.IEnumerator)disconnectType.GetMethod("HandleDisconnectAfterReason",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                        .Invoke(Activator.CreateInstance(disconnectType),new object[]{manager});
                    Time.timeScale=0;
                    manager.StartCoroutine(ObserveDisconnect(callback,()=>staleDisconnectRan=true));
                    try{await M0aNetworkShutdown.StopAsync(manager, new BrokenNetworkHandler());}
                    finally{Time.timeScale=savedTimeScale;}
                    double afterStop=Time.realtimeSinceStartupAsDouble+.08;
                    while(Time.realtimeSinceStartupAsDouble<afterStop)await Task.Yield();
                    Require(!staleDisconnectRan,"Old SDK delayed disconnect resumed after NGO shutdown");
                    await Task.Yield();
                    Require(!manager.IsListening && !manager.ShutdownInProgress && body == null, "Shutdown retained NGO/player object.");
                }
            }
            finally
            {
                await M0aNetworkShutdown.StopAsync(manager, null);
                manager.NetworkConfig = oldConfig;
            }
            Debug.Log("[M0a] Regression passed: real NGO shutdown destroys player objects, cancels installed delayed-disconnect coroutine and allows restart (2 cycles).");
            Debug.Log("[M0a] All 9 offline room regression groups passed. Two-process online DA NOT tested.");
        }

        private static System.Collections.IEnumerator ObserveDisconnect(System.Collections.IEnumerator sdk,Action resumed)
        {
            if(!sdk.MoveNext())yield break;
            yield return sdk.Current;
            resumed(); // Would enter DisconnectEventHandler with the old disposed message queue.
            while(sdk.MoveNext())yield return sdk.Current;
        }
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
