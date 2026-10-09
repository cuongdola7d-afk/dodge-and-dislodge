using System;
using DodgeDislodge.M0a;
using Unity.Netcode;
using UnityEngine;

namespace DodgeDislodge.M0b
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class M0bMatchState : NetworkBehaviour
    {
        private readonly NetworkVariable<M0bMatchSnapshot> _state = new NetworkVariable<M0bMatchSnapshot>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly M0bSnapshotView _view = new M0bSnapshotView();
        private double _lastClock, _nextRosterCheck;
        private IM0bSessionContext _context;
        // Tests substitute Lobby/Auth metadata without weakening the real NGO write gate.
        public IM0bSessionContext Context { get => _context ?? (_context = new M0bSessionContext()); set => _context = value; }
        public M0bMatchSnapshot Snapshot => _view.Current;
        public bool Ready => IsSpawned && Snapshot.Initialized && Snapshot.RoomId.ToString() == Context.RoomId;
        public double ClockNow
        {
            get
            {
                // DA service's network timeline, not the elected player's process clock.
                _lastClock = Math.Max(_lastClock, NetworkManager.ServerTime.Time);
                return _lastClock;
            }
        }
        public bool CanWrite => !string.IsNullOrEmpty(Context.RoomId) && M0bMatchRules.CanWrite(
            IsSpawned, Context.Connected && NetworkManager.IsConnectedClient, IsOwner,
            NetworkManager.LocalClient.IsSessionOwner, NetworkManager.LocalClientId,
            OwnerClientId, NetworkManager.CurrentSessionOwner);

        public static M0bMatchState FindFor(NetworkManager manager)
        {
            if (manager == null || manager.SpawnManager == null) return null;
            foreach (var obj in manager.SpawnManager.SpawnedObjects.Values)
                if (obj.TryGetComponent<M0bMatchState>(out var match)) return match;
            return null;
        }

        public override void OnNetworkSpawn()
        {
            _view.Clear();
            _lastClock = 0;
            _nextRosterCheck = 0;
            _state.OnValueChanged += OnSnapshot;
            OnSnapshot(default, _state.Value); // Late-join synchronization precedes OnNetworkSpawn.
        }
        public override void OnNetworkDespawn()
        {
            _state.OnValueChanged -= OnSnapshot;
            _view.Clear();
            _lastClock = 0;
        }
        private void OnSnapshot(M0bMatchSnapshot before, M0bMatchSnapshot after) => _view.Accept(after, Context.RoomId);

        private void Update()
        {
            if (!IsSpawned || string.IsNullOrEmpty(Context.RoomId)) return;
            _view.Accept(_state.Value, Context.RoomId); // MPS may attach after NGO has spawned the scene.
            if (!CanWrite) return;
            var next = Ready ? Snapshot : _state.Value;
            if (!next.Initialized || next.RoomId.ToString() != Context.RoomId)
            {
                // Scene objects survive NGO shutdown locally. A different backend room ID is a fresh match.
                // Ownership gain in the SAME room never takes this path.
                next = M0bMatchRules.Create(Context.RoomId, Context.AuthenticationId, ClockNow);
                Commit(next);
            }
            if (M0bMatchRules.TakeOver(ref next, Context.AuthenticationId, true))
            {
                Commit(next);
                Debug.Log($"[M0b] State takeover: room={next.RoomId}, writer={next.WriterAuthenticationId}, revision={next.Revision}. Clocks preserved.");
            }
            if (Time.realtimeSinceStartupAsDouble >= _nextRosterCheck)
            {
                _nextRosterCheck = Time.realtimeSinceStartupAsDouble + 0.2;
                if (M0bMatchRules.Reconcile(ref next, Context.MemberIds, Context.AuthenticationId, true)) Commit(next);
            }
        }
        private void Commit(M0bMatchSnapshot next)
        {
            if (!CanWrite) return;
            _state.Value = next;
            _view.Accept(next, Context.RoomId);
        }
        public bool TryDebug(M0bDebugOperation operation, int target, int value)
        {
            if (!CanWrite || !Ready) return false;
            var next = Ready ? Snapshot : _state.Value;
            if (!M0bMatchRules.Debug(ref next, operation, target, value, Context.AuthenticationId, CanWrite, ClockNow)) return false;
            Commit(next);
            return true;
        }
        public int FindSlot(string authenticationId) => Ready ? Snapshot.FindSlot(authenticationId) : -1;

        private void OnGUI()
        {
            var local = M0aSessionController.Instance;
            if (local == null || local.Netcode != NetworkManager || local.Session == null || !IsSpawned) return;
            float width = Mathf.Min(380, Screen.width - 24);
            GUILayout.BeginArea(new Rect(Screen.width - width - 12, 12, width, Screen.height - 24));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("M0b / EXPERIMENTAL DEBUG / not match rules");
            if (!Ready) GUILayout.Label("Waiting for synchronized MatchState...");
            else
            {
                var state = Snapshot;
                double now = ClockNow;
                GUILayout.Label($"Object: {NetworkObjectId} / revision: {state.Revision}");
                GUILayout.Label($"NGO session owner: {NetworkManager.CurrentSessionOwner} / object owner: {OwnerClientId}");
                GUILayout.Label($"Writer Authentication ID: {state.WriterAuthenticationId}");
                GUILayout.Label(CanWrite ? "THIS PROCESS HAS WRITE AUTHORITY" : "READ ONLY");
                for (int i = 0; i < 2; i++)
                {
                    var slot = state.Slot(i);
                    GUILayout.Label($"Slot {i} ({(i == 0 ? "LEFT" : "RIGHT")}): {slot.AuthenticationId}");
                    GUILayout.Label($"Present: {slot.Present} / HP: {slot.Hp}/3 / Wins: {slot.Wins}");
                    GUI.enabled = CanWrite && slot.AuthenticationId.Length != 0;
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("HP -1")) TryDebug(M0bDebugOperation.Hp, i, slot.Hp - 1);
                    if (GUILayout.Button("HP +1")) TryDebug(M0bDebugOperation.Hp, i, slot.Hp + 1);
                    if (GUILayout.Button("Win +1")) TryDebug(M0bDebugOperation.Wins, i, slot.Wins + 1);
                    if (GUILayout.Button("Win -1")) TryDebug(M0bDebugOperation.Wins, i, slot.Wins - 1);
                    GUILayout.EndHorizontal();
                }
                GUI.enabled = true;
                GUILayout.Label($"Round: {state.Round}/5 / Score: {state.Left.Wins}-{state.Right.Wins} / Phase: {state.Phase}");
                GUILayout.Label($"Active match: {state.MatchElapsed(now):F1}s / Active round: {state.RoundElapsed(now):F1}s");
                GUILayout.Label($"Phase remaining: {state.PhaseRemaining(now):F1}s / NGO time: {now:F2}");
                GUILayout.Label("3s prepare/end, 140s round reference. No auto transitions/shrink.");
                GUI.enabled = CanWrite;
                GUILayout.BeginHorizontal();
                foreach (M0bPhase phase in Enum.GetValues(typeof(M0bPhase)))
                    if (GUILayout.Button(phase.ToString())) TryDebug(M0bDebugOperation.Phase, 0, (int)phase);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("TEST: next round (reset HP only)")) TryDebug(M0bDebugOperation.NextRound, 0, 0);
                GUI.enabled = CanWrite && Context.MemberIds.Count > 1 && NetworkManager.ConnectedClientsIds.Count > 1;
                if (GUILayout.Button("TEST: disconnect my NGO link (keep room)"))
                {
                    Debug.Log("[M0b] Experimental link shutdown requested; not a room Delete or reconnect.");
                    NetworkManager.Shutdown();
                }
                GUI.enabled = true;
                GUILayout.Label("Connection-drop test requires a second peer. Timers continue; reconnect/pause is not implemented.");
            }
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
