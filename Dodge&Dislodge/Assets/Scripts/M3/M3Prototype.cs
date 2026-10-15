using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
namespace DodgeDislodge.M3 {
 public sealed class M3Prototype:MonoBehaviour {
  public static M3Prototype Instance{get;private set;}
  public M3Settings Settings;public Material LeftMaterial,RightMaterial;
  private bool _expanded;private string _room="";
  public Rect Panel=>new Rect((Screen.width-340)*.5f,Screen.height-(_expanded?282:94)-12,340,_expanded?282:94);
  private void Awake(){Instance=this;}
  private void OnDestroy(){if(Instance==this)Instance=null;}
  private void OnGUI(){
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.FrontendVisible == true) return;
   var c=M0aSessionController.Instance;var m=M0bMatchState.FindFor(c?.Netcode);
   var s=c?.Recovery?.LocalStopped==true?c.Recovery.CachedMatch:m?.Ready==true?m.Snapshot:c?.Recovery?.CachedMatch??default;
   string room=s.RoomId.ToString();if(room!=_room){_room=room;_expanded=false;}
   if(!s.Bodies.Enabled||c==null||room!=c.Recovery.RoomId)return;
   int slot=s.FindSlot(c.PlayerId);if(slot<0)return;
   var b=s.Bodies.Body(slot);var r=m?.GetComponent<M0cRecoveryState>();bool paused=r?.GameplayPaused!=false||c.Recovery.IsRecovering;
   GUILayout.BeginArea(Panel,GUI.skin.box);
   if(GUILayout.Button(_expanded?"M3 BODY DEBUG [-]":"M3 BODY [+]"))_expanded=!_expanded;
   GUILayout.Label($"HP {s.Slot(slot).Hp} | {b.Phase} | {(b.Protected?"PROTECTED":s.Loop.Enabled&&s.Phase!=M0bPhase.Playing?"GAMEPLAY LOCKED":"CONTROLLABLE")}");
   double left=b.Phase==M3Phase.Ragdoll?b.Deadline-b.SimulatedSeconds+s.Bodies.Parameters.GetUpSeconds+Mathf.Sqrt(2*s.Bodies.Parameters.DropHeight/9.81f):b.Deadline-b.SimulatedSeconds;
   GUILayout.Label(c.Recovery.LocalStopped?"LOCAL MATCH STOPPED / no pending body return":s.Phase==M0bPhase.MatchEnd?"MATCH END / body return cancelled":paused?"RECONNECT PAUSE / body progress frozen":b.Phase==M3Phase.Playing?"Playing":b.Phase==M3Phase.Eliminated?"Eliminated / next round only":b.Phase==M3Phase.Stopped?"Round ended / return cancelled":$"Returning: {Mathf.Max(0,(float)left):F1}s estimated");
   if(_expanded){
    for(int i=0;i<2;i++){var x=s.Bodies.Body(i);GUILayout.Label($"Slot {i} / gen {x.Generation} / {x.Phase} / protected {x.Protected}\nShot {x.HitShot}, events {x.HitEvent}, kick {x.Kick.magnitude:F2} / impact {x.ImpactVelocity.magnitude:F2}m/s\nSafety {x.SafetyReason} count {x.SafetyCount} / phase left {Mathf.Max(0,(float)(x.Deadline-x.SimulatedSeconds)):F2}s");}
    GUI.enabled=m?.CanWrite==true&&!paused&&s.Phase==M0bPhase.Playing;
    if(!s.Loop.Enabled && GUILayout.Button("TEST: end round (cancel pending bodies)"))m.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.RoundEnd);
    GUI.enabled=true;
    GUILayout.Label("TEST tools are not GUI mouse/network-loss evidence.");
   }
   GUILayout.EndArea();
  }
 }
}
