using System;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;
using UnityEngine;using UnityEngine.InputSystem;
namespace DodgeDislodge.M2 {
 [DefaultExecutionOrder(125)]
 public sealed class M2Prototype:MonoBehaviour {
  public static M2Prototype Instance{get;private set;}
  public M2BallSettings Settings;
  public readonly M2ChargeState Charge=new M2ChargeState();
  private bool _expanded;private bool _focusReturned;private string _room="";private Vector2 _scroll;
  public Rect Panel=>new Rect(Screen.width-DodgeDislodge.M4a.M4aMatchLoop.ColumnWidth(288)-12,12,DodgeDislodge.M4a.M4aMatchLoop.ColumnWidth(288),_expanded?Mathf.Min(555,Screen.height-24):CompactHeight);
  public float CompactHeight=>Read(out _,out _,out var s,out _)&&s.Phase==M0bPhase.Waiting?196:166;
  private void Awake(){Instance=this;Charge.Transition+=Trace;}
  private void OnDestroy(){Charge.Cancel("Destroyed");Charge.Transition-=Trace;if(Instance==this)Instance=null;}
  private bool Read(out M0aSessionController c,out M0bMatchState m,out M0bMatchSnapshot s,out M0cRecoveryState r) {
   c=M0aSessionController.Instance;m=M0bMatchState.FindFor(c?.Netcode);r=m?.GetComponent<M0cRecoveryState>();
   s=c?.Recovery?.LocalStopped==true?c.Recovery.CachedMatch:m?.Ready==true?m.Snapshot:c?.Recovery.CachedMatch??default;
   return c!=null&&s.Initialized&&s.RoomId.ToString()==c.Recovery.RoomId;
  }
  private M1MovementSnapshot Motion(M0aSessionController c,M0bMatchState m,M0cRecoveryState r,int slot) {
   var local=m?.GetComponent<M0dBallState>()?.MotionFor(c.Netcode.LocalClientId)??default;
   if(!local.Enabled||r?.GameplayPaused!=false)return slot>=0?c.Recovery.CachedRecovery.Peer(slot).Motion:default;
   return local;
  }
  private void Trace(string message) {
   Read(out var c,out _,out var s,out _);
   Debug.Log($"[M2 input] t={Time.realtimeSinceStartupAsDouble:F3} room={_room} slot={c?.LocalSide} phase={s.Phase} ball={s.Ball.Mode} holder={s.Ball.Loop.HolderSlot} receiver={s.Ball.Loop.ReceiverSlot} turn={s.Ball.Loop.Turn} gen={s.Ball.ResetGeneration} {message}");
  }
  private void OnApplicationFocus(bool focus) {
   if(!focus){Trace("FOCUS lost");Charge.Cancel("FocusLost");}
   else _focusReturned=true;
  }
  private void OnDisable(){Charge.Cancel("Disabled");}
  private void Update() {
   bool ready=Read(out var c,out var m,out var s,out var r);string room=ready?s.RoomId.ToString():"";
   if(room!=_room){Charge.Cancel("RoomChanged");_room=room;_expanded=false;}
   var mouse=Mouse.current;var key=Keyboard.current;
   // Always sample edges, even over UI. An earlier invalid frame must not swallow
   // the one press edge when the user next clicks the court.
   bool low=mouse?.leftButton.isPressed==true,high=mouse?.rightButton.isPressed==true;
   bool pressLow=mouse?.leftButton.wasPressedThisFrame==true,pressHigh=mouse?.rightButton.wasPressedThisFrame==true;
   if(_focusReturned){Charge.FenceHeldButtons(low,high);_focusReturned=false;}
   if(mouse?.leftButton.wasReleasedThisFrame==true)Trace("BUTTON released Left");
   if(mouse?.rightButton.wasReleasedThisFrame==true)Trace("BUTTON released Right");
   int slot=ready?s.FindSlot(c.PlayerId):-1;var motion=ready?Motion(c,m,r,slot):default;
   var engine=m?.GetComponent<M0dBallState>();
   bool bodyAllowed=ready&&DodgeDislodge.M3.M3Rules.Allows(s,slot);
   bool paused=engine?.Playable!=true || c?.CanControl!=true || !bodyAllowed;
   if(!bodyAllowed){Charge.Cancel("BodyUnavailable");Charge.FenceHeldButtons(low,high);}
   var p=mouse?.position.ReadValue()??default;
   string inputReason=DodgeDislodge.M4b.M4bPrototype.Instance?.BallInputBlocked==true?"UtilityPreviewOrMouseFence":!Application.isFocused?"FocusLost":mouse==null?"NoMouse":
     c==null?"NoSession":c.InputBlocked?"MenuOrTextInput":
     !PointerInView(p,Screen.width,Screen.height)?"OutsideGameView":
     M0dArena.Instance?.MouseOverUi(p)==true?"PointerOverUI":null;
   bool input=inputReason==null;
   bool held=ready&&slot>=0&&s.Ball.Mode==M0dBallMode.Held&&s.Ball.Loop.HolderSlot==slot
     &&s.Ball.Loop.HolderId.ToString()==c.PlayerId&&s.Phase==M0bPhase.Playing;
   bool canThrow=motion.CanThrow;
   string action=!motion.Enabled?"MotionNotReady":motion.Dashing?"Dashing":motion.Jumping?"Jumping":
     motion.Sprinting?"Sprinting":!motion.Grounded?"NotGrounded":"InvalidStance";
   bool wasCharging=Charge.Active;
   bool fire=Charge.Update(low,high,pressLow,pressHigh,key?.rKey.wasPressedThisFrame==true,
     input,canThrow,paused,held,s.Ball.ResetGeneration,Time.deltaTime,Mathf.Max(.01f,DodgeDislodge.M4b.M4bRules.ChargeSeconds(s,slot)),
     out var kind,out float charge,inputReason??"InputBlocked",action);
   if(wasCharging!=Charge.Active)DodgeDislodge.M4b.M4bState.Find(c?.Netcode)?.Request(0,Charge.Active?DodgeDislodge.M4b.M4bAction.ChargeStart:DodgeDislodge.M4b.M4bAction.ChargeStop);
   // Resolve aim only AFTER charge gates. Release uses this immutable request direction,
   // not movement-facing that may change in the same frame or on the next frame.
   Vector3 throwAim=motion.Aim;
   var player=c?.Netcode?.LocalClient?.PlayerObject?.GetComponent<M1Movement>();
   if(!paused&&(Charge.Active||fire)){
    if(M1Prototype.TryAim(motion.Feet,out var mouseAim))throwAim=mouseAim;
    player?.SetAcceptedChargeFacing(throwAim);
   }
   if(fire&&engine!=null)engine.RequestThrow(throwAim,kind,charge);
   // Rejected/cancelled/finished charge cannot leave movement facing latched to mouse.
   if(wasCharging&&!Charge.Active&&!paused&&player&&player.WorldInputDirection.sqrMagnitude>.001f)
    player.SetAcceptedChargeFacing(player.WorldInputDirection);
   DodgeDislodge.M4b.M4bPickupTrace.Observe(s,r?.Snapshot.Epoch??0);
   if(key?.fKey.wasPressedThisFrame==true) {
    string pickupReason=DodgeDislodge.M4b.M4bPickupInput.Reason(ready,Application.isFocused,c?.InputBlocked!=false,engine?.Playable==true,c?.CanControl==true,bodyAllowed,DodgeDislodge.M4b.M4bPrototype.Instance?.PickupInputBlocked==true);
    ulong ticket=DodgeDislodge.M4b.M4bPickupTrace.Press(s,slot,r?.Snapshot.Epoch??0,pickupReason);
    if(pickupReason==null)engine.RequestPickup(ticket);
   }
  }
  public static bool PointerInView(Vector2 p,int width,int height)
    =>p.x>=0&&p.x<width&&p.y>=0&&p.y<height;
  private void OnGUI() {
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
   bool ready=Read(out var c,out var m,out var s,out var r);int slot=ready?s.FindSlot(c.PlayerId):-1;
   var b=s.Ball;var l=b.Loop;var engine=m?.GetComponent<M0dBallState>();
   double game=m?.Ready==true?s.MatchElapsed(Math.Min(m.ClockNow,r?.PredictedPauseAt??double.PositiveInfinity)):s.MatchSeconds;
   bool held=ready&&slot>=0&&b.Mode==M0dBallMode.Held&&l.HolderId.ToString()==c.PlayerId;
   var motion=ready?Motion(c,m,r,slot):default;
   GUILayout.BeginArea(Panel,GUI.skin.box);
   if(GUILayout.Button(_expanded?"M2 BALL / DEBUG [-]":"M2 BALL [+]"))_expanded=!_expanded;
   GUILayout.Label($"{(held?"HOLDING":"EMPTY HANDS")} | {s.Phase} | turn {l.Turn}");
   string receiver=l.Enabled?(l.ReceiverSlot==0?"LEFT / A":"RIGHT / B"):"none";
   string right=slot==l.ReceiverSlot?"YOU":"opponent";
   GUILayout.Label(!ready||s.Phase!=M0bPhase.Playing?"Ball right: "+receiver:
     l.ControlActive?$"{receiver} ({right}) prepares: {l.PreparationRemaining(game):F1}s":
     l.PickupWindowStarted?$"{receiver} ({right}) F: {l.PickupRemaining(game):F1}s{(l.PickupTimerRunning?"":" [SUSPENDED]")}":
     $"{receiver} ({right}) | wait for pickup-ready Free");
   if(Charge.Active) {
    GUILayout.Label($"PRIVATE {Charge.Kind} | {Charge.Seconds/Mathf.Max(.01f,DodgeDislodge.M4b.M4bRules.ChargeSeconds(s,slot)):P0} | release");
    var bar=GUILayoutUtility.GetRect(20,8);GUI.Box(bar,GUIContent.none);var fill=bar;fill.width*=Mathf.Clamp01(Charge.Seconds/Mathf.Max(.01f,DodgeDislodge.M4b.M4bRules.ChargeSeconds(s,slot)));
    var tint=GUI.color;GUI.color=Color.yellow;GUI.DrawTexture(fill,Texture2D.whiteTexture);GUI.color=tint;
   }
   else GUILayout.Label(ready&&M2BallRules.CanPickup(s,slot,motion.Feet)?"F: pick up":"F pickup | L/R charge | R cancel");
   GUILayout.Label($"HP {s.Left.Hp}/{s.Right.Hp} | {b.Mode} | {(m?.CanWrite==true?"AUTHORITY":"REPLICA")}");
   GUILayout.Label(l.RetrievalWaiting?$"STOPPED | transfer in {l.RetrievalRemaining(b.SimulatedSeconds):F2}s -> {receiver}":
     b.Mode==M0dBallMode.Free?$"{(b.Grounded&&b.Velocity.magnitude<=l.RetrievalStopSpeed?"STOPPED":"ROLLING / BOUNCING")} | receiver {receiver}":"");
   if(s.Phase==M0bPhase.Waiting && !s.Loop.Enabled) {
    GUI.enabled=m?.CanWrite==true&&r?.GameplayPaused==false&&r.Snapshot.Armed&&c.GameReadyCount==2;
    if(GUILayout.Button("Start round (3s prepare)"))m.TryDebug(M0bDebugOperation.Phase,0,(int)M0bPhase.Preparing);
    GUI.enabled=true;
   }
   if(_expanded) {
    _scroll=GUILayout.BeginScrollView(_scroll);
    GUILayout.Label("TEST tools / partial round loop, no auto win.");
    GUILayout.Label("Input: "+Charge.LastTransition);
    GUILayout.Label($"Holder slot {l.HolderSlot} / {l.HolderId}");
    GUILayout.Label($"Receiver slot {l.ReceiverSlot} / Auth {(l.ReceiverSlot>=0&&l.ReceiverSlot<2?s.Slot(l.ReceiverSlot).AuthenticationId.ToString():"none")}\nTurn {l.Turn} / transfers {l.Transfers} / preparer {l.ControlSlot}\nActive {l.ControlActive} / left {l.PreparationRemaining(game):F2}s");
    GUILayout.Label($"Free age {(b.Mode==M0dBallMode.Free?Math.Max(0,game-l.FreeSince):0):F2}s (pickup budget below)\nOutside {l.OutsideActive} {(l.OutsideActive?Math.Max(0,game-l.OutsideSince):0):F2}/{l.OutsideSeconds}s");
    GUILayout.Label($"Pickup started {l.PickupWindowStarted} / running {l.PickupTimerRunning}\nLeft {l.PickupRemaining(game):F2}/{l.PickupSeconds:F1}s / deadline {l.PickupDeadline:F3}\nFree does NOT collide with players.");
    GUILayout.Label($"Rest threshold {l.RetrievalStopSpeed:F2}m/s / wait {l.RetrievalWaitSeconds:F1}s\nPending {l.RetrievalWaiting} / left {l.RetrievalRemaining(b.SimulatedSeconds):F2}s");
    GUILayout.Label($"Recall {l.Recalls}: {l.RecallReason} / assigned side {l.AssignedSide}\nShot {b.ShotId} / hits {b.HitCount} / generation {b.ResetGeneration}");
    GUILayout.Label($"Speed {b.Velocity.magnitude:F2} / launch {b.LaunchSpeed:F2}\nFloor {b.HasTouchedFloor} / damage {b.CanDamage} / cutoff {b.DamageCutoffSpeed:F1}\nKind {(b.Mode==M0dBallMode.Held?"private":b.Kind.ToString())} / wall {b.WallBounces}");
    GUILayout.Label($"Writer {s.WriterAuthenticationId}\nRevision {s.Revision} / game {game:F2} / sim {b.SimulatedSeconds:F2}");
    GUI.enabled=engine?.Playable==true&&held&&motion.CanThrow&&DodgeDislodge.M3.M3Rules.Allows(s,slot);
    if(GUILayout.Button("TEST: throw LOW immediately (12)")){Charge.Cancel("DebugTool");engine.RequestThrow(motion.Aim,M0dShotKind.Low,0);}
    if(GUILayout.Button("TEST: throw HIGH full (22)")){Charge.Cancel("DebugTool");engine.RequestThrow(motion.Aim,M0dShotKind.High,DodgeDislodge.M4b.M4bRules.ChargeSeconds(s,slot));}
    GUI.enabled=engine?.Playable==true&&m.CanWrite;
    if(GUILayout.Button("TEST: Free to CURRENT receiver (keep HP)")){Charge.Cancel("DebugTool");engine.TestRecall();}
    if(GUILayout.Button("TEST: FREE on centerline")){Charge.Cancel("DebugTool");engine.TestRecall(center:true);}
    if(GUILayout.Button("TEST: outside region (1s recall)")){Charge.Cancel("DebugTool");engine.TestRecall(outside:true);}
    if(!s.Loop.Enabled && GUILayout.Button("TEST: next round (HP reset only)"))m.TryDebug(M0bDebugOperation.NextRound,0,0);
    if(!s.Loop.Enabled && GUILayout.Button("TEST: restore HP 3/3")){m.TryDebug(M0bDebugOperation.Hp,0,3);m.TryDebug(M0bDebugOperation.Hp,1,3);}
    GUI.enabled=true;GUILayout.Label("Reconnect TEST and Leave: open Esc room panel. TEST is not real network-loss evidence.");
    GUILayout.EndScrollView();
   }
   GUILayout.EndArea();
   if(ready&&l.ControlActive&&l.ControlDeadline-game<=l.WarningSeconds&&Camera.main!=null&&l.ControlSlot>=0) {
    var lease=r?.Ready==true?r.Snapshot:c.Recovery.CachedRecovery;
    var p=lease.Peer(l.ControlSlot).Motion.Feet+Vector3.up*2.3f;
    var screen=Camera.main.WorldToScreenPoint(p);
    GUI.Label(new Rect(screen.x-55,Screen.height-screen.y-24,110,30),$"BALL {Math.Max(0,l.ControlDeadline-game):F1}s",GUI.skin.box);
   }
  }
 }
}
