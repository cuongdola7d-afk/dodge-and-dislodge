using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0b;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0bOfflinePlayCheck
    {
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch project.");
            M0bProjectTools.PrepareAssets();
            M0aOfflinePlayCheck.Run();
        }
    }

    public static class M0bRegressionChecks
    {
        private sealed class RoomContext : IM0bSessionContext
        {
            public string RoomId { get; set; } = "offline-room";
            public string AuthenticationId { get; set; }
            public bool Connected => true;
            public IReadOnlyList<string> MemberIds { get; set; }
        }
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[M0b regression] " + message);
        }
        private static async Task WaitUntil(Func<bool> predicate, string label, double seconds = 8)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!predicate())
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline) throw new TimeoutException("[M0b regression] " + label);
                await Task.Yield();
            }
        }

        public static async Task RunAsync(NetworkManager host)
        {
            // Test every authority prerequisite, not just which button is enabled.
            Require(M0bMatchRules.CanWrite(true, true, true, true, 2, 2, 2), "Valid writer denied.");
            Require(!M0bMatchRules.CanWrite(false, true, true, true, 2, 2, 2), "Unspawned writer accepted.");
            Require(!M0bMatchRules.CanWrite(true, false, true, true, 2, 2, 2), "Disconnected writer accepted.");
            Require(!M0bMatchRules.CanWrite(true, true, false, true, 2, 2, 2), "Non-object-owner accepted.");
            Require(!M0bMatchRules.CanWrite(true, true, true, false, 2, 2, 2), "Non-session-owner accepted.");
            Require(!M0bMatchRules.CanWrite(true, true, true, true, 2, 3, 2), "Object owner mismatch accepted.");
            Require(!M0bMatchRules.CanWrite(true, true, true, true, 2, 2, 3), "Session owner mismatch accepted.");
            var state = M0bMatchRules.Create("room", "auth-A", 100);
            Require(state.Left.Hp == 3 && state.Right.Hp == 3 && state.Round == 0 && state.Revision == 1, "Initial match defaults invalid.");
            M0bMatchRules.Reconcile(ref state, new[] { "auth-A", "auth-B" }, "auth-A", true);
            Require(state.FindSlot("auth-A") == 0 && state.FindSlot("auth-B") == 1 && state.FindSlot("same-display-name") == -1, "Slot identity is not Authentication based.");
            M0bMatchRules.Debug(ref state, M0bDebugOperation.Hp, 1, 1, "auth-A", true, 100);
            M0bMatchRules.Debug(ref state, M0bDebugOperation.Wins, 1, 2, "auth-A", true, 100);
            var before = state;
            Require(!M0bMatchRules.Debug(ref state, M0bDebugOperation.Hp, 1, 3, "auth-B", false, 101) && state.Equals(before), "Reader mutated state/revision.");
            Require(!M0bMatchRules.TakeOver(ref state, "auth-B", false) && state.Equals(before), "Reader claimed authority.");
            M0bMatchRules.Reconcile(ref state, new[] { "auth-A" }, "auth-A", true);
            Require(!state.Right.Present && state.Right.AuthenticationId.ToString() == "auth-B" && state.Right.Hp == 1, "Leave lost stable identity/HP.");
            M0bMatchRules.Reconcile(ref state, new[] { "auth-B", "auth-A" }, "auth-A", true);
            Require(state.FindSlot("auth-B") == 1 && state.Right.Hp == 1 && state.Right.Wins == 2, "Rejoin/order change reset a stable slot.");
            Debug.Log("[M0b] Core checks passed: authority gate, initial HP, stable IDs and leave/rejoin.");

            M0bMatchRules.Debug(ref state, M0bDebugOperation.Phase, 0, (int)M0bPhase.Preparing, "auth-A", true, 100);
            Require(state.PhaseRemaining(101) == 2 && state.RoundElapsed(101) == 0, "Preparation countdown/gameplay time invalid.");
            M0bMatchRules.Debug(ref state, M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing, "auth-A", true, 103);
            before = state;
            M0bMatchRules.TakeOver(ref state, "auth-B", true);
            Require(state.PhaseStartedAt == before.PhaseStartedAt && state.RoundSeconds == before.RoundSeconds
                && state.MatchSeconds == before.MatchSeconds && state.Left.Equals(before.Left) && state.Right.Equals(before.Right)
                && state.Round == before.Round && state.Phase == before.Phase && state.Revision == before.Revision + 1, "Takeover reset gameplay/clock.");
            Require(state.RoundElapsed(113) == 10 && state.MatchElapsed(113) == 10 && state.PhaseRemaining(113) == 130, "Clock jumped at handoff.");
            M0bMatchRules.Debug(ref state, M0bDebugOperation.Phase, 0, (int)M0bPhase.RoundEnd, "auth-B", true, 113);
            Require(state.RoundElapsed(120) == 10 && state.PhaseRemaining(114) == 2, "Round-end did not freeze gameplay clock.");
            M0bMatchRules.Debug(ref state, M0bDebugOperation.NextRound, 0, 0, "auth-B", true, 116);
            Require(state.Round == 2 && state.Right.Hp == 3 && state.Right.Wins == 2 && state.MatchSeconds == 10 && state.RoundSeconds == 0, "Next-round debug reset wrong fields.");
            M0bMatchRules.Reconcile(ref state, new[] { "auth-B", "auth-C" }, "auth-B", true);
            Require(state.FindSlot("auth-B") == 1 && state.FindSlot("auth-C") == 0 && state.Round == 2 && state.MatchSeconds == 10, "Replacement shifted surviving player or reset match.");
            Debug.Log("[M0b] Core checks passed: phase clocks, takeover preservation, next round and new-ID replacement.");

            using (var writer = new FastBufferWriter(1024, Allocator.Temp))
            {
                writer.WriteValueSafe(state);
                using (var reader = new FastBufferReader(writer, Allocator.Temp))
                {
                    reader.ReadValueSafe(out M0bMatchSnapshot decoded);
                    Require(decoded.Equals(state), "NGO snapshot serialization dropped fields.");
                    var lateJoin = new M0bSnapshotView();
                    Require(lateJoin.Accept(decoded, "room") && lateJoin.Current.Equals(state), "Late consumer did not get the full current snapshot.");
                    Require(!lateJoin.Accept(before, "room") && !lateJoin.Accept(decoded, "other-room"), "Stale revision/wrong-room snapshot accepted.");
                }
            }
            Debug.Log("[M0b] Snapshot checks passed: real NGO serialization and revision/room filtering.");

            // Two real NGO peers using a local DA host, fake Lobby/Auth metadata, no Unity Cloud requests.
            // Controlled promotion below is an internal NGO test hook only, not a production API or service test.
            var originalConfig = host.NetworkConfig;
            NetworkManager client = null;
            M0bMatchState hostMatch = null;
            try
            {
                var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M0a/NetworkPrefabs.asset");
                host.NetworkConfig = LocalConfig(host.GetComponent<UnityTransport>(), prefabs);
                var transport = host.GetComponent<UnityTransport>();
                transport.SetConnectionData("127.0.0.1", 0, "127.0.0.1");
                Require(host.StartHost(), "Offline DA host failed to start.");
                hostMatch = M0bMatchState.FindFor(host);
                if (hostMatch == null)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath);
                    hostMatch = UnityEngine.Object.Instantiate(prefab).GetComponent<M0bMatchState>();
                    hostMatch.GetComponent<NetworkObject>().Spawn();
                }
                hostMatch.Context = new RoomContext { AuthenticationId = "auth-A", MemberIds = new[] { "auth-A" } };
                await WaitUntil(() => hostMatch.Ready && hostMatch.CanWrite, "Host snapshot did not initialize.");
                Require(hostMatch.TryDebug(M0bDebugOperation.Hp, 0, 1), "Host HP mutation denied.");
                Require(hostMatch.TryDebug(M0bDebugOperation.Wins, 0, 2), "Host score mutation denied.");
                Require(hostMatch.TryDebug(M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing), "Host phase mutation denied.");

                var clientObject = new GameObject("M0b offline second NGO peer", typeof(NetworkManager), typeof(UnityTransport));
                client = clientObject.GetComponent<NetworkManager>();
                var clientTransport = clientObject.GetComponent<UnityTransport>();
                client.NetworkConfig = LocalConfig(clientTransport, prefabs);
                clientTransport.SetConnectionData("127.0.0.1", transport.GetLocalEndpoint().Port);
                Require(client.StartClient(), "Offline second peer failed to start.");
                await WaitUntil(() => client.IsConnectedClient && M0bMatchState.FindFor(client) != null, "Late peer/state spawn failed.");
                var clientMatch = M0bMatchState.FindFor(client);
                clientMatch.Context = new RoomContext { AuthenticationId = "auth-B", MemberIds = new[] { "auth-A", "auth-B" } };
                hostMatch.Context = new RoomContext { AuthenticationId = "auth-A", MemberIds = new[] { "auth-A", "auth-B" } };
                await WaitUntil(() => clientMatch.Ready && clientMatch.Snapshot.FindSlot("auth-B") == 1 && clientMatch.Snapshot.Equals(hostMatch.Snapshot), "Late peer did not receive current snapshot/roster.");
                Require(clientMatch.Snapshot.Left.Hp == 1 && clientMatch.Snapshot.Left.Wins == 2
                    && clientMatch.Snapshot.Phase == M0bPhase.Playing && clientMatch.Snapshot.FindSlot("auth-B") == 1, "Late join reset values.");
                before = clientMatch.Snapshot;
                Require(!clientMatch.CanWrite && !clientMatch.TryDebug(M0bDebugOperation.Hp, 0, 3)
                    && clientMatch.Snapshot.Equals(before), "Real second peer wrote without authority.");
                Require(hostMatch.TryDebug(M0bDebugOperation.Hp, 1, 2), "Writer could not update second slot.");
                await WaitUntil(() => clientMatch.Snapshot.Equals(hostMatch.Snapshot), "Snapshot delta did not synchronize.");
                before = clientMatch.Snapshot;
                var phaseAnchor = before.PhaseStartedAt;
                var objectId = clientMatch.NetworkObjectId;
                var elapsedBeforeHandoff = clientMatch.Snapshot.RoundElapsed(clientMatch.ClockNow);
                var handoffStart = Time.realtimeSinceStartupAsDouble;
                var promote = typeof(NetworkManager).GetMethod("PromoteSessionOwner", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Require(promote != null, "Installed NGO promotion test hook missing.");
                promote.Invoke(host, new object[] { client.LocalClientId });
                await WaitUntil(() => clientMatch.CanWrite && !hostMatch.CanWrite
                    && clientMatch.Snapshot.WriterAuthenticationId.ToString() == "auth-B", "New session owner did not take over.");
                Require(clientMatch.NetworkObjectId == objectId && clientMatch.Snapshot.Left.Equals(before.Left)
                    && clientMatch.Snapshot.Right.Equals(before.Right) && clientMatch.Snapshot.PhaseStartedAt == phaseAnchor
                    && clientMatch.Snapshot.Round == before.Round && clientMatch.Snapshot.Phase == before.Phase
                    && clientMatch.Snapshot.Revision > before.Revision, "Real NGO handoff reset state/object/clock.");
                var elapsedAfterHandoff = clientMatch.Snapshot.RoundElapsed(clientMatch.ClockNow);
                Require(elapsedAfterHandoff >= elapsedBeforeHandoff
                    && elapsedAfterHandoff - elapsedBeforeHandoff <= Time.realtimeSinceStartupAsDouble - handoffStart + 0.5, "Actual NGO clock jumped during handoff.");
                Require(Math.Abs(hostMatch.Snapshot.RoundElapsed(hostMatch.ClockNow) - elapsedAfterHandoff) < 0.5, "Peer clocks disagree.");
                Require(!hostMatch.TryDebug(M0bDebugOperation.Hp, 0, 3), "Previous owner still had write authority.");
                Require(clientMatch.TryDebug(M0bDebugOperation.Wins, 1, 1), "Promoted writer could not update score.");
                await WaitUntil(() => hostMatch.Snapshot.Equals(clientMatch.Snapshot), "Previous owner did not receive the new writer's snapshot.");
                before = hostMatch.Snapshot;
                var disconnectedId = client.LocalClientId;
                await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(client, null);
                UnityEngine.Object.Destroy(client.gameObject);
                client = null;
                await WaitUntil(() => !host.ConnectedClientsIds.Contains(disconnectedId), "Real peer disconnect was not observed by host.");
                // The package DAHost auto-election call is conditional on ENABLE_DAHOST_AUTOPROMOTE_SESSION_OWNER.
                // Local host cannot emulate the Cloud election; inject its notification after a real disconnect.
                Require(hostMatch.IsSpawned, "Disconnect destroyed the persistent match before election.");
                promote.Invoke(host, new object[] { host.LocalClientId });
                await WaitUntil(() => hostMatch.CanWrite && hostMatch.Snapshot.WriterAuthenticationId.ToString() == "auth-A", "Injected owner election after disconnect did not return authority.");
                Require(hostMatch.IsSpawned && hostMatch.NetworkObjectId == objectId && hostMatch.Snapshot.Left.Equals(before.Left)
                    && hostMatch.Snapshot.Right.Equals(before.Right) && hostMatch.Snapshot.PhaseStartedAt == phaseAnchor,
                    "Disconnect destroyed/reset persistent state.");
                Debug.Log("[M0b] Two-peer local NGO DA checks passed: late join, snapshot delta, read-only peer, ownership handoff, actual clocks, new-writer updates and real owner disconnect + injected election. Automatic Unity Cloud election NOT tested.");

                await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(host, null);
                transport.SetConnectionData("127.0.0.1", 0, "127.0.0.1");
                Require(host.StartHost(), "Manager did not restart for a fresh room.");
                hostMatch = M0bMatchState.FindFor(host);
                if (hostMatch == null)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath);
                    hostMatch = UnityEngine.Object.Instantiate(prefab).GetComponent<M0bMatchState>();
                    hostMatch.GetComponent<NetworkObject>().Spawn();
                }
                hostMatch.Context = new RoomContext { RoomId = "offline-new-room", AuthenticationId = "auth-A", MemberIds = new[] { "auth-A" } };
                await WaitUntil(() => hostMatch.Ready && hostMatch.CanWrite, "New-room state did not initialize.");
                Require(hostMatch.Snapshot.RoomId.ToString() == "offline-new-room" && hostMatch.Snapshot.Left.Hp == 3
                    && hostMatch.Snapshot.Left.Wins == 0 && hostMatch.Snapshot.Round == 0
                    && hostMatch.Snapshot.Phase == M0bPhase.Waiting && hostMatch.Snapshot.MatchSeconds == 0,
                    "A fresh room inherited previous match state.");
                Debug.Log("[M0b] Fresh-room restart check passed: reused manager has a new match, HP/score/round/time reset only for the new room.");
            }
            finally
            {
                if (client != null)
                {
                    await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(client, null);
                    UnityEngine.Object.Destroy(client.gameObject);
                }
                await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(host, null);
                if (hostMatch != null) hostMatch.Context = null;
                host.NetworkConfig = originalConfig;
            }
            Debug.Log("[M0b] All offline M0b regressions passed. Editor + Windows online still requires manual testing.");
        }

        private static NetworkConfig LocalConfig(UnityTransport transport, NetworkPrefabsList prefabs)
        {
            var config = new NetworkConfig
            {
                NetworkTransport = transport, NetworkTopology = NetworkTopologyTypes.DistributedAuthority,
                EnableSceneManagement = false, PlayerPrefab = null, AutoSpawnPlayerPrefabClientSide = false
            };
            config.Prefabs.NetworkPrefabsLists.Add(prefabs);
            return config;
        }
    }
}
