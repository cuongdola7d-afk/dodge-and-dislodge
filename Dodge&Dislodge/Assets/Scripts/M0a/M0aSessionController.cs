using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace DodgeDislodge.M0a
{
    [RequireComponent(typeof(NetworkManager))]
    public sealed class M0aSessionController : MonoBehaviour
    {
        public static M0aSessionController Instance { get; private set; }
        [SerializeField] private GameObject previewCapsules;
        [SerializeField] private string environmentName = "production";
        [SerializeField] private string region = "asia-southeast1";

        public NetworkManager Netcode { get; private set; }
        public DodgeDislodge.M0c.M0cSessionRecovery Recovery { get; private set; }
        public ISession Session => _rooms?.Current?.Session ?? Recovery?.ConnectingSession;
        public string PlayerId { get; private set; } = "";
        public string DisplayName { get; private set; } = "";
        private int _initialSide;
        public int LocalSide
        {
            get
            {
                var match = DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode);
                var stable = match != null ? match.FindSlot(PlayerId) : -1;
                return stable >= 0 ? stable : Recovery?.LocalSlot >= 0 ? Recovery.LocalSlot : _initialSide;
            }
            private set => _initialSide = value;
        }
        private bool Busy => _busy || _connectCleanupFailed || _rooms?.IsCleaning == true || Recovery?.IsRetiring == true;
        public bool CanControl => !Busy && Session != null && Session.State == SessionState.Connected
                                  && Netcode != null && Netcode.IsConnectedClient && Recovery?.AllowsGameplay == true;
        // Only the room menu and its visible text entry fields own keyboard input.
        // A global IMGUI control ID is not a gameplay-input focus flag.
        public bool InputBlocked => ExternalUiBlocksInput || BlocksGameplayInput(!MatchUiOwnsOverlay && _menuOpen, Session == null, GUIUtility.keyboardControl);
        public static bool BlocksGameplayInput(bool menuOpen, bool textFieldsVisible, int keyboardControl)
            => menuOpen || (textFieldsVisible && keyboardControl != 0);

        // Presentation boundary: UI owns visibility/text focus; room lifetime still owns all network cleanup.
        public bool ExternalUiBlocksInput { get; set; }
        public bool FrontendVisible { get; set; }
        // Presentation ownership only; input continues through ExternalUiBlocksInput.
        public bool MatchUiOwnsOverlay { get; set; }
        public bool HidePrototypeUi => FrontendVisible || MatchUiOwnsOverlay;
        public bool UiBusy => Busy;
        public string UiStatus => _status;
        public string UiPlayerName => _name;
        public bool UiConnectPending => _uiConnectTask != null && !_uiConnectTask.IsCompleted;
        public bool UiConnectCancellationPending => _cancelConnect && UiConnectPending;
        public bool UiConnectCleanupFailed => _connectCleanupFailed;
        public bool UiQuitConfirmationPending => _quitting && _confirmLeave;
        public void CancelUiQuitConfirmation() { _quitting = false; _confirmLeave = false; }
        private Task _uiConnectTask;
        private bool _cancelConnect;
        private bool _connectCleanupFailed;
        private ISession _connectCleanupSession;
        private bool _connectCleanupCreate;
        private string _connectCleanupLobbyId = "";
        private string _connectCleanupCode = "";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Opt-in regression seam. Production input never sets this delegate.
        public static Func<Task> TestBeforeCancelledConnectCleanup;
#endif
        public Task RequestUiConnectAsync(string displayName, string roomCode, bool create)
        {
            if (Busy || UiConnectPending) return Task.CompletedTask;
            _name = displayName; _code = roomCode ?? ""; _cancelConnect = false; _connectCleanupFailed = false;
            return _uiConnectTask = RunAsync(() => ConnectAsync(create));
        }
        public Task CancelUiConnectAsync()
        {
            if (_connectCleanupFailed) return RetryCancelledConnectCleanupAsync();
            if (!UiConnectPending || _cancelConnect) return Task.CompletedTask;
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cancel-requested/stop-DA-polling-at-request-boundary");
            _cancelConnect = true;
            ++_connectionGeneration;
            _connectionScope?.Retire(true);
            _status = "Cancel received. Finishing any current SDK request, stopping polling and removing this room. Create/Join stay locked.";
            // MPS 2.3.3 Create/Join exposes no CancellationToken. Return to the UI immediately;
            // ConnectAsync remains the single tracked drain and owns late-handle/backend/local cleanup.
            return Task.CompletedTask;
        }

        private async Task RetryCancelledConnectCleanupAsync()
        {
            if (_busy || UiConnectPending || !_connectCleanupFailed || _destroyed) return;
            _busy = true;
            _status = "Retrying cancelled connection cleanup...";
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cancel-cleanup-manual-retry-begin");
            try
            {
                await CleanupCancelledConnectResourceAsync(_connectCleanupSession, _connectCleanupCreate,
                    _connectCleanupLobbyId, _connectCleanupCode);
                await M0aNetworkShutdown.StopAsync(Netcode, _connectionScope?.Inner);
                _connectionScope?.Retire(true);
                if (!_connectCleanupCreate) LastFailedJoinMembershipReconciled = true;
                _connectCleanupSession = null; _connectCleanupLobbyId = ""; _connectCleanupCode = "";
                _connectCleanupFailed = false; _cancelConnect = false;
                _status = "Connection cancelled; cleanup completed. You can create or join again.";
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cancel-cleanup-manual-retry-completed");
            }
            catch (Exception cleanup)
            {
                _status = "Cleanup still failed; Create/Join remain locked. Retry cleanup or restart after the SDK request ends.";
                Debug.LogWarning("[DD NET] Cancel cleanup retry failed: " + cleanup.GetType().Name);
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cancel-cleanup-manual-retry-failed/" + cleanup.GetType().Name);
            }
            finally { _busy = false; }
        }
        public Task RequestUiLeaveAsync() => RunAsync(LeaveRoomAsync);

        private string _prototypeSceneName = "";
        public string PrototypeLabel => _prototypeSceneName.StartsWith("M6b") ? "M6b / M4c gameplay" : _prototypeSceneName.StartsWith("M6a") ? "M6a / M4c gameplay" : _prototypeSceneName.StartsWith("M4c") ? "M4c / Arena shrink" : _prototypeSceneName.StartsWith("M4b") ? "M4b / Utilities" : _prototypeSceneName.StartsWith("M4a") ? "M4a / Match loop" : _prototypeSceneName.StartsWith("M3") ? "M3 / Ragdoll / visual r2"
            : _prototypeSceneName.StartsWith("M2") ? "M2 / Ball loop"
            : _prototypeSceneName.StartsWith("M1") ? "M1 / Movement"
            : _prototypeSceneName.StartsWith("M0d") ? "M0d / Ball spike" : "M0a-M0c / Distributed Authority";
        public string PrototypeShortLabel => _prototypeSceneName.StartsWith("M4a") ? "M4a / Match loop" : _prototypeSceneName.StartsWith("M3") ? "M3 r2" : _prototypeSceneName.StartsWith("M2") ? "M2" : "Prototype";
        public int GameConnectedCount => CountMembers(false);
        public int GameReadyCount => CountMembers(true);
        private int CountMembers(bool readyOnly)
        {
            if (Session == null) return 0;
            int count = 0;
            var ids = new HashSet<string>();
            foreach (var member in Session.Players)
            {
                if (!ids.Add(member.Id)) continue;
                var state = MemberReadiness(member.Id);
                if (readyOnly ? state == M0aMemberReadiness.Ready : state != M0aMemberReadiness.LobbyOnly) count++;
            }
            return count;
        }
        public M0aMemberReadiness MemberReadiness(string authenticationId)
        {
            if (Session == null || Netcode?.IsConnectedClient != true || Netcode.SpawnManager == null)
                return M0aMemberReadiness.LobbyOnly;
            var match = DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode);
            var recovery = match?.GetComponent<DodgeDislodge.M0c.M0cRecoveryState>();
            foreach (var obj in Netcode.SpawnManager.SpawnedObjects.Values)
            {
                if (!obj.IsSpawned || !obj.IsPlayerObject || !Netcode.ConnectedClients.ContainsKey(obj.OwnerClientId)
                    || !obj.TryGetComponent<M0aCapsule>(out var capsule) || capsule.AuthenticationId != authenticationId) continue;
                bool synchronized = match?.Ready == true && match.Snapshot.RoomId.ToString() == Session.Id
                    && recovery?.Ready == true;
                if (synchronized)
                {
                    int slot = match.FindSlot(authenticationId);
                    synchronized = slot >= 0;
                    if (synchronized)
                    {
                        var lease = recovery.Snapshot.Peer(slot);
                        synchronized = lease.HasPose && lease.ClientId == obj.OwnerClientId
                            && match.ClockNow - lease.SeenAt < DodgeDislodge.M0c.M0cRecoveryRules.LeaseSeconds;
                        if (obj.GetComponent<DodgeDislodge.M1.M1Movement>() != null)
                            synchronized &= DodgeDislodge.M1.M1MovementRules.Valid(lease.Motion,
                                Session.Id, authenticationId,
                                recovery.Snapshot.Stage == DodgeDislodge.M0c.M0cRecoveryStage.Running
                                    ? recovery.Snapshot.Epoch : lease.Motion.Epoch); // frozen pose keeps its original epoch; current ACK is checked below
                        if (recovery.Snapshot.Stage == DodgeDislodge.M0c.M0cRecoveryStage.Reconnecting
                            || recovery.Snapshot.Stage == DodgeDislodge.M0c.M0cRecoveryStage.ResumeCountdown)
                            synchronized &= DodgeDislodge.M0c.M0cRecoveryRules.Restored(recovery.Snapshot, slot,
                                obj.OwnerClientId, match.Snapshot.Revision, match.ClockNow);
                    }
                }
                bool stopped = match?.Ready == true && match.Snapshot.Phase == DodgeDislodge.M0b.M0bPhase.MatchEnd
                    || authenticationId == PlayerId && Recovery?.LocalStopped == true;
                return M0aRoomReadiness.Evaluate(true, synchronized, stopped);
            }
            return M0aMemberReadiness.LobbyOnly;
        }
        private string _readinessLog = "";
        private bool _compactExpanded;
        private Vector2 _roomScroll;
        private bool M4aWaiting => DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode)?.Snapshot.Loop.Enabled==true && DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode)?.Snapshot.Phase==DodgeDislodge.M0b.M0bPhase.Waiting;
        public Rect UiRect => new Rect(12, 12, Mathf.Min(DodgeDislodge.M4a.M4aMatchLoop.ColumnWidth(330), Screen.width - 24), DodgeDislodge.M0d.M0dArena.Instance != null && !_compactExpanded && Session != null && !_menuOpen && CanControl ? (M4aWaiting ? 164 : 80) : Screen.height - 24);
        private string _profile;
        private string _name;
        private string _code = "";
        private string _status = "Enter a display name, then create or join a room.";
        private bool _busy;
        private bool _destroyed;
        private M0aRoomLifetime _rooms;
        private bool _creator => _rooms?.IsCreator == true;
        private bool _menuOpen;
        private bool _quitting;
        private bool _allowQuit;
        private bool _confirmLeave, _wasCreator;
        private M0aNetworkTrace _trace;
        private int _connectionGeneration;
        private bool _transportFailed;
        private bool _connecting;
        public bool LastFailedJoinMembershipReconciled { get; private set; }
        private DodgeDislodge.M0c.M0cScopedNetworkHandler _connectionScope;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _prototypeSceneName = gameObject.scene.name;
            Netcode = GetComponent<NetworkManager>();
            _trace=gameObject.AddComponent<M0aNetworkTrace>();
#if UNITY_EDITOR
            M0aEditorTransportSafety.Acquire();
#endif
            Netcode.OnTransportFailure+=OnTransportFailure;
            Netcode.OnClientConnectedCallback+=TraceConnected;
            Netcode.OnClientDisconnectCallback+=TraceDisconnected;
            gameObject.AddComponent<DodgeDislodge.M3.M3NetworkScenes>();
            Recovery = GetComponent<DodgeDislodge.M0c.M0cSessionRecovery>() ?? gameObject.AddComponent<DodgeDislodge.M0c.M0cSessionRecovery>();
            var args = Environment.GetCommandLineArgs();
            _profile = M0aLocalSettings.Argument(args, "-dd-profile", Application.isEditor ? "m0a_editor" : "m0a_windows");
            _name = M0aLocalSettings.Argument(args, "-dd-name", PlayerPrefs.GetString("dd.m0a.name." + _profile, ""));
            environmentName = M0aLocalSettings.Argument(args, "-dd-environment", environmentName);
            region = M0aLocalSettings.Argument(args, "-dd-region", region);
            Application.runInBackground = true;
            Debug.Log($"[M0a build] scene={gameObject.scene.path}, editor={Application.isEditor}, dataPath={Application.dataPath}, buildGUID={Application.buildGUID}");
            Application.wantsToQuit += WantsToQuit;
            _rooms = new M0aRoomLifetime(message =>
            {
                if (_destroyed) return;
                _status = message;
                // Recovery UI is already shown by !CanControl. In M2 do not turn an automatic status callback
                // into an explicit menu-open input cancellation while the player keeps holding charge.
                if (Session != null && !CanControl && DodgeDislodge.M2.M2Prototype.Instance==null) _menuOpen = true;
            }, ResetRoomUi, exception => Debug.LogWarning($"[M0a] Room cleanup: {exception.Message}"), () => Recovery?.OnRemoved() == true);
        }

        private void TraceConnected(ulong client)=>_trace.ClientConnected(client,Session);
        private void TraceDisconnected(ulong client)=>_trace.ClientDisconnected(client,Session);
        private void OnTransportFailure()
        {
            _trace.Step("TRANSPORT-FAILURE",Session);
            if(_connecting){_transportFailed=true;return;} // SDK resolves its failed Start and cleans its private handle.
            if(Recovery.ActiveMatch&&!Recovery.LocalCancelled){Recovery.BeginRecovery();return;}
            if(Session!=null&&!_busy&&!_rooms.IsCleaning)_=RunAsync(async()=>{
                _status="Transport failed. Cleaning room...";
                await _rooms.ExitMatchAsync(); // Failure is not an intentional creator-close request.
                _status="Network connection failed; room cleaned. Create/join again. See DD NET trace.";
            });
        }
        private void Update()
        {
            if (previewCapsules != null) previewCapsules.SetActive(!Netcode.IsListening && Session == null && !Recovery.IsRecovering && !Recovery.ActiveMatch);
            if (Session != null && !_destroyed)
            {
                string state = $"room={Session.Id} lobby={Session.PlayerCount}/{Session.MaxPlayers} NGO={GameConnectedCount} ready={GameReadyCount}";
                foreach (var member in Session.Players) state += $" | {member.Id}={MemberReadiness(member.Id)}";
                if (state != _readinessLog) { _readinessLog = state; Debug.Log("[M0a readiness] " + state); }
            }
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (!HidePrototypeUi && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !(DodgeDislodge.M4b.M4bPrototype.Instance?.ConsumeEscape()??false))
            {
                _menuOpen = !_menuOpen;
                if(!_menuOpen)_confirmLeave=false;
                GUIUtility.keyboardControl = 0;
            }

        }

        private async Task AuthenticateAsync()
        {
            if (!M0aLocalSettings.ValidProfile(_profile))
                throw new InvalidOperationException("Profile: 1-30 characters, A-Z/a-z/0-9/_/- only.");
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions().SetProfile(_profile).SetEnvironmentName(environmentName);
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark("services-init-begin");
                await UnityServices.InitializeAsync(options);
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark("services-init-completed");
            }
            else DodgeDislodge.M6a.M6aConnectionMetrics.Mark("services-init-cached");
            if (_destroyed) return;
            var auth = AuthenticationService.Instance;
            if (auth.Profile != _profile)
            {
                if (auth.IsSignedIn) auth.SignOut();
                auth.SwitchProfile(_profile);
            }
            if (!auth.IsSignedIn) { DodgeDislodge.M6a.M6aConnectionMetrics.Mark("anonymous-auth-begin"); await auth.SignInAnonymouslyAsync(); DodgeDislodge.M6a.M6aConnectionMetrics.Mark("anonymous-auth-completed"); }
            else DodgeDislodge.M6a.M6aConnectionMetrics.Mark("anonymous-auth-cached");
            if (_destroyed) return;
            PlayerId = auth.PlayerId;
            Debug.Log($"[M0a] Authenticated profile={auth.Profile}, playerId={PlayerId}, environment={environmentName}");
        }

        private Dictionary<string, PlayerProperty> PlayerProperties() => new Dictionary<string, PlayerProperty>
        {
            // A room label, independent from the stable Authentication player ID. Duplicate names are allowed.
            { M0aLocalSettings.DisplayNameKey, new PlayerProperty(DisplayName, VisibilityPropertyOptions.Member) },
            { DodgeDislodge.M6a.M6aJoinDiagnostic.MemberKey, new PlayerProperty(DodgeDislodge.M6a.M6aJoinDiagnostic.Enabled ? "1" : "0", VisibilityPropertyOptions.Member) }
        };

        private async Task ConnectAsync(bool create)
        {
            _ = DodgeDislodge.M6a.M6aJoinDiagnostic.DisconnectMs; // Validate before starting any SDK operation.
            DodgeDislodge.M6a.M6aConnectionMetrics.Begin(create ? "create" : "join");
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cleanup-state-check-begin");
            await Recovery.WaitForRetirementAsync();
            if (_cancelConnect) throw new OperationCanceledException("Connection cancelled.");
            if (Recovery.LocalCancelled) Recovery.ClearRoom();
            DisplayName = M0aLocalSettings.CleanDisplayName(_name);
            if (string.IsNullOrWhiteSpace(DisplayName)) throw new InvalidOperationException("Enter a display name (max 24 characters).");
            if (!create && string.IsNullOrWhiteSpace(_code)) throw new InvalidOperationException("Enter a room code.");
            if (_rooms.HasRoom || Recovery.IsRecovering || Netcode.IsListening || Netcode.ShutdownInProgress)
                throw new InvalidOperationException("Leave the current room and wait for networking to stop first.");
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cleanup-state-check-completed-no-pending-network");
            _status = "Signing in anonymously...";
            await AuthenticateAsync();
            if (_destroyed) return;
            if (_cancelConnect) throw new OperationCanceledException("Connection cancelled.");
            PlayerPrefs.SetString("dd.m0a.name." + _profile, DisplayName);
            PlayerPrefs.Save();
            LocalSide = create ? 0 : 1;
            _status = create ? "Creating private DA room..." : "Joining DA room...";

            // MPS starts NGO and configures its transport. Do not call StartHost/StartClient here.
            // Type is a local SDK registry key, not the shared room ID. Isolate stale SDK callbacks/404 handles.
            var attemptType = M0aLocalSettings.SessionType + "-" + Guid.NewGuid().ToString("N");
            int connectionGeneration=++_connectionGeneration;
            _transportFailed=false;
            _trace.Begin(create?"create":"join-new-room");
            var scope=new DodgeDislodge.M0c.M0cScopedNetworkHandler(
                DodgeDislodge.M0c.M0cSdkNetworkBridge.CreateNetworkHandler(),Netcode,
                ()=>!_destroyed&&!_cancelConnect&&_connectionGeneration==connectionGeneration&&!_transportFailed,false);
            _connectionScope=scope;_connecting=true;LastFailedJoinMembershipReconciled=false;
            string requestedCode=_code.Trim().ToUpperInvariant();
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("session-API-begin");
            ISession connected=null;
            DodgeDislodge.M6a.M6aSdkTiming sdkTiming = null;
            try {
            sdkTiming = create ? DodgeDislodge.M6a.M6aSdkTiming.ObserveCreate(() => _cancelConnect || _destroyed || connectionGeneration != _connectionGeneration) : null;
            if (create)
            {
                var options = new SessionOptions
                {
                    Name = "Dodge & Dislodge M0a", Type = attemptType,
                    MaxPlayers = 2, IsPrivate = true, PlayerProperties = PlayerProperties()
                }.WithDistributedAuthorityNetwork(region).WithNetworkHandler(scope);
                connected = await MultiplayerService.Instance.CreateSessionAsync(options);
            }
            else
            {
                connected = await MultiplayerService.Instance.JoinSessionByCodeAsync(requestedCode,
                    new JoinSessionOptions { Type = attemptType, PlayerProperties = PlayerProperties() }.WithNetworkHandler(scope));
            }
            _trace.Step("session-API-completed",connected);
            if (_cancelConnect || connectionGeneration != _connectionGeneration) throw new OperationCanceledException("Connection cancelled.");
            if(_transportFailed||!Netcode.IsConnectedClient||Netcode.ShutdownInProgress)
                throw new InvalidOperationException("Session API returned without a live NGO handshake. Join not accepted.");
            if (_destroyed)
            {
                await CleanupOnDestroyAsync(connected, create, Netcode);
                return;
            }
            _rooms.Attach(new M0aSdkRoomSession(connected, Netcode), create);
            _wasCreator = create;
            Recovery.Bind(connected);
            var matchState = DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode);
            // If both IDs have been assigned in an active match, a third identity cannot take a reserved slot.
            double admissionUntil = Time.realtimeSinceStartupAsDouble + 2;
            while (matchState?.Ready != true && Time.realtimeSinceStartupAsDouble < admissionUntil)
            { await Task.Yield(); matchState = DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode); }
            if (DodgeDislodge.M6a.M6aJoinDiagnostic.Enabled && (matchState?.Ready != true || matchState.Snapshot.Phase != DodgeDislodge.M0b.M0bPhase.Waiting))
                throw new InvalidOperationException("Join diagnostic is lobby-only; use a room still Waiting. No gameplay with experimental timeout.");
            if (matchState?.Ready == true && matchState.Snapshot.Round > 0
                && matchState.Snapshot.Phase != DodgeDislodge.M0b.M0bPhase.Waiting
                && matchState.Snapshot.Left.AuthenticationId.Length != 0 && matchState.Snapshot.Right.AuthenticationId.Length != 0
                && matchState.FindSlot(PlayerId) < 0)
            {
                await _rooms.ExitMatchAsync();
                throw new InvalidOperationException("Match slots are reserved for the original Authentication IDs.");
            }
            if (_cancelConnect || connectionGeneration != _connectionGeneration) throw new OperationCanceledException("Connection cancelled.");
            _menuOpen = false;
            _status = "Connected. Click the court, then use WASD. Esc opens room controls.";
            _trace.Step("room-attached/NGO-handshake-confirmed; snapshot readiness still required",connected);
            DodgeDislodge.M6a.M6aConnectionMetrics.End(matchState?.Ready == true ? "local-snapshot-ready" : "attached-snapshot-pending");
            Debug.Log($"[M0a] Joined room={connected.Id}, code={connected.Code}, side={LocalSide}, topology={Netcode.NetworkConfig.NetworkTopology}");
            }
            catch(Exception e)
            {
                _trace.Step("connect-failed/"+e.GetType().Name,connected);
                DodgeDislodge.M6a.M6aConnectionMetrics.Failure(e);
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark("failed-attempt-cleanup-begin");
                scope.Retire(true); // No SDK callback from this attempt may start a future room.
                Exception cleanupFailure = null;
                try {
                    M0aNetworkShutdown.FlushDaDisconnect(Netcode);
                    if(_rooms.HasRoom) {
                        await _rooms.ExitMatchAsync();
                        // RoomLifetime reports backend failures through UI rather than throwing.
                        // Reconcile our membership explicitly before allowing another Join.
                        await CleanupCancelledConnectResourceAsync(connected, create,
                            sdkTiming?.ObservedLobbyId ?? "", requestedCode);
                        if (!create) LastFailedJoinMembershipReconciled = true;
                    }
                    else {
                        await CleanupCancelledConnectResourceAsync(connected, create,
                            sdkTiming?.ObservedLobbyId ?? "", requestedCode);
                        // SDK may return a handle even after its transport stopped. Record this existing
                        // successful service ACK too; the orphan-handle path below is not the only cleanup.
                        if(!create) {
                            LastFailedJoinMembershipReconciled=true;
                            if (connected != null) _trace.Step("failed-join-returned-handle-leave-service-ACK",connected);
                        }
                    }
                }catch(Exception cleanup){cleanupFailure=cleanup;Debug.LogWarning("[DD NET] Failed connection resource cleanup: "+cleanup.GetType().Name);}
                try { await M0aNetworkShutdown.StopAsync(Netcode,scope.Inner); }
                catch(Exception cleanup) { cleanupFailure ??= cleanup; Debug.LogWarning("[DD NET] Failed local network cleanup: " + cleanup.GetType().Name); }
                scope.Retire(true);
                if (cleanupFailure != null)
                {
                    _connectCleanupFailed = true;
                    _connectCleanupSession = connected;
                    _connectCleanupCreate = create;
                    _connectCleanupLobbyId = sdkTiming?.ObservedLobbyId ?? "";
                    _connectCleanupCode = requestedCode;
                    _trace.Step("cancel-cleanup-failed/new-connect-locked/" + cleanupFailure.GetType().Name, connected);
                }
                _trace.Step(cleanupFailure == null ? "failed-attempt-local-cleanup-completed" : "failed-attempt-cleanup-incomplete/retry-locked",connected);
                DodgeDislodge.M6a.M6aConnectionMetrics.Mark(cleanupFailure == null ? "failed-attempt-cleanup-completed" : "failed-attempt-cleanup-incomplete");
                throw;
            }
            finally{sdkTiming?.Dispose();_connecting=false;}
        }

        private async Task CleanupCancelledConnectResourceAsync(ISession connected, bool create, string lobbyId, string requestedCode)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var injected = TestBeforeCancelledConnectCleanup;
            if (injected != null) await injected();
#endif
            if (connected?.IsMember == true)
            {
                if (create && connected.IsHost) await connected.AsHost().DeleteAsync();
                else await connected.LeaveAsync();
            }
            if (create && !string.IsNullOrEmpty(lobbyId))
                await DodgeDislodge.M0c.M0cSdkNetworkBridge.CleanupCancelledCreateLobbyAsync(lobbyId, PlayerId, step => _trace.Step(step));
            else if (!create)
            {
                if (connected != null)
                    await DodgeDislodge.M0c.M0cSdkNetworkBridge.RemoveOwnMembershipAsync(connected.Id, PlayerId);
                else
                    await DodgeDislodge.M0c.M0cSdkNetworkBridge.CleanupFailedJoinByCodeAsync(requestedCode, PlayerId, step => _trace.Step(step));
                _trace.Step("failed-join-own-membership-reconciled/remote-relay-slot-release-unconfirmed");
            }
        }

        private void ResetRoomUi()
        {
            if (_destroyed) return;
            _connectionScope?.Retire(true);++_connectionGeneration;
            Recovery?.ClearRoom();
            _confirmLeave = false; _compactExpanded = false; _roomScroll = Vector2.zero;
            _code = "";
            _readinessLog = "";
            _menuOpen = false;
            LocalSide = -1;
            DisplayName = "";
            GUIUtility.keyboardControl = 0;
        }

        private async Task LeaveRoomAsync()
        {
            DodgeDislodge.M6a.M6aConnectionMetrics.Begin("leave");
            DodgeDislodge.M6a.M6aConnectionMetrics.Mark("cleanup-begin");
            bool matchLeave = Recovery.ActiveMatch;
            var abandonedSession = Session ?? Recovery.DetachedSession;
            bool guestLeave = !_wasCreator;
            _trace.Step("intentional-leave-begin",abandonedSession);
            if (matchLeave) await Recovery.ForfeitAsync();
            else Recovery.Cancel();
            M0aNetworkShutdown.FlushDaDisconnect(Netcode); // Before Lobby Leave can dispose the live DA driver.
            if (!_rooms.HasRoom && abandonedSession != null)
                _rooms.Attach(new M0aSdkRoomSession(abandonedSession, Netcode), _wasCreator);
            if (matchLeave) await _rooms.ExitMatchAsync();
            else await _rooms.ExitAsync();
            if (!_rooms.HasRoom)
            {
                try
                {
                    if (guestLeave && abandonedSession != null)
                        await CleanupCancelledConnectResourceAsync(abandonedSession, false, "", abandonedSession.Code);
                    await M0aNetworkShutdown.StopAsync(Netcode, null);
                }
                catch
                {
                    _connectCleanupFailed = true;
                    _connectCleanupSession = abandonedSession;
                    _connectCleanupCreate = false;
                    _connectCleanupLobbyId = "";
                    _connectCleanupCode = abandonedSession?.Code ?? "";
                    throw;
                }
                ResetRoomUi();
                _trace.Step("intentional-leave-cleanup-completed",abandonedSession);
                DodgeDislodge.M6a.M6aConnectionMetrics.End("cleanup-completed");
            }
        }
        public IM0aRoomSession SuspendRoomForRecovery() => _rooms.SuspendForRecovery();
        public void AttachRecoveredRoom(ISession session) => _rooms.Attach(new M0aSdkRoomSession(session, Netcode), _wasCreator);
        public Dictionary<string, PlayerProperty> RecoveryPlayerProperties() => PlayerProperties();
        public void RecoveryCancelled(string message) { _status = message; _menuOpen = true; }
        public void RecoveryRoomGone()
        {
            if (_rooms.HasRoom) _ = _rooms.ExitAsync(M0aRoomLifetime.ExitReason.RoomDeleted);
            else _ = RunAsync(async () =>
            {
                await M0aNetworkShutdown.StopAsync(Netcode, null);
                ResetRoomUi();
                _status = M0aRoomLifetime.RoomClosedMessage;
            });
        }

        private async Task RunAsync(Func<Task> operation)
        {
            if (Busy || _destroyed) return;
            _busy = true;
            try { await operation(); }
            catch (Exception exception)
            {
                DodgeDislodge.M6a.M6aConnectionMetrics.Failure(exception);
                DodgeDislodge.M6a.M6aConnectionMetrics.End("operation-failed/" + exception.GetType().Name);
                if (_destroyed) return;
                _status = _connectCleanupFailed
                    ? "Connection stopped but cleanup failed; Create/Join remain locked. Use Retry cleanup."
                    : _cancelConnect
                        ? "Connection cancelled; cleanup completed. You can create or join again."
                    : exception is SessionException sessionError
                        ? _trace.AllocationRejected && sessionError.Error == SessionError.NetworkManagerStartFailed
                            ? "Relay allocation rejected/invalid. Local cleanup completed. Manual Retry requests fresh connection data for the same room. Remote capacity release is unconfirmed; the game cannot free a retained Relay slot. Details: " + sessionError.Error
                            : $"Session error ({sessionError.Error}): {sessionError.Message}"
                        : exception.Message;
                Debug.LogWarning($"[M0a] {_status} | failureKind={DodgeDislodge.M6a.M6aConnectionMetrics.DescribeFailure(exception)}");
            }
            finally
            {
                _busy = false;
                if (_cancelConnect && !_connectCleanupFailed) _cancelConnect = false;
            }
        }

        private bool WantsToQuit()
        {
            if (_allowQuit || (Session == null && !Busy && !Recovery.ActiveMatch && !Recovery.IsRecovering)) return true;
            if (Recovery.ActiveMatch && !_quitting)
            {
                _quitting = true; _menuOpen = true; _confirmLeave = true;
                return false;
            }
            if (!_quitting)
            {
                _quitting = true;
                _ = QuitAsync();
            }
            return false;
        }

        private async Task QuitAsync()
        {
            while (Busy && !_destroyed) await Task.Yield();
            if (_destroyed) return;
            await RunAsync(LeaveRoomAsync);
            if (Session != null)
            {
                _status += " Leave failed; retry Leave room before quitting.";
                _quitting = false;
                return;
            }
            _allowQuit = true;
            Application.Quit();
        }

        private void OnDestroy()
        {
            _destroyed = true;
            Application.wantsToQuit -= WantsToQuit;
            if(Netcode!=null){Netcode.OnTransportFailure-=OnTransportFailure;Netcode.OnClientConnectedCallback-=TraceConnected;Netcode.OnClientDisconnectCallback-=TraceDisconnected;}
            // Share any cleanup already in flight; never launch a second Leave from OnDestroy.
            if (_rooms != null) _ = _rooms.DisposeAsync();
            if (Instance == this) Instance = null;
        }

        private static async Task CleanupOnDestroyAsync(ISession session, bool creator, NetworkManager netcode)
        {
            var abandoned = new M0aRoomLifetime(null, null,
                exception => Debug.LogWarning($"[M0a] Cleanup on stop: {exception.Message}"));
            abandoned.Attach(new M0aSdkRoomSession(session, netcode), creator);
            await abandoned.DisposeAsync();
        }

        private void OnGUI()
        {
            if (HidePrototypeUi) return;
            // Clear hidden room text focus before the compact branch can return.
            if (Event.current.type == EventType.MouseDown && !UiRect.Contains(Event.current.mousePosition))
                GUIUtility.keyboardControl = 0;
            bool compact = DodgeDislodge.M0d.M0dArena.Instance != null;
            GUILayout.BeginArea(UiRect);
            GUILayout.BeginVertical(GUI.skin.box);
            if (compact)
            {
                if (GUILayout.Button(_compactExpanded ? "Room / recovery [-]" : "Room / recovery [+]")) _compactExpanded = !_compactExpanded;
                if (!_compactExpanded && Session != null && !_menuOpen && CanControl)
                {
                    GUILayout.Label($"{PrototypeShortLabel} | {Session.Code} | ready {GameReadyCount}/2");
                    if(M4aWaiting){
                        foreach(var player in Session.Players){var label=player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey,out var property)?property.Value:"Player";GUILayout.Label(label+(player.Id==PlayerId?" (you)":""));}
                        GUI.enabled=!Busy;if(GUILayout.Button(_creator&&Session.IsHost?"Leave room (close room)":"Leave room"))_ = RunAsync(LeaveRoomAsync);GUI.enabled=true;
                    }
                    GUILayout.Label("Esc: Leave/recovery; expand for TEST disconnect");
                    GUILayout.EndVertical(); GUILayout.EndArea(); return;
                }
            }
            _roomScroll = GUILayout.BeginScrollView(_roomScroll);
            GUILayout.Label("DODGE & DISLODGE / " + PrototypeLabel);
            GUILayout.Label($"Scene: {_prototypeSceneName} / {(Application.isEditor ? "Editor" : "Windows")}");
            GUILayout.Label($"Net trace: {_trace.ProcessTag}/{_trace.Attempt} {_trace.Kind} | cleanup={Recovery.IsRetiring}");
            GUILayout.Label(Recovery.IsRecovering ? "Recovering network; gameplay paused." : _status);
            if (Session == null)
            {
                GUI.enabled = !Busy;
                GUILayout.Label("Display name (room label, max 24 characters)");
                _name = GUILayout.TextField(_name, 24);
                GUILayout.Label("Test Authentication profile (separate from display name)");
                GUI.enabled = !Busy && string.IsNullOrEmpty(PlayerId);
                _profile = GUILayout.TextField(_profile, 30);
                GUI.enabled = !Busy && !Recovery.IsRecovering && !Netcode.IsListening && !Netcode.ShutdownInProgress;
                if (GUILayout.Button("Create private room (2 players)")) _ = RunAsync(() => ConnectAsync(true));
                GUILayout.BeginHorizontal();
                _code = GUILayout.TextField(_code, 20);
                if (GUILayout.Button("Join by code", GUILayout.Width(130))) _ = RunAsync(() => ConnectAsync(false));
                GUILayout.EndHorizontal();
                GUI.enabled = true;
                GUILayout.Label($"Environment: {environmentName} / Region: {region}");
            }
            else
            {
                GUILayout.Label($"Room code: {Session.Code}    Game ready: {GameReadyCount}/{Session.MaxPlayers}");
                GUILayout.Label($"NGO connected: {GameConnectedCount}/{Session.MaxPlayers} | Lobby membership: {Session.PlayerCount}/{Session.MaxPlayers}");
                foreach (var player in Session.Players)
                {
                    var label = player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey, out var property) ? property.Value : "Player";
                    GUILayout.Label($"{label}{(player.Id == PlayerId ? " (you)" : "")}: {M0aRoomReadiness.Label(MemberReadiness(player.Id))}");
                }
                GUILayout.Label($"Local capsule: {(LocalSide == 0 ? "LEFT / blue" : "RIGHT / orange")} | WASD = walk, Esc = room controls");
                if (_menuOpen || !CanControl)
                {
                    GUI.enabled = !Busy;
                    if (!_confirmLeave && GUILayout.Button(Recovery.ActiveMatch ? "Leave match (forfeit)" : _creator && Session.IsHost ? "Leave room (close room)" : "Leave room"))
                    {
                        if (Recovery.ActiveMatch) _confirmLeave = true;
                        else _ = RunAsync(LeaveRoomAsync);
                    }
                    if (_confirmLeave)
                    {
                        GUILayout.Label("Leave this match? You forfeit the whole match. No auto-reconnect.");
                        if (GUILayout.Button("Confirm: forfeit and leave"))
                        { _confirmLeave = false; if (_quitting) _ = QuitAsync(); else _ = RunAsync(LeaveRoomAsync); }
                        if (GUILayout.Button("Keep playing")) { _confirmLeave = false; _quitting = false; _menuOpen=false; GUIUtility.keyboardControl=0; }
                    }
                    GUI.enabled = true;
                }
                else if (GUILayout.Button("Room controls (Esc)")) _menuOpen = true;
            }
            if (_confirmLeave && Session == null)
            {
                GUILayout.Label("Leave this match? Whole-match forfeit; auto-retry will stop.");
                if (GUILayout.Button("Confirm: forfeit and leave"))
                { _confirmLeave = false; if (_quitting) _ = QuitAsync(); else _ = RunAsync(LeaveRoomAsync); }
                if (GUILayout.Button("Keep restoring")) { _confirmLeave = false; _quitting = false; }
            }
            Recovery?.DrawUi();
            if ((Recovery.IsRecovering || Recovery.LocalCancelled) && GUILayout.Button("Leave recovery / clear old room (no auto-retry)")) _ = RunAsync(LeaveRoomAsync);
            GUILayout.Label($"Profile: {_profile}\nAuthentication ID: {(string.IsNullOrEmpty(PlayerId) ? "not signed in" : PlayerId)}");
            if (Session != null) GUILayout.Label($"NGO client: {Netcode.LocalClientId} / Session owner: {Netcode.LocalClient?.IsSessionOwner == true}");
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
