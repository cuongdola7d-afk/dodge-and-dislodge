using System;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEngine;
namespace DodgeDislodge.M2 {
 public static class M2BallRules {
  public static Vector3 SafePoint(int side,float width,float depth,float distance,float radius)
   =>new Vector3((side==0?-1:1)*Mathf.Clamp(distance,radius,Mathf.Max(radius,width-radius)),radius,Mathf.Clamp(0,-depth+radius,depth-radius));
  public static void Initialize(ref M0bMatchSnapshot m,M2BallSettings c,M0dBallSettings physics,int first,double now) {
   var b=m.Ball;var l=b.Loop;
   if(l.Enabled&&l.Round==m.Round)return;
   if(!l.Enabled) {
    l.FirstSide=first==0?0:1;l.PickupRange=c.PickupRange;l.ChargeSeconds=c.ChargeSeconds;
    l.MinimumSpeed=c.MinimumSpeed;l.MaximumSpeed=c.MaximumSpeed;l.ControlSeconds=c.ControlSeconds;l.PickupSeconds=c.PickupSeconds;
    l.OutsideSeconds=c.OutsideSeconds;l.SpawnDistance=c.SpawnDistance;l.WarningSeconds=c.WarningSeconds;
    l.RetrievalStopSpeed=c.RetrievalStopSpeed;l.RetrievalWaitSeconds=c.RetrievalWaitSeconds;
    l.BallRadius=physics.Radius;l.HalfWidth=physics.CourtHalfWidth;l.HalfDepth=physics.CourtHalfDepth;
    l.DangerEnabled=m.Arena.Enabled;l.SafeHalfWidth=m.Arena.HalfWidth;l.SafeHalfDepth=m.Arena.HalfDepth;l.DangerSeconds=m.Arena.FreeDangerSeconds;
   }
   l.Enabled=true;l.Round=m.Round;l.AssignedSide=(l.FirstSide+Math.Max(1,m.Round)-1)%2;l.ReceiverSlot=l.AssignedSide;
   l.HolderId=default;l.HolderSlot=-1;l.LastControllerSlot=-1;l.ControlSlot=-1;
   l.ControlActive=l.OutsideActive=l.DangerActive=false;l.DangerSince=0;l.FreeSince=now;l.ControlDeadline=l.OutsideSince=0;
   ResetPickupWindow(ref l);CancelRetrieval(ref l);l.Turn=1;l.Transfers=l.Possession=l.Recalls=0;l.RecallReason=M2RecallReason.None;
   b.Loop=l;b.ResetGeneration++;b.Mode=M0dBallMode.Free;b.Kind=M0dShotKind.None;
   b.CanDamage=false;b.FireActive=false;b.FireStillSince=0;b.HasTouchedFloor=false;b.Grounded=true;b.Velocity=default;
   b.Position=SafePoint(l.ReceiverSlot,l.HalfWidth,l.HalfDepth,l.SpawnDistance,physics.Radius);
   b.SimulatedSeconds=now;b.Gravity=physics.Gravity;b.PostFloorDrag=physics.FloorDrag;
   b.DamageCutoffSpeed=physics.DamageCutoffSpeed;b.FloorRestitution=physics.Restitution;b.WallRestitution=physics.WallRestitution;
   if(m.Phase==M0bPhase.Playing)SetPickupAvailability(ref b,now,PickupAvailable(b));
   m.Ball=b;
  }
  // +/-1mm is the centerline tolerance, never an invitation to race for possession.
  public static bool WrongReceiverSide(Vector3 p,M2LoopSnapshot l)
   =>l.ReceiverSlot==0?p.x>.001f:p.x<-.001f;
  public static bool CanPickup(M0bMatchSnapshot m,int slot,Vector3 feet) {
   var b=m.Ball;var l=b.Loop;
   return l.Enabled&&!m.GameplayPaused&&m.Phase==M0bPhase.Playing&&slot>=0&&slot<2&&slot==l.ReceiverSlot
    &&m.Slot(slot).Hp>0&&DodgeDislodge.M3.M3Rules.Allows(m,slot)&&m.Slot(slot).AuthenticationId.Length>0&&b.Mode==M0dBallMode.Free&&!b.CanDamage
    &&M0dBallRules.Finite(feet)&&PickupAvailable(b)&&(!l.PickupWindowStarted||l.PickupRemaining(b.SimulatedSeconds)>1e-7)
    &&Vector3.Distance(feet,b.Position)<=l.PickupRange;
  }
  public static bool Pickup(ref M0bMatchSnapshot m,int slot,Vector3 feet,ulong client,ulong seq,ulong shot,ulong gen,double now) {
   if(!m.Initialized||!m.Ball.Loop.Enabled||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   // Resolve deadlines before interpreting an input, including offline callers.
   Tick(ref m,null,now);
   var b=m.Ball;if(!M0dBallRules.RequestCurrent(b,shot,gen,slot,client,seq))return false;
   M0dBallRules.Remember(ref b,slot,client,seq);m.Ball=b;
   if(!CanPickup(m,slot,feet)||b.Loop.ControlActive)return false;
   var l=b.Loop;l.ControlActive=true;l.ControlSlot=slot;l.ControlDeadline=now+l.ControlSeconds;
   l.HolderSlot=slot;l.HolderId=m.Slot(slot).AuthenticationId;l.LastControllerSlot=slot;
   EndPickupWindow(ref l);CancelRetrieval(ref l);l.Possession++;l.DangerActive=false;l.DangerSince=0;l.FreeSince=0;l.OutsideActive=false;l.OutsideSince=0;
   b.Loop=l;b.ResetGeneration++;b.Mode=M0dBallMode.Held;b.Kind=M0dShotKind.None;b.FireActive=false;b.Velocity=default;b.CanDamage=false;
   b.SimulatedSeconds=now;m.Ball=b;return true;
  }
  public static Vector3 HeldPosition(M1MovementSnapshot motion,int slot,M2LoopSnapshot l,float radius,M0dBallSettings settings=null) {
   if(settings&&settings.UseCharacterGrip){
    var forward=Vector3.ProjectOnPlane(motion.Aim,Vector3.up).normalized;if(forward.sqrMagnitude<.001f)forward=Vector3.forward;
    float progress=Mathf.Clamp01(motion.Crouch.Progress),drop=settings.CharacterGripCrouchDrop*progress*progress*(3-2*progress);var offset=settings.CharacterGripOffset;
    // Held is not a flying collider. Clamping its centre against the court would push it
    // through the holder near a boundary. The player's existing movement limits still apply.
    return motion.Feet+Vector3.Cross(Vector3.up,forward)*offset.x+Vector3.up*(offset.y-drop)+forward*offset.z;
   }
   Vector3 p=motion.Feet+Vector3.up*(motion.Height*.55f)+motion.Aim*.55f;
   p.x=slot==0?Mathf.Clamp(p.x,-l.HalfWidth+radius,-radius):Mathf.Clamp(p.x,radius,l.HalfWidth-radius);
   p.z=Mathf.Clamp(p.z,-l.HalfDepth+radius,l.HalfDepth-radius);return p;
  }
  static void Transfer(ref M2LoopSnapshot l) {
   ResetPickupWindow(ref l);CancelRetrieval(ref l);l.ReceiverSlot=1-l.ReceiverSlot;l.Turn++;l.Transfers++;
   l.ControlActive=false;l.ControlSlot=-1;l.ControlDeadline=0;l.HolderSlot=-1;l.HolderId=default;
  }
  public static bool Throw(ref M0bMatchSnapshot m,M0dBallSettings physics,int slot,M1MovementSnapshot motion,Vector3 direction,
    M0dShotKind kind,float charge,ulong client,ulong seq,ulong shot,ulong gen,double now) {
   if(!m.Initialized||!m.Ball.Loop.Enabled||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   Tick(ref m,physics,now);var original=m.Ball;
   if(!M0dBallRules.RequestCurrent(original,shot,gen,slot,client,seq))return false;
   var consumed=original;M0dBallRules.Remember(ref consumed,slot,client,seq);m.Ball=consumed;
   var held=original.Loop;
   if(!DodgeDislodge.M3.M3Rules.Allows(m,slot)||!held.Enabled||original.Mode!=M0dBallMode.Held||held.HolderSlot!=slot||held.ReceiverSlot!=slot
    ||!held.ControlActive||held.ControlSlot!=slot||now>=held.ControlDeadline-1e-7
    ||!held.HolderId.Equals(m.Slot(slot).AuthenticationId)||!motion.CanThrow||!float.IsFinite(charge)
    ||!M1MovementRules.Valid(motion,m.RoomId.ToString(),m.Slot(slot).AuthenticationId.ToString(),motion.Epoch)
    ||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   var work=m;work.Ball=original;work.Ball.Mode=M0dBallMode.Absent;
   if(!M0dBallRules.Fire(ref work,physics,slot,motion.Feet,direction,kind,false,client,seq,shot,gen,now,motion.Crouch.Progress))return false;
   var b=work.Ball;var l=b.Loop;
   float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(m,slot);
   bool glove=m.Utilities.Enabled&&m.Utilities.Peer(slot).Glove;
   float boost=DodgeDislodge.M4b.M4bRules.ConsumeGlove(ref m,slot);
   b.GloveApplied=glove;b.ShotSpeedMultiplier=boost;b.AppliedChargeSeconds=full;
   b.LaunchSpeed=Mathf.Lerp(l.MinimumSpeed,l.MaximumSpeed,Mathf.Clamp01(charge/full))*boost;
   b.Velocity=(kind==M0dShotKind.High?b.Velocity.normalized:direction)*b.LaunchSpeed;b.FireActive=b.Velocity.magnitude>=physics.FireLaunchSpeed;b.ResetGeneration++;Transfer(ref l);l.FreeSince=0;b.Loop=l;
   TrackPath(ref b,original.Position,b.Position,now,now);
   m.Ball=b;return true;
  }
  public static void BecameFree(ref M0dBallSnapshot b) {if(b.Loop.Enabled)b.Loop.FreeSince=b.SimulatedSeconds;}
  public static bool Outside(Vector3 p,M2LoopSnapshot l)=>Mathf.Abs(p.x)>l.HalfWidth||Mathf.Abs(p.z)>l.HalfDepth||p.y<-.3f||p.y>10;
  public static void TrackPath(ref M0dBallSnapshot b,Vector3 from,Vector3 to,double start,double end) {
   if(!b.Loop.Enabled)return;var l=b.Loop;
   // Any physical displacement interrupts continuous rest. Free ignores capsules.
   if(l.RetrievalWaiting&&(to-from).sqrMagnitude>1e-12f)CancelRetrieval(ref l);
   // Receiver/turn never depend on crossing.
   float enter=0,exit=1;Vector3 d=to-from;
   bool intersects=Slab(from.x,d.x,-l.HalfWidth,l.HalfWidth,ref enter,ref exit)
     &&Slab(from.z,d.z,-l.HalfDepth,l.HalfDepth,ref enter,ref exit)
     &&Slab(from.y,d.y,-.3f,10,ref enter,ref exit);
   if(!Outside(to,l)){l.OutsideActive=false;l.OutsideSince=0;}
   else if(intersects&&exit>=enter&&exit>=0&&enter<=1){l.OutsideActive=true;l.OutsideSince=start+(end-start)*Mathf.Clamp01(exit);}
   else if(!l.OutsideActive){l.OutsideActive=true;l.OutsideSince=start;}
   b.Loop=l;TrackDangerPath(ref b,from,to,start,end);TrackPickupPath(ref b,from,to,start,end);
  }
  static bool SafeAvailable(Vector3 p,M2LoopSnapshot l)=>!l.DangerEnabled||M4c.M4cFloor.Rect(l.SafeHalfWidth,l.SafeHalfDepth,p);
  // Continuous floor interval; crossing safe space interrupts the old timer even if both endpoints are dangerous.
  static void TrackDangerPath(ref M0dBallSnapshot b,Vector3 from,Vector3 to,double start,double end){
   var l=b.Loop;
   if(!l.DangerEnabled||b.Mode!=M0dBallMode.Free||b.CanDamage||!b.Grounded||Outside(to,l)||SafeAvailable(to,l)){l.DangerActive=false;l.DangerSince=0;b.Loop=l;return;}
   float lo,hi;bool crossed=M4c.M4cFloor.Clip(l.SafeHalfWidth,l.SafeHalfDepth,from,to-from,1,out lo,out hi);
   if(!l.DangerActive||crossed){l.DangerActive=true;l.DangerSince=crossed?start+(end-start)*Mathf.Clamp01(hi):start;}
   b.Loop=l;
  }
  static float Radius(M0dBallSnapshot b,M0dBallSettings physics)
   =>physics!=null?physics.Radius:Mathf.Max(.001f,b.Loop.BallRadius);
  private static bool Slab(float p,float d,float min,float max,ref float enter,ref float exit) {
   if(Mathf.Abs(d)<1e-9f)return p>=min&&p<=max;
   float a=(min-p)/d,c=(max-p)/d;if(a>c){float t=a;a=c;c=t;}enter=Mathf.Max(enter,a);exit=Mathf.Min(exit,c);return enter<=exit;
  }
  public static double NextDeadline(M0dBallSnapshot b) {
   if(!b.Loop.Enabled)return double.PositiveInfinity;var l=b.Loop;
   double deadline=l.ControlActive?l.ControlDeadline:double.PositiveInfinity;
   if(l.DangerActive)deadline=Math.Min(deadline,l.DangerSince+l.DangerSeconds);
   if(l.OutsideActive)deadline=Math.Min(deadline,l.OutsideSince+l.OutsideSeconds);
   if(l.PickupTimerRunning)deadline=Math.Min(deadline,l.PickupDeadline);
   if(l.RetrievalWaiting)deadline=Math.Min(deadline,l.RetrievalDeadline);
   return deadline;
  }
  public static bool Tick(ref M0bMatchSnapshot m,M0dBallSettings physics,double now) {
   var b=m.Ball;var l=b.Loop;if(!l.Enabled||l.ReceiverSlot<0||l.ReceiverSlot>1||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   TrackPath(ref b,b.Position,b.Position,now,now);l=b.Loop;m.Ball=b;
   // Timeout/outside retrieval keeps priority and never waits for rest.
   if(l.ControlActive&&now>=l.ControlDeadline-1e-7)return Recall(ref m,physics,now,M2RecallReason.ControlExpired);
   if(l.OutsideActive&&now>=l.OutsideSince+l.OutsideSeconds-1e-7)return Recall(ref m,physics,now,M2RecallReason.OutsideExpired);
   if(l.DangerActive&&b.SimulatedSeconds>=l.DangerSince+l.DangerSeconds-1e-7)return Recall(ref m,physics,b.SimulatedSeconds,M2RecallReason.DangerZone);
   if(PickupExpired(l,now))return Recall(ref m,physics,now,M2RecallReason.PickupExpired);
   if(!StableForRetrieval(b,physics))CancelRetrieval(ref l);
   else {
    if(l.RetrievalWaiting&&((b.Position-l.RetrievalRestPosition).sqrMagnitude>1e-12f||b.Velocity.sqrMagnitude>1e-12f))
     CancelRetrieval(ref l);
    if(!l.RetrievalWaiting) {
     // Localized sleep: receiver-side Free always keeps its real rolling physics.
     b.Velocity=Vector3.zero;b.FireActive=false;l.RetrievalWaiting=true;
     l.RetrievalRestPosition=b.Position;l.RetrievalDeadline=b.SimulatedSeconds+l.RetrievalWaitSeconds;
    }
   }
   b.Loop=l;m.Ball=b;
   // Physical time must catch up; a newer input timestamp cannot finish this wait early.
   return l.RetrievalWaiting&&b.SimulatedSeconds>=l.RetrievalDeadline-1e-7
    &&Recall(ref m,physics,b.SimulatedSeconds,M2RecallReason.WrongReceiverSide);
  }
  public static bool Recall(ref M0bMatchSnapshot m,M0dBallSettings physics,double now,M2RecallReason reason) {
   var b=m.Ball;var l=b.Loop;
   if(!l.Enabled||l.ReceiverSlot<0||l.ReceiverSlot>1||m.GameplayPaused||m.Phase!=M0bPhase.Playing)return false;
   // Freeze the old budget at this physical placement time before changing availability.
   SetPickupAvailability(ref b,now,false);l=b.Loop;
   if(reason==M2RecallReason.PickupExpired) {
    if(!PickupExpired(m.Ball.Loop,now))return false;
    Transfer(ref l);
   }
   else if(reason==M2RecallReason.ControlExpired) {
    if(!l.ControlActive||now<l.ControlDeadline-1e-7)return false;
    Transfer(ref l); // preparation/pickup timeouts transfer; position-only retrieval never does
   }
   else if(reason==M2RecallReason.OutsideExpired) {
    if(!l.OutsideActive||now<l.OutsideSince+l.OutsideSeconds-1e-7)return false;
   }
   else if(reason==M2RecallReason.WrongReceiverSide) {
    if(!l.RetrievalWaiting||!StableForRetrieval(b,physics)
      ||b.Velocity.sqrMagnitude>1e-12f||(b.Position-l.RetrievalRestPosition).sqrMagnitude>1e-12f
      ||b.SimulatedSeconds<l.RetrievalDeadline-1e-7)return false;
    now=b.SimulatedSeconds;
   }
   else if(reason==M2RecallReason.DangerZone){if(!l.DangerActive||b.SimulatedSeconds<l.DangerSince+l.DangerSeconds-1e-7)return false;}
   else if(reason!=M2RecallReason.TestReset)return false;
   l.ControlActive=l.OutsideActive=l.DangerActive=false;l.DangerSince=0;l.ControlSlot=-1;l.HolderSlot=-1;l.HolderId=default;l.ControlDeadline=l.OutsideSince=0;
   CancelRetrieval(ref l);l.FreeSince=now;l.Recalls++;l.LastRecallAt=now;l.RecallReason=reason;
   float radius=Radius(b,physics);b.Loop=l;b.ResetGeneration++;b.Mode=M0dBallMode.Free;b.Kind=M0dShotKind.None;
   b.CanDamage=false;b.FireActive=false;b.Velocity=default;
   // Placement seam for future transfer presentation. No gameplay decision/timer belongs in animation.
   b.Position=m.Arena.Enabled?DodgeDislodge.M4c.M4cFloor.BallReturn(m.Arena,l.ReceiverSlot,l.SpawnDistance,radius):RetrievalDestination(l,radius);
   b.SimulatedSeconds=now;b.Grounded=true;b.HasTouchedFloor=false;
   SetPickupAvailability(ref b,now,PickupAvailable(b));m.Ball=b;return true;
  }
  // Availability is ball geometry/state, not the receiver's distance, stance, menu or focus.
  public static bool PickupAvailable(M0dBallSnapshot b) {
   var l=b.Loop;
   return l.Enabled&&b.Mode==M0dBallMode.Free&&!b.CanDamage&&!l.RetrievalWaiting
    &&M0dBallRules.Finite(b.Position)&&!Outside(b.Position,l)&&!WrongReceiverSide(b.Position,l);
  }
  static bool PickupExpired(M2LoopSnapshot l,double now)=>l.PickupWindowStarted
   &&(l.PickupTimerRunning?now>=l.PickupDeadline-1e-7:l.PickupRemainingSeconds<=1e-7);
  static void ResetPickupWindow(ref M2LoopSnapshot l) {
   l.PickupWindowStarted=l.PickupTimerRunning=false;l.PickupDeadline=0;l.PickupRemainingSeconds=l.PickupSeconds;
  }
  static void EndPickupWindow(ref M2LoopSnapshot l) {
   l.PickupWindowStarted=l.PickupTimerRunning=false;l.PickupDeadline=l.PickupRemainingSeconds=0;
  }
  static void SetPickupAvailability(ref M0dBallSnapshot b,double at,bool ready) {
   var l=b.Loop;if(!l.Enabled)return;
   if(ready) {
    if(!l.PickupWindowStarted){l.PickupWindowStarted=true;l.PickupRemainingSeconds=l.PickupSeconds;}
    if(!l.PickupTimerRunning){l.PickupDeadline=at+l.PickupRemainingSeconds;l.PickupTimerRunning=true;}
   }
   else if(l.PickupTimerRunning) {
    l.PickupRemainingSeconds=Math.Min(l.PickupRemainingSeconds,Math.Max(0,l.PickupDeadline-at));
    l.PickupTimerRunning=false;l.PickupDeadline=0;
   }
   b.Loop=l;
  }
  // Account for valid/invalid portions of the continuous swept path, including centerline crossings.
  static void TrackPickupPath(ref M0dBallSnapshot b,Vector3 from,Vector3 to,double start,double end) {
   var l=b.Loop;
   if(b.Mode!=M0dBallMode.Free||b.CanDamage||l.RetrievalWaiting){SetPickupAvailability(ref b,start,false);return;}
   if(b.Loop.FreeSince>end)return;
   if(start<b.Loop.FreeSince) {
    float fraction=(float)((b.Loop.FreeSince-start)/Math.Max(1e-12,end-start));
    from=Vector3.Lerp(from,to,Mathf.Clamp01(fraction));start=b.Loop.FreeSince;
   }
   float enter=0,exit=1;Vector3 d=to-from;
   bool valid=Slab(from.x,d.x,l.ReceiverSlot==0?-l.HalfWidth:-.001f,l.ReceiverSlot==0?.001f:l.HalfWidth,ref enter,ref exit)
    &&Slab(from.z,d.z,-l.HalfDepth,l.HalfDepth,ref enter,ref exit)&&Slab(from.y,d.y,-.3f,10,ref enter,ref exit)
    &&enter<=1&&exit>=0;
   bool begin=!Outside(from,l)&&!WrongReceiverSide(from,l);
   SetPickupAvailability(ref b,start,begin);
   if(valid) {
    double arrive=start+(end-start)*Mathf.Clamp01(enter);
    double depart=start+(end-start)*Mathf.Clamp01(exit);
    SetPickupAvailability(ref b,arrive,true);
    if(Outside(to,l)||WrongReceiverSide(to,l))SetPickupAvailability(ref b,depart,false);
   }
   else SetPickupAvailability(ref b,end,false);
  }
  public static Vector3 RetrievalDestination(M2LoopSnapshot l,float radius)
   =>SafePoint(l.ReceiverSlot,l.HalfWidth,l.HalfDepth,l.SpawnDistance,radius);
  public static bool StableForRetrieval(M0dBallSnapshot b,M0dBallSettings physics=null) {
   var l=b.Loop;
   return l.Enabled&&l.RetrievalStopSpeed>0&&l.RetrievalWaitSeconds>0
    &&b.Mode==M0dBallMode.Free&&!b.CanDamage&&b.Grounded
    &&Mathf.Abs(b.Position.y-Radius(b,physics))<=.001f
    &&!Outside(b.Position,l)&&WrongReceiverSide(b.Position,l)
    &&M0dBallRules.Finite(b.Velocity)&&b.Velocity.magnitude<=l.RetrievalStopSpeed;
  }
  static void CancelRetrieval(ref M2LoopSnapshot l) {
   l.RetrievalWaiting=false;l.RetrievalDeadline=0;l.RetrievalRestPosition=default;
  }
  // A swept contact interrupts rest before deadline evaluation at that contact.
  public static void DisturbRetrieval(ref M0dBallSnapshot b)=>CancelRetrieval(ref b.Loop);
  public static void Stop(ref M0dBallSnapshot b) {
   if(!b.Loop.Enabled)return;b.ResetGeneration++;b.CanDamage=false;b.FireActive=false;b.Mode=M0dBallMode.Free;
   EndPickupWindow(ref b.Loop);CancelRetrieval(ref b.Loop);b.Loop.HolderId=default;b.Loop.HolderSlot=-1;b.Loop.ControlSlot=-1;
   b.Loop.ControlActive=b.Loop.OutsideActive=b.Loop.DangerActive=false;b.Loop.DangerSince=0;b.Loop.ControlDeadline=0;
  }
 }
}
