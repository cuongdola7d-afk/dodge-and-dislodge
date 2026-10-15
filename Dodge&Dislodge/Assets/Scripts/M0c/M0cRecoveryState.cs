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
            && _match.Snapshot.Phase != M0bPhase.MatchEnd && (!_match.Snapshot.Loop.Enabled || !_match.Snapshot.Loop.Sealed);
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
            _motionRoom = ""; _latestMotion[0] = _latestMotion[1] = default;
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
        
        private readonly DodgeDislodge.M1.M1MovementSnapshot[] _latestMotion = new DodgeDislodge.M1.M1MovementSnapshot[2];
        private string _motionRoom = "";
        private void CacheMotion()
        {
            if(NetworkManager?.SpawnManager==null)return;
            string room=_match.Context.RoomId;
            if(_motionRoom!=room){_motionRoom=room;_latestMotion[0]=_latestMotion[1]=default;}
            if(!Ready || Snapshot.Stage!=M0cRecoveryStage.Running)return;
            foreach(var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
            {
                if(!obj.IsPlayerObject || !obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var body))continue;
                var m=body.Snapshot;int slot=_match.FindSlot(m.AuthenticationId.ToString());
                if(slot>=0 && Snapshot.Peer(slot).ClientId==obj.OwnerClientId
                    && DodgeDislodge.M1.M1MovementRules.Valid(m,room,m.AuthenticationId.ToString(),Snapshot.Epoch))
                    _latestMotion[slot]=DodgeDislodge.M4b.M4bRules.AuthorityMotion(_match.Snapshot,slot,m);
            }
        }
        private void FreezeMotion(ref M0cRecoverySnapshot s)
        {
            for(int slot=0;slot<2;slot++)
            {
                var m=DodgeDislodge.M4b.M4bRules.AuthorityMotion(_match.Snapshot,slot,_latestMotion[slot]);var peer=s.Peer(slot);
                if(_match.Snapshot.Bodies.Enabled){var body=_match.Snapshot.Bodies.Body(slot);if(body.Phase==DodgeDislodge.M3.M3Phase.Playing&&body.Motion.Enabled&&m.BodyGeneration!=body.Generation)m=body.Motion;}
                if(m.Enabled && m.RoomId.Equals(s.RoomId) && m.AuthenticationId.Equals(_match.Snapshot.Slot(slot).AuthenticationId))
                {peer.Motion=m;peer.Position=m.Feet;peer.Rotation=Quaternion.LookRotation(m.Aim);peer.HasPose=true;}
                if(slot==0)s.Left=peer;else s.Right=peer;
            }
        }
        private DodgeDislodge.M1.M1MovementSnapshot LocalMotion()
        {
            if(NetworkManager?.SpawnManager==null)return default;
            foreach(var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
                if(obj.IsPlayerObject && obj.OwnerClientId==NetworkManager.LocalClientId
                    && obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var m))return m.Snapshot;
            return default;
        }

        private void Update()
        {
            if(M0aSessionController.Instance?.Netcode==NetworkManager && M0aSessionController.Instance?.Recovery?.LocalStopped==true)return;
            if (!IsSpawned || NetworkManager == null || !NetworkManager.IsListening || NetworkManager.ShutdownInProgress
                || NetworkManager.SpawnManager == null || !Context.Enabled || _match == null || !_match.Ready) return;
            if (_match.CanWrite && Snapshot.RoomId.ToString() != _match.Snapshot.RoomId.ToString())
            {
                if (M0aSessionController.Instance?.Recovery?.IsRecovering == true) return;
                _state.Value = new M0cRecoverySnapshot { RoomId = _match.Snapshot.RoomId, Revision = 1, WinnerSlot = -1 };
            }
            if (!Ready) return;
            CacheMotion();
            Evaluate(); // Evaluate stale leases before accepting a pulse after takeover.
            if (Time.realtimeSinceStartupAsDouble >= _nextPulse && NetworkManager.IsConnectedClient && Snapshot.Stage != M0cRecoveryStage.Finished)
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
                    var motion=LocalMotion();
                    if(motion.Enabled) MotionPulseRpc(new FixedString64Bytes(id),position,rotation,ack,_match.Snapshot.Revision,motion);
                    else PulseRpc(new FixedString64Bytes(id), position, rotation, ack, _match.Snapshot.Revision);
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
            if(Finished || s.Stage==M0cRecoveryStage.Finished || _match.Snapshot.Phase==M0bPhase.MatchEnd)return false;
            if (_restoredEpoch == s.Epoch) return true;
            var pose = s.Peer(slot);
            if (!pose.HasPose) return false;
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
            {
                if (obj.IsPlayerObject && obj.OwnerClientId == NetworkManager.LocalClientId
                    && obj.TryGetComponent<M0aCapsule>(out var capsule) && capsule.AuthenticationId == Context.AuthenticationId)
                {
                    if(obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var movement))
                    {
                        if(!movement.Restore(pose.Motion,s.RoomId.ToString(),Context.AuthenticationId,slot,s.Epoch))return false;
                    }
                    else obj.GetComponent<NetworkTransform>().Teleport(pose.Position, pose.Rotation, Vector3.one);
                    if(_match.Snapshot.Arena.Enabled && DodgeDislodge.M4c.M4cPrototype.Instance?.RestoreBeforeAck(_match.Snapshot)!=true)return false;
                    if(_match.Snapshot.Bodies.Enabled && GetComponent<DodgeDislodge.M3.M3State>()?.RestoreBeforeAck(slot)!=true)return false;
                    if(_match.Snapshot.Utilities.Enabled && DodgeDislodge.M4b.M4bPrototype.Instance?.VisualsMatch(_match.Snapshot)!=true)return false;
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
            if (s.Left.HasPose && s.Right.HasPose && DodgeDislodge.M1.M1Prototype.Instance==null) s.Armed = true;
            _state.Value = s;
        }
        
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Everyone)]
        private void MotionPulseRpc(FixedString64Bytes authenticationId, Vector3 position, Quaternion rotation,
            ulong ackEpoch, ulong matchRevision, DodgeDislodge.M1.M1MovementSnapshot motion, RpcParams rpc=default)
        {
            if(!_match.CanWrite || !Ready || !Context.Enabled
                || !Context.TryResolvePeer(rpc.Receive.SenderClientId,out var bound,out _,out _)
                || bound!=authenticationId.ToString())return;
            int slot=_match.FindSlot(bound);var s=Snapshot;
            if(_match.Snapshot.Loop.Enabled && slot>=0 && _match.Snapshot.Bodies.Body(slot).Phase==DodgeDislodge.M3.M3Phase.Playing && motion.BodyGeneration!=_match.Snapshot.Bodies.Body(slot).Generation)return;
            if(slot<0 || !DodgeDislodge.M1.M1MovementRules.Valid(motion,_match.Context.RoomId,bound,s.Epoch))return;
            if(s.Stage!=M0cRecoveryStage.Running && s.Peer(slot).Motion.Enabled)
            {
                var held=s.Peer(slot).Motion;held.Epoch=motion.Epoch;held.Revision=motion.Revision;
                if(!held.Equals(motion))ackEpoch=0; // restore collider AND action/timers before ACK
            }
            if(matchRevision<s.FrozenMatchRevision)ackEpoch=0;
            M0cRecoveryRules.Pulse(ref s,slot,rpc.Receive.SenderClientId,ackEpoch,_match.ClockNow,position,rotation);
            if(s.Stage==M0cRecoveryStage.Running)
            {
                var peer=s.Peer(slot);peer.Motion=motion;peer.Position=motion.Feet;
                if(slot==0)s.Left=peer;else s.Right=peer;
                _latestMotion[slot]=motion;
            }
            if(s.Left.HasPose && s.Right.HasPose && s.Left.Motion.Enabled && s.Right.Motion.Enabled)s.Armed=true;
            _state.Value=s;
        }

        public void ResetForLobby() {
            if (_match?.CanWrite!=true || !Ready) return;
            var s=Snapshot;s.Stage=M0cRecoveryStage.Running;s.EndReason=M0cEndReason.None;s.WinnerSlot=-1;s.Deadline=s.ResumeAt=0;s.FrozenMatchRevision=0;s.MissingMask=0;s.Revision++;
            s.Left.AckEpoch=s.Right.AckEpoch=0;_state.Value=s;_restoredEpoch=0;
        }
        private void Evaluate()
        {
            if (!Ready || !_match.CanWrite) return;
            var s = Snapshot;
            if (s.Stage == M0cRecoveryStage.Finished && _match.Snapshot.Phase == M0bPhase.MatchEnd) return;
            double now = _match.ClockNow;
            var previousStage=s.Stage;
            // DA readers can receive disconnect before obtaining object ownership. Recheck
            // the actual NGO peer set on takeover; an owner change with both peers present is safe.
            if(s.Stage==M0cRecoveryStage.Running && s.Armed && ActiveMatch)
                for(int slot=0;slot<2;slot++){var peer=s.Peer(slot);
                    if(peer.HasPose && peer.ClientId!=NetworkManager.LocalClientId && !NetworkManager.ConnectedClients.ContainsKey(peer.ClientId)){
                        peer.SeenAt=Math.Min(peer.SeenAt,now-M0cRecoveryRules.LeaseSeconds);
                        if(slot==0)s.Left=peer;else s.Right=peer;
                    }}
            bool changed = M0cRecoveryRules.Tick(ref s, now, ActiveMatch);
            if(previousStage==M0cRecoveryStage.Running && s.Stage!=M0cRecoveryStage.Running)FreezeMotion(ref s);
            if (s.Stage != M0cRecoveryStage.Running && !_match.Snapshot.GameplayPaused)
            {
                _match.SetGameplayPaused(true, s.Stage == M0cRecoveryStage.Finished,
                    s.Deadline > 0 && s.EndReason != M0cEndReason.VoluntaryLeave ? s.Deadline - M0cRecoveryRules.ReconnectSeconds : now, s.EndReason, s.WinnerSlot);
                s.FrozenMatchRevision = _match.Snapshot.Revision;
                changed = true;
            }
            else if (s.Stage == M0cRecoveryStage.Finished && _match.Snapshot.Phase != M0bPhase.MatchEnd)
            { _match.SetGameplayPaused(true, true, double.NaN, s.EndReason, s.WinnerSlot); changed = true; }
            else if (s.Stage == M0cRecoveryStage.Running && _match.Snapshot.GameplayPaused)
            { _match.SetGameplayPaused(false); changed = true; }
            if (changed || Time.realtimeSinceStartupAsDouble >= _nextPublish)
            {
                _nextPublish = Time.realtimeSinceStartupAsDouble + 0.25;
                s.PulseAt = now; s.Revision++;
                _state.Value = s;
            }
        }
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Everyone)]
        public void ScopedForfeitRpc(FixedString64Bytes authenticationId, FixedString64Bytes room, ulong match, int round, ulong epoch, RpcParams rpc=default) {
            if (!_match.CanWrite || !ActiveMatch || !_match.Snapshot.Loop.Enabled
                || !_match.Snapshot.RoomId.Equals(room) || _match.Snapshot.Loop.MatchGeneration!=match || _match.Snapshot.Round!=round || Snapshot.Epoch!=epoch
                || !Context.TryResolvePeer(rpc.Receive.SenderClientId,out var id,out _,out _) || id!=authenticationId.ToString()) return;
            int slot=_match.FindSlot(id);if(slot<0||Snapshot.Peer(slot).ClientId!=rpc.Receive.SenderClientId)return;
            var s=Snapshot;M0cRecoveryRules.End(ref s,M0cEndReason.VoluntaryLeave,1-slot);_state.Value=s;Evaluate();
        }
        [Rpc(SendTo.Owner, RequireOwnership = false)]
        public void ForfeitRpc(FixedString64Bytes authenticationId, RpcParams rpc = default)
        {
            if (_match?.Snapshot.Loop.Enabled==true) return;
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
