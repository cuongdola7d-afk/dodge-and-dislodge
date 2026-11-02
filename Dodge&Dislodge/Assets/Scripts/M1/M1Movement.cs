using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
namespace DodgeDislodge.M1
{
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(M0aCapsule),typeof(CapsuleCollider))]
    public sealed class M1Movement : NetworkBehaviour, IM0cPausable
    {
        public M1MovementSettings Settings;
        public Transform BodyVisual, AimVisual;
        private readonly NetworkVariable<M1MovementSnapshot> _motion=new NetworkVariable<M1MovementSnapshot>(
            default,NetworkVariableReadPermission.Everyone,NetworkVariableWritePermission.Owner);
        public readonly DodgeDislodge.M4b.M4bJumpGate JumpGate=new DodgeDislodge.M4b.M4bJumpGate();
        readonly DodgeDislodge.M4b.M4bHealInputFence _healKeys=new DodgeDislodge.M4b.M4bHealInputFence();
        double _healPendingUntil;bool _healCancelSent,_healLocallyPrepared;string _healScope="";
        public static int HeldMovementKeys(){
            var k=Keyboard.current;if(k==null)return 0;
            return (k.wKey.isPressed?1:0)|(k.aKey.isPressed?2:0)|(k.sKey.isPressed?4:0)|(k.dKey.isPressed?8:0)|((k.leftShiftKey.isPressed||k.rightShiftKey.isPressed)?16:0);
        }
        public void BeginHealInput(){_healKeys.Block(HeldMovementKeys());_healPendingUntil=Time.realtimeSinceStartupAsDouble+1;_healCancelSent=false;_healLocallyPrepared=true;JumpGate.Cancel();}
        private bool _inputArmed; private Vector3 _displayFeet;
        private CapsuleCollider _collider;
        public M1MovementSnapshot Snapshot=>_motion.Value;
        public Vector3 PresentationFeet=>_displayFeet;
        public Vector3 WorldInputDirection {get;private set;}
        // Charge is resolved after movement; publish accepted facing before the throw RPC captures motion.
        public void SetAcceptedChargeFacing(Vector3 aim){
            if(!IsOwner||!GameplayAllowed||!Snapshot.CanThrow)return;
            aim.y=0;if(aim.sqrMagnitude<.001f)return;var s=Snapshot;aim.Normalize();if((s.Aim-aim).sqrMagnitude<1e-10f)return;s.Aim=aim;s.Revision++;_motion.Value=s;Apply(s,false);
        }
        // Read-only effective pose used by the capsule presentation, including restored body generations.
        public M1MovementSnapshot PresentationSnapshot { get; private set; }
                private bool _bodyInputFence, _syncingBody;
        // Persistent NGO player identity survives replacement of its physical presentation.
        public bool SyncM3Body(M0bMatchState match,M0cRecoveryState recovery,int slot) {
            if(!match.Snapshot.Bodies.Enabled||slot<0||slot>1)return false;
            var b=match.Snapshot.Bodies.Body(slot);
            bool locked=match.Snapshot.Phase==M0bPhase.MatchEnd || (M0aSessionController.Instance?.Netcode==NetworkManager && M0aSessionController.Instance?.Recovery?.LocalStopped==true) || !DodgeDislodge.M3.M3Rules.Allows(match.Snapshot,slot);
            _collider??=GetComponent<CapsuleCollider>();_collider.enabled=!locked;
            if(BodyVisual!=null)BodyVisual.gameObject.SetActive(!locked);
            if(AimVisual!=null)AimVisual.gameObject.SetActive(!locked);
            if(locked){_inputArmed=false;_bodyInputFence=true;return true;}
            if(IsOwner && Snapshot.BodyGeneration!=b.Generation) {
                var held=b.Motion.Enabled?b.Motion:M1MovementRules.Create(Settings,match.Context.RoomId,b.AuthenticationId.ToString(),slot,recovery.Snapshot.Epoch);
                held.RoomId=match.Snapshot.RoomId;held.AuthenticationId=b.AuthenticationId;held.Epoch=recovery.Snapshot.Epoch;held.BodyGeneration=b.Generation;held.Revision=Snapshot.Revision+1;
                DodgeDislodge.M3.M3Rules.CancelActions(ref held);
                _motion.Value=held;Apply(held,true,false);_inputArmed=false;_bodyInputFence=true;
            }
            if(!IsOwner && Snapshot.BodyGeneration!=b.Generation && b.Motion.Enabled)Apply(b.Motion,true,false);
            return false;
        }
        private void SyncKnownBody() {
            if(_syncingBody||!IsSpawned)return;
            var match=M0bMatchState.FindFor(NetworkManager);var recovery=match?.GetComponent<M0cRecoveryState>();
            if(match?.Ready!=true||recovery?.Ready!=true)return;
            string auth=GetComponent<M0aCapsule>().AuthenticationId;
            if(string.IsNullOrEmpty(auth))auth=Snapshot.AuthenticationId.ToString();
            _syncingBody=true;
            try{SyncM3Body(match,recovery,match.FindSlot(auth));}finally{_syncingBody=false;}
        }

        public bool CanThrow=>Snapshot.CanThrow && GameplayAllowed;
        public bool GameplayAllowed
        {
            get
            {
                var local=M0aSessionController.Instance;var m=M0bMatchState.FindFor(NetworkManager);
                var r=m?.GetComponent<M0cRecoveryState>();
                return IsSpawned && local?.CanControl==true && m?.Ready==true && m.Snapshot.Phase==M0bPhase.Playing
                    && r?.Ready==true && r.Snapshot.Armed && !r.GameplayPaused && !local.Recovery.IsRecovering && !local.Recovery.LocalStopped
                    && DodgeDislodge.M3.M3Rules.Allows(m.Snapshot,m.FindSlot(GetComponent<M0aCapsule>().AuthenticationId));
            }
        }
        public override void OnNetworkSpawn()
        {
            if(DodgeDislodge.M4c.M4cPrototype.Instance!=null)Settings=M1Prototype.Instance.Settings;
            _collider=GetComponent<CapsuleCollider>();_motion.OnValueChanged+=Changed;_inputArmed=false;
            if (Snapshot.Enabled) Apply(Snapshot,true);
            SyncKnownBody();
        }
        public override void OnNetworkDespawn(){JumpGate.Cancel();_motion.OnValueChanged-=Changed;_inputArmed=false;}
        private void Changed(M1MovementSnapshot old,M1MovementSnapshot current)
        { if(current.Enabled) Apply(current,!old.Enabled); }
        private void Apply(M1MovementSnapshot s,bool snap,bool synchronizeBody=true)
        {
            PresentationSnapshot=s;
            transform.SetPositionAndRotation(s.Feet,Quaternion.LookRotation(s.Aim.sqrMagnitude>0.001f?s.Aim:Vector3.forward));
            _collider ??=GetComponent<CapsuleCollider>();
            _collider.radius=s.Radius;_collider.height=s.Height;_collider.center=Vector3.up*(s.Height*0.5f);_collider.direction=1;
            if(snap || IsOwner || !GameplayAllowed) _displayFeet=s.Feet;
            if(BodyVisual!=null) BodyVisual.localScale=new Vector3(s.Radius*2,s.Height*0.5f,s.Radius*2);
            if(synchronizeBody)SyncKnownBody();
        }
        public bool Restore(M1MovementSnapshot held,string room,string id,int slot,ulong epoch)
        {
            if(!IsOwner || !held.Enabled || held.RoomId.ToString()!=room || held.AuthenticationId.ToString()!=id
                || !M1MovementRules.Valid(held,room,id,held.Epoch))return false;
            held.Epoch=epoch;held.Velocity.x=held.Velocity.z=0;held.Revision++;_motion.Value=held;_inputArmed=false;Apply(held,true);
            Debug.Log($"[M1] RESTORED auth={id} slot={slot} epoch={epoch} jump={held.JumpElapsed:F3} dash={held.DashElapsed:F3} crouch={held.Crouch.Phase}/{held.Crouch.Progress:F3} stamina={held.Stamina:F3} cooldown={held.DashCooldown:F3}");
            return true;
        }
        private void OnApplicationFocus(bool focused){if(!focused)JumpGate.Cancel();}
        public void SetGameplayPaused(bool paused){JumpGate.Cancel();_inputArmed=false;if(Snapshot.Enabled && paused)Apply(Snapshot,true);}
        private void Update()
        {
            WorldInputDirection=Vector3.zero;
            var local=M0aSessionController.Instance;
            if(!IsSpawned || !IsOwner || local==null || OwnerClientId!=local.Netcode.LocalClientId
                || GetComponent<M0aCapsule>().AuthenticationId!=local.PlayerId)return;
            var match=M0bMatchState.FindFor(NetworkManager);var recovery=match?.GetComponent<M0cRecoveryState>();
            if(match?.Ready!=true || recovery?.Ready!=true){_inputArmed=false;return;}
            int slot=match.FindSlot(local.PlayerId);if(slot<0)return;
            if(match.Snapshot.Arena.Enabled&&M1Prototype.Instance!=null&&Settings!=M1Prototype.Instance.Settings){Debug.Log($"[M4c movement] late scene settings bind slot={slot} old={Settings.CourtHalfWidth}/{Settings.CourtHalfDepth} new={M1Prototype.Instance.Settings.CourtHalfWidth}/{M1Prototype.Instance.Settings.CourtHalfDepth}");Settings=M1Prototype.Instance.Settings;}
            var s=Snapshot;
            if(!s.Enabled)
            {
                s=M1MovementRules.Create(Settings,match.Context.RoomId,local.PlayerId,slot,recovery.Snapshot.Epoch);
                _motion.Value=s;Apply(s,true);
            }
            if(SyncM3Body(match,recovery,slot)){JumpGate.Cancel();return;}
            s=Snapshot;
            var healPeer=match.Snapshot.Utilities.Peer(slot);
            string healScope=$"{match.Snapshot.RoomId}/{match.Snapshot.Loop.MatchGeneration}/{match.Snapshot.Round}/{s.BodyGeneration}/{recovery.Snapshot.Epoch}";
            if(_healScope!=healScope){_healScope=healScope;_healPendingUntil=0;_healCancelSent=false;_healLocallyPrepared=false;_healKeys.Block(HeldMovementKeys());}
            if(match.Snapshot.Utilities.Enabled&&healPeer.HealStopId!=0&&healPeer.HealStopMotion.BodyGeneration==s.BodyGeneration&&s.UtilityStopId!=healPeer.HealStopId){
                if(!_healLocallyPrepared)_healKeys.Block(HeldMovementKeys());_healLocallyPrepared=false;
                s.Feet=healPeer.HealStopMotion.Feet;s.Velocity=Vector3.zero;s.Sprinting=false;s.UtilityStopId=healPeer.HealStopId;s.Revision++;
                _motion.Value=s;Apply(s,true);JumpGate.Cancel();
            }
            if(healPeer.Healing)_healPendingUntil=0;
            if(!GameplayAllowed){JumpGate.Cancel();_inputArmed=false;return;}
            if(s.Epoch!=recovery.Snapshot.Epoch){_inputArmed=false;return;} // restored ACK must retire old input epoch
            bool input=local.CanControl && !local.InputBlocked && Application.isFocused;
            var keys=Keyboard.current;
            if(_bodyInputFence) {
                var mouse=Mouse.current;
                bool held=keys!=null&&(keys.wKey.isPressed||keys.aKey.isPressed||keys.sKey.isPressed||keys.dKey.isPressed||keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed||keys.leftCtrlKey.isPressed||keys.rightCtrlKey.isPressed||keys.spaceKey.isPressed||keys.cKey.isPressed);
                held|=mouse?.leftButton.isPressed==true||mouse?.rightButton.isPressed==true;
                if(!held)_bodyInputFence=false;else input=false;
            }
            var frame=new M1MovementInput{Aim=s.Aim,Crouch=s.Crouch.Held};
            int movementKeys=_healKeys.Sample(HeldMovementKeys(),input);
            if(input && keys!=null)
            {
                var camera=M1Prototype.Instance?.CourtCamera?M1Prototype.Instance.CourtCamera:Camera.main;
                frame.Direction=M1CameraControls.WorldMove(new Vector2(((movementKeys&8)!=0?1:0)-((movementKeys&2)!=0?1:0),
                    ((movementKeys&1)!=0?1:0)-((movementKeys&4)!=0?1:0)),camera?camera.transform.rotation:Quaternion.identity);
                frame.Sprint=(movementKeys&16)!=0;
                frame.Crouch=keys.leftCtrlKey.isPressed||keys.rightCtrlKey.isPressed;
                frame.JumpPressed=_inputArmed && keys.spaceKey.wasPressedThisFrame;
                frame.DashPressed=_inputArmed && M1CameraControls.DashPressed(keys);
            }
            var utilities=match.GetComponent<DodgeDislodge.M4b.M4bState>();
            if(match.Snapshot.Utilities.Enabled&&utilities!=null){
                bool holding=healPeer.Healing||Time.realtimeSinceStartupAsDouble<_healPendingUntil;
                if(holding){
                    if(input&&!_healCancelSent&&(frame.Direction.sqrMagnitude>0||frame.Sprint||frame.JumpPressed||frame.DashPressed)){
                        utilities.Request(healPeer.Healing?healPeer.HealCell:0,DodgeDislodge.M4b.M4bAction.CancelHeal);_healCancelSent=true;_healPendingUntil=0;
                    }
                    frame.Direction=Vector3.zero;frame.Sprint=false;s.Velocity.x=s.Velocity.z=0;
                }else _healCancelSent=false;
                if(!input)JumpGate.Cancel();
                if(frame.JumpPressed){utilities.RequestJump(this);frame.JumpPressed=false;}
                frame.JumpPressed=JumpGate.Consume(match.Snapshot,recovery.Snapshot.Epoch,match.OwnerClientId,Time.realtimeSinceStartupAsDouble,s,input,match.Snapshot.MatchElapsed(match.ClockNow));
            }
            _inputArmed=input; // menu/focus/pause edges are discarded, never buffered
            WorldInputDirection=frame.Direction;
            frame.Charging=DodgeDislodge.M2.M2Prototype.Instance?.Charge.Active==true;
            frame.Aim=M1CameraControls.Facing(s.Aim,frame.Direction,DodgeDislodge.M2.M2Prototype.Instance?.Charge.Active==true,s.Dashing);
            var glue=DodgeDislodge.M4b.M4bPrototype.Instance;
            if(input&&glue&&glue.GluePreviewActive){var facing=glue.GlueTarget-s.Feet;facing.y=0;if(facing.sqrMagnitude>.01f){frame.Aim=facing.normalized;frame.ImmediateAim=true;}}
            M1MovementRules.Step(ref s,Settings,frame,Time.deltaTime,slot,false,match.Snapshot.Utilities,match.Snapshot.MatchElapsed(match.ClockNow),match.Snapshot.Arena);
            _motion.Value=s;Apply(s,false);
        }
        private void LateUpdate()
        {
            if(!IsSpawned || !Snapshot.Enabled)return;
            var match=M0bMatchState.FindFor(NetworkManager);var recovery=match?.GetComponent<M0cRecoveryState>();
            if(match?.Ready==true && recovery?.Ready==true && SyncM3Body(match,recovery,match.FindSlot(Snapshot.AuthenticationId.ToString())))return;
            var s=Snapshot;
            if(match?.Ready==true)s=DodgeDislodge.M4b.M4bRules.AuthorityMotion(match.Snapshot,match.FindSlot(s.AuthenticationId.ToString()),s);
            if(match?.Ready==true&&match.Snapshot.Bodies.Enabled){int slot=match.FindSlot(s.AuthenticationId.ToString());if(slot>=0){var b=match.Snapshot.Bodies.Body(slot);if(s.BodyGeneration!=b.Generation&&b.Motion.Enabled)s=b.Motion;}}
            // Physics root follows the latest owner snapshot. Only the mesh smooths;
            // collider/hit decisions never depend on this presentation interpolation.
            PresentationSnapshot=s;
            transform.SetPositionAndRotation(s.Feet,Quaternion.LookRotation(s.Aim));
            if(IsOwner || !GameplayAllowed)_displayFeet=s.Feet;
            else _displayFeet=Vector3.Lerp(_displayFeet,s.Feet,1-Mathf.Exp(-Time.deltaTime/0.06f));
            // Jump pose samples the current gameplay phase. Do not low-pass its height
            // toward an older phase; retain the existing horizontal peer interpolation.
            _displayFeet.y=s.Feet.y;
            if(BodyVisual!=null)BodyVisual.position=_displayFeet+Vector3.up*s.Height*0.5f;
            if(AimVisual!=null)
            {AimVisual.position=_displayFeet+Vector3.up*(s.Height*0.55f)+s.Aim*0.55f;AimVisual.rotation=Quaternion.LookRotation(s.Aim);}
        }
    }
}
