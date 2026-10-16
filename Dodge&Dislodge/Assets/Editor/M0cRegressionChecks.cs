using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0cRegressionChecks
    {
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException("[M0c] " + message); }
        public static void CheckSdkBridge()
        {
            var assembly = typeof(Unity.Services.Multiplayer.ISession).Assembly;
            var module = assembly.GetType("Unity.Services.Multiplayer.NetworkModule", true);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            Require(module.GetMethod("ResetAsync", flags) != null && module.GetMethod("JoinNetworkAsync", flags) != null, "Installed SDK bridge methods missing.");
            var handlerType=assembly.GetType("Unity.Services.Multiplayer.GameObjectsNetcodeNetworkHandler",true);
            var schedulerType=handlerType.GetConstructors(flags)[0].GetParameters()[0].ParameterType;
            Require(schedulerType.FullName=="Unity.Services.Core.Scheduler.Internal.IActionScheduler"&&schedulerType.Assembly.GetName().Name=="Unity.Services.Core.Internal","Installed default handler scheduler bridge changed");
            var metadata = assembly.GetType("Unity.Services.Multiplayer.NetworkMetadata", true);
            Require(metadata.GetMethod("Deserialize", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null, "Installed SDK metadata parser missing.");
        }
        public class SdkMetadataProxy : DispatchProxy
        {
            protected override object Invoke(MethodInfo method, object[] args)
            {
                if (method.Name == "get_PlayerId") return "sdk-auth-A";
                if (method.Name == "GetTokenAsync")
                {
                    var tokenType = method.ReturnType.GetGenericArguments()[0];
                    var token = Activator.CreateInstance(tokenType);
                    tokenType.GetField("ChannelName").SetValue(token, "offline-lobby-channel");
                    tokenType.GetField("Token").SetValue(token, "fixture-only");
                    return typeof(Task).GetMethod("FromResult").MakeGenericMethod(tokenType).Invoke(null, new[] { token });
                }
                if (method.Name.StartsWith("add_") || method.Name.StartsWith("remove_")) return null;
                throw new NotSupportedException(method.Name);
            }
        }
        private static object MetadataProxy(Type contract) => typeof(DispatchProxy).GetMethod("Create")
            .MakeGenericMethod(contract, typeof(SdkMetadataProxy)).Invoke(null, null);
        private sealed class LobbyEventsProbe : Unity.Services.Lobbies.ILobbyEvents
        {
            public LobbyEventCallbacks Callbacks { get; } = new LobbyEventCallbacks();
            public int Unsubscribes;
            public Action OnUnsubscribe;
            public bool Fail;
            public Task SubscribeAsync() => Task.CompletedTask;
            public Task UnsubscribeAsync()
            {
                Unsubscribes++; OnUnsubscribe?.Invoke();
                return Fail ? Task.FromException(new InvalidOperationException("Injected unsubscribe failure")) : Task.CompletedTask;
            }
        }
        private static Unity.Services.Multiplayer.ISession SdkSession(LobbyEventsProbe events, out object lobby)
        {
            // REAL installed SessionHandler + LobbyHandler lifecycle, injected metadata/events only; no HTTP.
            var assembly = typeof(Unity.Services.Multiplayer.ISession).Assembly;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var core = Assembly.Load("Unity.Services.Core.Internal");
            var player = MetadataProxy(core.GetType("Unity.Services.Authentication.Internal.IPlayerId", true));
            var lt = assembly.GetType("Unity.Services.Multiplayer.LobbyHandler", true);
            lobby = Activator.CreateInstance(lt, flags, null, new object[] { null, null, player, null, null, null, false }, null);
            lt.GetProperty("Lobby", flags).SetValue(lobby, new Unity.Services.Lobbies.Models.Lobby(
                id: "sdk-room", hostId: "sdk-auth-A", maxPlayers: 2,
                players: new List<Unity.Services.Lobbies.Models.Player> { new Unity.Services.Lobbies.Models.Player(id: "sdk-auth-A") }));
            lt.GetProperty("State", flags).SetValue(lobby, Enum.Parse(lt.GetProperty("State", flags).PropertyType, "Joined"));
            lt.GetField("m_Callbacks", flags).SetValue(lobby, events.Callbacks);
            lt.GetField("m_Events", flags).SetValue(lobby, events);
            var st = assembly.GetType("Unity.Services.Multiplayer.SessionHandler", true);
            var session = (Unity.Services.Multiplayer.ISession)Activator.CreateInstance(st, flags, null,
                new object[] { "offline-sdk-fixture", null, lobby, null, player }, null);
            var nt = assembly.GetType("Unity.Services.Multiplayer.NetworkModule", true);
            var network = Activator.CreateInstance(nt, flags, null, new object[] { session, null, null, null }, null);
            st.GetMethod("RegisterModule", flags, null, new[] { typeof(Type), assembly.GetType("Unity.Services.Multiplayer.IModule", true) }, null)
                .Invoke(session, new[] { (object)nt, network });
            return session;
        }
        private static async Task CheckReconnectLifecycle()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var events = new LobbyEventsProbe();
            var old = SdkSession(events, out var lobby);
            int reconnects = 0, joins = 0;
            Func<Task<Unity.Services.Multiplayer.ISession>> reconnect = () =>
            {
                Require(events.Unsubscribes == 1, "Replacement session subscribed BEFORE old Lobby cleanup.");
                reconnects++; return Task.FromResult(old);
            };
            Func<Task<Unity.Services.Multiplayer.ISession>> join = () => { joins++; return Task.FromResult(old); };
            Require(M0cSdkNetworkBridge.CanRetainMembership(old, old.Id, "sdk-auth-A"), "Valid retained identity should avoid redundant membership HTTP.");
            Require(!M0cSdkNetworkBridge.CanRetainMembership(old, "wrong-room", "sdk-auth-A")
                && !M0cSdkNetworkBridge.CanRetainMembership(old, old.Id, "other-auth"), "Retained membership must validate exact room/Auth.");
            var orphan = new Unity.Services.Lobbies.Models.Lobby(id:"orphan-room",lobbyCode:"ABC123",
                players:new List<Unity.Services.Lobbies.Models.Player>{new Unity.Services.Lobbies.Models.Player(id:"sdk-auth-A")});
            Require(M0cSdkNetworkBridge.MatchesFailedJoin(orphan,"abc123","sdk-auth-A")
                && !M0cSdkNetworkBridge.MatchesFailedJoin(orphan,"OTHER","sdk-auth-A")
                && !M0cSdkNetworkBridge.MatchesFailedJoin(orphan,"ABC123","other-auth"), "Failed Join cleanup targeted another code/player.");
            var restored = await M0cSdkNetworkBridge.RestoreHandleAsync(true, old.Id, old, () => true, reconnect, join);
            Require(ReferenceEquals(restored, old) && reconnects == 0 && joins == 0 && events.Unsubscribes == 0,
                "Connected membership should retain the same Lobby subscription.");
            Require(M0cSdkNetworkBridge.DescribeSession(old).Contains("lobby=sdk-room"), "Diagnostic Lobby ID mismatch.");
            old.GetType().GetProperty("State", flags).SetValue(old, Unity.Services.Multiplayer.SessionState.Disconnected);
            await M0cSdkNetworkBridge.RestoreHandleAsync(true, old.Id, old, () => true, reconnect, join);
            Require(events.Unsubscribes == 1 && reconnects == 1 && !old.IsMember, "SDK cleanup did not reset the old local Lobby handle.");
            Require(lobby.GetType().GetProperty("Lobby", flags).GetValue(lobby) == null, "Retired Lobby still retained subscription state.");
            var removedEvents = new LobbyEventsProbe();
            var removed = SdkSession(removedEvents, out _);
            await M0cSdkNetworkBridge.RestoreHandleAsync(false, removed.Id, removed, () => true, reconnect, join);
            Require(removedEvents.Unsubscribes == 1 && joins == 1, "Lost membership should cleanup then join the SAME room.");
            var failEvents = new LobbyEventsProbe { Fail = true };
            var failed = SdkSession(failEvents, out _);
            bool caught = false;
            try { await M0cSdkNetworkBridge.RestoreHandleAsync(false, failed.Id, failed, () => true, reconnect, join); }
            catch (InvalidOperationException) { caught = true; }
            Require(caught && joins == 1, "Unsubscribe failure must block a replacement subscription.");
            failEvents.Fail = false;
            await M0cSdkNetworkBridge.CleanupRetiredHandleAsync(failed);
            bool current = true;
            var cancelEvents = new LobbyEventsProbe { OnUnsubscribe = () => current = false };
            var cancelled = SdkSession(cancelEvents, out _);
            caught = false;
            try { await M0cSdkNetworkBridge.RestoreHandleAsync(false, cancelled.Id, cancelled, () => current, reconnect, join); }
            catch (OperationCanceledException) { caught = true; }
            Require(caught && joins == 1, "Late Lobby cleanup initiated join after Leave/timeout.");
            var next = new Handler();
            bool retry = true, connectedRoom = false;
            var scope = new M0cScopedNetworkHandler(next, null, () => retry);
            scope.Rebind(() => connectedRoom);
            retry = false; connectedRoom = true;
            await scope.StopAsync();
            Require(next.Stops == 1 && scope.IsCurrent, "Successful reconnect lost the connected-room network handler.");
            connectedRoom = false;
            await scope.StopAsync();
            Require(next.Stops == 1, "Expired room callback stopped the next connection.");

            var go=new GameObject("M4c network lifecycle fixture");
            try {
                var manager=go.AddComponent<NetworkManager>();var transport=go.AddComponent<UnityTransport>();manager.NetworkConfig=new NetworkConfig{NetworkTransport=transport};
                transport.ConnectTimeoutMS=1234;transport.DisconnectTimeoutMS=9876;transport.MaxConnectAttempts=17;
                var fake=new Handler(transport);var recoveryScope=new M0cScopedNetworkHandler(fake,manager,()=>true);
                await recoveryScope.StartAsync(null);
                Require(transport.MaxConnectAttempts==2&&transport.DisconnectTimeoutMS==4000,"Recovery settings not exercised");
                await recoveryScope.StopAsync();
                Require(transport.ConnectTimeoutMS==1234&&transport.DisconnectTimeoutMS==9876&&transport.MaxConnectAttempts==17,"New-room transport inherited recovery overrides");
                var newRoom=new M0cScopedNetworkHandler(new Handler(transport),manager,()=>true,false);await newRoom.StartAsync(null);
                int freshAttempts=M0cScopedNetworkHandler.FreshConnectAttempts(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-fresh-connect-attempts","4"));
                Require(transport.MaxConnectAttempts==freshAttempts&&transport.ConnectTimeoutMS==1000&&transport.DisconnectTimeoutMS==4000,"Fresh policy not applied before start");
                recoveryScope.Retire(true);await recoveryScope.StopAsync();
                Require(transport.MaxConnectAttempts==freshAttempts,"Old stop changed new-room settings");
                await newRoom.StopAsync();
                Require(transport.MaxConnectAttempts==17&&transport.DisconnectTimeoutMS==9876,"Fresh policy not restored after stop");
                var fail=new PendingHandler();var failedScope=new M0cScopedNetworkHandler(fail,manager,()=>true);var starting=failedScope.StartAsync(null);
                fail.Completion.SetException(new InvalidOperationException("fixture BIND failure"));
                bool rejected=false;try{await starting;}catch(InvalidOperationException){rejected=true;}
                Require(rejected&&transport.MaxConnectAttempts==17&&transport.DisconnectTimeoutMS==9876,"Failed start leaked recovery settings");
                Debug.Log("[DD NET regression] OFFLINE PASS recovery override restored on stop/failure; fresh policy independent and restored after stop; retired callbacks inert. NOT Cloud/BIND network evidence.");
            }finally{UnityEngine.Object.Destroy(go);}
            // Installed Wire checks Channel BEFORE RetrieveTokenAsync: a new channel is still null,
            // so it misses the old subscription and sends another subscribe for the same channel.
            var wire = Assembly.Load("Unity.Services.Wire.Internal");
            var tokenProvider = MetadataProxy(Assembly.Load("Unity.Services.Core.Internal")
                .GetType("Unity.Services.Wire.Internal.IChannelTokenProvider", true));
            var subType = wire.GetType("Unity.Services.Wire.Internal.Subscription", true);
            var repoType = wire.GetType("Unity.Services.Wire.Internal.ConcurrentDictSubscriptionRepository", true);
            var sub = Activator.CreateInstance(subType, new[] { tokenProvider });
            var fresh = Activator.CreateInstance(subType, new[] { tokenProvider });
            var repository = Activator.CreateInstance(repoType);
            await (Task)subType.GetMethod("RetrieveTokenAsync", flags).Invoke(sub, null);
            var complete = repoType.GetMethod("OnSubscriptionComplete", flags);
            complete.Invoke(repository, new[] { sub, Activator.CreateInstance(complete.GetParameters()[1].ParameterType) });
            var subscribed = repoType.GetMethod("IsAlreadySubscribed", flags, null, new[] { subType }, null);
            Require(!(bool)subscribed.Invoke(repository, new[] { fresh }), "Wire fixture expected a new channel without resolved identity.");
            await (Task)subType.GetMethod("RetrieveTokenAsync", flags).Invoke(fresh, null);
            Require((bool)subscribed.Invoke(repository, new[] { fresh }), "Wire duplicate channel was not resolved after token retrieval.");
            var cmType = wire.GetType("Unity.Services.Wire.Internal.CommandManager", true);
            var commandManager = Activator.CreateInstance(cmType, new object[] { null, null });
            var map = cmType.GetMethod("CentrifugeErrorToException", flags);
            var error = Activator.CreateInstance(map.GetParameters()[0].ParameterType);
            var code = error.GetType().GetField("code");
            code.SetValue(error, Enum.ToObject(code.FieldType, 105)); // Server ErrorAlreadySubscribed.
            error.GetType().GetField("message").SetValue(error, "already subscribed");
            var mapped = (Unity.Services.Core.RequestFailedException)map.Invoke(commandManager, new[] { error });
            Require(mapped.ErrorCode == 23000, "Installed Wire mapping of duplicate subscribe changed.");
            repoType.GetMethod("RemoveSub", flags).Invoke(repository, new[] { sub });
            Require(!(bool)subscribed.Invoke(repository, new[] { fresh }), "Unsubscribe did not release the channel.");
            Debug.Log("[M0c] Installed SDK lifecycle/Wire checks passed: retained Lobby handle, unsubscribe before replacement, membership-loss join, cleanup failure, stale callbacks, handler lifetime transfer; duplicate-channel pre-token check and server error 105 -> Wire 23000 reproduced offline.");
        }
        private sealed class PendingHandler : Unity.Services.Multiplayer.INetworkHandler
        {
            public readonly TaskCompletionSource<bool> Completion = new TaskCompletionSource<bool>();
            public int Starts;
            public Task StartAsync(Unity.Services.Multiplayer.NetworkConfiguration c) { Starts++; return Completion.Task; }
            public Task StopAsync() => Task.CompletedTask;
        }
        private static async Task CheckLateRecovery()
        {
            bool live = true;
            var pending = new PendingHandler();
            var scope = new M0cScopedNetworkHandler(pending, null, () => live);
            var start = scope.StartAsync(null);
            live = false; scope.Retire(true);
            pending.Completion.SetResult(true);
            bool cancelled = false;
            try { await start; } catch (OperationCanceledException) { cancelled = true; }
            Require(cancelled && pending.Starts == 1 && !scope.IsCurrent, "Late NGO completion revived a retired attempt.");

            live = true;
            var waiting = M0cSdkNetworkBridge.WaitRelayQuietAsync(Time.realtimeSinceStartupAsDouble + 1, () => live);
            live = false; cancelled = false;
            try { await waiting; } catch (OperationCanceledException) { cancelled = true; }
            Require(cancelled, "Cancelled Relay quiet wait allowed the next SDK request.");
            var held = new M0bMatchSnapshot { RoomId = new FixedString64Bytes("held-room"), Revision = 12,
                Left = new M0bPlayerSlot { AuthenticationId = new FixedString64Bytes("auth-A") },
                Right = new M0bPlayerSlot { AuthenticationId = new FixedString64Bytes("auth-B") } };
            var candidate = held; candidate.Revision++;
            Require(M0cRecoveryRules.MatchesHeldIdentity(held, candidate), "New snapshot revision rejected.");
            candidate.Revision = 11;
            Require(!M0cRecoveryRules.MatchesHeldIdentity(held, candidate), "Older snapshot overwrote recovery baseline.");
            candidate = held; candidate.Left = held.Right; candidate.Right = held.Left;
            Require(!M0cRecoveryRules.MatchesHeldIdentity(held, candidate), "Authentication slots swapped during recovery.");
            candidate = held; candidate.RoomId = new FixedString64Bytes("new-room");
            Require(!M0cRecoveryRules.MatchesHeldIdentity(held, candidate), "Another room snapshot accepted.");

            var events = new LobbyEventsProbe();
            var old = SdkSession(events, out _);
            live = true;
            var http = new TaskCompletionSource<Unity.Services.Multiplayer.ISession>();
            var restore = M0cSdkNetworkBridge.RestoreHandleAsync(false, old.Id, old, () => live,
                () => http.Task, () => http.Task);
            live = false; http.SetResult(old);
            cancelled = false;
            try { await restore; } catch (OperationCanceledException) { cancelled = true; }
            Require(cancelled, "Late membership HTTP completion returned a recoverable handle.");

            // Exercise the actual terminal guard without depending on MonoBehaviour.Update or an await completing.
            var recovery = M0aSessionController.Instance.Recovery;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var fields = typeof(M0cSessionRecovery).GetFields(flags);
            var saved = new Dictionary<FieldInfo, object>();
            foreach (var field in fields) saved[field] = field.GetValue(recovery);
            var status = typeof(M0aSessionController).GetField("_status", flags);
            var oldStatus = status.GetValue(M0aSessionController.Instance);
            try
            {
                var pendingCleanup=new TaskCompletionSource<bool>();
                typeof(M0cSessionRecovery).GetField("_terminalCleanup",flags).SetValue(recovery,pendingCleanup.Task);
                recovery.ClearRoom();var waitCleanup=recovery.WaitForRetirementAsync();
                Require(recovery.IsRetiring&&!waitCleanup.IsCompleted,"ClearRoom bypassed terminal retirement");
                pendingCleanup.SetResult(true);await waitCleanup;
                Require(!recovery.IsRetiring,"Completed retirement still blocked");
                typeof(M0cSessionRecovery).GetField("_retrying", flags).SetValue(recovery, true);
                typeof(M0cSessionRecovery).GetField("_intentional", flags).SetValue(recovery, false);
                typeof(M0cSessionRecovery).GetField("_deadline", flags).SetValue(recovery, recovery.Now - 0.1);
                typeof(M0cSessionRecovery).GetMethod("PollRecoveryDeadline", flags).Invoke(recovery, null);
                Require(!recovery.IsRecovering && recovery.LocalCancelled && recovery.ConnectingSession == null,
                    "Expired recovery remained Restoring at zero without a player Update.");
                typeof(M0cSessionRecovery).GetMethod("PollRecoveryDeadline", flags).Invoke(recovery, null);
                Require(!recovery.IsRecovering, "Repeated terminal callback re-entered recovery.");
            }
            finally
            {
                foreach (var pair in saved) pair.Key.SetValue(recovery, pair.Value);
                status.SetValue(M0aSessionController.Instance, oldStatus);
            }
            Debug.Log("[M0c] Late HTTP/NGO completion rejected; deadline guard exits Restoring without player Update, terminal cleanup idempotent.");
        }
        private sealed class Room : IM0aRoomSession
        {
            public Unity.Services.Multiplayer.ISession Session => null;
            public bool IsMember => true;
            public bool IsHost => true;
            public Unity.Services.Multiplayer.SessionState State => Unity.Services.Multiplayer.SessionState.Connected;
            public int Leaves, Deletes;
            public event Action Deleted, Removed, NetworkDisconnected;
            public event Action<Unity.Services.Multiplayer.SessionState> StateChanged;
            public event Action<string> HostChanged;
            public void Remove() => Removed?.Invoke();
            public Action CaptureDeleted() => Deleted;
            public Task LeaveAsync() { Leaves++; return Task.CompletedTask; }
            public Task DeleteAsync() { Deletes++; return Task.CompletedTask; }
            public Task StopNetworkAsync() => Task.CompletedTask;
        }
        private sealed class Handler : Unity.Services.Multiplayer.INetworkHandler
        {
            public int Stops, Starts;
            private readonly UnityTransport transport;
            public Handler(UnityTransport value=null) { transport=value; }
            public Task StartAsync(Unity.Services.Multiplayer.NetworkConfiguration c) {
                Starts++;
                // Policy verification now requires a real native driver, not just changed setters.
                if(transport!=null) { transport.SetConnectionData("127.0.0.1", 9); Require(transport.StartClient(),"Fixture native driver failed to start"); }
                return Task.CompletedTask;
            }
            public Task StopAsync() { Stops++; if(transport!=null)transport.Shutdown(); return Task.CompletedTask; }
        }
        private sealed class Context : IM0bSessionContext, IM0cRecoveryContext
        {
            public string RoomId => "offline-m0c";
            public string AuthenticationId { get; set; }
            public bool Connected => true;
            public bool Enabled => true;
            public IReadOnlyList<string> MemberIds => new[] { "auth-A", "auth-B" };
            public ulong A, B;
            public bool TryResolvePeer(ulong client, out string id, out Vector3 p, out Quaternion q)
            {
                id = client == A ? "auth-A" : client == B ? "auth-B" : "";
                p = id == "auth-A" ? new Vector3(-7, 1, 2) : new Vector3(6, 1, -3); q = Quaternion.Euler(0, 47, 0);
                return id.Length != 0;
            }
            public bool RestoreLocalPose(Vector3 p, Quaternion q) => true; // Virtual bodies, explicitly offline metadata fixture.
        }
        private static async Task Until(Func<bool> condition, string message, double seconds = 8)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition()) { if (Time.realtimeSinceStartupAsDouble >= until) throw new TimeoutException("[M0c] " + message); await Task.Yield(); }
        }
        public static async Task RunAsync(NetworkManager host)
        {
            CheckSdkBridge();
            Require(M0aSessionController.Instance?.Recovery?.AllowsGameplay != true,
                "Missing network snapshot enabled gameplay or threw during cleanup.");
            await CheckReconnectLifecycle();
            await CheckLateRecovery();
            var s = new M0cRecoverySnapshot { Armed = true, Left = new M0cPeerLease { SeenAt = 100 }, Right = new M0cPeerLease { SeenAt = 100 }, WinnerSlot = -1 };
            M0cRecoveryRules.Pulse(ref s, 0, 4, 0, 104, Vector3.left, Quaternion.identity);
            Require(M0cRecoveryRules.Tick(ref s, 104, true) && s.Stage == M0cRecoveryStage.Reconnecting && s.Deadline == 117, "Pause/deadline did not use original last-seen clock.");
            var deadline = s.Deadline; var epoch = s.Epoch;
            var handshake = s;
            handshake.FrozenMatchRevision = 12;
            handshake.Left = new M0cPeerLease { SeenAt = 110, ClientId = 77, AckEpoch = epoch, HasPose = true };
            Require(M0cRecoveryRules.Restored(handshake, 0, 77, 12, 110), "Current Auth slot/NGO ACK not accepted.");
            Require(!M0cRecoveryRules.Restored(handshake, -1, 77, 12, 110)
                && !M0cRecoveryRules.Restored(handshake, 0, 76, 12, 110)
                && !M0cRecoveryRules.Restored(handshake, 0, 77, 11, 110)
                && !M0cRecoveryRules.Restored(handshake, 0, 77, 12, handshake.Deadline),
                "Wrong slot/client, stale snapshot or timeout accepted.");
            handshake.Stage = M0cRecoveryStage.Finished;
            Require(!M0cRecoveryRules.Restored(handshake, 0, 77, 12, 110), "Finished snapshot revived gameplay.");
            var finished = handshake;
            M0cRecoveryRules.Pulse(ref handshake, 0, 77, epoch, 111, Vector3.zero, Quaternion.identity);
            M0cRecoveryRules.Tick(ref handshake, 111, true);
            Require(handshake.Equals(finished), "Late pulse changed terminal result.");
            M0cRecoveryRules.Tick(ref s, 110, true);
            Require(s.Deadline == deadline && s.Epoch == epoch, "Takeover/tick extended reconnect window.");
            M0cRecoveryRules.Pulse(ref s, 0, 4, epoch - 1, 110, Vector3.left, Quaternion.identity);
            M0cRecoveryRules.Pulse(ref s, 1, 8, epoch, 110, Vector3.right, Quaternion.identity);
            M0cRecoveryRules.Tick(ref s, 110, true);
            Require(s.Stage == M0cRecoveryStage.Reconnecting, "Old acknowledgement enabled countdown.");
            M0cRecoveryRules.Pulse(ref s, 0, 4, epoch, 110, Vector3.left, Quaternion.identity);
            M0cRecoveryRules.Tick(ref s, 110, true);
            Require(s.Stage == M0cRecoveryStage.ResumeCountdown && s.ResumeAt == 113, "Both snapshots did not start 3s countdown.");
            M0cRecoveryRules.Pulse(ref s, 0, 4, epoch, 112.1, Vector3.left, Quaternion.identity);
            M0cRecoveryRules.Tick(ref s, 112.1, true);
            Require(s.Stage == M0cRecoveryStage.Reconnecting && s.Epoch > epoch && s.Deadline == 127.1, "Second disconnect did not invalidate old countdown.");
            M0cRecoveryRules.Pulse(ref s, 0, 4, s.Epoch, 127, Vector3.left, Quaternion.identity);
            M0cRecoveryRules.Tick(ref s, 127.1, true);
            Require(s.Stage == M0cRecoveryStage.Finished && s.EndReason == M0cEndReason.ReconnectTimeout && s.WinnerSlot == 0, "Timeout did not forfeit whole match to connected slot.");
            s = new M0cRecoverySnapshot { Armed = true, Left = new M0cPeerLease { SeenAt = 100 }, Right = new M0cPeerLease { SeenAt = 100 } };
            M0cRecoveryRules.Tick(ref s, 118, true);
            Require(s.EndReason == M0cEndReason.BothDisconnectedCancelled && s.WinnerSlot == -1, "Both absent fabricated winner.");
            using (var writer = new FastBufferWriter(2048, Allocator.Temp))
            {
                writer.WriteValueSafe(s);
                using (var reader = new FastBufferReader(writer, Allocator.Temp)) { reader.ReadValueSafe(out M0cRecoverySnapshot copy); Require(copy.Equals(s), "Recovery snapshot lost fields."); }
            }
            Require(!M0cGameplayGate.Allows(true, true, true, false, false) && !M0cGameplayGate.Allows(true, true, false, true, false), "Paused/recovering input allowed.");
            var handler = new Handler();
            bool current = true;
            var retired = new M0cScopedNetworkHandler(handler, null, () => current);
            retired.Retire(true); current = false;
            await retired.StopAsync(); await retired.StartAsync(null);
            Require(!retired.IsCurrent && handler.Starts == 0 && handler.Stops == 0, "Retired SDK callback changed next connection.");
            var oldRoom = new Room(); var newRoom = new Room();
            var lifetime = new M0aRoomLifetime(null, null, null, () => true);
            lifetime.Attach(oldRoom, true);
            oldRoom.Remove();
            Require(lifetime.HasRoom && !lifetime.IsCleaning, "Removed membership skipped reconnect interception.");
            var staleDeleted = oldRoom.CaptureDeleted();
            Require(lifetime.SuspendForRecovery() == oldRoom, "Recovery did not suspend old handle.");
            lifetime.Attach(newRoom, true); staleDeleted?.Invoke();
            Require(lifetime.Current == newRoom && !lifetime.IsCleaning, "Old session callback closed replacement handle.");
            await lifetime.ExitMatchAsync();
            Require(newRoom.Leaves == 1 && newRoom.Deletes == 0, "Active creator Leave deleted room instead of forfeiting/Leave.");
            Debug.Log("[M0c] Core checks passed: pause/deadline, epoch/old ACK, countdown interruption, whole-match timeout, both-absent cancellation, serialization, gameplay gate, retired SDK callbacks, removed-member recovery, stale handle callbacks and active-creator Leave semantics.");

            NetworkManager client = null;
            var original = host.NetworkConfig;
            try
            {
                var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/M0a/NetworkPrefabs.asset");
                var transport = host.GetComponent<UnityTransport>();
                host.NetworkConfig = Config(transport, prefabs);
                transport.SetConnectionData("127.0.0.1", 0, "127.0.0.1");
                Require(host.StartHost(), "Host start failed.");
                var match = M0bMatchState.FindFor(host);
                if (match == null) { match = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(M0bProjectTools.PrefabPath)).GetComponent<M0bMatchState>(); match.NetworkObject.Spawn(); }
                var a = new Context { AuthenticationId = "auth-A", A = host.LocalClientId, B = ulong.MaxValue };
                match.Context = a;
                var recovery = match.GetComponent<M0cRecoveryState>(); recovery.Context = a;
                await Until(() => match.Ready && match.FindSlot("auth-B") == 1, "Host slots not initialized.");
                client = new GameObject("M0c local peer", typeof(NetworkManager), typeof(UnityTransport)).GetComponent<NetworkManager>();
                var ct = client.GetComponent<UnityTransport>();
                client.NetworkConfig = Config(ct, prefabs); ct.SetConnectionData("127.0.0.1", transport.GetLocalEndpoint().Port);
                Require(client.StartClient(), "Client start failed.");
                await Until(() => client.IsConnectedClient && M0bMatchState.FindFor(client) != null, "Client failed.");
                var cm = M0bMatchState.FindFor(client);
                var b = new Context { AuthenticationId = "auth-B", A = host.LocalClientId, B = client.LocalClientId };
                a.B = client.LocalClientId;
                cm.Context = b;
                var cr = cm.GetComponent<M0cRecoveryState>(); cr.Context = b;
                await Until(() => recovery.Snapshot.Armed && cr.Ready, "Both real NGO heartbeats missing.");
                if (match.GetComponent<DodgeDislodge.M0d.M0dBallState>() != null)
                    await M0dRegressionChecks.RunNetworkAsync(match, cm, recovery, cr);
                Require(match.TryDebug(M0bDebugOperation.Hp, 1, 1) && match.TryDebug(M0bDebugOperation.Wins, 0, 2)
                    && match.TryDebug(M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing), "Initial debug fields failed.");
                await Until(() => cm.Snapshot.Equals(match.Snapshot), "Snapshot mismatch.");
                cr.TestMuteHeartbeat = true;
                await Until(() => recovery.GameplayPaused && cr.GameplayPaused && match.Snapshot.GameplayPaused && cm.Snapshot.GameplayPaused, "Both peers did not pause.");
                double frozen = match.Snapshot.RoundElapsed(match.ClockNow);
                var before = recovery.Snapshot;
                Require(!match.TryDebug(M0bDebugOperation.Hp, 1, 3), "Debug mutated during pause.");
                double pauseWait = Time.realtimeSinceStartupAsDouble + 0.4;
                while (Time.realtimeSinceStartupAsDouble < pauseWait) await Task.Yield();
                Require(Math.Abs(match.Snapshot.RoundElapsed(match.ClockNow) - frozen) < 0.001, "Gameplay timer continued.");
                // Installed NGO internal promotion is a local-fixture hook; Cloud election is not exercised.
                typeof(NetworkManager).GetMethod("PromoteSessionOwner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(host, new object[] { client.LocalClientId });
                cr.TestMuteHeartbeat = false;
                await Until(() => cm.CanWrite && cr.Snapshot.Stage == M0cRecoveryStage.ResumeCountdown, "New authority did not accept both snapshot ACKs.");
                Require(cr.Snapshot.Deadline == before.Deadline && cm.Snapshot.Left.Wins == 2 && cm.Snapshot.Right.Hp == 1, "Takeover reset deadline or stats.");
                recovery.TestMuteHeartbeat = true;
                await Until(() => cr.Snapshot.Stage == M0cRecoveryStage.Reconnecting && cr.Snapshot.Epoch > before.Epoch, "Countdown interruption failed.");
                recovery.TestMuteHeartbeat = false;
                await Until(() => cr.Snapshot.Stage == M0cRecoveryStage.Running && !cm.Snapshot.GameplayPaused && !match.Snapshot.GameplayPaused, "Resume failed.", 10);
                Require(cm.Snapshot.Right.Hp == 1 && cm.Snapshot.Left.Wins == 2 && cm.FindSlot("auth-A") == 0 && cm.FindSlot("auth-B") == 1, "Resume reset identity/stats.");
                double playUntil = Time.realtimeSinceStartupAsDouble + 0.5;
                while (Time.realtimeSinceStartupAsDouble < playUntil) await Task.Yield();
                double beforeForfeitTime = cm.Snapshot.RoundElapsed(cm.ClockNow);
                recovery.ForfeitRpc(new FixedString64Bytes("auth-A")); // Non-authority creator sends a real RPC to the current writer.
                await Until(() => cr.Finished && recovery.Finished && match.Snapshot.Phase == M0bPhase.MatchEnd, "Forfeit result not synchronized.");
                Require(cm.Snapshot.RoundElapsed(cm.ClockNow) >= beforeForfeitTime, "Forfeit after resume rewound gameplay time.");
                Require(recovery.Snapshot.EndReason == M0cEndReason.VoluntaryLeave && recovery.Snapshot.WinnerSlot == 1, "Forfeit selected wrong winner/reason.");
                Debug.Log("[M0c] Two real loopback NGO peers passed: replicated pause, frozen clock, takeover deadline, snapshot ACK, countdown re-interruption/resume, preserved stats/slots and synchronized voluntary forfeit. Auth/Lobby/poses are virtual; no Cloud reconnect or actual network loss tested.");
            }
            finally
            {
                if (client != null) { await M0aNetworkShutdown.StopAsync(client, null); UnityEngine.Object.Destroy(client.gameObject); }
                await M0aNetworkShutdown.StopAsync(host, null);
                host.NetworkConfig = original;
            }
        }
        private static NetworkConfig Config(UnityTransport transport, NetworkPrefabsList prefabs)
        {
            var c = new NetworkConfig { NetworkTransport = transport, NetworkTopology = NetworkTopologyTypes.DistributedAuthority,
                EnableSceneManagement = false, PlayerPrefab = null, AutoSpawnPlayerPrefabClientSide = false };
            c.Prefabs.NetworkPrefabsLists.Add(prefabs); return c;
        }
    }
}
