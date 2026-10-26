using System;using UnityEngine;using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M3;using Unity.Collections;
namespace DodgeDislodge.M4b {
 // Pure authority decisions. No item/body NetworkObjects and no timer callbacks.
 public static class M4bRules {
 public static bool Playing(M0bMatchSnapshot m)=>m.Utilities.Enabled&&m.Utilities.Round==m.Round&&m.Utilities.MatchGeneration==m.Loop.MatchGeneration&&m.Phase==M0bPhase.Playing&&!m.GameplayPaused&&!m.Loop.Sealed;
 public static void Reset(ref M4bSnapshot u,int round,ulong match,double game,M4bParameters parameters){
 var old=u;u=new M4bSnapshot{Enabled=true,Round=round,MatchGeneration=match,Parameters=parameters,NextId=old.NextId,NextSpawnAt=game+parameters.SpawnSeconds};
 u.Left.Client=old.Left.Client;u.Left.Sequence=old.Left.Sequence;u.Right.Client=old.Right.Client;u.Right.Sequence=old.Right.Sequence;
 }
 public static void ClearGlue(ref M4bPeer p){p.GlueAiming=false;p.GlueItem=p.GlueBody=0;p.GlueCell=-1;}
 public static void ClearHeal(ref M4bPeer p){p.Healing=false;p.HealCell=-1;p.HealItem=0;p.HealBody=0;p.HealDeadline=0;}
 public static void End(ref M4bSnapshot u){if(!u.Enabled)return;var a=u.Left;var b=u.Right;a.Q=a.E=default;b.Q=b.E=default;a.Glove=b.Glove=false;a.HealStopId=b.HealStopId=0;a.HealStopMotion=b.HealStopMotion=default;ClearHeal(ref a);ClearHeal(ref b);ClearGlue(ref a);ClearGlue(ref b);a.Charging=b.Charging=false;a.LastReason=b.LastReason=new FixedString64Bytes("Round/Match ended");u.Left=a;u.Right=b;for(int i=0;i<M4bSnapshot.DropCapacity;i++)u.SetDrop(i,default);for(int i=0;i<16;i++)u.SetZone(i,default);}
 public static void Pause(ref M4bSnapshot u){u.Left.Charging=u.Right.Charging=false;ClearGlue(ref u.Left);ClearGlue(ref u.Right);}
 public static bool Current(M0bMatchSnapshot m,string room,ulong match,int round,ulong body,ulong input,int slot)=>Playing(m)&&m.RoomId.ToString()==room&&m.Loop.MatchGeneration==match&&m.Round==round&&slot>=0&&slot<2&&M3Rules.InputCurrent(m,slot,body,input)&&M3Rules.Allows(m,slot);
 public static bool Remember(ref M4bSnapshot u,int slot,ulong client,ulong seq){
 var p=u.Peer(slot);if(seq==0||p.Client==client&&seq<=p.Sequence)return false;p.Client=client;p.Sequence=seq;u.SetPeer(slot,p);return true;
 }
 public static bool Floor(M4bSnapshot u,Vector3 p,int side,float inset=0)=>M0dBallRules.Finite(p)&&side>=0&&side<2&&Mathf.Abs(p.y)<=.01f&&DodgeDislodge.M4c.M4cFloor.Rect(u.Parameters.HalfWidth,u.Parameters.HalfDepth,p,inset)&&(side==0?p.x<=-inset:p.x>=inset);
 public static bool Clear(M0bMatchSnapshot m,Vector3 p,int side){
 var u=m.Utilities;if(!Floor(u,p,side,Mathf.Max(.01f,u.Parameters.Inset)))return false;
 for(int i=0;i<2;i++){var b=m.Bodies.Body(i);if(b.Phase==M3Phase.Playing&&new Vector2(p.x-b.Motion.Feet.x,p.z-b.Motion.Feet.z).magnitude<u.Parameters.ItemRadius+b.Motion.Radius+.2f)return false;}
 for(int slot=0;slot<2;slot++){var b=m.Bodies.Body(slot);if(b.Enabled&&b.Protected&&b.Phase!=M3Phase.Stopped)for(int i=0;i<6;i++)if(Vector3.Distance(b.Bone(i).Position,p+Vector3.up*.25f)<.65f)return false;}
 for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=u.Drop(i);if(d.Item.Exists&&(d.Position-p).magnitude<2*u.Parameters.ItemRadius+.2f)return false;}
 if(m.Ball.Mode!=M0dBallMode.Absent&&(m.Ball.Position-(p+Vector3.up*.25f)).magnitude<u.Parameters.ItemRadius+m.Ball.Loop.BallRadius+.15f)return false;
 return true;
 }
 public static bool Grant(ref M4bSnapshot u,int slot,M4bKind kind){
 if(kind<M4bKind.Glove||kind>M4bKind.Heal)return false;var p=u.Peer(slot);int cell=!p.Q.Exists?0:!p.E.Exists?1:-1;if(cell<0)return false;
 p.Set(cell,new M4bItem{Id=++u.NextId,Kind=kind,DropRemaining=u.Parameters.DroppedLifetime});p.LastReason=new FixedString64Bytes("TEST grant (fixture)");u.SetPeer(slot,p);return true;
 }
 public static bool Spawn(ref M0bMatchSnapshot m,int side,M4bKind kind,Vector3 point,double at){
 var u=m.Utilities;if(u.Count(side)>=M4bSnapshot.SideCapacity||kind<M4bKind.Glove||kind>M4bKind.Heal||!Clear(m,point,side))return false;
 for(int i=side*M4bSnapshot.SideCapacity;i<(side+1)*M4bSnapshot.SideCapacity;i++)if(!u.Drop(i).Item.Exists){u.SetDrop(i,new M4bDrop{Item=new M4bItem{Id=++u.NextId,Kind=kind,DropRemaining=u.Parameters.Lifetime},Side=side,Position=point,ExpiresAt=at+u.Parameters.Lifetime});m.Utilities=u;return true;}return false;
 }
 static void Expire(ref M4bSnapshot u,double at){for(int i=0;i<M4bSnapshot.DropCapacity;i++)if(u.Drop(i).Item.Exists&&u.Drop(i).ExpiresAt<=at+1e-7)u.SetDrop(i,default);for(int i=0;i<16;i++)if(u.Zone(i).Id!=0&&u.Zone(i).ExpiresAt<=at+1e-7)u.SetZone(i,default);}
 // Each wave is acknowledged in the snapshot even if a side is capped or has no legal location.
 public static void Tick(ref M0bMatchSnapshot m,double game,Func<int,M4bKind> kind,Func<int,Vector3> location,Func<Vector3,bool> physicalFloor,M1MovementSnapshot left,M1MovementSnapshot right){
 if(!Playing(m))return;
 var u=m.Utilities;
 // Expire before each due wave, then again at the current time; bounded catch-up.
 int steps=0;
 while(u.NextSpawnAt<=game+1e-7&&steps++<64){
 double at=u.NextSpawnAt;Expire(ref u,at);u.Wave++;u.NextSpawnAt+=u.Parameters.SpawnSeconds;m.Utilities=u;
 for(int side=0;side<2;side++){
 if(m.Utilities.Count(side)>=M4bSnapshot.SideCapacity)continue;bool spawned=false;var type=kind(side);
 for(int j=0;j<u.Parameters.Attempts;j++){var p=location(side);if(Clear(m,p,side)&&(physicalFloor==null||physicalFloor(p))){spawned=Spawn(ref m,side,type,p,at);break;}}
 if(!spawned)m.Utilities.Skipped++;
 }u=m.Utilities;
 }
 if(u.NextSpawnAt<=game){ulong skip=(ulong)Math.Floor((game-u.NextSpawnAt)/u.Parameters.SpawnSeconds)+1;u.Wave+=skip;u.Skipped+=skip*2;u.NextSpawnAt+=skip*u.Parameters.SpawnSeconds;}
 Expire(ref u,game);
 for(int slot=0;slot<2;slot++){
 var p=u.Peer(slot);var motion=slot==0?left:right;
 if(p.GlueAiming&&(!M3Rules.Allows(m,slot)||p.GlueBody!=m.Bodies.Body(slot).Generation||p.Item(p.GlueCell).Id!=p.GlueItem))ClearGlue(ref p);
 if(!M3Rules.Allows(m,slot)){if(p.Healing||p.Charging)p.LastReason=new FixedString64Bytes("Action cancelled: body unavailable");ClearHeal(ref p);p.Charging=false;}
 else if(p.Healing&&((!Stationary(motion)||!DodgeDislodge.M4c.M4cFloor.Support(m.Arena,motion.Feet))||p.HealBody!=m.Bodies.Body(slot).Generation||p.Item(p.HealCell).Id!=p.HealItem)){ClearHeal(ref p);p.LastReason=new FixedString64Bytes("Heal cancelled: movement/body/item");}
 u.SetPeer(slot,p);
 }
 // Reserve a zone slot on acceptance, but activate only after the shared flight.
 // Release samples the authority motion once; subsequent movement/hits cannot steer it.
 for(int i=0;i<16;i++){var z=u.Zone(i);if(z.Id==0||z.Released||game<z.ReleaseAt)continue;
 var motion=z.Placer==0?left:right;
 if(motion.Enabled&&motion.BodyGeneration==z.Body){z.Start=M4bGlueTrajectory.Start(motion,u.Peer(z.Placer).Glove);z.Aim=motion.Aim;M4bGlueTrajectory.Configure(ref z,u.Parameters);}
 z.Released=true;u.SetZone(i,z);
 }
 m.Utilities=u;
 }
 public static string PickupReason(M0bMatchSnapshot m,int slot,Vector3 feet,double game,out int nearest){
 nearest=-1;if(!Playing(m))return "UtilitiesNotPlaying";
 if(!M3Rules.Allows(m,slot))return "BodyProtectedOrUnavailable";
 var u=m.Utilities;var p=u.Peer(slot);if(p.Q.Exists&&p.E.Exists)return "InventoryFull";
 float distance=u.Parameters.PickupRange;bool own=false,live=false,floor=false;
 for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=u.Drop(i);if(!d.Item.Exists||d.Side!=slot)continue;own=true;if(d.ExpiresAt<=game)continue;live=true;if(!Floor(u,d.Position,slot))continue;floor=true;float dist=Vector3.Distance(feet,d.Position);if(dist<=distance){distance=dist;nearest=i;}}
 return nearest>=0?null:!own?"NoOwnUtility":!live?"UtilityExpired":!floor?"UtilityNotOnOwnFloor":"UtilityOutOfRange";
 }
 public static bool Pickup(ref M0bMatchSnapshot m,int slot,Vector3 feet,double game){
 if(!Playing(m)||!M3Rules.Allows(m,slot))return false;
 var u=m.Utilities;var p=u.Peer(slot);int cell=!p.Q.Exists?0:!p.E.Exists?1:-1;if(cell<0){p.LastReason=new FixedString64Bytes("Inventory full");u.SetPeer(slot,p);m.Utilities=u;return false;}
 if(PickupReason(m,slot,feet,game,out int nearest)!=null)return false;var picked=u.Drop(nearest);var item=picked.Item;item.DropRemaining=Math.Max(0,picked.ExpiresAt-game);p.Set(cell,item);u.SetDrop(nearest,default);p.LastReason=new FixedString64Bytes("Picked utility");u.SetPeer(slot,p);m.Utilities=u;return true;
 }
 public static bool HealEligible(M1MovementSnapshot s)=>s.Enabled&&s.Grounded&&!s.Jumping&&!s.Dashing;
 public static M1MovementSnapshot Stop(M1MovementSnapshot motion,ulong id){motion.Velocity=Vector3.zero;motion.Sprinting=false;motion.UtilityStopId=id;return motion;}
 // Authority collision/action queries use the accepted stop until the owner acknowledges it.
 public static M1MovementSnapshot AuthorityMotion(M0bMatchSnapshot m,int slot,M1MovementSnapshot live){
 if(!m.Utilities.Enabled||slot<0)return live;var p=m.Utilities.Peer(slot);
 if(p.HealStopId==0||p.HealStopMotion.BodyGeneration!=live.BodyGeneration)return live;
 if(live.UtilityStopId==p.HealStopId&&(!p.Healing||Stationary(live)&&Vector3.Distance(live.Feet,p.HealStopMotion.Feet)<.001f))return live;
 var stopped=p.HealStopMotion;stopped.Epoch=live.Epoch;return stopped;
 }
 public static bool DropItem(ref M0bMatchSnapshot m,int slot,int cell,ulong itemId,M1MovementSnapshot motion,double game,Func<Vector3,bool> floor=null){
 if(!Playing(m)||!M3Rules.Allows(m,slot)||!motion.Enabled||cell<0||cell>1)return false;
 var u=m.Utilities;Expire(ref u,game);var p=u.Peer(slot);var item=p.Item(cell);string reason;
 if(!item.Exists||item.Id!=itemId)reason="Item token expired";
 else if(u.Count(slot)>=M4bSnapshot.SideCapacity)reason="Drop rejected: own floor full (3)";
 else {
 Vector3 aim=motion.Aim;aim.y=0;aim=aim.sqrMagnitude>.001f?aim.normalized:Vector3.forward;
 var wanted=motion.Feet+aim;wanted.y=0;bool found=false;Vector3 at=default;
 float inset=Mathf.Max(.01f,u.Parameters.Inset);
 for(int n=0;n<u.Parameters.Attempts;n++){
 var candidate=wanted;
 if(n>0){float angle=(n-1)*2.399963f;float r=.35f*Mathf.Sqrt(n);candidate+=new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);}
 candidate.x=Mathf.Clamp(candidate.x,slot==0?-u.Parameters.HalfWidth+inset:inset,slot==0?-inset:u.Parameters.HalfWidth-inset);
 candidate.z=Mathf.Clamp(candidate.z,-u.Parameters.HalfDepth+inset,u.Parameters.HalfDepth-inset);
 m.Utilities=u;if(!Clear(m,candidate,slot)||(floor!=null&&!floor(candidate)))continue;found=true;at=candidate;break;
 }
 if(!found)reason="Drop rejected: no valid own floor";
 else {
 if(!item.DropBudgetStarted){item.DropBudgetStarted=true;item.DropRemaining=Math.Min(item.DropRemaining,u.Parameters.DroppedLifetime);}
 if(item.DropRemaining<=0)reason="Drop lifetime exhausted";
 else {
 int free=-1;for(int i=slot*M4bSnapshot.SideCapacity;i<(slot+1)*M4bSnapshot.SideCapacity;i++)if(!u.Drop(i).Item.Exists){free=i;break;}
 if(free<0)reason="Drop rejected: own floor full (3)";
 else {
 u.SetDrop(free,new M4bDrop{Item=item,Side=slot,Position=at,ExpiresAt=game+item.DropRemaining});
 if(p.Healing&&p.HealItem==item.Id)ClearHeal(ref p);p.Set(cell,default);p.LastReason=new FixedString64Bytes("Dropped item");
 u.SetPeer(slot,p);m.Utilities=u;return true;
 }
 }
 }
 }
 p.LastReason=new FixedString64Bytes(reason);u.SetPeer(slot,p);m.Utilities=u;return false;
 }
 public static bool Stationary(M1MovementSnapshot s)=>s.Enabled&&s.Grounded&&!s.Jumping&&!s.Dashing&&!s.Sprinting&&new Vector2(s.Velocity.x,s.Velocity.z).sqrMagnitude<.0004f;
 public static bool Action(ref M0bMatchSnapshot m,int slot,int cell,ulong itemId,M4bAction action,Vector3 center,M1MovementSnapshot motion,double game,Func<Vector3,bool> floor=null){
 if(!Playing(m)||!M3Rules.Allows(m,slot)||cell<0||cell>1||action<M4bAction.Use||action>M4bAction.CancelGlue)return false;
 if(action==M4bAction.Drop)return DropItem(ref m,slot,cell,itemId,motion,game,floor);
 var u=m.Utilities;var p=u.Peer(slot);bool accepted=false;string reason="Rejected";
 if(action==M4bAction.CancelGlue){ClearGlue(ref p);reason="Glue aim cancelled";accepted=true;}
 else if(action==M4bAction.AimGlue){var selected=p.Item(cell);if(selected.Kind==M4bKind.Glue&&selected.Id==itemId){ClearHeal(ref p);p.Charging=false;p.GlueAiming=true;p.GlueBody=m.Bodies.Body(slot).Generation;p.GlueItem=itemId;p.GlueCell=cell;reason="Glue aiming";accepted=true;}else reason="Glue aim item expired";}
 else if(action==M4bAction.CancelHeal){ClearHeal(ref p);reason="Heal cancelled by input";accepted=true;}
 else if(action==M4bAction.ChargeStart){ClearGlue(ref p);ClearHeal(ref p);p.Charging=true;reason="Charge started";accepted=true;}
 else if(action==M4bAction.ChargeStop){p.Charging=false;reason="Charge stopped";accepted=true;}
 else {
 var item=p.Item(cell);if(item.Exists&&item.Id==itemId&&action==M4bAction.Use&&p.Healing&&(cell!=p.HealCell||item.Kind!=M4bKind.Heal))ClearHeal(ref p);
 if(!item.Exists||item.Id!=itemId)reason="Item token expired";
 else if(action==M4bAction.PlaceGlue){
 if(item.Kind!=M4bKind.Glue||!Floor(u,center,1-slot)||(floor!=null&&!floor(center)))reason="Invalid opponent floor";
 else {int free=-1;for(int i=0;i<16;i++)if(u.Zone(i).Id==0){free=i;break;}if(free<0)reason="Glue region cap";else{ClearHeal(ref p);ClearGlue(ref p);p.Charging=false;p.Set(cell,default);var projectile=new M4bZone{Id=++u.NextId,Placer=slot,Body=motion.BodyGeneration,Center=center,Aim=motion.Aim,Start=M4bGlueTrajectory.Start(motion,p.Glove),ReleaseAt=game+Mathf.Max(0,u.Parameters.GlueReleaseDelay)};M4bGlueTrajectory.Configure(ref projectile,u.Parameters);u.SetZone(free,projectile);reason="Glue throw accepted";accepted=true;}}
 }
 else if(item.Kind==M4bKind.Glove){
 if(p.Charging)reason="Glove rejected while charging";else if(p.Glove)reason="Glove already pending";else{ClearHeal(ref p);p.Glove=true;p.Set(cell,default);reason="Glove queued for next accepted throw";accepted=true;}
 }
 else if(item.Kind==M4bKind.Heal){
 if(m.Slot(slot).Hp>=M0bMatchRules.MaximumHp)reason="HP full";else if(!HealEligible(motion)||!DodgeDislodge.M4c.M4cFloor.Support(m.Arena,motion.Feet))reason="Heal requires grounded, no jump/dash";
 else if(p.Healing)reason="Heal already active";
 else {ClearGlue(ref p);p.Charging=false;p.Healing=true;p.HealCell=cell;p.HealItem=itemId;p.HealBody=m.Bodies.Body(slot).Generation;p.HealDeadline=game+u.Parameters.HealSeconds;p.HealStopId=++u.NextId;p.HealStopMotion=Stop(motion,p.HealStopId);var body=m.Bodies.Body(slot);body.Motion=p.HealStopMotion;m.Bodies.Set(slot,body);reason="Heal started: movement stopped";accepted=true;}
 }else reason="Select glue locally then confirm";
 }
 p.LastReason=new FixedString64Bytes(reason);u.SetPeer(slot,p);m.Utilities=u;return accepted;
 }
 public static void Heal(ref M0bMatchSnapshot m,double game,M1MovementSnapshot left,M1MovementSnapshot right){
 if(!Playing(m)||m.Left.Hp<=0||m.Right.Hp<=0)return;var u=m.Utilities;
 for(int slot=0;slot<2;slot++){var p=u.Peer(slot);if(!p.Healing)continue;var motion=slot==0?left:right;
 if(!M3Rules.Allows(m,slot)||(!Stationary(motion)||!DodgeDislodge.M4c.M4cFloor.Support(m.Arena,motion.Feet))||p.HealBody!=m.Bodies.Body(slot).Generation||p.Item(p.HealCell).Id!=p.HealItem){ClearHeal(ref p);p.LastReason=new FixedString64Bytes("Heal cancelled before completion");}
 else if(game>=p.HealDeadline-1e-7){int completedCell=p.HealCell;ClearHeal(ref p);if(m.Slot(slot).Hp<M0bMatchRules.MaximumHp){if(slot==0)m.Left.Hp++;else m.Right.Hp++;p.Set(completedCell,default);p.LastReason=new FixedString64Bytes("Heal completed: +1 HP");}else p.LastReason=new FixedString64Bytes("Heal stopped: HP full");}
 u.SetPeer(slot,p);
 }m.Utilities=u;
 }
 public static float ChargeSeconds(M0bMatchSnapshot m,int slot)=>m.Utilities.Enabled&&slot>=0&&m.Utilities.Peer(slot).Glove?m.Utilities.Parameters.GloveCharge:m.Ball.Loop.ChargeSeconds;
 public static float ConsumeGlove(ref M0bMatchSnapshot m,int slot){
 if(!m.Utilities.Enabled)return 1;var p=m.Utilities.Peer(slot);float scale=p.Glove?m.Utilities.Parameters.GloveMultiplier:1;
 p.Glove=false;ClearHeal(ref p);p.Charging=false;p.LastReason=new FixedString64Bytes(scale>1?"Glove consumed on accepted shot":"Throw accepted");m.Utilities.SetPeer(slot,p);return scale;
 }
 public static bool JumpLocked(M4bSnapshot u,M1MovementSnapshot motion,double game)=>motion.Grounded&&InGlue(u,motion.Feet,game);
 public static bool JumpAllowed(M0bMatchSnapshot m,int slot,M1MovementSnapshot motion,double game)=>Playing(m)&&M3Rules.Allows(m,slot)&&motion.Enabled&&DodgeDislodge.M4c.M4cFloor.Support(m.Arena,motion.Feet)&&motion.Grounded&&!motion.Jumping&&!motion.Dashing&&!JumpLocked(m.Utilities,motion,game);
 public static bool InGlue(M4bSnapshot u,Vector3 feet,double game){
 if(!u.Enabled||Mathf.Abs(feet.y)>.03f)return false;
 for(int i=0;i<16;i++){var z=u.Zone(i);if(z.Active(game)&&Floor(u,new Vector3(feet.x,0,feet.z),feet.x<0?0:1)&&new Vector2(feet.x-z.Center.x,feet.z-z.Center.z).sqrMagnitude<=u.Parameters.GlueRadius*u.Parameters.GlueRadius)return true;}return false;
 }
 // Exact segment-circle entry, catches a full dash passing through a region in one step.
 public static float GlueEntry(M4bSnapshot u,Vector3 from,Vector3 to,double game){
 if(!u.Enabled||Mathf.Abs(from.y)>.03f)return 1;float earliest=1;Vector2 a=new Vector2(from.x,from.z),d=new Vector2(to.x-from.x,to.z-from.z);float dd=d.sqrMagnitude;
 if(!DodgeDislodge.M4c.M4cFloor.Clip(u.Parameters.HalfWidth,u.Parameters.HalfDepth,from,to-from,1,out float floorLo,out float floorHi))return 1;
 for(int i=0;i<16;i++){var z=u.Zone(i);if(!z.Active(game))continue;Vector2 q=a-new Vector2(z.Center.x,z.Center.z);float c=q.sqrMagnitude-u.Parameters.GlueRadius*u.Parameters.GlueRadius;if(c<=0&&floorLo==0)return 0;if(dd<1e-12f)continue;float b=Vector2.Dot(q,d),disc=b*b-dd*c;if(disc<0)continue;float t=Mathf.Max(floorLo,(-b-Mathf.Sqrt(disc))/dd),exit=(-b+Mathf.Sqrt(disc))/dd;if(t>=0&&t<earliest&&t<=floorHi&&t<=exit)earliest=t;}return earliest;
 }
 public static Vector3 Walk(M4bSnapshot u,Vector3 from,Vector3 displacement,double game,bool grounded){
 if(!grounded||!u.Enabled)return from+displacement;
 // Integrate normal/slow travel over the union of circles; overlaps never stack.
 float length=displacement.magnitude;if(length<1e-8f)return from;var dir=displacement/length;
 if(!DodgeDislodge.M4c.M4cFloor.Clip(u.Parameters.HalfWidth,u.Parameters.HalfDepth,from,dir,length,out float floorLo,out float floorHi))return from+displacement;
 var intervals=new System.Collections.Generic.List<Vector2>();Vector2 a=new Vector2(from.x,from.z),v=new Vector2(dir.x,dir.z);
 for(int i=0;i<16;i++){var z=u.Zone(i);if(!z.Active(game))continue;Vector2 q=a-new Vector2(z.Center.x,z.Center.z);float b=Vector2.Dot(q,v),disc=b*b-(q.sqrMagnitude-u.Parameters.GlueRadius*u.Parameters.GlueRadius);if(disc<0)continue;float lo=Mathf.Max(floorLo,-b-Mathf.Sqrt(disc)),hi=Mathf.Min(floorHi,-b+Mathf.Sqrt(disc));if(hi>lo)intervals.Add(new Vector2(lo,hi));}
 intervals.Sort((a1,b1)=>a1.x.CompareTo(b1.x));float at=0,budget=length,coveredEnd=0;
 foreach(var iv in intervals){float lo=Mathf.Max(coveredEnd,iv.x),hi=iv.y;if(hi<=lo)continue;float gap=lo-at;if(budget<=gap)return from+dir*(at+budget);budget-=gap;at=lo;float cost=(hi-lo)/u.Parameters.GlueSlow;if(budget<=cost)return from+dir*(at+budget*u.Parameters.GlueSlow);budget-=cost;at=hi;coveredEnd=hi;}
 return from+dir*(at+budget);
 }
 }
}
