using System;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace DodgeDislodge.M0c
{
    // Retired SDK handles must not stop/start the networking of a subsequent connection.
    public sealed class M0cScopedNetworkHandler : INetworkHandler
    {
        public INetworkHandler Inner { get; }
        public bool IsCurrent => !_retired && _current();
        private Func<bool> _current;
        private readonly NetworkManager _manager;
        private bool _retired, _ignoreRetiredStart;
        private static readonly System.Collections.Generic.Dictionary<NetworkManager,M0cScopedNetworkHandler> TransportOwner=new System.Collections.Generic.Dictionary<NetworkManager,M0cScopedNetworkHandler>();
        private readonly bool _configureRecoveryTransport;
        // Explicit fresh-connection experiment; recovery always keeps its original policy.
        public static int FreshConnectAttempts(string value) => value == "2" ? 2 : 4;
        private readonly int _freshAttempts = DodgeDislodge.M6a.M6aJoinDiagnostic.Enabled ? 4 : FreshConnectAttempts(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-fresh-connect-attempts", "4"));
        private readonly System.Collections.Generic.Dictionary<UnityTransport,(int disconnect,int connect,int attempts)> _transportSettings = new System.Collections.Generic.Dictionary<UnityTransport,(int,int,int)>();
        public M0cScopedNetworkHandler(INetworkHandler inner, NetworkManager manager, Func<bool> current, bool configureRecoveryTransport=true)
        { Inner = inner; _manager = manager; _current = current; _configureRecoveryTransport=configureRecoveryTransport; }
        public void Rebind(Func<bool> current)
        {
            if (_retired) throw new InvalidOperationException("Cannot rebind a retired network handler.");
            _current = current;
        }
        public void Retire(bool ignoreStart = false) { RestoreTransport(); _retired = true; _ignoreRetiredStart = ignoreStart; }
        private void RestoreTransport()
        {
            if(_manager!=null&&TransportOwner.TryGetValue(_manager,out var owner)&&!ReferenceEquals(owner,this)){_transportSettings.Clear();return;}
            if(_manager!=null&&(_manager.IsListening||_manager.ShutdownInProgress))return;
            foreach(var pair in _transportSettings)if(pair.Key!=null){pair.Key.DisconnectTimeoutMS=pair.Value.disconnect;pair.Key.ConnectTimeoutMS=pair.Value.connect;pair.Key.MaxConnectAttempts=pair.Value.attempts;}
            _transportSettings.Clear();
            if(_manager!=null)TransportOwner.Remove(_manager);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static Action<NetworkConfiguration> TestBeforeSdkConfigure;
#endif
        public async Task StartAsync(NetworkConfiguration configuration)
        {
            if (_retired || !_current())
            { if (_ignoreRetiredStart) return; throw new OperationCanceledException("Retired M0c network attempt."); }
            if(_manager!=null)TransportOwner[_manager]=this;
            _manager?.GetComponent<M0aNetworkTrace>()?.Configuration(configuration);
            ConfigureTransport();
            _manager?.GetComponent<M0aNetworkTrace>()?.Step("connect-policy/" + (_configureRecoveryTransport ? "recovery" : "fresh")
                + "/connectMS=1000/attempts=" + (_configureRecoveryTransport ? 2 : _freshAttempts)
                + "/requestedDisconnectMS=" + (_configureRecoveryTransport ? 4000 : DodgeDislodge.M6a.M6aJoinDiagnostic.DisconnectMs)
                + "/lobbyOnly=" + DodgeDislodge.M6a.M6aJoinDiagnostic.Enabled);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            TestBeforeSdkConfigure?.Invoke(configuration);
#endif
            try
            {
                var starting = Inner.StartAsync(configuration); // Installed SDK configures DA transport/payload.
                _manager?.GetComponent<M0aNetworkTrace>()?.ObserveTransport();
                _manager?.GetComponent<M0aNetworkTrace>()?.Step("handler-start-invoked/current="+IsCurrent);
                VerifyDriverPolicy(false);
                await starting;
                VerifyDriverPolicy(true);
            }
            catch { _manager?.GetComponent<M0aNetworkTrace>()?.Step("handler-start-fault/current="+IsCurrent); RestoreTransport(); throw; }
            _manager?.GetComponent<M0aNetworkTrace>()?.Step("handler-start-completed/current="+IsCurrent);
            if (!IsCurrent) throw new OperationCanceledException("Network start completed after recovery was cancelled.");
        }
        private void ConfigureTransport()
        {
            if (_manager == null) return;
            foreach (var transport in _manager.GetComponents<UnityTransport>())
            { if(!_transportSettings.ContainsKey(transport))_transportSettings[transport]=(transport.DisconnectTimeoutMS,transport.ConnectTimeoutMS,transport.MaxConnectAttempts); transport.DisconnectTimeoutMS = _configureRecoveryTransport ? 4000 : DodgeDislodge.M6a.M6aJoinDiagnostic.DisconnectMs; transport.ConnectTimeoutMS = 1000; transport.MaxConnectAttempts = _configureRecoveryTransport ? 2 : _freshAttempts; }
        }
        private void VerifyDriverPolicy(bool required)
        {
            var transport = _manager?.NetworkConfig?.NetworkTransport as UnityTransport;
            if (transport == null || !transport.GetNetworkDriver().IsCreated)
            {
                if (required && IsCurrent) throw new InvalidOperationException("SDK start completed without a native driver.");
                return;
            }
            var settings = transport.GetNetworkDriver().CurrentSettings;
            var actual = settings.GetNetworkConfigParameters();
            int disconnect = _configureRecoveryTransport ? 4000 : DodgeDislodge.M6a.M6aJoinDiagnostic.DisconnectMs;
            int attempts = _configureRecoveryTransport ? 2 : _freshAttempts;
            bool matches = actual.disconnectTimeoutMS == disconnect && actual.connectTimeoutMS == 1000 && actual.maxConnectAttempts == attempts;
            _manager.GetComponent<M0aNetworkTrace>()?.Step("driver-policy-observed/matches=" + matches
                + "/stage=" + (required ? "start-completed" : "start-invoked"));
            // Always drain the SDK Start task before rejecting; it owns late callbacks/resources.
            if (required && !matches) throw new InvalidOperationException("Native driver policy mismatch; connection rejected. See DD NET native settings.");
        }
        public async Task StopAsync() { _manager?.GetComponent<M0aNetworkTrace>()?.Step("SDK-handler-stop-request/current="+IsCurrent); if(_retired || !_current())return;try{await Inner.StopAsync();}finally{RestoreTransport();} }
    }

    [RequireComponent(typeof(M0aSessionController))]
    public sealed class M0cSessionRecovery : MonoBehaviour
    {
        private M0aSessionController _controller;
        private M0cScopedNetworkHandler _scope;
        private ISession _watched;
        private Action _deleted;
        private M0bMatchSnapshot _savedMatch, _heldMatch;
        private ulong _heldEpoch, _checkpointLoggedEpoch=ulong.MaxValue;
        private M0cRecoverySnapshot _savedRecovery;
        private double _anchor, _anchorRealtime, _deadline, _holdUntil, _nextAdmissionCheck;
        private int _generation;
        private ulong _snapshotObservedEpoch = ulong.MaxValue, _ackObservedEpoch = ulong.MaxValue;
        private bool _retrying, _intentional, _admissionBusy;
        private Task _recoveryTask;
        private ISession _detached;
        private Task _terminalCleanup=Task.CompletedTask;
        public bool IsRetiring=>!_terminalCleanup.IsCompleted;
        public async Task WaitForRetirementAsync(){await _terminalCleanup;}
        private double _frozenRound, _frozenMatch;
        private string _message = "";
        public M0bMatchSnapshot CachedMatch { get { var held=_savedMatch;if(!LocalStopped)return held;held.RoundSeconds=_frozenRound;held.MatchSeconds=_frozenMatch;return DodgeDislodge.M3.M3Rules.TerminalView(held); } }
        public bool LocalStopped => _intentional || LocalCancelled;
        public M0cRecoverySnapshot CachedRecovery => _savedRecovery;
        // Read-only presentation access. The recovery lifecycle remains the sole clock/deadline owner.
        public double ReconnectDeadline => _deadline;
        public double FrozenRoundSeconds => _frozenRound;
        public double FrozenMatchSeconds => _frozenMatch;
        public string RoomId { get; private set; } = "";
        public ISession ConnectingSession { get; private set; }
        public ISession DetachedSession => _detached;
        public int LocalSlot => _savedMatch.FindSlot(_controller?.PlayerId);
        public bool IsRecovering => _retrying;
        public bool LocalCancelled { get; private set; }
        public bool ActiveMatch => _savedMatch.Round > 0 && _savedMatch.Phase != M0bPhase.Waiting
            && _savedMatch.Phase != M0bPhase.MatchEnd && (!_savedMatch.Loop.Enabled || !_savedMatch.Loop.Sealed) && !LocalCancelled;
        public double Now
        {
            get
            {
                double realtime = Time.realtimeSinceStartupAsDouble;
                // A new NGO binding may have a different ServerTime origin. A pending 15s
                // recovery is a realtime lease, so do not jump its clock at socket connection.
                bool connected=_controller?.Netcode?.IsConnectedClient==true;
                double now=M0cRecoveryRules.AdvanceClock(_anchor,_anchorRealtime,realtime,connected?_controller.Netcode.ServerTime.Time:0,connected&&!_retrying);
                _anchor = now; _anchorRealtime = realtime;
                return now;
            }
        }
        public bool AllowsGameplay
        {
            get
            {
                var match = M0bMatchState.FindFor(_controller?.Netcode);
                var state = match != null ? match.GetComponent<M0cRecoveryState>() : null;
                if (match == null || state == null || !match.Ready || !state.Ready) return false;
                return M0cGameplayGate.Allows(_controller?.Netcode?.IsConnectedClient == true,
                    true, match.Snapshot.GameplayPaused,
                    _retrying || LocalCancelled || match.FindSlot(_controller.PlayerId) < 0 || state.GameplayPaused, state.Finished);
            }
        }
        private void Awake()
        {
            _controller = GetComponent<M0aSessionController>();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += EditorRecoveryWatchdog;
#endif
        }
        private void Start()
        {
            _controller.Netcode.OnClientDisconnectCallback += OnDisconnect;
            _controller.Netcode.OnClientConnectedCallback += OnConnected;
        }
        private void OnConnected(ulong client)
        {
            if (_retrying && !_intentional && client == _controller.Netcode.LocalClientId)
                Trace("NGO local connection callback (SDK API may still be pending)", ConnectingSession);
        }
        private void OnDestroy()
        {
            if (_controller?.Netcode != null)
            {
                _controller.Netcode.OnClientDisconnectCallback -= OnDisconnect;
                _controller.Netcode.OnClientConnectedCallback -= OnConnected;
            }
            Cancel(); Unwatch();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditorRecoveryWatchdog;
#endif
        }
#if UNITY_EDITOR
        private void EditorRecoveryWatchdog()
        {
            // Error Pause stops MonoBehaviour.Update and SDK awaits, but not editor updates or realtime.
            // Never unpause the user's Editor. Retire attempts at the deadline even while paused.
            if (UnityEditor.EditorApplication.isPlaying && UnityEditor.EditorApplication.isPaused && _retrying)
                PollRecoveryDeadline();
        }
#endif
        public void Bind(ISession session)
        {
            Unwatch();
            int generation = ++_generation;
            if (RoomId != session.Id)
            {
                _scope?.Retire();
                _retrying = false; _recoveryTask = null; ConnectingSession = null;
                _heldMatch = default; _heldEpoch=0; _checkpointLoggedEpoch=ulong.MaxValue; _message = ""; _deadline = _holdUntil = _frozenMatch = _frozenRound = 0;
                _snapshotObservedEpoch = _ackObservedEpoch = ulong.MaxValue;
                RoomId = session.Id; _pendingMutation = Task.CompletedTask;
                _anchor = _controller.Netcode.ServerTime.Time; _anchorRealtime = Time.realtimeSinceStartupAsDouble;
                M0bMatchState.FindFor(_controller.Netcode)?.BindFreshRoomClock(session.Id, _anchor);
                _savedMatch = default; _savedRecovery = default; _detached = null; LocalCancelled = false; _intentional = false;
            }
            var inner = session.Network.NetworkHandler;
            if (inner is M0cScopedNetworkHandler guarded)
            {
                // Transfer the SAME handler from the retry lifetime to the connected-room lifetime.
                // MPS and M0aSdkRoomSession both retain this instance, not the replacement wrapper.
                guarded.Rebind(() => !_intentional && _generation == generation);
                _scope = guarded;
            }
            else _scope = new M0cScopedNetworkHandler(inner, _controller.Netcode,
                () => !_intentional && _generation == generation);
            // Already-started SDK handlers cannot be replaced through the public setter.
            // Recovery retirement resets the old module before replacing it with an inert wrapper.
            _watched = session;
            _deleted = () =>
            {
                if (_generation != generation) return;
                Cancel();
                _controller.RecoveryRoomGone();
            };
            session.Deleted += _deleted;
        }
        private void Unwatch()
        {
            if (_watched != null && _deleted != null) _watched.Deleted -= _deleted;
            _watched = null; _deleted = null;
        }
        public void Observe(M0bMatchState match, M0cRecoveryState recovery)
        {
            if (RoomId != match.Snapshot.RoomId.ToString() || (LocalStopped && !recovery.Finished)) return;
            if (_retrying && !MatchesRecoveryCheckpoint(match,recovery)) return;
            if (!_retrying && !LocalStopped && match.Snapshot.Loop.Enabled && recovery.Snapshot.Stage==M0cRecoveryStage.Running && (match.Snapshot.Phase==M0bPhase.Waiting || match.Snapshot.Loop.MatchGeneration!=_savedMatch.Loop.MatchGeneration)) _message="";
            _savedMatch = match.Snapshot; _savedRecovery = recovery.Snapshot;
            if (_retrying && _controller.Netcode.IsConnectedClient && recovery.Ready)
            {
                var s = recovery.Snapshot;
                if (_snapshotObservedEpoch != s.Epoch)
                {
                    _snapshotObservedEpoch = s.Epoch;
                    Trace($"snapshot observed / revision={match.Snapshot.Revision} / epoch={s.Epoch} / sharedDeadline={s.Deadline:F3}", ConnectingSession);
                }
                int slot = match.FindSlot(_controller.PlayerId);
                if (_ackObservedEpoch != s.Epoch && M0cRecoveryRules.Restored(s, slot,
                    _controller.Netcode.LocalClientId, match.Snapshot.Revision, Now))
                {
                    _ackObservedEpoch = s.Epoch;
                    Trace($"authority slot ACK observed / slot={slot} / epoch={s.Epoch} / stage={s.Stage}", ConnectingSession);
                }
            }
            if (recovery.Finished)
            {
                _message = "Match ended: " + (match.Snapshot.Loop.Enabled && match.Snapshot.Loop.Sealed ? match.Snapshot.Loop.Reason.ToString() : recovery.Snapshot.EndReason.ToString());
                if (_retrying) StopRecovery(_message);
            }
        }
        private bool MatchesRecoveryCheckpoint(M0bMatchState match,M0cRecoveryState recovery)
        {
            if(M0cRecoveryRules.MatchesHeldIdentity(_heldMatch,match.Snapshot))return true;
            var manager=_controller.Netcode;
            bool bound=match.NetworkObject.OwnerClientId==manager.CurrentSessionOwner
                && recovery.Context.TryResolvePeer(manager.CurrentSessionOwner,out var writer,out _,out _)
                && match.Snapshot.WriterAuthenticationId.ToString()==writer;
            bool accepted=M0cRecoveryRules.MatchesTakeoverCheckpoint(_heldMatch,match.Snapshot,_heldEpoch,recovery.Snapshot,bound);
            if(accepted && _checkpointLoggedEpoch!=recovery.Snapshot.Epoch)
            {
                _checkpointLoggedEpoch=recovery.Snapshot.Epoch;
                Debug.Log($"[M0c] Accepted new-writer recovery checkpoint: heldRevision={_heldMatch.Revision}, publishedRevision={match.Snapshot.Revision}, frozenRevision={recovery.Snapshot.FrozenMatchRevision}, heldEpoch={_heldEpoch}, epoch={recovery.Snapshot.Epoch}. Preserving authoritative snapshot; local unflushed revisions are provisional.");
            }
            return accepted;
        }
        private void OnDisconnect(ulong id)
        {
            if (_controller.Netcode.LocalClientId == id && ActiveMatch && !_intentional) BeginRecovery();
        }
        public bool OnRemoved()
        {
            if (!ActiveMatch || _intentional) return false;
            BeginRecovery(); return true;
        }
        public void Cancel()
        {
            if(!_intentional&&!_retrying){_frozenRound=_savedMatch.RoundElapsed(Now);_frozenMatch=_savedMatch.MatchElapsed(Now);}
            _intentional = true; _retrying = false; _recoveryTask = null; ConnectingSession = null; ++_generation;
            _scope?.Retire(); Unwatch();
        }
        public void ClearRoom()
        {
            Cancel(); ConnectingSession = null; RoomId = ""; _savedMatch = default; _savedRecovery = default; _detached = null; LocalCancelled = false;
            _heldMatch = default; _heldEpoch=0; _checkpointLoggedEpoch=ulong.MaxValue; _message = ""; _deadline = _holdUntil = _frozenMatch = _frozenRound = 0;
            _snapshotObservedEpoch = _ackObservedEpoch = ulong.MaxValue; _scope = null;
        }
        private void Update()
        {
            if (_intentional || string.IsNullOrEmpty(RoomId)) return;
            var manager = _controller.Netcode;
            PollRecoveryDeadline();
            if (_intentional) return;
            if (!_retrying && ActiveMatch && !LocalCancelled && _controller.Session != null
                && (_controller.Session.State == SessionState.Disconnected || !_controller.Session.IsMember))
                BeginRecovery();
            // Remote authority pulse stalls while NGO still believes its socket is connected.
            if (!_retrying && ActiveMatch && !LocalCancelled && manager.IsConnectedClient
                && manager.LocalClient.IsSessionOwner == false && _savedRecovery.Revision != 0
                && Now - _savedRecovery.PulseAt > 4)
            { BeginRecovery(); }
            if (!_retrying && ActiveMatch && !LocalCancelled && !manager.IsConnectedClient && _recoveryTask == null)
                BeginRecovery();
            if (!_admissionBusy && _controller.Session?.IsHost == true && ActiveMatch
                && Time.realtimeSinceStartupAsDouble >= _nextAdmissionCheck)
            {
                _nextAdmissionCheck = Time.realtimeSinceStartupAsDouble + 1;
                _ = EnforceReservedSlotsAsync(_controller.Session, _generation);
            }
        }
        private async Task EnforceReservedSlotsAsync(ISession session, int generation)
        {
            _admissionBusy = true;
            try
            {
                foreach (var player in session.Players.ToArray())
                    if (_savedMatch.FindSlot(player.Id) < 0 && generation == _generation)
                        await session.AsHost().RemovePlayerAsync(player.Id);
            }
            catch (Exception e) { Debug.LogWarning("[M0c] Reserved-slot admission: " + e.Message); }
            finally { _admissionBusy = false; }
        }
        public void BeginRecovery(double testHoldSeconds = 0)
        {
            if (_retrying || _intentional || !ActiveMatch || _recoveryTask != null) return;
            var latest = M0bMatchState.FindFor(_controller.Netcode);
            if (latest?.Ready == true && latest.Snapshot.RoomId.ToString() == RoomId)
            { _savedMatch = latest.Snapshot; var r = latest.GetComponent<M0cRecoveryState>(); if (r?.Ready == true) _savedRecovery = r.Snapshot; }
            _retrying = true;
            _heldMatch = _savedMatch; // Immutable minimum revision and Auth/slot layout across recovery.
            _heldEpoch=_savedRecovery.Epoch; _checkpointLoggedEpoch=ulong.MaxValue;
            _snapshotObservedEpoch = _ackObservedEpoch = ulong.MaxValue;
            double now = Now;
            _frozenRound = _savedMatch.RoundElapsed(now); _frozenMatch = _savedMatch.MatchElapsed(now);
            _deadline = _savedRecovery.Stage == M0cRecoveryStage.Reconnecting ? _savedRecovery.Deadline : now + M0cRecoveryRules.ReconnectSeconds;
            _holdUntil = Time.realtimeSinceStartupAsDouble + testHoldSeconds;
            _message = "Restoring old session automatically...";
            int generation = _generation;
            _controller.GetComponent<M0aNetworkTrace>()?.Begin("recovery");
            Trace("begin", _controller.Session);
            _recoveryTask = RecoverAsync(generation);
        }
        private bool Current(int generation) => !_intentional && _generation == generation && _retrying && !LocalCancelled;
        private void PollRecoveryDeadline()
        {
            if (!_retrying) return;
            if (_savedRecovery.Stage == M0cRecoveryStage.Finished)
                StopRecovery("Match ended: " + _savedRecovery.EndReason);
            else if (Now >= _deadline)
                StopRecovery("Reconnect window expired. Local match stopped; authoritative result unavailable (no winner guessed).");
        }
        private void StopRecovery(string message)
        {
            if (!_retrying) return;
            Trace("terminal / " + message, ConnectingSession ?? _detached);
            LocalCancelled = true;
            Cancel(); // Invalidate ALL requests before shutdown, including a pending membership/hash HTTP call.
            _message = message; _controller.RecoveryCancelled(message);
            var manager = _controller.Netcode;
            if (manager.IsListening && !manager.ShutdownInProgress) { manager.GetComponent<M0aNetworkTrace>()?.Step("game-shutdown-intent/recovery-terminal"); manager.Shutdown(); }
            _terminalCleanup = ReleaseCancelledMembershipAsync(_detached, _scope, _pendingMutation, RoomId, _controller.PlayerId);
        }
        private async Task ReleaseCancelledMembershipAsync(ISession session, M0cScopedNetworkHandler scope,
            Task pending, string room, string authenticationId)
        {
            // MPS public APIs do not expose HTTP cancellation. Retire first, then drain mutation
            // before service departure/new-room admission, so late Join cannot recreate old membership.
            ISession late = null;
            try { await pending; if (pending is Task<ISession> result) late = result.Result; }
            catch (Exception e) { _controller.GetComponent<M0aNetworkTrace>()?.Step("retired-mutation-drained/" + e.GetType().Name); }
            try
            {
                if (late != null && !ReferenceEquals(late, session) && late.IsMember) await late.LeaveAsync();
                if (session?.IsMember == true) await session.LeaveAsync();
            }
            catch (Exception e) { Debug.LogWarning("[M0c] Session Leave failed; checking exact old membership: " + e.GetType().Name); }
            try
            {
                // Run this even if Leave failed or only reset local membership. Exact old ID only.
                await M0cSdkNetworkBridge.RemoveOwnMembershipAsync(room, authenticationId);
                _controller.GetComponent<M0aNetworkTrace>()?.Step("terminal-membership-remove-service-ACK/room=" + room);
            }
            catch (Exception e) { Debug.LogWarning("[M0c] Terminal membership UNCONFIRMED room=" + room + ": " + e.GetType().Name); }
            finally
            {
                try {
                    await M0cSdkNetworkBridge.CleanupRetiredHandleAsync(late);
                    await M0cSdkNetworkBridge.CleanupRetiredHandleAsync(session);
                } catch(Exception e) { Debug.LogWarning("[M0c] Local handle cleanup: " + e.GetType().Name); }
                // Always stop the driver, including an unsubscribe failure.
                await M0aNetworkShutdown.StopAsync(_controller.Netcode,null);
                scope?.Retire(true);
                _controller.GetComponent<M0aNetworkTrace>()?.Step("terminal-local-cleanup-completed",session);
            }
        }
        private void CheckAttempt(int generation)
        {
            PollRecoveryDeadline(); // The same guard at every await boundary; Update ordering is irrelevant.
            if (!Current(generation)) throw new OperationCanceledException("Retired/expired M0c recovery.");
        }
        private async Task AwaitStep(Task task, string step, ISession session, int generation)
        {
            Trace(step + " started", session);
            while (!task.IsCompleted)
            {
                CheckAttempt(generation);
                await Task.Yield();
            }
            CheckAttempt(generation);
            await task;
            CheckAttempt(generation);
            Trace(step + " completed", session);
        }
        private Task _pendingMutation = Task.CompletedTask;
        private static async Task ObserveAbandonedTaskAsync(Task task)
        {
            try { await task; }
            catch (Exception e) { Debug.LogWarning("[M0c] Retired SDK operation: " + e.Message); }
        }
        private async Task RecoverAsync(int generation)
        {
            var old = _controller.SuspendRoomForRecovery();
            _detached = old?.Session;
            var oldScope = _scope;
            var inner = oldScope?.Inner;
            double relayQuietUntil;
            try
            {
                await AwaitStep(M0aNetworkShutdown.StopAsync(_controller.Netcode, oldScope), "NGO shutdown", old?.Session, generation);
                relayQuietUntil = Time.realtimeSinceStartupAsDouble + 10.5; // Last driver traffic is now stopped; never move this point on a retry.
                if (old?.Session != null)
                    await AwaitStep(M0cSdkNetworkBridge.RetireNetworkingAsync(old.Session, oldScope), "network retired / Lobby retained", old.Session, generation);
                else oldScope?.Retire();
                while (Current(generation))
                {
                    CheckAttempt(generation);
                    if (Time.realtimeSinceStartupAsDouble < _holdUntil) { await Task.Yield(); continue; }
                    Trace("retry begins", old?.Session);
                    if (inner == null) throw new InvalidOperationException("SDK network handler missing.");
                    var attemptScope = new M0cScopedNetworkHandler(inner, _controller.Netcode,
                        () => Current(generation) && Now < _deadline && _savedRecovery.Stage != M0cRecoveryStage.Finished);
                    _scope = attemptScope;
                    ISession restored = null;
                    Task pending = null;
                    try
                    {
                        bool member = M0cSdkNetworkBridge.CanRetainMembership(old?.Session, RoomId, _controller.PlayerId);
                        if (member) Trace("membership retained / same room and Authentication ID / no redundant HTTP", old.Session);
                        else
                        {
                            var joinedTask = MultiplayerService.Instance.GetJoinedSessionIdsAsync();
                            pending = joinedTask;
                            await AwaitStep(joinedTask, "membership API (retained handle invalid)", old?.Session, generation);
                            member = (await joinedTask).Contains(RoomId);
                        }
                        Debug.Log($"[M0c] Membership room={RoomId}, auth={_controller.PlayerId}, member={member}");
                        // Gate BEFORE any SDK reconnect/join; those APIs can start NGO automatically.
                        // Never await a delay with SDK's Allocator.Temp DA payload in NetworkConfiguration.
                        Trace("waiting for old Relay binding TTL (within original deadline)", old?.Session);
                        pending = M0cSdkNetworkBridge.WaitRelayQuietAsync(relayQuietUntil,
                            () => Current(generation) && Now < _deadline);
                        await AwaitStep(pending, "Relay quiet time", old?.Session, generation);
                        var request = RequestRestoreAsync(member, RoomId, "dd-m0c-recovery-" + Guid.NewGuid().ToString("N"),
                            attemptScope, old?.Session);
                        pending = _pendingMutation = request;
                        await AwaitStep(request, "session handle API", old?.Session, generation);
                        restored = await request;
                        ConnectingSession = restored;
                        Trace(ReferenceEquals(restored, old?.Session) ? "retained Lobby handle" : "replacement Lobby handle", restored);
                        if (!_controller.Netcode.IsConnectedClient)
                        {
                            if (restored.Network.State != NetworkState.Stopped)
                                throw new InvalidOperationException("SDK network is not stopped before explicit DA reconnect.");
                            restored.Network.NetworkHandler = attemptScope;
                            pending = _pendingMutation = M0cSdkNetworkBridge.JoinExistingDaNetworkAsync(restored);
                            await AwaitStep(pending, "fresh Relay binding / DA join", restored, generation);
                        }
                        Trace("NGO connected / waiting for snapshot", restored);
                        bool loggedSnapshot = false;
                        while (Current(generation))
                        {
                            CheckAttempt(generation);
                            var match = M0bMatchState.FindFor(_controller.Netcode);
                            var state = match != null ? match.GetComponent<M0cRecoveryState>() : null;
                            if (match?.Ready == true && state?.Ready == true
                                && match.Snapshot.RoomId.ToString() == RoomId && MatchesRecoveryCheckpoint(match,state))
                            {
                                int slot = match.FindSlot(_controller.PlayerId);
                                if (state.Finished || match.Snapshot.Phase == M0bPhase.MatchEnd)
                                {
                                    _savedMatch = match.Snapshot; _savedRecovery = state.Snapshot;
                                    StopRecovery("Match ended: " + (match.Snapshot.Loop.Enabled && match.Snapshot.Loop.Sealed ? match.Snapshot.Loop.Reason.ToString() : state.Snapshot.EndReason.ToString()));
                                    return;
                                }
                                if (!loggedSnapshot)
                                {
                                    Trace($"snapshot received / slot={slot} / revision={match.Snapshot.Revision} / epoch={state.Snapshot.Epoch} / sharedDeadline={state.Snapshot.Deadline:F3}", restored);
                                    loggedSnapshot = true;
                                }
                                if (M0cRecoveryRules.Restored(state.Snapshot, slot, _controller.Netcode.LocalClientId, match.Snapshot.Revision, Now))
                                {
                                    CheckAttempt(generation); // Timeout wins even on the frame that ACK arrives.
                                    Trace($"slot present / slot={slot} / client={_controller.Netcode.LocalClientId} / ACK={state.Snapshot.Peer(slot).AckEpoch}", restored);
                                    _controller.AttachRecoveredRoom(restored);
                                    _detached = null; ConnectingSession = null; _retrying = false; _recoveryTask = null;
                                    Bind(restored);
                                    if (old?.Session != null && !ReferenceEquals(old.Session, restored)) _ = CleanupRetiredAsync(old.Session);
                                    _message = "Snapshot and slot ACK confirmed; waiting for both players and 3s resume.";
                                    return;
                                }
                            }
                            await Task.Yield();
                        }
                    }
                    catch (OperationCanceledException) when (!Current(generation) || Now >= _deadline)
                    {
                        PollRecoveryDeadline();
                        attemptScope.Retire(true);
                        if (pending != null) _ = ObserveAbandonedTaskAsync(pending);
                        return;
                    }
                    catch (SessionException e) when (e.Error == SessionError.SessionNotFound || e.Error == SessionError.SessionDeleted)
                    { StopRecovery("Old session no longer exists; match cancelled locally (no winner fabricated)."); return; }
                    catch (SessionException e) when (e.Error == SessionError.Forbidden)
                    {
                        CheckAttempt(generation);
                        await AwaitStep(M0cSdkNetworkBridge.CleanupRetiredHandleAsync(old?.Session), "membership rejected / retire retained handle", old?.Session, generation);
                        _message = "Membership rejected by service; refreshing membership within original deadline.";
                    }
                    catch (Exception e)
                    {
                        CheckAttempt(generation);
                        _message = "Retrying old session: " + e.Message;
                        Debug.LogWarning("[M0c] " + _message);
                    }
                    CheckAttempt(generation);
                    await AwaitStep(M0aNetworkShutdown.StopAsync(_controller.Netcode, attemptScope), "failed attempt shutdown", restored, generation);
                    if (restored != null)
                    {
                        await AwaitStep(M0cSdkNetworkBridge.RetireNetworkingAsync(restored, attemptScope), "failed attempt reset", restored, generation);
                        if (!ReferenceEquals(restored, old?.Session))
                            await AwaitStep(M0cSdkNetworkBridge.CleanupRetiredHandleAsync(restored), "replacement handle cleanup", restored, generation);
                    }
                    else attemptScope.Retire();
                    ConnectingSession = null;
                    double retryAt = Time.realtimeSinceStartupAsDouble + 0.5;
                    while (Current(generation) && Time.realtimeSinceStartupAsDouble < retryAt)
                    { CheckAttempt(generation); await Task.Yield(); }
                }
            }
            catch (OperationCanceledException) { PollRecoveryDeadline(); }
            catch (Exception e) { if (Current(generation)) StopRecovery("Recovery stopped: " + e.Message); }
            finally { if (_generation == generation) { _recoveryTask = null; ConnectingSession = null; } }
        }
        private Task<ISession> RequestRestoreAsync(bool member, string room, string type,
            M0cScopedNetworkHandler handler, ISession retained)
        {
            return M0cSdkNetworkBridge.RestoreHandleAsync(member, room, retained, () => handler.IsCurrent,
                () => MultiplayerService.Instance.ReconnectToSessionAsync(room,
                    new ReconnectSessionOptions { Type = type }.WithNetworkHandler(handler)),
                () => MultiplayerService.Instance.JoinSessionByIdAsync(room,
                    new JoinSessionOptions { Type = type, PlayerProperties = _controller.RecoveryPlayerProperties() }.WithNetworkHandler(handler)));
        }
        private void Trace(string step, ISession session)
        {
            var n = _controller.Netcode;
            _controller.GetComponent<M0aNetworkTrace>()?.Step("recovery/"+step,session);
            Debug.Log($"[M0c] Recovery {step}: room={RoomId}, {M0cSdkNetworkBridge.DescribeSession(session)}, auth={_controller.PlayerId}, "
                + $"NGO listening={n.IsListening}, connected={n.IsConnectedClient}, shutdown={n.ShutdownInProgress}, client={n.LocalClientId}, "
                + $"objects={n.SpawnManager?.SpawnedObjects.Count ?? 0}, heldRevision={_heldMatch.Revision}, heldEpoch={_heldEpoch}, utc={DateTime.UtcNow:O}, now={Now:F3}, deadline={_deadline:F3}, remaining={Math.Max(0, _deadline - Now):F2}s, generation={_generation}");
        }
        private static async Task CleanupRetiredAsync(ISession session)
        {
            try { await M0cSdkNetworkBridge.CleanupRetiredHandleAsync(session); }
            catch (Exception e) { Debug.LogWarning("[M0c] Retired handle cleanup: " + e.Message); }
        }
        private static async Task ObserveAbandonedAsync(Task<ISession> request)
        {
            try { var retired = await request; await CleanupRetiredAsync(retired); } catch (Exception e) { Debug.LogWarning("[M0c] Retired SDK attempt: " + e.Message); }
        }
        public async Task ForfeitAsync()
        {
            var match = M0bMatchState.FindFor(_controller.Netcode);
            var state = match?.GetComponent<M0cRecoveryState>();
            if (state?.ActiveMatch == true)
            {
                if(match.Snapshot.Loop.Enabled) state.ScopedForfeitRpc(new Unity.Collections.FixedString64Bytes(_controller.PlayerId),match.Snapshot.RoomId,match.Snapshot.Loop.MatchGeneration,match.Snapshot.Round,state.Snapshot.Epoch);
                else state.ForfeitRpc(new Unity.Collections.FixedString64Bytes(_controller.PlayerId));
                Cancel(); // Invalidate retry BEFORE waiting for the forfeit result; Leave cannot attach/resume meanwhile.
                double until = Time.realtimeSinceStartupAsDouble + 2;
                while (state != null && !state.Finished && Time.realtimeSinceStartupAsDouble < until) await Task.Yield();
                if (state?.Finished == true)
                {
                    double flush = Time.realtimeSinceStartupAsDouble + 0.3;
                    while (Time.realtimeSinceStartupAsDouble < flush) await Task.Yield();
                }
                else Debug.LogWarning("[M0c] Leave chosen while result could not be confirmed by authority.");
            }
            Cancel(); // Choosing Leave always cancels automatic retry before backend awaits.
        }
        public void DrawUi()
        {
            if (string.IsNullOrEmpty(RoomId)) return;
            GUILayout.Label("M0c / RECONNECT PROTOTYPE");
            var current = M0bMatchState.FindFor(_controller.Netcode)?.GetComponent<M0cRecoveryState>();
            var state = current?.Ready == true ? current.Snapshot : _savedRecovery;
            GUILayout.Label(_message);
            if (_retrying || LocalCancelled) GUILayout.Label($"Held: HP {_savedMatch.Left.Hp}/{_savedMatch.Right.Hp}, score {_savedMatch.Left.Wins}-{_savedMatch.Right.Wins}, round {_savedMatch.Round}, {CachedMatch.Phase}\nGameplay time frozen: round {_frozenRound:F1}s / match {_frozenMatch:F1}s");
            if (_retrying) GUILayout.Label($"Automatically restoring same Authentication ID / {Math.Max(0, _deadline - Now):F1}s left");
            if (!LocalCancelled && state.Stage == M0cRecoveryStage.Reconnecting)
            {
                string lost = ((state.MissingMask & 1) != 0 ? _savedMatch.Left.AuthenticationId.ToString() + " " : "")
                    + ((state.MissingMask & 2) != 0 ? _savedMatch.Right.AuthenticationId.ToString() : "");
                GUILayout.Label($"PAUSED: {lost}\nReconnect: {Math.Max(0, state.Deadline - Now):F1}s / epoch {state.Epoch}");
            }
            if (!LocalCancelled && state.Stage == M0cRecoveryStage.ResumeCountdown) GUILayout.Label($"Both snapshots restored. Resume in {Math.Max(0, state.ResumeAt - Now):F1}s");
            if (state.Stage == M0cRecoveryStage.Finished) GUILayout.Label($"MATCH END: {state.EndReason} / winner slot: {state.WinnerSlot}");
            if (ActiveMatch && !_intentional && !_retrying && _controller.Netcode.IsConnectedClient)
            {
                if (GUILayout.Button("TEST: disconnect NGO + auto-retry after 6s")) BeginRecovery(6);
                if (GUILayout.Button("TEST: disconnect NGO + hold retry 20s (timeout)")) BeginRecovery(20);
                GUILayout.Label("TEST buttons simulate shutdown only; real network loss is unverified.");
            }
        }
    }
}
