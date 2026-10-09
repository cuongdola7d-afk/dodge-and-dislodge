using System;
using System.Threading.Tasks;
using Unity.Netcode;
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
        public static async Task StopAsync(NetworkManager netcode, INetworkHandler networkHandler)
        {
            Task stopping = null;
            try
            {
                if (networkHandler != null)
                {
                    stopping = networkHandler.StopAsync();
                    // MPS documents that NGO StopAsync is not guaranteed to finish. Bound this stage.
                    if (await Task.WhenAny(stopping, Task.Delay(5000)) == stopping) await stopping;
                    else Debug.LogWarning("[M0a] SDK network stop timed out; completing local NGO shutdown.");
                }
            }
            catch (Exception exception) { Debug.LogWarning($"[M0a] SDK network stop: {exception.Message}"); }
            finally
            {
                // Ordinary exits go through MPS first. Fallback handles exceptions/already-deleted backend state.
                if (netcode != null && netcode.IsListening && !netcode.ShutdownInProgress) netcode.Shutdown();
                var deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (netcode != null && (netcode.IsListening || netcode.ShutdownInProgress))
                {
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                        throw new TimeoutException("NGO shutdown did not finish. New room connection remains disabled until networking stops.");
                    await Task.Yield();
                }
                // NGO's stopped callbacks dispose the old MPS manager binding before a new room may start.
                if (stopping != null) _ = ObserveStopAsync(stopping);
            }
        }

        private static async Task ObserveStopAsync(Task stopping)
        {
            try { await stopping; }
            catch (Exception exception) { Debug.LogWarning($"[M0a] Retired network stop: {exception.Message}"); }
        }
    }
}
