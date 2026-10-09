using System;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;

namespace DodgeDislodge.M0c
{
    // MPS 2.3.3 does not expose client-network reset and skips network join for a retained Lobby host.
    // Narrow compatibility bridge to the INSTALLED implementation, not a package edit or new DA allocation.
    // Fail closed if these methods change. link.xml preserves precisely these SDK types for Windows.
    public static class M0cSdkNetworkBridge
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        // NGO shutdown is not Lobby departure. Do not subscribe a second Lobby handle while the
        // original connected membership/subscription is still alive (Wire 23000 on duplicate subscribe).
        public static async Task<ISession> RestoreHandleAsync(bool member, string room, ISession retained,
            Func<bool> current, Func<Task<ISession>> reconnect, Func<Task<ISession>> join)
        {
            void CheckCurrent()
            {
                if (!current()) throw new OperationCanceledException("Retired M0c membership request.");
            }
            CheckCurrent();
            if (member && retained != null && retained.Id == room && retained.IsMember
                && retained.State == SessionState.Connected)
                return retained;
            // Replacing a handle requires releasing its Lobby subscription FIRST, without Leave/Delete.
            // Cleanup errors must propagate: retrying before unsubscribe recreates the same conflict.
            await CleanupRetiredHandleAsync(retained);
            CheckCurrent();
            if (member)
            {
                try
                {
                    var restored = await reconnect();
                    if (!current()) { await CleanupRetiredHandleAsync(restored); CheckCurrent(); }
                    return restored;
                }
                catch (SessionException e) when (e.Error == SessionError.Forbidden || e.Error == SessionError.SessionNotFound)
                { UnityEngine.Debug.LogWarning("[M0c] Membership changed; trying JoinSessionById for the old room."); }
            }
            CheckCurrent();
            var joined = await join();
            if (!current()) { await CleanupRetiredHandleAsync(joined); CheckCurrent(); }
            return joined;
        }
        public static string DescribeSession(ISession session)
        {
            if (session == null) return "session=null";
            var lobbyHandler = session.GetType().GetField("LobbyHandler", Flags)?.GetValue(session);
            var lobby = lobbyHandler?.GetType().GetProperty("Lobby", Flags)?.GetValue(lobbyHandler);
            var lobbyId = lobby?.GetType().GetProperty("Id", Flags)?.GetValue(lobby);
            // IDs/states only. Never log network metadata, allocation keys, hashes or access tokens.
            return $"session={session.Id}, lobby={lobbyId ?? "(unavailable)"}, member={session.IsMember}, "
                + $"sessionState={session.State}, lobbyHost={session.IsHost}, networkState={session.Network?.State}";
        }
        public static async Task RetireNetworkingAsync(ISession session, M0cScopedNetworkHandler retired)
        {
            if (session?.Network == null) return;
            var module = session.Network;
            var reset = module.GetType().GetMethod("ResetAsync", Flags);
            if (reset == null) throw new NotSupportedException("MPS 2.3.3 NetworkModule.ResetAsync missing.");
            await (Task)reset.Invoke(module, null);
            retired.Retire(true);
            module.NetworkHandler = retired; // Now stopped: the SDK setter allows this only after Reset.
        }
        public static Task CleanupRetiredHandleAsync(ISession session)
        {
            if (session == null || !session.IsMember || session.State == SessionState.Deleted) return Task.CompletedTask;
            var cleanup = session.GetType().GetMethod("CleanupAsync", Flags);
            if (cleanup == null) throw new NotSupportedException("Installed SDK non-membership cleanup missing.");
            return (Task)cleanup.Invoke(session, null); // Leaves modules/subscriptions, does NOT remove Lobby membership.
        }
        public static async Task WaitRelayQuietAsync(double notBeforeRealtime, Func<bool> current)
        {
            while (UnityEngine.Time.realtimeSinceStartupAsDouble < notBeforeRealtime)
            {
                if (!current()) throw new OperationCanceledException("Recovery retired while waiting for old Relay binding TTL.");
                await Task.Yield();
            }
            if (!current()) throw new OperationCanceledException("Recovery expired before SDK reconnect/join.");
        }
        public static Task JoinExistingDaNetworkAsync(ISession session)
        {
            if (!session.Properties.TryGetValue("_session_network", out var property))
                throw new InvalidOperationException("Existing session networking metadata missing.");
            var module = session.Network;
            var metadataType = module.GetType().Assembly.GetType("Unity.Services.Multiplayer.NetworkMetadata", true);
            var deserialize = metadataType.GetMethod("Deserialize", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var join = module.GetType().GetMethod("JoinNetworkAsync", Flags);
            if (deserialize == null || join == null) throw new NotSupportedException("Installed MPS DA network join bridge unavailable.");
            var metadata = deserialize.Invoke(null, new object[] { property.Value });
            return (Task)join.Invoke(module, new[] { metadata });
        }
    }
}
