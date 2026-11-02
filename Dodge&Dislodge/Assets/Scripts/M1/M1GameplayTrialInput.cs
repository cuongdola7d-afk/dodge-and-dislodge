#if UNITY_EDITOR
using System.Reflection;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using Unity.Netcode;
using UnityEngine;
namespace DodgeDislodge.M1
{
    // Scripted input seam used only in the local validation fixture. Not part of the player prefab.
    // The normal human-input M1Movement.Update is disabled only on these fixture-owned instances.
    public sealed class M1GameplayTrialInput:MonoBehaviour
    {
        public M1Movement Movement;public M0bMatchState Match;public M0cRecoveryState Recovery;public int Slot;
        public M1MovementInput Input;
        public bool FaceMovement,UseJumpGate;
        NetworkVariable<M1MovementSnapshot> state;
        void Start(){state=(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Movement);}
        void Update(){
            if(state==null||!Match.Ready||!Recovery.Ready)return;
            // Match the real input path: consume round/body resets during Preparing too,
            // otherwise the fixture sends stale body generations and loses heartbeat leases.
            if(Movement.SyncM3Body(Match,Recovery,Slot))return;
            if(Recovery.GameplayPaused||Match.Snapshot.Phase!=M0bPhase.Playing)return;
            var input=Input;
            if(DodgeDislodge.M0a.M0aSessionController.Instance?.Netcode==Movement.NetworkManager)
                input.Charging|=DodgeDislodge.M2.M2Prototype.Instance?.Charge.Active==true;
            var s=Movement.Snapshot;
            if(UseJumpGate){
                if(input.JumpPressed)Match.GetComponent<DodgeDislodge.M4b.M4bState>().RequestJump(Movement);
                input.JumpPressed=Movement.JumpGate.Consume(Match.Snapshot,Recovery.Snapshot.Epoch,Match.OwnerClientId,Time.realtimeSinceStartupAsDouble,s,true,Match.Snapshot.MatchElapsed(Match.ClockNow));
            }
            if(FaceMovement)input.Aim=M1CameraControls.Facing(s.Aim,input.Direction,input.Charging,s.Dashing);
            M1MovementRules.Step(ref s,Movement.Settings,input,Time.deltaTime,Slot,false,Match.Snapshot.Utilities,Match.Snapshot.MatchElapsed(Match.ClockNow),Match.Snapshot.Arena);state.Value=s;
            Input.JumpPressed=Input.DashPressed=false;
        }
    }
}
#endif
