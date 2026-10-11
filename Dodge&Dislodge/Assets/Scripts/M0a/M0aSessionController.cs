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
        private bool Busy => _busy || _rooms?.IsCleaning == true;
        public bool CanControl => !Busy && Session != null && Session.State == SessionState.Connected
                                  && Netcode != null && Netcode.IsConnectedClient && Recovery?.AllowsGameplay == true;
        // Only the room menu and its visible text entry fields own keyboard input.
        // A global IMGUI control ID is not a gameplay-input focus flag.
        public bool InputBlocked => BlocksGameplayInput(_menuOpen, Session == null, GUIUtility.keyboardControl);
        public static bool BlocksGameplayInput(bool menuOpen, bool textFieldsVisible, int keyboardControl)
            => menuOpen || (textFieldsVisible && keyboardControl != 0);

        private string _prototypeSceneName = "";
        public string PrototypeLabel => _prototypeSceneName.StartsWith("M4b") ? "M4b / Utilities" : _prototypeSceneName.StartsWith("M4a") ? "M4a / Match loop" : _prototypeSceneName.StartsWith("M3") ? "M3 / Ragdoll / visual r2"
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

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _prototypeSceneName = gameObject.scene.name;
            Netcode = GetComponent<NetworkManager>();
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
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !(DodgeDislodge.M4b.M4bPrototype.Instance?.ConsumeEscape()??false))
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
                await UnityServices.InitializeAsync(options);
            }
            if (_destroyed) return;
            var auth = AuthenticationService.Instance;
            if (auth.Profile != _profile)
            {
                if (auth.IsSignedIn) auth.SignOut();
                auth.SwitchProfile(_profile);
            }
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            if (_destroyed) return;
            PlayerId = auth.PlayerId;
            Debug.Log($"[M0a] Authenticated profile={auth.Profile}, playerId={PlayerId}, environment={environmentName}");
        }

        private Dictionary<string, PlayerProperty> PlayerProperties() => new Dictionary<string, PlayerProperty>
        {
            // A room label, independent from the stable Authentication player ID. Duplicate names are allowed.
            { M0aLocalSettings.DisplayNameKey, new PlayerProperty(DisplayName, VisibilityPropertyOptions.Member) }
        };

        private async Task ConnectAsync(bool create)
        {
            if (Recovery.LocalCancelled) Recovery.ClearRoom();
            DisplayName = M0aLocalSettings.CleanDisplayName(_name);
            if (string.IsNullOrWhiteSpace(DisplayName)) throw new InvalidOperationException("Enter a display name (max 24 characters).");
            if (!create && string.IsNullOrWhiteSpace(_code)) throw new InvalidOperationException("Enter a room code.");
            if (_rooms.HasRoom || Recovery.IsRecovering || Netcode.IsListening || Netcode.ShutdownInProgress)
                throw new InvalidOperationException("Leave the current room and wait for networking to stop first.");
            _status = "Signing in anonymously...";
            await AuthenticateAsync();
            if (_destroyed) return;
            PlayerPrefs.SetString("dd.m0a.name." + _profile, DisplayName);
            PlayerPrefs.Save();
            LocalSide = create ? 0 : 1;
            _status = create ? "Creating private DA room..." : "Joining DA room...";

            // MPS starts NGO and configures its transport. Do not call StartHost/StartClient here.
            // Type is a local SDK registry key, not the shared room ID. Isolate stale SDK callbacks/404 handles.
            var attemptType = M0aLocalSettings.SessionType + "-" + Guid.NewGuid().ToString("N");
            ISession connected;
            if (create)
            {
                var options = new SessionOptions
                {
                    Name = "Dodge & Dislodge M0a", Type = attemptType,
                    MaxPlayers = 2, IsPrivate = true, PlayerProperties = PlayerProperties()
                }.WithDistributedAuthorityNetwork(region);
                connected = await MultiplayerService.Instance.CreateSessionAsync(options);
            }
            else
            {
                connected = await MultiplayerService.Instance.JoinSessionByCodeAsync(_code.Trim().ToUpperInvariant(),
                    new JoinSessionOptions { Type = attemptType, PlayerProperties = PlayerProperties() });
            }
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
            if (matchState?.Ready == true && matchState.Snapshot.Round > 0
                && matchState.Snapshot.Phase != DodgeDislodge.M0b.M0bPhase.Waiting
                && matchState.Snapshot.Left.AuthenticationId.Length != 0 && matchState.Snapshot.Right.AuthenticationId.Length != 0
                && matchState.FindSlot(PlayerId) < 0)
            {
                await _rooms.ExitMatchAsync();
                throw new InvalidOperationException("Match slots are reserved for the original Authentication IDs.");
            }
            _menuOpen = false;
            _status = "Connected. Click the court, then use WASD. Esc opens room controls.";
            Debug.Log($"[M0a] Joined room={connected.Id}, code={connected.Code}, side={LocalSide}, topology={Netcode.NetworkConfig.NetworkTopology}");
        }

        private void ResetRoomUi()
        {
            if (_destroyed) return;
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
            bool matchLeave = Recovery.ActiveMatch;
            var abandonedSession = Session ?? Recovery.DetachedSession;
            if (matchLeave) await Recovery.ForfeitAsync();
            else Recovery.Cancel();
            if (!_rooms.HasRoom && abandonedSession != null)
                _rooms.Attach(new M0aSdkRoomSession(abandonedSession, Netcode), _wasCreator);
            if (matchLeave) await _rooms.ExitMatchAsync();
            else await _rooms.ExitAsync();
            if (!_rooms.HasRoom)
            {
                await M0aNetworkShutdown.StopAsync(Netcode, null);
                ResetRoomUi();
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
                if (_destroyed) return;
                _status = exception is SessionException sessionError
                    ? $"Session error ({sessionError.Error}): {sessionError.Message}"
                    : exception.Message;
                Debug.LogWarning($"[M0a] {_status}");
            }
            finally { _busy = false; }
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
