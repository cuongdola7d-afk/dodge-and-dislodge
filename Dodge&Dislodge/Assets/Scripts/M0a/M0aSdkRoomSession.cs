using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace DodgeDislodge.M0a
{
    public sealed class M0aSdkRoomSession : IM0aRoomSession
    {
        public ISession Session { get; }
        public bool IsMember => Session.IsMember;
        public bool IsHost => Session.IsHost;
        public SessionState State => Session.State;
        private readonly NetworkManager _netcode;
        private readonly INetworkHandler _networkHandler;
        private readonly ulong _clientId;
        private Action _networkDisconnected;

        public M0aSdkRoomSession(ISession session, NetworkManager netcode)
        {
            Session = session;
            _netcode = netcode;
            _clientId = netcode != null ? netcode.LocalClientId : 0;
            _networkHandler = session.Network?.NetworkHandler;
        }

        public event Action Deleted { add => Session.Deleted += value; remove => Session.Deleted -= value; }
        public event Action Removed { add => Session.RemovedFromSession += value; remove => Session.RemovedFromSession -= value; }
        public event Action<SessionState> StateChanged { add => Session.StateChanged += value; remove => Session.StateChanged -= value; }
        public event Action<string> HostChanged { add => Session.SessionHostChanged += value; remove => Session.SessionHostChanged -= value; }
        public event Action NetworkDisconnected
        {
            add
            {
                if (_networkDisconnected == null && _netcode != null) _netcode.OnClientDisconnectCallback += OnDisconnected;
                _networkDisconnected += value;
            }
            remove
            {
                _networkDisconnected -= value;
                if (_networkDisconnected == null && _netcode != null) _netcode.OnClientDisconnectCallback -= OnDisconnected;
            }
        }

        private void OnDisconnected(ulong clientId)
        {
            if (clientId == _clientId) _networkDisconnected?.Invoke();
        }

        public Task LeaveAsync() => Session.LeaveAsync();
        public Task DeleteAsync() => Session.AsHost().DeleteAsync();
        public Task StopNetworkAsync() => M0aNetworkShutdown.StopAsync(_netcode, _networkHandler);
    }

    public static class M0aNetworkShutdown
    {
        private static readonly System.Collections.Generic.Dictionary<NetworkManager, Task> PendingStops = new System.Collections.Generic.Dictionary<NetworkManager, Task>();
        public static async Task StopAsync(NetworkManager netcode, INetworkHandler networkHandler)
        {
            Task stopping = null;
            try
            {
                if (netcode != null) PendingStops.TryGetValue(netcode, out stopping);
                if (stopping != null || networkHandler != null)
                {
                    netcode?.GetComponent<M0aNetworkTrace>()?.Step("game-stop-intent/cleanup-SDK-StopAsync");
                    if (stopping == null) stopping = networkHandler.StopAsync();
                    if (netcode != null) PendingStops[netcode] = stopping;
                    // MPS documents that NGO StopAsync is not guaranteed to finish. Bound this stage.
                    if (await Task.WhenAny(stopping, Task.Delay(5000)) == stopping) await stopping;
                    else Debug.LogWarning("[M0a] SDK network stop timed out; completing local NGO shutdown.");
                }
            }
            catch (Exception exception) { Debug.LogWarning($"[M0a] SDK network stop: {exception.Message}"); }
            finally
            {
                // Ordinary exits go through MPS first. Fallback handles exceptions/already-deleted backend state.
                if (netcode != null && netcode.IsListening && !netcode.ShutdownInProgress) { netcode.GetComponent<M0aNetworkTrace>()?.Step("game-shutdown-intent/cleanup-fallback"); netcode.Shutdown(); }
                var deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (netcode != null && (netcode.IsListening || netcode.ShutdownInProgress))
                {
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                        throw new TimeoutException("NGO shutdown did not finish. New room connection remains disabled until networking stops.");
                    await Task.Yield();
                }
                // NGO 2.13.3 DisconnectReasonMessage schedules a FixedUpdate coroutine on this manager.
                // After shutdown it can access the disposed receive queue, or target the next room.
                // Retire only the NetworkManager's own coroutines after it is fully stopped.
                if (netcode != null) netcode.StopAllCoroutines();
                // NGO's stopped callbacks dispose the old MPS manager binding before a new room may start.
                if (stopping != null) _ = ObserveStopAsync(stopping);
            }
            if (stopping != null && !stopping.IsCompleted)
                throw new TimeoutException("SDK stop still pending. New Join remains locked until Retry cleanup drains the original stop.");
            if (netcode != null) PendingStops.Remove(netcode);
        }

        // UTP 6.6 SimpleConnectionLayer first defers OUDP Disconnect, then disconnects the
        // underlying Relay connection on the next receive pass. Relay receives that transition
        // on the third pass and sends its own DISCONNECT. UnityTransport.Shutdown pumps only
        // once before Dispose: the service can retain the old slot until its TTL. Complete these
        // protocol passes before SDK/NGO shutdown disposes the driver. No delay/timeout change.
        public static bool FlushDaDisconnect(NetworkManager netcode)
        {
            if (netcode == null || !netcode.IsClient || !netcode.IsListening
                || !netcode.DistributedAuthorityMode || !netcode.CMBServiceConnection
                || !(netcode.NetworkConfig.NetworkTransport is UnityTransport transport)) return false;
            ref var driver = ref transport.GetNetworkDriver();
            if (!driver.IsCreated || transport.ServerClientId == 0
                || driver.GetRelayConnectionStatus() != RelayConnectionStatus.Established) return false;
            var trace = netcode.GetComponent<M0aNetworkTrace>();
            trace?.Step("graceful-DA-disconnect-begin");
            transport.DisconnectLocalClient(); // Queues disconnect; NGO shutdown remains on its normal path.
            if (driver.IsCreated)
            {
                for (int pass = 0; pass < 3; pass++) driver.ScheduleUpdate().Complete();
                driver.ScheduleFlushSend(default).Complete();
            }
            trace?.Step("graceful-DA-disconnect-protocol-drained/passes=3");
            return true;
        }

        private static async Task ObserveStopAsync(Task stopping)
        {
            try { await stopping; }
            catch (Exception exception) { Debug.LogWarning($"[M0a] Retired network stop: {exception.Message}"); }
        }
    }
}
