using System;
using System.Collections.Generic;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace DodgeDislodge.M0c
{
    public interface IM0cRecoveryContext
    {
        bool Enabled { get; }
        string AuthenticationId { get; }
        bool TryResolvePeer(ulong clientId, out string authenticationId, out Vector3 position, out Quaternion rotation);
        bool RestoreLocalPose(Vector3 position, Quaternion rotation);
    }
    public sealed class M0cRecoveryContext : IM0cRecoveryContext
    {
        private M0aSessionController Local => M0aSessionController.Instance;
        public bool Enabled => Local?.Session != null;
        public string AuthenticationId => Local?.PlayerId ?? "";
        public bool RestoreLocalPose(Vector3 position, Quaternion rotation) => false;
        public bool TryResolvePeer(ulong clientId, out string id, out Vector3 position, out Quaternion rotation)
        {
            id = ""; position = default; rotation = Quaternion.identity;
            var manager = Local?.Netcode;
            if (manager?.SpawnManager == null) return false;
            foreach (var obj in manager.SpawnManager.SpawnedObjects.Values)
            {
                if (!obj.IsPlayerObject || obj.OwnerClientId != clientId || !obj.TryGetComponent<M0aCapsule>(out var capsule)) continue;
                id = capsule.AuthenticationId; position = obj.transform.position; rotation = obj.transform.rotation;
                foreach (var member in Local.Session.Players) if (member.Id == id) return true;
            }
            return false;
        }
    }
    [RequireComponent(typeof(M0bMatchState))]
    public sealed class M0cRecoveryState : NetworkBehaviour
    {
        private readonly NetworkVariable<M0cRecoverySnapshot> _state = new NetworkVariable<M0cRecoverySnapshot>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private M0bMatchState _match;
        private double _nextPulse, _nextPublish;
        private ulong _restoredEpoch;
        private bool _lastPaused;
        private M0cRecoveryStage _loggedStage;
        private ulong _loggedEpoch = ulong.MaxValue;
        public IM0cRecoveryContext Context { get; set; } = new M0cRecoveryContext();
        public M0cRecoverySnapshot Snapshot => _state.Value;
        public bool Ready => IsSpawned && _match != null && _match.Ready
            && Snapshot.RoomId.Equals(_match.Snapshot.RoomId) && Snapshot.Revision != 0;
        public bool ActiveMatch => Ready && _match.Snapshot.Round > 0 && _match.Snapshot.Phase != M0bPhase.Waiting
            && _match.Snapshot.Phase != M0bPhase.MatchEnd;
        public bool Finished => Ready && Snapshot.Stage == M0cRecoveryStage.Finished;
        public double PredictedPauseAt
        {
            get
            {
                if (!Ready || !ActiveMatch || !Snapshot.Armed) return double.PositiveInfinity;
                int missing = M0cRecoveryRules.Missing(Snapshot, _match.ClockNow);
                double at = double.PositiveInfinity;
                if ((missing & 1) != 0) at = Math.Min(at, Snapshot.Left.SeenAt + M0cRecoveryRules.LeaseSeconds);
                if ((missing & 2) != 0) at = Math.Min(at, Snapshot.Right.SeenAt + M0cRecoveryRules.LeaseSeconds);
                return at;
            }
        }
        public bool GameplayPaused => !Ready || _match.Snapshot.GameplayPaused || Snapshot.Stage != M0cRecoveryStage.Running
            || !double.IsPositiveInfinity(PredictedPauseAt);
        public float GameplayDeltaTime => GameplayPaused ? 0 : Time.deltaTime;
        public event Action<bool> PauseChanged;
#if UNITY_EDITOR
        public bool TestMuteHeartbeat { get; set; }
#endif
        public override void OnNetworkSpawn()
        {
            _match = GetComponent<M0bMatchState>();
            _nextPulse = _nextPublish = 0; _restoredEpoch = 0; _loggedEpoch = ulong.MaxValue;
            NetworkManager.OnClientDisconnectCallback += OnPeerDisconnected;
        }
        public override void OnNetworkDespawn()
        {
            NetworkManager.OnClientDisconnectCallback -= OnPeerDisconnected;
            PauseChanged?.Invoke(true);
        }
        private void OnPeerDisconnected(ulong client)
        {
            if (!Context.Enabled || !Ready || !_match.CanWrite) return;
            var s = Snapshot;
            if (s.Left.ClientId == client) s.Left.SeenAt = Math.Min(s.Left.SeenAt, _match.ClockNow - M0cRecoveryRules.LeaseSeconds);
            if (s.Right.ClientId == client) s.Right.SeenAt = Math.Min(s.Right.SeenAt, _match.ClockNow - M0cRecoveryRules.LeaseSeconds);
            _state.Value = s;
            Evaluate();
        }
        private void Update()
        {
            if (!IsSpawned || !Context.Enabled || _match == null || !_match.Ready) return;
            if (_match.CanWrite && Snapshot.RoomId.ToString() != _match.Snapshot.RoomId.ToString())
            {
                if (M0aSessionController.Instance?.Recovery?.IsRecovering == true) return;
                _state.Value = new M0cRecoverySnapshot { RoomId = _match.Snapshot.RoomId, Revision = 1, WinnerSlot = -1 };
            }
            if (!Ready) return;
            Evaluate(); // Evaluate stale leases before accepting a pulse after takeover.
            if (Time.realtimeSinceStartupAsDouble >= _nextPulse && NetworkManager.IsConnectedClient)
            {
                _nextPulse = Time.realtimeSinceStartupAsDouble + 0.25;
#if UNITY_EDITOR
                if (TestMuteHeartbeat) return;
#endif
                if (Context.TryResolvePeer(NetworkManager.LocalClientId, out var id, out var position, out var rotation)
                    && id == Context.AuthenticationId && _match.FindSlot(id) >= 0)
                {
                    ulong ack = 0;
                    var s = Snapshot;
                    int slot = _match.FindSlot(id);
                    if (s.Stage == M0cRecoveryStage.Reconnecting || s.Stage == M0cRecoveryStage.ResumeCountdown)
                    {
                        if (_match.Snapshot.GameplayPaused && _match.Snapshot.Revision >= s.FrozenMatchRevision && s.FrozenMatchRevision != 0)
                        {
                            if (RestorePose(slot, s)) ack = s.Epoch;
                        }
                    }
                    PulseRpc(new FixedString64Bytes(id), position, rotation, ack, _match.Snapshot.Revision);
                }
            }
            if (_loggedEpoch != Snapshot.Epoch || _loggedStage != Snapshot.Stage)
            {
                _loggedEpoch = Snapshot.Epoch; _loggedStage = Snapshot.Stage;
                Debug.Log($"[M0c] State transition: room={Snapshot.RoomId}, auth={Context.AuthenticationId}, "
                    + $"stage={Snapshot.Stage}, epoch={Snapshot.Epoch}, deadline={Snapshot.Deadline:F3}, resumeAt={Snapshot.ResumeAt:F3}, "
                    + $"now={_match.ClockNow:F3}, frozenRevision={Snapshot.FrozenMatchRevision}, reason={Snapshot.EndReason}");
            }
            bool paused = GameplayPaused;
            if (_lastPaused != paused)
            {
                _lastPaused = paused;
                PauseChanged?.Invoke(paused);
                foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (behaviour is IM0cPausable pausable) pausable.SetGameplayPaused(paused);
            }
            var local = M0aSessionController.Instance;
            if (local != null && local.Netcode == NetworkManager) local.Recovery?.Observe(_match, this);
        }
        private bool RestorePose(int slot, M0cRecoverySnapshot s)
        {
            if (_restoredEpoch == s.Epoch) return true;
            var pose = s.Peer(slot);
            if (!pose.HasPose) return false;
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
            {
                if (obj.IsPlayerObject && obj.OwnerClientId == NetworkManager.LocalClientId
                    && obj.TryGetComponent<M0aCapsule>(out var capsule) && capsule.AuthenticationId == Context.AuthenticationId)
                {
                    obj.GetComponent<NetworkTransform>().Teleport(pose.Position, pose.Rotation, Vector3.one);
                    _restoredEpoch = s.Epoch;
                    Debug.Log($"[M0c] Pose restored: room={s.RoomId}, auth={Context.AuthenticationId}, slot={slot}, epoch={s.Epoch}, object={obj.NetworkObjectId}");
                    return true;
                }
            }
            return Context.RestoreLocalPose(pose.Position, pose.Rotation);
            // Metadata-only local fixtures have no capsule. Production acknowledgement requires the capsule.
        }
        [Rpc(SendTo.Owner, RequireOwnership = false)]
        private void PulseRpc(FixedString64Bytes authenticationId, Vector3 position, Quaternion rotation,
            ulong ackEpoch, ulong matchRevision, RpcParams rpc = default)
        {
            if (!_match.CanWrite || !Ready || !Context.Enabled
                || !Context.TryResolvePeer(rpc.Receive.SenderClientId, out var bound, out _, out _)
                || bound != authenticationId.ToString()) return;
            int slot = _match.FindSlot(bound);
            if (slot < 0 || !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)) return;
            var s = Snapshot;
            if (matchRevision < s.FrozenMatchRevision) ackEpoch = 0;
            M0cRecoveryRules.Pulse(ref s, slot, rpc.Receive.SenderClientId, ackEpoch, _match.ClockNow, position, rotation);
            if (s.Left.HasPose && s.Right.HasPose) s.Armed = true;
            _state.Value = s;
        }
        private void Evaluate()
        {
            if (!Ready || !_match.CanWrite) return;
            var s = Snapshot;
            double now = _match.ClockNow;
            bool changed = M0cRecoveryRules.Tick(ref s, now, ActiveMatch);
            if (s.Stage != M0cRecoveryStage.Running && !_match.Snapshot.GameplayPaused)
            {
                _match.SetGameplayPaused(true, s.Stage == M0cRecoveryStage.Finished,
                    s.Deadline > 0 && s.EndReason != M0cEndReason.VoluntaryLeave ? s.Deadline - M0cRecoveryRules.ReconnectSeconds : now);
                s.FrozenMatchRevision = _match.Snapshot.Revision;
                changed = true;
            }
            else if (s.Stage == M0cRecoveryStage.Finished && _match.Snapshot.Phase != M0bPhase.MatchEnd)
            { _match.SetGameplayPaused(true, true); changed = true; }
            else if (s.Stage == M0cRecoveryStage.Running && _match.Snapshot.GameplayPaused)
            { _match.SetGameplayPaused(false); changed = true; }
            if (changed || Time.realtimeSinceStartupAsDouble >= _nextPublish)
            {
                _nextPublish = Time.realtimeSinceStartupAsDouble + 0.25;
                s.PulseAt = now; s.Revision++;
                _state.Value = s;
            }
        }
        [Rpc(SendTo.Owner, RequireOwnership = false)]
        public void ForfeitRpc(FixedString64Bytes authenticationId, RpcParams rpc = default)
        {
            if (!_match.CanWrite || !ActiveMatch
                || !Context.TryResolvePeer(rpc.Receive.SenderClientId, out var id, out _, out _)
                || id != authenticationId.ToString()) return;
            int slot = _match.FindSlot(id);
            if (slot < 0) return;
            var s = Snapshot;
            M0cRecoveryRules.End(ref s, M0cEndReason.VoluntaryLeave, 1 - slot);
            _state.Value = s;
            Evaluate();
        }
    }
}
