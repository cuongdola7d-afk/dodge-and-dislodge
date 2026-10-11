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
        private bool _inputArmed; private Vector3 _displayFeet;
        private CapsuleCollider _collider;
        public M1MovementSnapshot Snapshot=>_motion.Value;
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
            _collider=GetComponent<CapsuleCollider>();_motion.OnValueChanged+=Changed;_inputArmed=false;
            if (Snapshot.Enabled) Apply(Snapshot,true);
            SyncKnownBody();
        }
        public override void OnNetworkDespawn(){_motion.OnValueChanged-=Changed;_inputArmed=false;}
        private void Changed(M1MovementSnapshot old,M1MovementSnapshot current)
        { if(current.Enabled) Apply(current,!old.Enabled); }
        private void Apply(M1MovementSnapshot s,bool snap,bool synchronizeBody=true)
        {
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
            held.Epoch=epoch;held.Revision++;_motion.Value=held;_inputArmed=false;Apply(held,true);
            Debug.Log($"[M1] RESTORED auth={id} slot={slot} epoch={epoch} jump={held.JumpElapsed:F3} dash={held.DashElapsed:F3} stamina={held.Stamina:F3} cooldown={held.DashCooldown:F3}");
            return true;
        }
        public void SetGameplayPaused(bool paused){_inputArmed=false;if(Snapshot.Enabled && paused)Apply(Snapshot,true);}
        private void Update()
        {
            var local=M0aSessionController.Instance;
            if(!IsSpawned || !IsOwner || local==null || OwnerClientId!=local.Netcode.LocalClientId
                || GetComponent<M0aCapsule>().AuthenticationId!=local.PlayerId)return;
            var match=M0bMatchState.FindFor(NetworkManager);var recovery=match?.GetComponent<M0cRecoveryState>();
            if(match?.Ready!=true || recovery?.Ready!=true){_inputArmed=false;return;}
            int slot=match.FindSlot(local.PlayerId);if(slot<0)return;
            var s=Snapshot;
            if(!s.Enabled)
            {
                s=M1MovementRules.Create(Settings,match.Context.RoomId,local.PlayerId,slot,recovery.Snapshot.Epoch);
                _motion.Value=s;Apply(s,true);
            }
            if(SyncM3Body(match,recovery,slot))return;
            s=Snapshot;
            if(!GameplayAllowed){_inputArmed=false;return;}
            if(s.Epoch!=recovery.Snapshot.Epoch){_inputArmed=false;return;} // restored ACK must retire old input epoch
            bool input=local.CanControl && !local.InputBlocked && Application.isFocused;
            var keys=Keyboard.current;
            if(_bodyInputFence) {
                var mouse=Mouse.current;
                bool held=keys!=null&&(keys.wKey.isPressed||keys.aKey.isPressed||keys.sKey.isPressed||keys.dKey.isPressed||keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed||keys.leftCtrlKey.isPressed||keys.rightCtrlKey.isPressed||keys.spaceKey.isPressed||keys.leftAltKey.isPressed||keys.rightAltKey.isPressed);
                held|=mouse?.leftButton.isPressed==true||mouse?.rightButton.isPressed==true;
                if(!held)_bodyInputFence=false;else input=false;
            }
            var frame=new M1MovementInput{Aim=s.Aim,Crouch=s.Crouched};
            if(input && keys!=null)
            {
                frame.Direction=new Vector3((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,
                    (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
                frame.Sprint=keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed;
                frame.Crouch=keys.leftCtrlKey.isPressed||keys.rightCtrlKey.isPressed;
                frame.JumpPressed=_inputArmed && keys.spaceKey.wasPressedThisFrame;
                frame.DashPressed=_inputArmed && (keys.leftAltKey.wasPressedThisFrame||keys.rightAltKey.wasPressedThisFrame);
                if(M1Prototype.TryAim(s.Feet,out var aim))frame.Aim=aim;
            }
            _inputArmed=input; // menu/focus/pause edges are discarded, never buffered
            M1MovementRules.Step(ref s,Settings,frame,Time.deltaTime,slot,false);
            _motion.Value=s;Apply(s,false);
        }
        private void LateUpdate()
        {
            if(!IsSpawned || !Snapshot.Enabled)return;
            var match=M0bMatchState.FindFor(NetworkManager);var recovery=match?.GetComponent<M0cRecoveryState>();
            if(match?.Ready==true && recovery?.Ready==true && SyncM3Body(match,recovery,match.FindSlot(Snapshot.AuthenticationId.ToString())))return;
            var s=Snapshot;
            if(match?.Ready==true&&match.Snapshot.Bodies.Enabled){int slot=match.FindSlot(s.AuthenticationId.ToString());if(slot>=0){var b=match.Snapshot.Bodies.Body(slot);if(s.BodyGeneration!=b.Generation&&b.Motion.Enabled)s=b.Motion;}}
            // Physics root follows the latest owner snapshot. Only the mesh smooths;
            // collider/hit decisions never depend on this presentation interpolation.
            transform.SetPositionAndRotation(s.Feet,Quaternion.LookRotation(s.Aim));
            if(IsOwner || !GameplayAllowed)_displayFeet=s.Feet;
            else _displayFeet=Vector3.Lerp(_displayFeet,s.Feet,1-Mathf.Exp(-Time.deltaTime/0.06f));
            if(BodyVisual!=null)BodyVisual.position=_displayFeet+Vector3.up*s.Height*0.5f;
            if(AimVisual!=null)
            {AimVisual.position=_displayFeet+Vector3.up*(s.Height*0.55f)+s.Aim*0.55f;AimVisual.rotation=Quaternion.LookRotation(s.Aim);}
        }
    }
}
