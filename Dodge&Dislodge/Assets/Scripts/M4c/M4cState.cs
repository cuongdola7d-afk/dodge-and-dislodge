using UnityEngine;using Unity.Netcode;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M4a;
namespace DodgeDislodge.M4c {
 [DefaultExecutionOrder(300),RequireComponent(typeof(M4aMatchLoop))]
 public sealed class M4cState:NetworkBehaviour {
 M0bMatchState m;M0cRecoveryState r;M4aMatchLoop loop;
 public override void OnNetworkSpawn(){m=GetComponent<M0bMatchState>();r=GetComponent<M0cRecoveryState>();loop=GetComponent<M4aMatchLoop>();loop.ShrinkStage+=Step;}
 public override void OnNetworkDespawn(){if(loop!=null)loop.ShrinkStage-=Step;}
 public override void OnDestroy(){if(loop!=null)loop.ShrinkStage-=Step;base.OnDestroy();}
 void Update(){
 if(m?.Ready!=true||!m.CanWrite||M4cPrototype.Instance==null||m.Snapshot.Arena.Enabled)return;
 var next=m.Snapshot;next.Arena=M4cPrototype.Instance.Settings.Capture();M4cRules.Reset(ref next);m.TryCommitLoop(next,next.Revision);
 }
 void Step(ref M0bMatchSnapshot next,double now){
 if(r.GameplayPaused)return;
 var old=next.Arena;var engine=GetComponent<M0dBallState>();
 M4cRules.Step(ref next,next.RoundElapsed(now),next.MatchElapsed(now),engine.MotionFor(r.Snapshot.Left.ClientId),engine.MotionFor(r.Snapshot.Right.ClientId));
 if(old.Stage!=next.Arena.Stage)Debug.Log($"[M4c] SHRINK match={next.Loop.MatchGeneration} round={next.Round} stage={next.Arena.Stage} clock={next.Arena.Clock:F3} size={next.Arena.HalfWidth*2:F3}x{next.Arena.HalfDepth*2:F3} transitions={next.Arena.Transitions}");
 for(int i=0;i<2;i++)if((i==0?old.LeftDamageCount:old.RightDamageCount)!=(i==0?next.Arena.LeftDamageCount:next.Arena.RightDamageCount))Debug.Log($"[M4c] ZONE DAMAGE slot={i} count={(i==0?next.Arena.LeftDamageCount:next.Arena.RightDamageCount)} HP={next.Slot(i).Hp} next={next.Arena.DamageAt(i):F3} clock={next.Arena.Clock:F3}");
 for(int i=0;i<2;i++)if(!old.Out(i)&&next.Arena.Out(i))Debug.Log($"[M4c] OUT slot={i} why={(i==0?next.Arena.LeftOut:next.Arena.RightOut)} HP={next.Slot(i).Hp} body={next.Bodies.Body(i).Generation}");
 }
 // Moves the authoritative clock, then the normal hit -> shrink -> heal path performs effects.
 public bool TestNear(int milestone){
 if(m?.Ready!=true||!m.CanWrite||r.GameplayPaused||m.Snapshot.Phase!=M0bPhase.Playing||milestone<0||milestone>4)return false;
 var next=m.Snapshot;double at=next.Arena.Milestone(milestone);
 if(next.Arena.Stage>milestone||next.RoundElapsed(m.ClockNow)>at-4)return false;
 double current=next.RoundElapsed(m.ClockNow);next.RoundSeconds+=System.Math.Max(0,at-4-current);
 Debug.Log($"[M4c TEST] clock near {at} production stage pending");return m.TryCommitLoop(next,next.Revision);
 }
 }
}