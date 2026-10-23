using System;using System.Text;using UnityEngine;using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M2;using DodgeDislodge.M3;using DodgeDislodge.M0a;using DodgeDislodge.M0c;
namespace DodgeDislodge.M4b {
 // Keyboard interaction has no mouse hover/throw fence. No delayed or repeated F input.
 public static class M4bPickupInput {
 public static string Reason(bool ready,bool focused,bool menu,bool playable,bool control,bool body,bool preview)
 =>!focused?"FocusLost":!ready?"NoCurrentRoom":menu?"MenuOrTextInput":!playable?"NotPlayingOrRecovery":!control?"SessionNotControllable":!body?"BodyProtectedOrUnavailable":preview?"GluePreview":null;
 }
 public static class M4bPickupRules {
 public static bool Fresh(M0dBallSnapshot b,int slot,ulong client,ulong seq)=>slot>=0&&slot<2&&seq!=0&&((slot==0?b.LeftClient:b.RightClient)!=client||seq>(slot==0?b.LeftSequence:b.RightSequence));
 public static bool Resolve(ref M0bMatchSnapshot m,M0dBallSettings settings,int slot,M1MovementSnapshot motion,ulong client,ulong seq,ulong shot,ulong generation,double game,out string reason,out ulong item) {
 item=0;reason="NotPlaying";
 if(m.Phase!=M0bPhase.Playing||m.GameplayPaused||slot<0||slot>1)return false;
 if(!M3Rules.Allows(m,slot)){reason="BodyProtectedOrUnavailable";return false;}
 if(!Fresh(m.Ball,slot,client,seq)){reason="DuplicateOrOldRequest";return false;}
 M2BallRules.Tick(ref m,settings,game);
 bool current=M0dBallRules.RequestCurrent(m.Ball,shot,generation,slot,client,seq);
 if(current&&M2BallRules.Pickup(ref m,slot,motion.Feet,client,seq,shot,generation,game)) {
 m.Ball.Position=M2BallRules.HeldPosition(motion,slot,m.Ball.Loop,settings.Radius,settings);reason="PickedBall";return true;
 }
 // A ball timeout/shot is not a utility identity token. Both objects share ONE press ledger.
 M0dBallRules.Remember(ref m.Ball,slot,client,seq);
 reason=M4bRules.PickupReason(m,slot,motion.Feet,game,out int nearest);
 if(reason!=null)return false;
 item=m.Utilities.Drop(nearest).Item.Id;
 if(M4bRules.Pickup(ref m,slot,motion.Feet,game)){reason="PickedUtility";return true;}
 reason="UtilityChanged";item=0;return false;
 }
 }
 public static class M4bPickupTrace {
 static ulong next,request,revision,item;static string scope="",result="No F press in this round";static bool waitingSnapshot,visualsLogged;static double at;static int receiver;static string accepted="";
 public static ulong LatestRequest=>request;
 public static string LatestResult=>result;
 public static string Hud=>$"F #{request} @ {at:F1}s: {result}"+(result=="Waiting for authority"&&Time.realtimeSinceStartupAsDouble-at>3?" (no reply yet; press not retried)":"");
 public static void Visuals(M0bMatchSnapshot s,ulong epoch){
 if(visualsLogged||request==0||accepted!="PickedUtility"||Scope(s,epoch)!=scope||OnFloor(s,item))return;
 var p=s.Utilities.Peer(receiver);if(p.Q.Id!=item&&p.E.Id!=item)return;
 visualsLogged=true;Log(request,"CLIENT-RENDER",s,receiver,epoch,$"item={item} inventory visible / floor renderer removed");
 }
 public static string Scope(M0bMatchSnapshot s,ulong epoch)=>s.Initialized?$"{s.RoomId}/{s.Loop.MatchGeneration}/{s.Round}/{epoch}":"";
 public static void Observe(M0bMatchSnapshot s,ulong epoch) {
 string current=Scope(s,epoch);
 if(current!=scope){scope=current;request=0;waitingSnapshot=false;visualsLogged=false;accepted="";result="No F press in this round";at=Time.realtimeSinceStartupAsDouble;}
 if(!waitingSnapshot||s.Revision<revision)return;
 bool visible=accepted=="PickedUtility"?(s.Utilities.Peer(receiver).Q.Id==item||s.Utilities.Peer(receiver).E.Id==item)&&!OnFloor(s,item):s.Ball.Mode==M0dBallMode.Held&&s.Ball.Loop.HolderSlot==receiver;
 if(!visible)return;
 waitingSnapshot=false;result=accepted+" / snapshot confirmed";at=Time.realtimeSinceStartupAsDouble;Log(request,"CLIENT-SNAPSHOT",s,receiver,epoch,result);
 }
 static bool OnFloor(M0bMatchSnapshot s,ulong id){for(int i=0;i<M4bSnapshot.DropCapacity;i++)if(s.Utilities.Drop(i).Item.Id==id)return true;return false;}
 public static ulong Press(M0bMatchSnapshot s,int slot,ulong epoch,string blocked,string source="keyboard") {
 Observe(s,epoch);request=++next;at=Time.realtimeSinceStartupAsDouble;waitingSnapshot=false;visualsLogged=false;accepted="";result=blocked==null?"Waiting for authority":"Input blocked: "+blocked;Log(request,"PRESS",s,slot,epoch,$"source={source} {result}");return request;
 }
 public static void Reply(ulong ticket,M0bMatchSnapshot s,int slot,ulong epoch,string reason,ulong acceptedItem,ulong committedRevision) {
 if(ticket!=request)return;at=Time.realtimeSinceStartupAsDouble;
 bool ok=reason=="PickedBall"||reason=="PickedUtility";
 result=ok?reason+" / waiting snapshot":"Authority rejected: "+reason;
 waitingSnapshot=ok;accepted=reason;item=acceptedItem;revision=committedRevision;receiver=slot;
 Log(ticket,"CLIENT-RESULT",s,slot,epoch,$"{result} item={item} committedRevision={revision}");Observe(s,epoch);
 }
 public static void LocalFailure(ulong ticket,string reason){if(ticket!=request)return;result="Input blocked: "+reason;at=Time.realtimeSinceStartupAsDouble;}
 public static void Log(ulong ticket,string stage,M0bMatchSnapshot s,int slot,ulong epoch,string detail) {
 var b=s.Bodies.Body(slot);var u=s.Utilities.Peer(slot);
 var controller=M0aSessionController.Instance;var match=M0bMatchState.FindFor(controller?.Netcode);
 double game=s.MatchSeconds;
 if(match?.Ready==true&&match.Snapshot.RoomId.Equals(s.RoomId))game=s.MatchElapsed(Math.Min(match.ClockNow,match.GetComponent<M0cRecoveryState>()?.PredictedPauseAt??double.PositiveInfinity));
 Debug.Log($"[M4b F] utc={DateTime.UtcNow:O} t={Time.realtimeSinceStartupAsDouble:F3} id={ticket} stage={stage} slot={slot} match={s.Loop.MatchGeneration} round={s.Round} epoch={epoch} body={b.Generation}/{b.InputGeneration} phase={s.Phase}/{b.Phase} protected={b.Protected} bodyControllable={M3Rules.Allows(s,slot)} localSessionControl={controller?.CanControl} focus={Application.isFocused} protectionLeft={Math.Max(0,b.Deadline-game):F3} game={game:F3} Q={u.Q.Kind}:{u.Q.Id} E={u.E.Kind}:{u.E.Id} glove={u.Glove} healing={u.Healing} ball={s.Ball.Mode}/{s.Ball.ResetGeneration} receiver={s.Ball.Loop.ReceiverSlot} revision={s.Revision} {detail}");
 }
 public static string World(M0bMatchSnapshot s,Vector3 feet,double game) {
 var text=new StringBuilder($"feet={feet:F3}");
 for(int i=0;i<M4bSnapshot.DropCapacity;i++){var d=s.Utilities.Drop(i);if(d.Item.Exists)text.Append($" item={d.Item.Id}:{d.Item.Kind} side={d.Side} pos={d.Position:F3} distance={Vector3.Distance(feet,d.Position):F3} lifetime={Math.Max(0,d.ExpiresAt-game):F3} floor={M4bRules.Floor(s.Utilities,d.Position,d.Side)}");}
 return text.ToString();
 }
 }
}
