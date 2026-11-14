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
        private double _nextRosterCheck;
        private readonly M0bRoomClock _roomClock = new M0bRoomClock();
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
                var recovery = M0aSessionController.Instance?.Recovery;
                string room = Context.RoomId;
                double sample = !string.IsNullOrEmpty(room) && recovery != null && recovery.RoomId == room ? recovery.Now : NetworkManager.ServerTime.Time;
                return _roomClock.Sample(room, sample);
            }
        }
        public void BindFreshRoomClock(string room, double sample) => _roomClock.BindFresh(room, sample);
        public bool CanWrite => !(M0aSessionController.Instance?.Netcode==NetworkManager && M0aSessionController.Instance?.Recovery?.RoomId==Context.RoomId && M0aSessionController.Instance?.Recovery?.LocalStopped==true)
            && !string.IsNullOrEmpty(Context.RoomId) && M0bMatchRules.CanWrite(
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
            _roomClock.Clear();
            _nextRosterCheck = 0;
            _state.OnValueChanged += OnSnapshot;
            OnSnapshot(default, _state.Value); // Late-join synchronization precedes OnNetworkSpawn.
        }
        public override void OnNetworkDespawn()
        {
            _state.OnValueChanged -= OnSnapshot;
            _view.Clear();
            _roomClock.Clear();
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
                if (M0aSessionController.Instance?.Recovery?.IsRecovering == true) return; // Never seed a lost DA match from scratch.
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
                if ((GetComponent<DodgeDislodge.M0c.M0cRecoveryState>()?.Finished != true || next.Loop.Enabled && (next.Phase==M0bPhase.Waiting || next.Phase==M0bPhase.MatchEnd)) && (next.Left.AuthenticationId.Length == 0 || next.Right.AuthenticationId.Length == 0 || next.Round == 0 || next.Phase == M0bPhase.Waiting || next.Phase == M0bPhase.MatchEnd)
                    && M0bMatchRules.Reconcile(ref next, Context.MemberIds, Context.AuthenticationId, true)) Commit(next);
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
            if (DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch || GetComponent<DodgeDislodge.M4a.M4aMatchLoop>() != null) return false;
            if (!CanWrite || !Ready || Snapshot.GameplayPaused || GetComponent<DodgeDislodge.M0c.M0cRecoveryState>()?.Finished == true) return false;
            var local = M0aSessionController.Instance;
            // Starting M2/M3 gameplay requires two actually restored NGO players, not two Lobby members.
            if (DodgeDislodge.M2.M2Prototype.Instance != null && local?.Netcode == NetworkManager
                && operation == M0bDebugOperation.Phase
                && (value == (int)M0bPhase.Preparing || value == (int)M0bPhase.Playing)
                && local.GameReadyCount != 2) return false;
            var next = Ready ? Snapshot : _state.Value;
            if (!M0bMatchRules.Debug(ref next, operation, target, value, Context.AuthenticationId, CanWrite, ClockNow)) return false;
            var loop=DodgeDislodge.M2.M2Prototype.Instance;
            if(loop!=null && next.Round>0 && next.Phase!=M0bPhase.MatchEnd)
                DodgeDislodge.M2.M2BallRules.Initialize(ref next,loop.Settings,DodgeDislodge.M0d.M0dArena.Instance.Settings,next.Ball.Loop.Enabled?next.Ball.Loop.FirstSide:UnityEngine.Random.Range(0,2),next.MatchElapsed(ClockNow));
            if(DodgeDislodge.M3.M3Prototype.Instance!=null) {
                if(next.Phase==M0bPhase.RoundEnd||next.Phase==M0bPhase.MatchEnd||next.Phase==M0bPhase.Waiting)DodgeDislodge.M3.M3Rules.Stop(ref next.Bodies);
                else if(!next.Bodies.Enabled||next.Bodies.Left.Round!=next.Round)DodgeDislodge.M3.M3Rules.Ensure(ref next,DodgeDislodge.M3.M3Prototype.Instance.Settings,next.MatchElapsed(ClockNow));
            }
            if(next.Phase==M0bPhase.MatchEnd)DodgeDislodge.M2.M2BallRules.Stop(ref next.Ball);
            Commit(next);
            return true;
        }
        public bool SetGameplayPaused(bool paused, bool finished = false, double freezeAt = double.NaN, DodgeDislodge.M0c.M0cEndReason terminalReason = DodgeDislodge.M0c.M0cEndReason.None, int terminalWinner = -1)
        {
            if (!CanWrite || !Ready) return false;
            if (Snapshot.Loop.Enabled && Snapshot.Loop.Sealed) return false;
            var next = Snapshot;
            if (next.GameplayPaused == paused && !finished) return false;
            double now = ClockNow;
            if (paused && !double.IsNaN(freezeAt)) now = Math.Min(now, freezeAt);
            if (paused && !next.GameplayPaused)
            {
                next.RoundSeconds = next.RoundElapsed(now);
                next.MatchSeconds = next.MatchElapsed(now);
                next.FrozenPhaseSeconds = Math.Max(0, now - next.PhaseStartedAt);
                DodgeDislodge.M4c.M4cRules.FreezeClock(ref next);
            }
            else if (!paused)
                next.PhaseStartedAt = next.Phase == M0bPhase.Playing ? now : now - next.FrozenPhaseSeconds;
            next.GameplayPaused = paused;
            if (paused) { DodgeDislodge.M4b.M4bRules.Pause(ref next.Utilities); next.Ball.SimulatedSeconds = next.MatchSeconds; DodgeDislodge.M3.M3Rules.FreezeClock(ref next.Bodies,next.PresentationElapsed(now)); }
            if (finished) { next.Ball.CanDamage = false; if (next.Ball.Mode == DodgeDislodge.M0d.M0dBallMode.Attack) next.Ball.Mode = DodgeDislodge.M0d.M0dBallMode.Free; }
            if (finished) { DodgeDislodge.M4b.M4bRules.End(ref next.Utilities); next.Phase = M0bPhase.MatchEnd; DodgeDislodge.M2.M2BallRules.Stop(ref next.Ball); DodgeDislodge.M3.M3Rules.Stop(ref next.Bodies); }
            if (finished && next.Loop.Enabled) { var end=GetComponent<DodgeDislodge.M0c.M0cRecoveryState>().Snapshot; if(terminalReason!=DodgeDislodge.M0c.M0cEndReason.None){end.EndReason=terminalReason;end.WinnerSlot=terminalWinner;} DodgeDislodge.M4a.M4aRules.Seal(ref next,end.EndReason==DodgeDislodge.M0c.M0cEndReason.VoluntaryLeave?DodgeDislodge.M4a.M4aEndReason.VoluntaryLeave:end.EndReason==DodgeDislodge.M0c.M0cEndReason.ReconnectTimeout?DodgeDislodge.M4a.M4aEndReason.ReconnectTimeout:DodgeDislodge.M4a.M4aEndReason.BothDisconnectedCancelled,end.WinnerSlot); }
            next.Revision++;
            Commit(next);
            return true;
        }
        // Ball and HP are committed together; reject stale authority/room/revision work.
        public bool TryCommitBall(M0bMatchSnapshot next, ulong expectedRevision)
        {
            var recovery = GetComponent<DodgeDislodge.M0c.M0cRecoveryState>();
            if (!CanWrite || !Ready || Snapshot.Revision != expectedRevision
                || !next.RoomId.Equals(Snapshot.RoomId) || !next.Left.AuthenticationId.Equals(Snapshot.Left.AuthenticationId)
                || !next.Right.AuthenticationId.Equals(Snapshot.Right.AuthenticationId)
                || Snapshot.GameplayPaused || (Snapshot.Phase != M0bPhase.Playing && !(Snapshot.Loop.Enabled && Snapshot.Phase==M0bPhase.RoundEnd))
                || next.Round!=Snapshot.Round || next.Loop.MatchGeneration!=Snapshot.Loop.MatchGeneration
                || recovery?.GameplayPaused != false || recovery.Finished) return false;
            next.WriterAuthenticationId = new Unity.Collections.FixedString64Bytes(Context.AuthenticationId);
            next.Revision = expectedRevision + 1;
            Commit(next); return true;
        }
        public bool TryCommitLoop(M0bMatchSnapshot next, ulong expectedRevision) {
            if (!CanWrite || !Ready || Snapshot.Revision!=expectedRevision || !next.RoomId.Equals(Snapshot.RoomId)
                || !next.Left.AuthenticationId.Equals(Snapshot.Left.AuthenticationId) || !next.Right.AuthenticationId.Equals(Snapshot.Right.AuthenticationId)) return false;
            next.WriterAuthenticationId=new Unity.Collections.FixedString64Bytes(Context.AuthenticationId);next.Revision=expectedRevision+1;Commit(next);return true;
        }
        public int FindSlot(string authenticationId) => Ready ? Snapshot.FindSlot(authenticationId) : -1;

        private void OnGUI()
        {
            if (DodgeDislodge.M0d.M0dArena.Instance != null) return;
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
                double now = Math.Min(ClockNow, GetComponent<DodgeDislodge.M0c.M0cRecoveryState>()?.PredictedPauseAt ?? double.PositiveInfinity);
                GUILayout.Label($"Object: {NetworkObjectId} / revision: {state.Revision}");
                GUILayout.Label($"NGO session owner: {NetworkManager.CurrentSessionOwner} / object owner: {OwnerClientId}");
                GUILayout.Label($"Writer Authentication ID: {state.WriterAuthenticationId}");
                GUILayout.Label(CanWrite ? "THIS PROCESS HAS WRITE AUTHORITY" : "READ ONLY");
                for (int i = 0; i < 2; i++)
                {
                    var slot = state.Slot(i);
                    GUILayout.Label($"Slot {i} ({(i == 0 ? "LEFT" : "RIGHT")}): {slot.AuthenticationId}");
                    GUILayout.Label($"Roster flag (M0b): {slot.Present} / HP: {slot.Hp}/3 / Wins: {slot.Wins}");
                    var recovery = GetComponent<DodgeDislodge.M0c.M0cRecoveryState>();
                    if (recovery?.Ready == true)
                    {
                        var peer = recovery.Snapshot.Peer(i);
                        bool present = (DodgeDislodge.M0c.M0cRecoveryRules.Missing(recovery.Snapshot, ClockNow) & (1 << i)) == 0;
                        GUILayout.Label($"NGO lease present: {present} / client: {peer.ClientId} / ACK: {peer.AckEpoch}/{recovery.Snapshot.Epoch}");
                    }
                    GUI.enabled = CanWrite && !state.GameplayPaused && slot.AuthenticationId.Length != 0;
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
                GUI.enabled = CanWrite && !state.GameplayPaused;
                GUILayout.BeginHorizontal();
                foreach (M0bPhase phase in Enum.GetValues(typeof(M0bPhase)))
                    if (GUILayout.Button(phase.ToString())) TryDebug(M0bDebugOperation.Phase, 0, (int)phase);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("TEST: next round (reset HP only)")) TryDebug(M0bDebugOperation.NextRound, 0, 0);
                GUI.enabled = true;
                GUILayout.Label(state.GameplayPaused ? "GAMEPLAY PAUSED (M0c)" : "M0c recovery controls are on the left panel.");
            }
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
