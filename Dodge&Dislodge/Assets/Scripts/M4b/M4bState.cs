using System;using UnityEngine;using Unity.Netcode;using Unity.Collections;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M4a;
namespace DodgeDislodge.M4b {
 [DefaultExecutionOrder(350),RequireComponent(typeof(M4aMatchLoop))]
 public sealed class M4bState:NetworkBehaviour {
 M0bMatchState m;M0cRecoveryState recovery;M4aMatchLoop loop;ulong sequence;bool subscribed;
 public static M4bState Find(NetworkManager manager)=>M0bMatchState.FindFor(manager)?.GetComponent<M4bState>();
 public bool Playable=>m?.GetComponent<M0dBallState>()?.Playable==true;
 public override void OnNetworkSpawn(){m=GetComponent<M0bMatchState>();recovery=GetComponent<M0cRecoveryState>();loop=GetComponent<M4aMatchLoop>();sequence=0;Subscribe();}
 void Subscribe(){if(subscribed||loop==null)return;loop.UtilityStage+=Maintenance;loop.HealingStage+=Healing;subscribed=true;}
 void Unsubscribe(){if(!subscribed)return;loop.UtilityStage-=Maintenance;loop.HealingStage-=Healing;subscribed=false;}
 public override void OnNetworkDespawn(){Unsubscribe();sequence=0;}
 public override void OnDestroy(){Unsubscribe();base.OnDestroy();}
 void Update(){
 if(m?.Ready!=true||!m.CanWrite||M4bPrototype.Instance==null)return;
 if(!m.Snapshot.Utilities.Enabled){var next=m.Snapshot;M4bRules.Reset(ref next.Utilities,next.Round,next.Loop.MatchGeneration,next.MatchElapsed(m.ClockNow),M4bPrototype.Instance.Settings.Capture(M1Prototype.Instance.Settings.CourtHalfWidth,M1Prototype.Instance.Settings.CourtHalfDepth));m.TryCommitLoop(next,next.Revision);}
 }
 M1MovementSnapshot Motion(int slot)=>m.GetComponent<M0dBallState>().MotionFor(recovery.Snapshot.Peer(slot).ClientId);
 public static bool FloorExists(Vector3 point){
 if(!M0dBallRules.Finite(point)||Mathf.Abs(point.y)>.01f)return false;
 foreach(var hit in Physics.RaycastAll(point+Vector3.up*2,Vector3.down,3,~0,QueryTriggerInteraction.Ignore))if(hit.normal.y>.9f&&Mathf.Abs(hit.point.y)<.05f)return true;return false;
 }
 static bool SpawnFloor(Vector3 point){
 if(!FloorExists(point))return false;
 foreach(var c in Physics.OverlapSphere(point+Vector3.up*.28f,.25f,~0,QueryTriggerInteraction.Ignore))if(c.bounds.max.y>.05f)return false;return true;
 }
 void Maintenance(ref M0bMatchSnapshot next,double now){
 if(!m.CanWrite||recovery.GameplayPaused)return;
 if(next.Phase==M0bPhase.Playing&&next.Utilities.Enabled){
 var p=next.Utilities.Parameters;
 M4bRules.Tick(ref next,next.MatchElapsed(now),side=>(M4bKind)UnityEngine.Random.Range(1,4),side=>new Vector3((side==0?-1:1)*UnityEngine.Random.Range(p.Inset,p.HalfWidth-p.Inset),0,UnityEngine.Random.Range(-p.HalfDepth+p.Inset,p.HalfDepth-p.Inset)),SpawnFloor,Motion(0),Motion(1));
 }
 }
 void Healing(ref M0bMatchSnapshot next,double now){if(m.CanWrite&&!recovery.GameplayPaused)M4bRules.Heal(ref next,next.MatchElapsed(now),Motion(0),Motion(1));}
 ulong Seq(int slot){sequence=Math.Max(sequence,m.Snapshot.Utilities.Peer(slot).Sequence);return ++sequence;}
 public void Request(int cell,M4bAction action,Vector3 center=default){
 if(!Playable||M0aSessionController.Instance?.Recovery.LocalStopped==true){Debug.Log($"[M4b request] blocked action={action} reason=NotPlayable/local terminal phase={m?.Snapshot.Phase}");return;}var s=m.Snapshot;int slot=s.FindSlot(m.Context.AuthenticationId);if(slot<0)return;var b=s.Bodies.Body(slot);
 Debug.Log($"[M4b request] SEND action={action} slot={slot} cell={cell} item={s.Utilities.Peer(slot).Item(cell).Id} generation={b.Generation} input={b.InputGeneration} epoch={recovery.Snapshot.Epoch}");
 UtilityRpc(s.RoomId,new FixedString64Bytes(m.Context.AuthenticationId),s.Loop.MatchGeneration,s.Round,recovery.Snapshot.Epoch,b.Generation,b.InputGeneration,Seq(slot),cell,s.Utilities.Peer(slot).Item(cell).Id,action,center);
 }
 [Rpc(SendTo.Owner,InvokePermission=RpcInvokePermission.Everyone)]
 public void UtilityRpc(FixedString64Bytes room,FixedString64Bytes auth,ulong match,int round,ulong epoch,ulong body,ulong input,ulong seq,int cell,ulong item,M4bAction action,Vector3 center,RpcParams rpc=default){
 if(!Playable||m?.CanWrite!=true||!recovery.Ready||epoch!=recovery.Snapshot.Epoch||cell<0||cell>1){Debug.Log($"[M4b request] REJECT action={action} reason=Authority/phase/epoch/cell sender={rpc.Receive.SenderClientId} playable={Playable} writer={m?.CanWrite} epoch={epoch}/{recovery?.Snapshot.Epoch}");return;}
 int slot=m.FindSlot(auth.ToString());
 if(!M4bRules.Current(m.Snapshot,room.ToString(),match,round,body,input,slot)||!recovery.Context.TryResolvePeer(rpc.Receive.SenderClientId,out var bound,out _,out _)||bound!=auth.ToString()||recovery.Snapshot.Peer(slot).ClientId!=rpc.Receive.SenderClientId){Debug.Log($"[M4b request] REJECT action={action} reason=Scope/body/identity slot={slot} sender={rpc.Receive.SenderClientId} generation={body} input={input} match={match} round={round}");return;}
 var motion=Motion(slot);if(!M1MovementRules.Valid(motion,room.ToString(),bound,epoch)){Debug.Log($"[M4b request] REJECT action={action} reason=MotionNotReady slot={slot} enabled={motion.Enabled} epoch={motion.Epoch}/{epoch} aim2={motion.Aim.sqrMagnitude} room={motion.RoomId}/{room}");return;}
 var next=m.Snapshot;if(!M4bRules.Remember(ref next.Utilities,slot,rpc.Receive.SenderClientId,seq))return;
 var liveBody=next.Bodies.Body(slot);liveBody.Motion=motion;next.Bodies.Set(slot,liveBody);
 bool accepted=M4bRules.Action(ref next,slot,cell,item,action,center,motion,next.MatchElapsed(m.ClockNow),FloorExists);
 if(m.TryCommitBall(next,m.Snapshot.Revision))Debug.Log($"[M4b] action={action} accepted={accepted} slot={slot} cell={cell} item={item} seq={seq} reason={next.Utilities.Peer(slot).LastReason} match={match} round={round}");
 }
 public void RequestJump(M1Movement player){
 if(!Playable||player==null||!player.IsOwner||player.NetworkManager!=NetworkManager)return;
 var state=m.Snapshot;int slot=state.FindSlot(m.Context.AuthenticationId);if(slot<0)return;
 ulong ticket=Seq(slot);player.JumpGate.Begin(state,slot,ticket,recovery.Snapshot.Epoch,OwnerClientId,Time.realtimeSinceStartupAsDouble);
 var b=state.Bodies.Body(slot);
 JumpRpc(state.RoomId,new FixedString64Bytes(m.Context.AuthenticationId),state.Loop.MatchGeneration,state.Round,recovery.Snapshot.Epoch,b.Generation,b.InputGeneration,ticket);
 }
 [Rpc(SendTo.Owner,InvokePermission=RpcInvokePermission.Everyone)]
 public void JumpRpc(FixedString64Bytes room,FixedString64Bytes auth,ulong match,int round,ulong epoch,ulong body,ulong input,ulong ticket,RpcParams rpc=default){
 if(!Playable||m?.CanWrite!=true||!recovery.Ready||epoch!=recovery.Snapshot.Epoch)return;
 int slot=m.FindSlot(auth.ToString());
 if(!M4bRules.Current(m.Snapshot,room.ToString(),match,round,body,input,slot)||!recovery.Context.TryResolvePeer(rpc.Receive.SenderClientId,out var bound,out _,out _)||bound!=auth.ToString()||recovery.Snapshot.Peer(slot).ClientId!=rpc.Receive.SenderClientId)return;
 var next=m.Snapshot;if(!M4bRules.Remember(ref next.Utilities,slot,rpc.Receive.SenderClientId,ticket))return;
 var motion=Motion(slot);bool allowed=M1MovementRules.Valid(motion,room.ToString(),bound,epoch)&&M4bRules.JumpAllowed(next,slot,motion,next.MatchElapsed(m.ClockNow));
 var p=next.Utilities.Peer(slot);if(allowed)M4bRules.ClearHeal(ref p);p.LastReason=new FixedString64Bytes(allowed?"Jump approved":"Jump rejected: glue/body/air");next.Utilities.SetPeer(slot,p);
 if(!m.TryCommitBall(next,next.Revision))return;
 Debug.Log($"[M4b jump] decision allowed={allowed} slot={slot} seq={ticket} epoch={epoch} round={round}");
 JumpResultRpc(rpc.Receive.SenderClientId,ticket,allowed);
 }
 [Rpc(SendTo.Everyone,InvokePermission=RpcInvokePermission.Owner)]
 public void JumpResultRpc(ulong recipient,ulong ticket,bool allowed,RpcParams rpc=default){
 if(!Playable||recipient!=NetworkManager.LocalClientId||rpc.Receive.SenderClientId!=OwnerClientId)return;
 foreach(var o in NetworkManager.SpawnManager.SpawnedObjects.Values)if(o.IsPlayerObject&&o.OwnerClientId==recipient&&o.TryGetComponent<M1Movement>(out var player)){
 if(player.JumpGate.Decide(ticket,allowed,m.Snapshot,recovery.Snapshot.Epoch,OwnerClientId,Time.realtimeSinceStartupAsDouble))Debug.Log($"[M4b jump] reply allowed={allowed} seq={ticket}");break;
 }
 }
 public bool TestGrant(int slot,M4bKind kind){
 if(!Playable||!m.CanWrite||slot<0||slot>1)return false;var next=m.Snapshot;if(!M4bRules.Grant(ref next.Utilities,slot,kind))return false;
 Debug.Log($"[M4b TEST fixture] grant {kind} slot={slot}");return m.TryCommitBall(next,next.Revision);
 }
 public bool TestSpawn(int slot,M4bKind kind,Vector3 position){
 if(!Playable||!m.CanWrite)return false;position.y=0;var next=m.Snapshot;if(!SpawnFloor(position)||!M4bRules.Spawn(ref next,slot,kind,position,next.MatchElapsed(m.ClockNow)))return false;
 Debug.Log($"[M4b TEST fixture] spawn {kind} slot={slot}");return m.TryCommitBall(next,next.Revision);
 }
 public bool TestHp(int slot){
 if(!Playable||!m.CanWrite||slot<0||slot>1)return false;var next=m.Snapshot;if(slot==0)next.Left.Hp=2;else next.Right.Hp=2;
 var p=next.Utilities.Peer(slot);M4bRules.ClearHeal(ref p);p.LastReason=new FixedString64Bytes("TEST HP2 (fixture)");next.Utilities.SetPeer(slot,p);Debug.Log("[M4b TEST fixture] HP2");return m.TryCommitBall(next,next.Revision);
 }
 }
}
