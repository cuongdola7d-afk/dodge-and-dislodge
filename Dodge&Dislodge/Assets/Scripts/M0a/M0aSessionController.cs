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
        public ISession Session => _rooms?.Current?.Session;
        public string PlayerId { get; private set; } = "";
        public string DisplayName { get; private set; } = "";
        private int _initialSide;
        public int LocalSide
        {
            get
            {
                var match = DodgeDislodge.M0b.M0bMatchState.FindFor(Netcode);
                var stable = match != null ? match.FindSlot(PlayerId) : -1;
                return stable >= 0 ? stable : _initialSide;
            }
            private set => _initialSide = value;
        }
        private bool Busy => _busy || _rooms?.IsCleaning == true;
        public bool CanControl => !Busy && Session != null && Session.State == SessionState.Connected
                                  && Netcode != null && Netcode.IsConnectedClient;
        public bool InputBlocked => _menuOpen || GUIUtility.keyboardControl != 0;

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

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Netcode = GetComponent<NetworkManager>();
            var args = Environment.GetCommandLineArgs();
            _profile = M0aLocalSettings.Argument(args, "-dd-profile", Application.isEditor ? "m0a_editor" : "m0a_windows");
            _name = M0aLocalSettings.Argument(args, "-dd-name", PlayerPrefs.GetString("dd.m0a.name." + _profile, ""));
            environmentName = M0aLocalSettings.Argument(args, "-dd-environment", environmentName);
            region = M0aLocalSettings.Argument(args, "-dd-region", region);
            Application.runInBackground = true;
            Application.wantsToQuit += WantsToQuit;
            _rooms = new M0aRoomLifetime(message =>
            {
                if (_destroyed) return;
                _status = message;
                if (Session != null && !CanControl) _menuOpen = true;
            }, ResetRoomUi, exception => Debug.LogWarning($"[M0a] Room cleanup: {exception.Message}"));
        }

        private void Update()
        {
            if (previewCapsules != null) previewCapsules.SetActive(!Netcode.IsListening && Session == null);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _menuOpen = !_menuOpen;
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
            DisplayName = M0aLocalSettings.CleanDisplayName(_name);
            if (string.IsNullOrWhiteSpace(DisplayName)) throw new InvalidOperationException("Enter a display name (max 24 characters).");
            if (!create && string.IsNullOrWhiteSpace(_code)) throw new InvalidOperationException("Enter a room code.");
            if (_rooms.HasRoom || Netcode.IsListening || Netcode.ShutdownInProgress)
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
            _menuOpen = false;
            _status = "Connected. Click the court, then use WASD. Esc opens room controls.";
            Debug.Log($"[M0a] Joined room={connected.Id}, code={connected.Code}, side={LocalSide}, topology={Netcode.NetworkConfig.NetworkTopology}");
        }

        private void ResetRoomUi()
        {
            if (_destroyed) return;
            _code = "";
            _menuOpen = false;
            LocalSide = -1;
            DisplayName = "";
            GUIUtility.keyboardControl = 0;
        }

        private Task LeaveRoomAsync() => _rooms.ExitAsync();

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
            if (_allowQuit || (Session == null && !Busy)) return true;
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
            var width = Mathf.Min(330, Screen.width - 24);
            GUILayout.BeginArea(new Rect(12, 12, width, Screen.height - 24));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("DODGE & DISLODGE / M0a / Distributed Authority");
            GUILayout.Label(_status);
            if (Session == null)
            {
                GUI.enabled = !Busy;
                GUILayout.Label("Display name (room label, max 24 characters)");
                _name = GUILayout.TextField(_name, 24);
                GUILayout.Label("Test Authentication profile (separate from display name)");
                GUI.enabled = !Busy && string.IsNullOrEmpty(PlayerId);
                _profile = GUILayout.TextField(_profile, 30);
                GUI.enabled = !Busy && !Netcode.IsListening && !Netcode.ShutdownInProgress;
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
                GUILayout.Label($"Room code: {Session.Code}    Players: {Session.PlayerCount}/{Session.MaxPlayers}");
                foreach (var player in Session.Players)
                {
                    var label = player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey, out var property) ? property.Value : "Player";
                    GUILayout.Label($"{label}{(player.Id == PlayerId ? " (you)" : "")}");
                }
                GUILayout.Label($"Local capsule: {(LocalSide == 0 ? "LEFT / blue" : "RIGHT / orange")} | WASD = walk, Esc = room controls");
                if (_menuOpen || !CanControl)
                {
                    GUI.enabled = !Busy;
                    if (GUILayout.Button(_creator && Session.IsHost ? "Leave room (close room)" : "Leave room")) _ = RunAsync(LeaveRoomAsync);
                    GUI.enabled = true;
                }
                else if (GUILayout.Button("Room controls (Esc)")) _menuOpen = true;
            }
            GUILayout.Label($"Profile: {_profile}\nAuthentication ID: {(string.IsNullOrEmpty(PlayerId) ? "not signed in" : PlayerId)}");
            if (Session != null) GUILayout.Label($"NGO client: {Netcode.LocalClientId} / Session owner: {Netcode.LocalClient?.IsSessionOwner == true}");
            GUILayout.EndVertical();
            GUILayout.EndArea();
            if (Event.current.type == EventType.MouseDown && Event.current.mousePosition.x > width + 24)
                GUIUtility.keyboardControl = 0;
        }
    }
}
