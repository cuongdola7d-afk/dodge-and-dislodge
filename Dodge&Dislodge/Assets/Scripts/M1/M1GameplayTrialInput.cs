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
        NetworkVariable<M1MovementSnapshot> state;
        void Start(){state=(NetworkVariable<M1MovementSnapshot>)typeof(M1Movement).GetField("_motion",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Movement);}
        void Update(){
            if(state==null||!Match.Ready||!Recovery.Ready||Recovery.GameplayPaused||Match.Snapshot.Phase!=M0bPhase.Playing)return;
            if(Movement.SyncM3Body(Match,Recovery,Slot))return;
            var s=Movement.Snapshot;M1MovementRules.Step(ref s,Movement.Settings,Input,Time.deltaTime,Slot,false,Match.Snapshot.Utilities,Match.Snapshot.MatchElapsed(Match.ClockNow),Match.Snapshot.Arena);state.Value=s;
            Input.JumpPressed=Input.DashPressed=false;
        }
    }
}
#endif
