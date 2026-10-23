using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Collections;
using DodgeDislodge.M0a;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M3;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool MaleRagdoll=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="male-ragdoll";
  public static void RunMaleRagdollBatch(){RunJumpResponseBatch();}
  [Serializable]class RagdollRow {
   public string test,view,phase,auth;public int frame,blocks,parts,joints,modelRenderers,playingRenderers,modelBodies,modelColliders;
   public double time,sim;public ulong generation,modelGeneration;public bool authority,modelVisible,playingVisible,indicator,returning,debug,stunEyes,halo;
   public float haloAngle,readerPoseError;public Vector3 haloPosition,velocity;public M3Bone[] pose;
   public float floorLift,lowest,lengthError;public Vector3 modelPosition,head,torso;public Quaternion modelRotation;
  }
  static readonly List<RagdollRow> ragdollRows=new List<RagdollRow>();
  static void RagdollAudit(){
   var state=(capture.RemoteView?peer:match);var mover=capture.RemoteView?reader:left;var b=state.Snapshot.Bodies.Left;var m3=state.GetComponent<M3State>();var model=m3.Model(0);var rig=m3.Rig(0);var normal=mover.GetComponent<M1CharacterVisual>();
   ragdollRows.Add(new RagdollRow{test=capture.Case,view=capture.RagdollCloseupPass?"Reader_Closeup":capture.RagdollDebugPass?"Reader_Debug":capture.RemoteView?"Reader_Side":"Owner_Gameplay",frame=Time.frameCount,time=Time.realtimeSinceStartupAsDouble,sim=b.SimulatedSeconds,phase=b.Phase.ToString(),auth=b.AuthenticationId.ToString(),generation=b.Generation,modelGeneration=model?.Generation??0,authority=state.CanWrite,debug=m3.ShowPhysicsBlocks||capture.RagdollDebugPass,stunEyes=model?.StunnedEyesVisible??false,halo=model?.HaloVisible??false,haloAngle=model?.HaloAngle??0,haloPosition=model?.HaloPosition??default,velocity=b.Torso.Velocity,pose=Enumerable.Range(0,M3RigDefinition.Count).Select(b.Bone).ToArray(),readerPoseError=rig==null?0:Enumerable.Range(0,rig.Parts.Length).Max(i=>Vector3.Distance(rig.Parts[i].position,b.Bone(i).Position)),parts=rig?.Parts.Length??0,joints=rig?.Parts.Sum(p=>p.GetComponents<UnityEngine.Joint>().Length)??0,blocks=rig?.Parts.Count(p=>p.GetComponentInChildren<Renderer>().enabled)??0,modelVisible=model!=null&&model.Root.activeInHierarchy,playingVisible=normal.ModelVisible,playingRenderers=normal.ActiveRendererCount,modelRenderers=model?.ActiveRenderers??0,modelBodies=model?.Root.GetComponentsInChildren<Rigidbody>(true).Length??0,modelColliders=model?.Root.GetComponentsInChildren<Collider>(true).Length??0,indicator=mover.GetComponent<M2ChargeAimIndicator>().Visible,returning=normal.ReturningFromBody,floorLift=model?.FloorLift??0,lowest=model?.LowestSample??0,lengthError=model?.MaximumLengthError??0,modelPosition=model!=null?model.Root.transform.position:default,modelRotation=model!=null?model.Root.transform.rotation:Quaternion.identity,head=model!=null?model.Head.position:default,torso=b.Torso.Position});
  }
  static void SaveRagdollAudit(){Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"ragdoll_frames.jsonl"),ragdollRows.Select(JsonUtility.ToJson));}
  static void InjectAcceptedHit(Vector3 velocity,bool eliminated=false){
   var next=match.Snapshot;next.Left.Hp=eliminated?1:DodgeDislodge.M0b.M0bMatchRules.MaximumHp;
   var body=next.Bodies.Left;body.Motion=left.Snapshot;next.Bodies.Left=body;
   var ball=next.Ball;ball.ShotId++;ball.Mode=M0dBallMode.Attack;ball.Kind=M0dShotKind.Low;ball.ThrowerSlot=1;ball.ThrowerId=next.Right.AuthenticationId;ball.CanDamage=true;ball.Position=left.Snapshot.Feet+Vector3.up*.9f;ball.Velocity=velocity;ball.SimulatedSeconds=next.MatchElapsed(match.ClockNow);next.Ball=ball;
   Check(M0dBallRules.Hit(ref next,0),"accepted-hit fixture runs normal HP + BeginHit rules");Check(match.TryCommitBall(next,match.Snapshot.Revision),"commit accepted hit atomically");
  }
  static async Task RagdollStarted(){
   await Wait(()=>match.Snapshot.Bodies.Left.Phase!=M3Phase.Playing,"accepted hit body phase");
   await Wait(()=>match.GetComponent<M3State>().Model(0)!=null&&peer.GetComponent<M3State>().Model(0)!=null,"owner and peer model adapters");await Delay(.15);
   var a=match.GetComponent<M3State>();var b=peer.GetComponent<M3State>();
   Check(!left.GetComponent<M1CharacterVisual>().ModelVisible&&!reader.GetComponent<M1CharacterVisual>().ModelVisible,"playing models hidden; no competing animation/IK");
   Check(a.Rig(0).Parts.Length==M3RigDefinition.Count&&a.Rig(0).Parts.Sum(p=>p.GetComponents<UnityEngine.Joint>().Length)==M3RigDefinition.Count-1,"ten physical segments and nine joints");
   Check(a.Rig(0).Parts.All(p=>!p.GetComponentInChildren<Renderer>().enabled)&&b.Rig(0).Parts.All(p=>!p.GetComponentInChildren<Renderer>().enabled),"normal view hides block renderers only");
   Check(!left.GetComponent<M2ChargeAimIndicator>().Visible,"charge indicator hidden when control is lost");
   Check(b.Rig(0).Parts.All(p=>p.isKinematic),"peer physics remains kinematic snapshot reader");
  }
  static async Task RagdollRecovered(ulong hitGeneration){
   await Wait(()=>match.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&match.Snapshot.Bodies.Left.Generation>hitGeneration,"replacement fall/getup returns control",9);
   await Wait(()=>peer.Snapshot.Bodies.Left.Phase==M3Phase.Playing&&peer.Snapshot.Bodies.Left.Generation==match.Snapshot.Bodies.Left.Generation&&match.GetComponent<M3State>().Model(0)==null&&peer.GetComponent<M3State>().Model(0)==null,"both peers consume Playing and dispose protected visuals",3);
   await Delay(.1);Check(match.GetComponent<M3State>().Model(0)==null&&peer.GetComponent<M3State>().Model(0)==null,"old ragdoll visuals disposed on Playing");
   Check(left.GetComponent<M1CharacterVisual>().ModelVisible&&reader.GetComponent<M1CharacterVisual>().ModelVisible,"same approved models resume animation");
   if(FemaleTrial)Check(left.GetComponent<M1CharacterVisual>().PresentedCharacter==1&&reader.GetComponent<M1CharacterVisual>().PresentedCharacter==1,"female selection survives recovery/body generation on both peers");
   M2Prototype.Instance.Charge.Cancel("fixture next case");drive.Input=default;
  }
  static async Task LateRagdollReader(){
   // Third independent NGO manager joins the already paused body snapshot; no local player is spawned.
   bool record=capture.RecordFrames;capture.RecordFrames=false;
   var observer=new GameObject("TEST late snapshot observer",typeof(NetworkManager),typeof(UnityTransport)).GetComponent<NetworkManager>();var transport=observer.GetComponent<UnityTransport>();observer.NetworkConfig=Config(transport);transport.SetConnectionData("127.0.0.1",host.GetComponent<UnityTransport>().GetLocalEndpoint().Port);
   Check(observer.StartClient(),"late observer starts real NGO transport");await Wait(()=>observer.IsConnectedClient&&DodgeDislodge.M0b.M0bMatchState.FindFor(observer)!=null,"late observer receives match");
   var state=DodgeDislodge.M0b.M0bMatchState.FindFor(observer);var context=new Context{Manager=observer,AuthenticationId="observer",A=host.LocalClientId,B=client.LocalClientId};state.Context=context;state.GetComponent<DodgeDislodge.M0c.M0cRecoveryState>().Context=context;
   await Wait(()=>state.GetComponent<M3State>().Model(0)!=null,"late observer reconstructs current model");await Delay(.1);
   foreach(var obj in observer.SpawnManager.SpawnedObjects.Values)if(obj.IsPlayerObject)Layers(obj.gameObject,29);
   for(int i=0;i<2;i++){var model=state.GetComponent<M3State>().Model(i);if(model!=null)Layers(model.Root,29);}
   capture.GameplayCamera.cullingMask&=~(1<<29);capture.SideCamera.cullingMask&=~(1<<29);
   var observed=state.GetComponent<M3State>().Model(0);var current=match.GetComponent<M3State>().Model(0);
   if(FemaleTrial)Check(observed.Settings==Resources.Load<M3ModelSettings>("FemaleRagdollVisualSettings"),"late join reconstructs replicated female ragdoll, not male fallback");
   Check(observed.Generation==state.Snapshot.Bodies.Left.Generation&&Vector3.Distance(observed.Head.position,current.Head.position)<.005f,"late join restores current pose without replaying hit");
   Check(state.GetComponent<M3State>().Rig(0).Parts.All(p=>p.isKinematic)&&observed.Root.GetComponentsInChildren<Rigidbody>(true).Length==0,"late peer uses snapshots, no second dynamic ragdoll");
   File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"late_join_evidence.txt"),$"NGO/UTP late observer client={observer.LocalClientId}; generation={observed.Generation}; phase={state.Snapshot.Bodies.Left.Phase}; head error={Vector3.Distance(observed.Head.position,current.Head.position)}; kinematic reader; no local player. Scene management disabled in fixture.");
   await M0aNetworkShutdown.StopAsync(observer,null);UnityEngine.Object.Destroy(observer.gameObject);capture.RecordFrames=record;
  }
  static async Task MaleRagdollSuite(){
   if(FemaleTrial&&M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-female-ragdoll-only","")!="true")await FemalePrelude();
   if(M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-ragdoll-audit-only","")=="true")return;
   bool smoke=M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-ragdoll-smoke","")=="true";
   Check(Resources.Load<M3ModelSettings>("MaleRagdollVisualSettings")?.Prefab,"male ragdoll prefab configured");
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   capture.RagdollViews=true;capture.FrameAudit=RagdollAudit;drive.Input=default;drive.Input.Aim=Vector3.right;
   Mark("Ragdoll_Baseline_Playing");await Delay(.2);
   // First case is a real LOW request / sweep / damage, not a forced body phase.
   Mark("Ragdoll_Real_LOW_Hit_Pause_Restore");await Pickup(1);Seed(left,0,new Vector3(-3,0,0));Seed(right,1,new Vector3(3,0,0));await Delay(.2);
   peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.Low,0);await RagdollStarted();ulong gen=match.Snapshot.Bodies.Left.Generation;
   Check(match.Snapshot.Bodies.Left.ImpactVelocity.sqrMagnitude>1,"real ball impact velocity captured");
   // Wire + reader reconstruction; it must not replay an entry blend or create physics.
   var saved=match.Snapshot;using(var writer=new FastBufferWriter(16384,Allocator.Temp)){writer.WriteValueSafe(saved);using(var read=new FastBufferReader(writer,Allocator.Temp)){read.ReadValueSafe(out DodgeDislodge.M0b.M0bMatchSnapshot copy);Check(copy.Equals(saved),"full snapshot wire round trip");var clone=new M3ModelVisual(Resources.Load<M3ModelSettings>("MaleRagdollVisualSettings"),copy.Bodies.Left,null);clone.Present(copy.Bodies.Left,12,8,null,false);Check(clone.Generation==gen&&clone.Root.GetComponentsInChildren<Rigidbody>(true).Length==0,"snapshot/late-reader reconstruction adds no independent physics");clone.Dispose();}}
   peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"actual heartbeat pause");await Delay(.1);
   var frozen=match.Snapshot.Bodies.Left;var position=match.GetComponent<M3State>().Model(0).Root.transform.position;var haloAngle=match.GetComponent<M3State>().Model(0).HaloAngle;await Delay(.2);
   Check(match.Snapshot.Bodies.Left.SimulatedSeconds==frozen.SimulatedSeconds&&Vector3.Distance(position,match.GetComponent<M3State>().Model(0).Root.transform.position)<.001f,"pause freezes model with body clock");
   Check(Mathf.Abs(Mathf.DeltaAngle(haloAngle,match.GetComponent<M3State>().Model(0).HaloAngle))<.001f,"pause freezes halo orbit with authoritative body clock");
   Check(match.GetComponent<M3State>().RestoreBeforeAck(0)&&peer.GetComponent<M3State>().RestoreBeforeAck(0),"restore ACK validates hidden-block poses and matching generation");
   if(!smoke){
    await LateRagdollReader();
    Mark("Ragdoll_Paused_SessionOwner_Takeover");
    typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(host,new object[]{client.LocalClientId});
    await Wait(()=>peer.CanWrite&&!match.CanWrite,"actual NGO session-owner takeover");await Delay(.1);
    Check(peer.Snapshot.Bodies.Left.Generation==frozen.Generation&&peer.GetComponent<M3State>().Model(0).Generation==frozen.Generation,"takeover keeps body generation and mapped model");
   }
   peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume after heartbeat");await RagdollRecovered(gen);
   if(!smoke){typeof(NetworkManager).GetMethod("PromoteSessionOwner",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(host,new object[]{host.LocalClientId});await Wait(()=>match.CanWrite&&!peer.CanWrite,"restore fixture session owner");await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"restore owner ready");}
   if(!smoke){
    foreach(string kind in new[]{"Walk","Run","Crouch","Jump","Dash","Held","Charge","Boundary","Outside"}){
     Mark("Ragdoll_"+kind+"_AcceptedHit");Seed(left,0,kind=="Boundary"?new Vector3(-11.4f,0,7.2f):new Vector3(-6,0,0));drive.Input=default;drive.Input.Aim=Vector3.right;
     if(kind=="Walk"||kind=="Run"){drive.Input.Direction=Vector3.forward;drive.Input.Sprint=kind=="Run";}
     if(kind=="Crouch")drive.Input.Crouch=true;
     if(kind=="Jump")drive.Input.JumpPressed=true;
     if(kind=="Dash") {drive.Input.Direction=Vector3.right;drive.Input.DashPressed=true;}
     if(kind=="Held"||kind=="Charge"){await Pickup(0);if(kind=="Charge"){AimStart(false);await AimHold(false,.25f);}}
     await Delay(kind=="Dash" ? .04 : .2);
     if(kind=="Outside")Seed(left,0,new Vector3(-12.7f,0,0)); // Accepted-hit fixture beyond the initial floor.
     InjectAcceptedHit(kind=="Boundary"?new Vector3(-22,0,8):kind=="Jump"?new Vector3(0,0,22):kind=="Crouch"?new Vector3(12,0,0):new Vector3(-18,0,-6));drive.Input=default;
     await RagdollStarted();gen=match.Snapshot.Bodies.Left.Generation;
     if(kind=="Crouch"){
      // The debug view only toggles renderers; body/joints keep running.
      Mark("Ragdoll_Debug_Blocks_Comparison");match.GetComponent<M3State>().ShowPhysicsBlocks=peer.GetComponent<M3State>().ShowPhysicsBlocks=true;await Delay(.25);Check(match.GetComponent<M3State>().Rig(0).Parts.All(p=>p.GetComponentInChildren<Renderer>().enabled)&&!match.GetComponent<M3State>().Model(0).Root.activeSelf,"debug returns blocks without a duplicate model");match.GetComponent<M3State>().ShowPhysicsBlocks=peer.GetComponent<M3State>().ShowPhysicsBlocks=false;Mark("Ragdoll_Crouch_Recovery");
     }
     await RagdollRecovered(gen);
    }
    foreach(var incoming in new[]{("Front",Vector3.left),("Back",Vector3.right),("Left",Vector3.back),("Right",Vector3.forward)})foreach(float strength in new[]{12f,17f,22f}){
     Mark("Ragdoll_"+incoming.Item1+"_Speed"+strength);Seed(left,0,new Vector3(-3,0,0));drive.Input=default;drive.Input.Aim=Vector3.right;await Delay(.15);
     InjectAcceptedHit(incoming.Item2*strength);await RagdollStarted();gen=match.Snapshot.Bodies.Left.Generation;await RagdollRecovered(gen);
    }
    Mark("Ragdoll_Real_HIGH_Hit");await Pickup(1);Seed(left,0,new Vector3(-3,0,0));Seed(right,1,new Vector3(3,0,0));await Delay(.15);peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,1);await RagdollStarted();gen=match.Snapshot.Bodies.Left.Generation;await RagdollRecovered(gen);
    Mark("Ragdoll_Eliminated_No_Recovery");InjectAcceptedHit(new Vector3(22,0,0),true);await RagdollStarted();gen=match.Snapshot.Bodies.Left.Generation;await Delay(1.2);
    Check(match.Snapshot.Bodies.Left.Phase==M3Phase.Eliminated&&match.Snapshot.Bodies.Left.Generation==gen,"zero HP stays eliminated, never starts recover");
   }
   var mapped=ragdollRows.Where(r=>r.modelGeneration!=0).ToArray();
   Check(mapped.Length>0&&mapped.All(r=>r.generation==r.modelGeneration),"every displayed body matches current generation");
   Check(mapped.All(r=>r.modelBodies==0&&r.modelColliders==0&&r.lengthError<.0001f),"visual adds no physics; physical limb lengths preserved");
   Check(mapped.Where(r=>!r.debug).All(r=>r.blocks==0&&r.modelRenderers==2&&!r.playingVisible),"one real character: two skins, no blocks or playing duplicate");
   Check(mapped.Where(r=>!r.debug).All(r=>r.stunEyes&&r.halo),"stun eyes and halo follow every protected generation");
   Check(mapped.Where(r=>!r.authority).All(r=>r.readerPoseError<.005f),"all ten reader parts apply received positions");
   Check(mapped.All(r=>!r.indicator),"indicator stays hidden throughout protected phases");
   Check(ragdollRows.Any(r=>r.phase=="Falling")&&ragdollRows.Any(r=>r.phase=="GettingUp")&&ragdollRows.Any(r=>r.returning),"captured replacement fall, getup and presentation return blend");
   capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"ragdoll_results.txt"),results);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"ragdoll_frames.jsonl"),ragdollRows.Select(JsonUtility.ToJson));
  }
 }
}
