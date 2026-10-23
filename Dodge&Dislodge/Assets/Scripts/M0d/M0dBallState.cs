using System;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DodgeDislodge.M0d
{
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(M0bMatchState), typeof(M0cRecoveryState))]
    public sealed class M0dBallState : NetworkBehaviour, IM0cPausable
    {
        private M0bMatchState _match;
        private M0cRecoveryState _recovery;
        private Vector3 _left, _right;
        private float _leftHeight, _rightHeight;
        private bool _havePoses;
        private ulong _epoch = ulong.MaxValue, _owner = ulong.MaxValue, _sequence;
        private string _room = "";
        public M0bMatchState Match => _match;
        readonly M0dAcceptedThrowVisual[] acceptedVisuals=new M0dAcceptedThrowVisual[2];
        public bool TryAcceptedThrowVisual(int slot,out M0dAcceptedThrowVisual value){
            value=slot>=0&&slot<2?acceptedVisuals[slot]:default;
            if(!value.Valid||_match?.Ready!=true)return false;var s=_match.Snapshot;
            return s.RoomId.Equals(value.Room)&&s.Round==value.Round&&s.Loop.MatchGeneration==value.MatchGeneration
                &&s.Ball.ShotId>=value.ShotId&&(!s.Bodies.Enabled||s.Bodies.Body(slot).Generation==value.BodyGeneration);
        }
        public bool Playable => IsSpawned && NetworkManager?.IsListening==true && !NetworkManager.ShutdownInProgress && NetworkManager.SpawnManager!=null && M0dArena.Instance != null && _match?.Ready == true
            && _recovery?.Ready == true && _recovery.Snapshot.Armed && !_recovery.GameplayPaused
            && !(_match.NetworkManager == M0aSessionController.Instance?.Netcode && (M0aSessionController.Instance.Recovery.IsRecovering||M0aSessionController.Instance.Recovery.LocalStopped))
            && _match.Snapshot.Phase == M0bPhase.Playing;
        public override void OnNetworkSpawn()
        {
            _match = GetComponent<M0bMatchState>(); _recovery = GetComponent<M0cRecoveryState>();
            _havePoses = false; _epoch = _owner = ulong.MaxValue; _sequence = 0; _room = "";
            acceptedVisuals[0]=acceptedVisuals[1]=default;
        }
        public override void OnNetworkDespawn() { _havePoses = false; _room = "";acceptedVisuals[0]=acceptedVisuals[1]=default; }
        public void SetGameplayPaused(bool paused) { if (paused) _havePoses = false; }
        private bool Poses(out M0dTargetPose left, out M0dTargetPose right)
        {
            left = right = default;
            for (int slot = 0; slot < 2; slot++)
            {
                var peer = _recovery.Snapshot.Peer(slot);
                if (!_recovery.Context.TryResolvePeer(peer.ClientId, out var id, out var p, out _)
                    || id != _match.Snapshot.Slot(slot).AuthenticationId.ToString() || !M0dBallRules.Finite(p)) return false;
                var pose = new M0dTargetPose { Present = true, Before = _havePoses ? (slot == 0 ? _left : _right) : p, After = p };
                foreach(var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
                {
                    if(!obj.IsPlayerObject || obj.OwnerClientId!=peer.ClientId || !obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var body))continue;
                    var motion=DodgeDislodge.M4b.M4bRules.AuthorityMotion(_match.Snapshot,slot,body.Snapshot);
                    bool bodyRestored=false;
                    if(_match.Snapshot.Bodies.Enabled){var physical=_match.Snapshot.Bodies.Body(slot);if(physical.Phase==DodgeDislodge.M3.M3Phase.Playing&&motion.BodyGeneration!=physical.Generation&&physical.Motion.Enabled){motion=physical.Motion;motion.Epoch=_recovery.Snapshot.Epoch;bodyRestored=true;}}
                    if(!DodgeDislodge.M1.M1MovementRules.Valid(motion,_match.Context.RoomId,id,_recovery.Snapshot.Epoch))return false;
                    pose.HasGeometry=true;pose.Radius=motion.Radius;pose.Height=motion.Height;
                    pose.After=motion.Feet+Vector3.up*(motion.Height*0.5f);
                    pose.Before=_havePoses&&!bodyRestored?(slot==0?_left:_right)+Vector3.up*((motion.Height-(slot==0?_leftHeight:_rightHeight))*0.5f):pose.After;
                    break;
                }
                if (slot == 0) left = pose; else right = pose;
            }
            return true;
        }
        private void Update()
        {
            if(GetComponent<DodgeDislodge.M4a.M4aMatchLoop>()==null && DodgeDislodge.M2.M2Prototype.Instance!=null && _match?.Ready==true && _match.CanWrite
                && _recovery?.Ready==true && _recovery.Snapshot.Armed && !_recovery.GameplayPaused
                && _match.Snapshot.Phase==M0bPhase.Preparing && _match.Snapshot.PhaseRemaining(_match.ClockNow)<=0)
                _match.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Playing);
            if (!Playable || !_match.CanWrite) { _havePoses = false; return; }
            if (_room != _match.Context.RoomId || _epoch != _recovery.Snapshot.Epoch || _owner != OwnerClientId)
            { _room = _match.Context.RoomId; _epoch = _recovery.Snapshot.Epoch; _owner = OwnerClientId; _havePoses = false; }
            if (!Poses(out var left, out var right)) return;
            var next = _match.Snapshot;
            var settings = M0dArena.Instance.Settings;
            double seconds = next.MatchElapsed(_match.ClockNow);
            double delta = Math.Max(0, seconds - next.Ball.SimulatedSeconds);
            if(next.Ball.Mode==M0dBallMode.Held && next.Ball.Loop.Enabled) {
                var before=next.Ball;int holder=next.Ball.Loop.HolderSlot;
                if(holder>=0 && holder<2)next.Ball.Position=DodgeDislodge.M2.M2BallRules.HeldPosition(
                    MotionFor(_recovery.Snapshot.Peer(holder).ClientId),holder,next.Ball.Loop,settings.Radius,settings);
                next.Ball.SimulatedSeconds=seconds;
                DodgeDislodge.M2.M2BallRules.Tick(ref next,settings,seconds);
                if((delta>=settings.PublishSeconds && (next.Ball.Position-before.Position).sqrMagnitude>0.0000001f)||next.Ball.ResetGeneration!=before.ResetGeneration)
                    if(_match.TryCommitBall(next,_match.Snapshot.Revision)&&next.Ball.Loop.Recalls!=before.Loop.Recalls)
                        Debug.Log($"[M2] RECALL reason={next.Ball.Loop.RecallReason} count={next.Ball.Loop.Recalls} game={seconds:F3}");
                _left=left.After;_right=right.After;_leftHeight=left.Height;_rightHeight=right.Height;_havePoses=true;return;
            }
            if (next.Ball.Mode != M0dBallMode.Absent && delta >= settings.PublishSeconds)
            {
                // Never skip collision checks during a slow frame. Bounded workload leaves a visible backlog.
                float duration = (float)Math.Min(delta, 0.25);
                left.After = Vector3.Lerp(left.Before, left.After, (float)(duration / delta));
                right.After = Vector3.Lerp(right.Before, right.After, (float)(duration / delta));
                int steps = Mathf.CeilToInt(duration / settings.MaxStep);
                float dt = duration / steps;
                var beforeBall = next.Ball;
                ulong hits = beforeBall.HitCount;
                for (int i = 0; i < steps; i++)
                {
                    var l = left; var r = right;
                    l.Before = Vector3.Lerp(left.Before, left.After, (float)i / steps);
                    l.After = Vector3.Lerp(left.Before, left.After, (float)(i + 1) / steps);
                    r.Before = Vector3.Lerp(right.Before, right.After, (float)i / steps);
                    r.After = Vector3.Lerp(right.Before, right.After, (float)(i + 1) / steps);
                    double cursor = next.Ball.SimulatedSeconds;
                    M0dBallRules.Step(ref next, settings, dt, l, r);
                    if (next.Ball.SimulatedSeconds - cursor < dt - 1e-6) break;
                }
                if (_match.TryCommitBall(next, _match.Snapshot.Revision))
                {
                    if(next.Ball.Loop.PickupWindowStarted!=beforeBall.Loop.PickupWindowStarted||next.Ball.Loop.PickupTimerRunning!=beforeBall.Loop.PickupTimerRunning)
                        Debug.Log($"[M2] PICKUP-WINDOW started={next.Ball.Loop.PickupWindowStarted} running={next.Ball.Loop.PickupTimerRunning} receiver={next.Ball.Loop.ReceiverSlot} left={next.Ball.Loop.PickupRemaining(next.Ball.SimulatedSeconds):F3}");
                    if(next.Ball.Loop.RetrievalWaiting!=beforeBall.Loop.RetrievalWaiting)
                        Debug.Log($"[M2] REST-WAIT {(next.Ball.Loop.RetrievalWaiting?"started":"cleared")} shot={next.Ball.ShotId} receiver={next.Ball.Loop.ReceiverSlot} sim={next.Ball.SimulatedSeconds:F3} left={next.Ball.Loop.RetrievalRemaining(next.Ball.SimulatedSeconds):F3}");
                    if(next.Ball.Loop.Recalls!=beforeBall.Loop.Recalls)Debug.Log($"[M2] RECALL reason={next.Ball.Loop.RecallReason} count={next.Ball.Loop.Recalls} game={next.Ball.SimulatedSeconds:F3}");
                    if (next.Ball.HitCount != hits)
                        Debug.Log($"[M0d] HIT room={next.RoomId} shot={next.Ball.ShotId} victimSlot={next.Ball.LastHitSlot} HP={next.Left.Hp}/{next.Right.Hp} hits={next.Ball.HitCount} revision={next.Revision + 1} authority={_match.Context.AuthenticationId}");
                    if (next.Ball.WallBounces != beforeBall.WallBounces)
                        Debug.Log($"[M0d] WALL shot={next.Ball.ShotId} bounces={next.Ball.WallBounces} speed={next.Ball.Velocity.magnitude:F2} floor={next.Ball.HasTouchedFloor} damage={next.Ball.CanDamage}");
                    if (!beforeBall.HasTouchedFloor && next.Ball.HasTouchedFloor)
                        Debug.Log($"[M0d] FLOOR shot={next.Ball.ShotId} speed={next.Ball.Velocity.magnitude:F2} damage={next.Ball.CanDamage}");
                    if (beforeBall.CanDamage && !next.Ball.CanDamage && next.Ball.HitCount == hits)
                        Debug.Log($"[M0d] DAMAGE-SPENT shot={next.Ball.ShotId} reason=FloorSpeedCrossed currentSpeed={next.Ball.Velocity.magnitude:F2} cutoff={next.Ball.DamageCutoffSpeed:F2}");
                }
            }
            if (next.Ball.Mode == M0dBallMode.Absent || delta >= settings.PublishSeconds)
            { _left = left.After; _right = right.After; _leftHeight=left.Height; _rightHeight=right.Height; _havePoses = true; }
        }
        
        public DodgeDislodge.M1.M1MovementSnapshot MotionFor(ulong client) {
            if(NetworkManager?.SpawnManager==null)return default;
            foreach(var o in NetworkManager.SpawnManager.SpawnedObjects.Values)
                if(o.IsPlayerObject&&o.OwnerClientId==client&&o.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var body)) {
                    int slot=_match?.FindSlot(body.Snapshot.AuthenticationId.ToString())??-1;
                    var live=body.Snapshot;
                    if(_match?.Snapshot.Bodies.Enabled==true) {
                        if(slot<0)return default;
                        var restored=_match.Snapshot.Bodies.Body(slot);
                        // Same canonical replacement pose used by Poses/rendering until owner publication catches up.
                        if(restored.Phase==DodgeDislodge.M3.M3Phase.Playing&&live.BodyGeneration!=restored.Generation&&restored.Motion.Enabled){live=restored.Motion;live.Epoch=_recovery.Snapshot.Epoch;}
                        if(!DodgeDislodge.M3.M3Rules.LiveMotion(restored,live,_match.Context.RoomId,body.Snapshot.AuthenticationId.ToString(),_recovery.Snapshot.Epoch))return default;
                    }
                    return _match?.Ready==true?DodgeDislodge.M4b.M4bRules.AuthorityMotion(_match.Snapshot,slot,live):live;
                }
            return default;
        }
        public void RequestPickup(ulong ticket=0) {
            if(!Playable||DodgeDislodge.M2.M2Prototype.Instance==null){DodgeDislodge.M4b.M4bPickupTrace.LocalFailure(ticket,"NotPlayable");return;}
            var s=_match.Snapshot;string id=_recovery.Context.AuthenticationId;
            int slot=s.FindSlot(id);if(slot<0){DodgeDislodge.M4b.M4bPickupTrace.LocalFailure(ticket,"IdentityNotInSlots");return;}
            if(ticket==0)ticket=DodgeDislodge.M4b.M4bPickupTrace.Press(s,slot,_recovery.Snapshot.Epoch,null,"script/API");
            ulong seq=NextSequence();M0dArena.Instance.RecordRequest(seq);
            DodgeDislodge.M4b.M4bPickupTrace.Log(ticket,"SEND",s,slot,_recovery.Snapshot.Epoch,$"seq={seq} authBound={s.Slot(slot).AuthenticationId.ToString()==id} "+DodgeDislodge.M4b.M4bPickupTrace.World(s,LocalMotion().Feet,s.MatchElapsed(_match.ClockNow)));
            PickupRpc(s.RoomId,new FixedString64Bytes(id),slot,_recovery.Snapshot.Epoch,s.Ball.ShotId,s.Ball.ResetGeneration,seq,s.Bodies.Enabled?s.Bodies.Body(slot).Generation:0,s.Bodies.Enabled?s.Bodies.Body(slot).InputGeneration:0,ticket,s.Loop.MatchGeneration,s.Round);
        }
        public void RequestThrow(Vector3 direction,M0dShotKind kind,float charge) {
            if(!Playable||DodgeDislodge.M2.M2Prototype.Instance==null) {
                Debug.Log("[M2 input] THROW send rejected reason=NotPlayable");return;
            }
            var s=_match.Snapshot;string id=_recovery.Context.AuthenticationId;
            ulong seq=NextSequence();M0dArena.Instance.RecordRequest(seq);
            Debug.Log($"[M2 input] THROW send room={s.RoomId} slot={s.FindSlot(id)} seq={seq} epoch={_recovery.Snapshot.Epoch} gen={s.Ball.ResetGeneration} shot={s.Ball.ShotId} charge={charge:F3}");
            ThrowRpc(s.RoomId,new FixedString64Bytes(id),s.FindSlot(id),_recovery.Snapshot.Epoch,s.Ball.ShotId,s.Ball.ResetGeneration,seq,direction,kind,charge,LocalMotion(),s.Bodies.Enabled?s.Bodies.Body(s.FindSlot(id)).InputGeneration:0);
        }
        [Rpc(SendTo.Owner,InvokePermission=RpcInvokePermission.Everyone)]
        public void PickupRpc(FixedString64Bytes room,FixedString64Bytes id,int slot,ulong epoch,ulong shot,ulong gen,ulong seq,ulong bodyGeneration=0,ulong inputGeneration=0,ulong ticket=0,ulong matchGeneration=ulong.MaxValue,int round=-1,RpcParams rpc=default) {
            var sender=rpc.Receive.SenderClientId;var current=_match.Snapshot;
            DodgeDislodge.M4b.M4bPickupTrace.Log(ticket,"RECEIVE",current,slot,_recovery.Snapshot.Epoch,$"sender={sender} seq={seq} expectedMatch={matchGeneration} expectedRound={round} expectedBody={bodyGeneration}/{inputGeneration} expectedBall={shot}/{gen}");
            string reason=null;ulong item=0;
            if(DodgeDislodge.M2.M2Prototype.Instance==null)reason="NoPickupModule";
            else if(!Playable||!_match.CanWrite)reason="AuthorityNotPlayable";
            else if(!current.RoomId.Equals(room)||epoch!=_recovery.Snapshot.Epoch)reason="OldRoomOrEpoch";
            else if(current.Utilities.Enabled&&(current.Loop.MatchGeneration!=matchGeneration||current.Round!=round))reason="OldMatchOrRound";
            else if(slot<0||slot>1||current.FindSlot(id.ToString())!=slot||!_recovery.Context.TryResolvePeer(sender,out var bound,out _,out _)||bound!=id.ToString()||_recovery.Snapshot.Peer(slot).ClientId!=sender)reason="IdentityOrLeaseMismatch";
            else if(!DodgeDislodge.M3.M3Rules.InputCurrent(current,slot,bodyGeneration,inputGeneration))reason="BodyProtectedOrGenerationChanged";
            else if(!Poses(out _,out _))reason="PeerPoseNotReady";
            var motion=reason==null?MotionFor(sender):default;
            if(reason==null&&!DodgeDislodge.M1.M1MovementRules.Valid(motion,room.ToString(),id.ToString(),epoch))reason="MotionNotReady";
            var next=current;
            bool accepted=false,committed=false;
            if(reason==null) {
                DodgeDislodge.M4b.M4bPickupTrace.Log(ticket,"AUTHORITY-WORLD",current,slot,epoch,$"seq={seq} authBound=True motionBody={motion.BodyGeneration} "+DodgeDislodge.M4b.M4bPickupTrace.World(current,motion.Feet,current.MatchElapsed(_match.ClockNow)));
                accepted=DodgeDislodge.M4b.M4bPickupRules.Resolve(ref next,M0dArena.Instance.Settings,slot,motion,sender,seq,shot,gen,next.MatchElapsed(_match.ClockNow),out reason,out item);
                if(!next.Ball.Equals(current.Ball)||!next.Utilities.Equals(current.Utilities))committed=_match.TryCommitBall(next,current.Revision);
                if(accepted&&!committed){reason="CommitScopeChanged";accepted=false;item=0;}
            }
            DodgeDislodge.M4b.M4bPickupTrace.Log(ticket,"DECISION",committed?_match.Snapshot:current,slot,epoch,$"seq={seq} accepted={accepted} committed={committed} reason={reason} item={item}");
            if(ticket!=0&&IsSpawned&&_match.CanWrite)PickupResultRpc(sender,room,matchGeneration,round,epoch,ticket,reason,item,_match.Snapshot.Revision);
        }
        [Rpc(SendTo.Everyone,InvokePermission=RpcInvokePermission.Owner)]
        public void PickupResultRpc(ulong recipient,FixedString64Bytes room,ulong matchGeneration,int round,ulong epoch,ulong ticket,FixedString64Bytes reason,ulong item,ulong revision,RpcParams rpc=default) {
            if(recipient!=NetworkManager.LocalClientId||rpc.Receive.SenderClientId!=OwnerClientId||_match?.Ready!=true||!_match.Snapshot.RoomId.Equals(room)||_match.Snapshot.Loop.MatchGeneration!=matchGeneration||_match.Snapshot.Round!=round||_recovery.Snapshot.Epoch!=epoch)return;
            DodgeDislodge.M4b.M4bPickupTrace.Reply(ticket,_match.Snapshot,_match.FindSlot(_recovery.Context.AuthenticationId),epoch,reason.ToString(),item,revision);
        }
        [Rpc(SendTo.Owner,InvokePermission=RpcInvokePermission.Everyone)]
        public void ThrowRpc(FixedString64Bytes room,FixedString64Bytes id,int slot,ulong epoch,ulong shot,ulong gen,ulong seq,
            Vector3 direction,M0dShotKind kind,float charge,DodgeDislodge.M1.M1MovementSnapshot motion,ulong inputGeneration=0,RpcParams rpc=default) {
            Debug.Log($"[M2 input] THROW receive room={room} slot={slot} sender={rpc.Receive.SenderClientId} seq={seq} epoch={epoch} gen={gen} shot={shot}");
            if(DodgeDislodge.M2.M2Prototype.Instance==null||!Validate(room,id,slot,epoch,rpc.Receive.SenderClientId,out _)||!DodgeDislodge.M3.M3Rules.InputCurrent(_match.Snapshot,slot,motion.BodyGeneration,inputGeneration)) {
                Debug.Log($"[M2 input] THROW rejected seq={seq} reason=RoomEpochPeerPhaseOrPause");return;
            }
            var actual=MotionFor(rpc.Receive.SenderClientId);
            if(!actual.CanThrow||!DodgeDislodge.M1.M1MovementRules.Valid(actual,room.ToString(),id.ToString(),epoch)
                ||!DodgeDislodge.M1.M1MovementRules.Valid(motion,room.ToString(),id.ToString(),epoch)
                ||Vector3.Distance(motion.Feet,DodgeDislodge.M1.M1MovementRules.Clamp(motion.Feet,slot,DodgeDislodge.M1.M1Prototype.Instance.Settings))>.002f
                ||Vector3.Distance(motion.Feet,actual.Feet)>.6f) {
                var rejected=_match.Snapshot;
                if(M0dBallRules.RequestCurrent(rejected.Ball,shot,gen,slot,rpc.Receive.SenderClientId,seq)) {
                    M0dBallRules.Remember(ref rejected.Ball,slot,rpc.Receive.SenderClientId,seq);
                    _match.TryCommitBall(rejected,_match.Snapshot.Revision);
                }
                Debug.Log($"[M2 input] THROW rejected seq={seq} reason=MotionScopeStanceOrPosition actualEnabled={actual.Enabled} grounded={actual.Grounded} sprint={actual.Sprinting} jump={actual.Jumping} dash={actual.Dashing}");
                return;
            }
            var next=_match.Snapshot;var before=next.Ball;
            DodgeDislodge.M2.M2BallRules.Tick(ref next,M0dArena.Instance.Settings,next.MatchElapsed(_match.ClockNow));
            bool accepted=DodgeDislodge.M2.M2BallRules.Throw(ref next,M0dArena.Instance.Settings,slot,motion,direction,kind,charge,
                rpc.Receive.SenderClientId,seq,shot,gen,next.MatchElapsed(_match.ClockNow));
            bool committed=!next.Ball.Equals(before)&&_match.TryCommitBall(next,_match.Snapshot.Revision);
            if(accepted&&committed)
                ThrowAcceptedVisualRpc(room,next.Loop.MatchGeneration,next.Round,slot,motion.BodyGeneration,next.Ball.ShotId,kind,
                    new Vector3(direction.x,0,direction.z).normalized,next.Ball.SimulatedSeconds,
                    Mathf.Clamp01(charge/Mathf.Max(.01f,next.Ball.AppliedChargeSeconds)));
            Debug.Log($"[M2 input] THROW result seq={seq} accepted={accepted} committed={committed} reason={(accepted?"Accepted":"HeldTokenDirectionOrExpiredControl")} currentGen={next.Ball.ResetGeneration}");
            if(committed)
                Debug.Log($"[M2] THROW accepted={accepted} seq={seq} room={room} shot={next.Ball.ShotId} slot={slot} kind={kind} speed={next.Ball.LaunchSpeed:F2} turn={next.Ball.Loop.Turn} active={next.Ball.Loop.ControlActive} receiver={next.Ball.Loop.ReceiverSlot} transfers={next.Ball.Loop.Transfers}");
        }
        [Rpc(SendTo.Everyone,InvokePermission=RpcInvokePermission.Owner)]
        public void ThrowAcceptedVisualRpc(FixedString64Bytes room,ulong matchGeneration,int round,int slot,ulong bodyGeneration,
            ulong shot,M0dShotKind kind,Vector3 aim,double at,float charge01,RpcParams rpc=default){
            if(rpc.Receive.SenderClientId!=OwnerClientId||_match?.Ready!=true||slot<0||slot>1||shot==0)return;
            var s=_match.Snapshot;
            if(!s.RoomId.Equals(room)||s.Loop.MatchGeneration!=matchGeneration||s.Round!=round
                ||s.Bodies.Enabled&&s.Bodies.Body(slot).Generation!=bodyGeneration||!double.IsFinite(at)||at<0
                ||!M0dBallRules.Finite(aim)||aim.sqrMagnitude<.99f||aim.sqrMagnitude>1.01f
                ||!float.IsFinite(charge01)||charge01<0||charge01>1||(kind!=M0dShotKind.Low&&kind!=M0dShotKind.High))return;
            var previous=acceptedVisuals[slot];
            if(previous.Room.Equals(room)&&previous.MatchGeneration==matchGeneration&&previous.Round==round
                &&previous.BodyGeneration==bodyGeneration&&previous.ShotId>=shot)return;
            // Snapshot may arrive after this RPC. The renderer waits for the accepted ShotId.
            acceptedVisuals[slot]=new M0dAcceptedThrowVisual{Room=room,MatchGeneration=matchGeneration,Round=round,Slot=slot,
                BodyGeneration=bodyGeneration,ShotId=shot,Kind=kind,Aim=aim,At=at,Charge01=charge01};
        }
        public void TestRecall(bool outside=false,bool center=false) {
            if(!Playable||!_match.CanWrite||!_match.Snapshot.Ball.Loop.Enabled)return;
            var next=_match.Snapshot;
            DodgeDislodge.M2.M2BallRules.Recall(ref next,M0dArena.Instance.Settings,next.MatchElapsed(_match.ClockNow),DodgeDislodge.M2.M2RecallReason.TestReset);
            if(outside) {next.Ball.Position.y=11;next.Ball.Grounded=false;next.Ball.Velocity=Vector3.up*20;}
            if(center)next.Ball.Position.x=0;
            _match.TryCommitBall(next,_match.Snapshot.Revision);
        }

        public ulong NextSequence() {
            if(_match?.Ready==true&&_recovery!=null){int slot=_match.FindSlot(_recovery.Context.AuthenticationId);if(slot>=0)_sequence=Math.Max(_sequence,slot==0?_match.Snapshot.Ball.LeftSequence:_match.Snapshot.Ball.RightSequence);}
            return ++_sequence;
        }
        public void RequestFire(Vector3 direction, M0dShotKind kind, bool fast)
        {
            if (!Playable || DodgeDislodge.M2.M2Prototype.Instance!=null) return;
            var s = _match.Snapshot;
            string id = _recovery.Context.AuthenticationId;
            var motion=LocalMotion();
            if(DodgeDislodge.M1.M1Prototype.Instance!=null && !motion.CanThrow)return;
            ulong sequence = NextSequence();
            M0dArena.Instance?.RecordRequest(sequence);
            FireRpc(s.RoomId, new FixedString64Bytes(id), s.FindSlot(id), _recovery.Snapshot.Epoch,
                s.Ball.ShotId, s.Ball.ResetGeneration, sequence, direction, kind, fast, motion);
        }
        private DodgeDislodge.M1.M1MovementSnapshot LocalMotion()
        {
            if(NetworkManager?.SpawnManager==null)return default;
            foreach(var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
                if(obj.IsPlayerObject && obj.OwnerClientId==NetworkManager.LocalClientId && obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var m))return m.Snapshot;
            return default;
        }
        public void RequestReset()
        {
            if (!Playable || DodgeDislodge.M2.M2Prototype.Instance!=null) return;
            var s = _match.Snapshot; string id = _recovery.Context.AuthenticationId;
            ResetRpc(s.RoomId, new FixedString64Bytes(id), s.FindSlot(id), _recovery.Snapshot.Epoch,
                s.Ball.ShotId, s.Ball.ResetGeneration, NextSequence());
        }
        private bool Validate(FixedString64Bytes room, FixedString64Bytes id, int slot, ulong epoch, ulong sender, out Vector3 position)
        {
            position = default;
            return Playable && _match.CanWrite && epoch == _recovery.Snapshot.Epoch
                && M0dBallRules.CanAct(_match.Snapshot, _match.CanWrite, _recovery.GameplayPaused, room.ToString(), slot)
                && _match.Snapshot.FindSlot(id.ToString()) == slot
                && _recovery.Context.TryResolvePeer(sender, out var bound, out position, out _) && bound == id.ToString()
                && _recovery.Snapshot.Peer(slot).ClientId == sender
                && Poses(out _, out _);
        }
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Everyone)]
        public void FireRpc(FixedString64Bytes room, FixedString64Bytes id, int slot, ulong epoch,
            ulong expectedShot, ulong generation, ulong sequence, Vector3 direction, M0dShotKind kind, bool fast,
            DodgeDislodge.M1.M1MovementSnapshot motion=default, RpcParams rpc = default)
        {
            if (DodgeDislodge.M2.M2Prototype.Instance!=null || !Validate(room, id, slot, epoch, rpc.Receive.SenderClientId, out var origin)) return;
            if(DodgeDislodge.M1.M1Prototype.Instance!=null)
            {
                if(!DodgeDislodge.M1.M1MovementRules.Valid(motion,room.ToString(),id.ToString(),epoch) || !motion.CanThrow)return;
                bool foundBody=false;
                foreach(var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
                    if(obj.IsPlayerObject && obj.OwnerClientId==rpc.Receive.SenderClientId && obj.TryGetComponent<DodgeDislodge.M1.M1Movement>(out var m))
                    {foundBody=true;if(!m.Snapshot.CanThrow || Vector3.Distance(motion.Feet,DodgeDislodge.M1.M1MovementRules.Clamp(motion.Feet,slot,m.Settings))>0.002f)return;origin=motion.Feet;}
                if(!foundBody)return;
            }
            var next = _match.Snapshot;
            if (!M0dBallRules.Fire(ref next, M0dArena.Instance.Settings, slot, origin, direction, kind, fast,
                rpc.Receive.SenderClientId, sequence, expectedShot, generation, next.MatchElapsed(_match.ClockNow))) return;
            if (_match.TryCommitBall(next, _match.Snapshot.Revision))
                Debug.Log($"[M0d] SHOT room={room} shot={next.Ball.ShotId} slot={slot} auth={id} kind={kind} speed={next.Ball.LaunchSpeed} sequence={sequence} epoch={epoch} revision={next.Revision + 1}");
        }
        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Everyone)]
        public void ResetRpc(FixedString64Bytes room, FixedString64Bytes id, int slot, ulong epoch,
            ulong expectedShot, ulong generation, ulong sequence, RpcParams rpc = default)
        {
            if (DodgeDislodge.M2.M2Prototype.Instance!=null || !Validate(room, id, slot, epoch, rpc.Receive.SenderClientId, out _)) return;
            var next = _match.Snapshot;
            if (M0dBallRules.Reset(ref next, slot, rpc.Receive.SenderClientId, sequence, expectedShot, generation))
                _match.TryCommitBall(next, _match.Snapshot.Revision);
        }
    }
}
