using UnityEngine;using DodgeDislodge.M0b;using DodgeDislodge.M1;using DodgeDislodge.M3;using DodgeDislodge.M4b;
namespace DodgeDislodge.M4c {
 public static class M4cRules {
 public static void Reset(ref M0bMatchSnapshot m){
 if(!m.Arena.Enabled)return;var a=m.Arena;a.Stage=0;a.Round=m.Round;a.MatchGeneration=m.Loop.MatchGeneration;a.HalfWidth=a.InitialWidth;a.HalfDepth=a.InitialDepth;a.Clock=0;a.NextAt=a.FirstAt;a.Warning=false;a.LeftOut=a.RightOut=M4cOutReason.None;a.LeftDamageAt=a.RightDamageAt=0;a.LeftDamageCount=a.RightDamageCount=0;m.Arena=a;
 if(m.Utilities.Enabled){m.Utilities.Parameters.HalfWidth=a.HalfWidth;m.Utilities.Parameters.HalfDepth=a.HalfDepth;}
 }
 public static void FreezeClock(ref M0bMatchSnapshot m){
 if(!m.Arena.Enabled||m.Arena.Round!=m.Round||m.Arena.MatchGeneration!=m.Loop.MatchGeneration||m.Phase!=M0bPhase.Playing)return;
 m.Arena.Clock=m.RoundSeconds;m.Arena.Warning=m.Arena.Stage<5&&m.Arena.Clock>=m.Arena.NextAt-m.Arena.WarningSeconds;
 }
 public static bool Current(M0bMatchSnapshot m)=>m.Arena.Enabled&&m.Arena.Round==m.Round&&m.Arena.MatchGeneration==m.Loop.MatchGeneration&&m.Phase==M0bPhase.Playing&&!m.GameplayPaused&&!m.Loop.Sealed;
 static void Eliminate(ref M0bMatchSnapshot m,int slot,M4cOutReason why,M1MovementSnapshot motion){
 if(m.Arena.Out(slot))return;if(slot==0)m.Arena.LeftOut=why;else m.Arena.RightOut=why;
 var b=m.Bodies.Body(slot);if(motion.Enabled)b.Motion=motion;b.Phase=M3Phase.Stopped;b.InputGeneration++;b.Deadline=0;M3Rules.CancelActions(ref b.Motion);m.Bodies.Set(slot,b);
 var p=m.Utilities.Peer(slot);M4bRules.ClearHeal(ref p);p.Charging=false;m.Utilities.SetPeer(slot,p);
 }
 public static void Step(ref M0bMatchSnapshot m,double roundClock,double game,M1MovementSnapshot left,M1MovementSnapshot right){
 if(!Current(m))return;var a=m.Arena;int stage=a.StageAt(roundClock);
 if(roundClock-a.Clock>=a.PublishSeconds||stage!=a.Stage)a.Clock=roundClock;
 bool change=stage>a.Stage;
 if(change){a.Transitions+=(ulong)(stage-a.Stage);a.Stage=stage;float scale=Mathf.Sqrt(a.Area(stage));a.HalfWidth=a.InitialWidth*scale;a.HalfDepth=a.InitialDepth*scale;}
 a.NextAt=stage<5?a.Milestone(stage):0;bool warning=stage<5&&roundClock>=a.NextAt-a.WarningSeconds;if(warning!=a.Warning)a.Clock=roundClock;a.Warning=warning;m.Arena=a;
 if(stage==5){for(int slot=0;slot<2;slot++)if(m.Slot(slot).Hp>0)Eliminate(ref m,slot,M4cOutReason.FinalShrink,slot==0?left:right);return;}
 m.Ball.Loop.DangerEnabled=true;m.Ball.Loop.SafeHalfWidth=a.HalfWidth;m.Ball.Loop.SafeHalfDepth=a.HalfDepth;m.Ball.Loop.DangerSeconds=a.FreeDangerSeconds;
 if(change){
 m.Utilities.Parameters.HalfWidth=a.HalfWidth;m.Utilities.Parameters.HalfDepth=a.HalfDepth;
 for(int i=0;i<M4bSnapshot.DropCapacity;i++)if(m.Utilities.Drop(i).Item.Exists&&!M4cFloor.Contains(a,m.Utilities.Drop(i).Position))m.Utilities.SetDrop(i,default);
 for(int slot=0;slot<2;slot++){var b=m.Bodies.Body(slot);if(b.Protected)b.SafeFeet=M4cFloor.Safe(a,slot);m.Bodies.Set(slot,b);}
 M2.M2BallRules.TrackPath(ref m.Ball,m.Ball.Position,m.Ball.Position,game,game);
 }
 for(int slot=0;slot<2;slot++){
 var motion=slot==0?left:right;var b=m.Bodies.Body(slot);
 if(!M3Rules.Allows(m,slot)||!M3Rules.LiveMotion(b,motion,m.RoomId.ToString(),m.Slot(slot).AuthenticationId.ToString(),motion.Epoch)||!M4cFloor.Danger(a,motion.Feet)||roundClock+1e-7<a.DamageAt(slot))continue;
 if(slot==0){m.Left.Hp=Mathf.Max(0,m.Left.Hp-1);m.Arena.LeftDamageAt=roundClock+Mathf.Max(1,a.DamageInterval);m.Arena.LeftDamageCount++;}
 else{m.Right.Hp=Mathf.Max(0,m.Right.Hp-1);m.Arena.RightDamageAt=roundClock+Mathf.Max(1,a.DamageInterval);m.Arena.RightDamageCount++;}
 m.Arena.Clock=roundClock;var peer=m.Utilities.Peer(slot);M4bRules.ClearHeal(ref peer);peer.LastReason=new Unity.Collections.FixedString64Bytes("Heal cancelled: danger damage");m.Utilities.SetPeer(slot,peer);
 if(m.Slot(slot).Hp<=0)Eliminate(ref m,slot,M4cOutReason.Danger,motion);
 }
 }
 }
}
