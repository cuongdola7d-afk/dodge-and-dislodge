using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using Unity.Collections;
using Unity.Netcode;

namespace DodgeDislodge.Editor
{
    // Current M6b scene/player, real NGO/UTP and RPCs. Auth/Lobby and input are fixtures.
    public static partial class M1MaleGameplayChecks
    {
        static bool PickupEffects=>DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="pickup-effects";
        static bool SupportItems=>PickupEffects||DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="support-items";
        static M4bPrototype itemOwner,itemRemote;static SupportItemsPeerRenderer itemPresentation;
        static Dictionary<ulong,GameObject> ItemObjects(M4bPrototype v)=>(Dictionary<ulong,GameObject>)typeof(M4bPrototype).GetField("drops",F).GetValue(v);
        static IEnumerable<M4bDrop> LiveDrops(M0bMatchSnapshot s)=>Enumerable.Range(0,M4bSnapshot.DropCapacity).Select(s.Utilities.Drop).Where(d=>d.Item.Exists);
        static void CheckItemVisuals(M4bPrototype visual,M0bMatchSnapshot s,string label)
        {
            var live=LiveDrops(s).ToArray();var shown=ItemObjects(visual);
            Check(live.Length==shown.Count,label+" exact live item count, no ghost/duplicate");
            foreach(var d in live)
            {
                Check(shown.TryGetValue(d.Item.Id,out var obj)&&obj.activeSelf,label+" item ID "+d.Item.Id);
                var effect=obj.GetComponent<M4bGroundItemEffect>();
                Check(effect&&effect.Model&&obj.transform.childCount==3,label+" model with independent ring and sparks "+d.Item.Kind);
                Check(obj.GetComponentsInChildren<Collider>().Length==0&&obj.GetComponentsInChildren<Rigidbody>().Length==0&&obj.GetComponentsInChildren<NetworkObject>().Length==0,label+" cosmetic only "+d.Item.Kind);
                var renderer=effect.Model.GetComponentInChildren<Renderer>();
                Check(Vector3.Distance(obj.transform.position,d.Position)<.0001f&&renderer.bounds.min.y>=d.Position.y+.018f,label+" fixed pickup position and model above floor "+d.Item.Kind);
                Check(renderer.sharedMaterial.shader.name=="Universal Render Pipeline/Lit"&&renderer.sharedMaterials.Length==1,label+" URP palette material retained");
            }
        }
        static async Task ItemPeers(string label)
        {
            await Wait(()=>peer.Snapshot.Utilities.Equals(match.Snapshot.Utilities),"item snapshot reaches peer: "+label);
            await Delay(.10);CheckItemVisuals(itemOwner,match.Snapshot,label+" owner");CheckItemVisuals(itemRemote,peer.Snapshot,label+" replicated peer renderer");
        }
        static async Task ItemPickup(int slot,ulong id,bool approach=false)
        {
            var drop=LiveDrops(match.Snapshot).Single(d=>d.Item.Id==id);var body=slot==0?left:right;var input=slot==0?drive:opponent;
            if(approach){var destination=drop.Position+Vector3.back*.86f;Seed(body,slot,destination+Vector3.left*1.2f);input.FaceMovement=true;input.Input.Direction=Vector3.right;await Delay(.27);input.Input.Direction=default;}
            else Seed(body,slot,drop.Position+Vector3.back*.86f);
            await Delay(.16);(slot==0?match:peer).GetComponent<M0dBallState>().RequestPickup();
            await Wait(()=>match.Snapshot.Utilities.Peer(slot).Q.Id==id||match.Snapshot.Utilities.Peer(slot).E.Id==id,"production F pickup RPC item="+id);
            await ItemPeers("pickup "+slot+"/"+id);
        }
        static async Task SupportItemsSuite()
        {
            if(PickupEffects){await PickupEffectsSuite();return;}
            SupportItemsTools.Validate();
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            M1ToyLook.SetTrial(true,true);capture.Width=1280;capture.Height=720;capture.Side=false;capture.RemoteView=false;
            capture.CompactArenaLabel=true;capture.FastJpeg=true;capture.AuditMeshes=false;capture.CaptureEveryFrame=false;
            var framing=M1Prototype.Instance;framing.enabled=false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);
            await GymSourceHud();await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"resume after initial rendering",15);itemOwner=M4bPrototype.Instance;
            var remoteObject=new GameObject("TEST actual replicated utility presentation (layer31)");itemRemote=remoteObject.AddComponent<M4bPrototype>();itemRemote.Settings=itemOwner.Settings;itemRemote.enabled=false;
            typeof(M4bPrototype).GetProperty("Instance").SetValue(null,itemOwner);
            itemPresentation=remoteObject.AddComponent<SupportItemsPeerRenderer>();itemPresentation.Owner=itemOwner;itemPresentation.Remote=itemRemote;itemPresentation.Peer=peer;
            var authority=match.GetComponent<M4bState>();var remoteState=peer.GetComponent<M4bState>();
            Check(match.Snapshot.Utilities.Parameters.PickupRange==1.2f&&match.Snapshot.Utilities.Parameters.ItemRadius==.25f,"pickup range1.2/radius.25 unchanged");
            Seed(left,0,new Vector3(-7.7f,0,-6));Seed(right,1,new Vector3(8,0,-5));drive.Input=default;opponent.Input=default;
            // Explicit spawn fixtures use the production floor gate; no parameter/clock edits.
            var next=match.Snapshot;var ball=next.Ball;ball.Position=new Vector3(-8.5f,.21f,-8);next.Ball=ball;Check(match.TryCommitBall(next,match.Snapshot.Revision),"fixture ball away from utility pickup path");
            foreach(int slot in new[]{0,1})foreach(var kind in new[]{M4bKind.Heal,M4bKind.Glove,M4bKind.Glue})
            {
                float x=(slot==0?-1:1)*(6.4f-((int)kind-1)*1.3f);var position=new Vector3(x,0,-8);
                Check(authority.TestSpawn(slot,kind,position),"native floor spawn "+slot+"/"+kind);
            }
            await ItemPeers("three designs per half");Mark("SupportItems_Three_Models_Character_CherryBall");await Delay(2.0);
            var ours=LiveDrops(match.Snapshot).Where(d=>d.Side==0).ToDictionary(d=>d.Item.Kind,d=>d.Item.Id);
            Mark("SupportItems_Heal_Q_Pickup");await ItemPickup(0,ours[M4bKind.Heal],true);await Delay(.6);
            Mark("SupportItems_Glove_E_Pickup");await ItemPickup(0,ours[M4bKind.Glove],true);await Delay(.6);
            Mark("SupportItems_FullSlots_Reject_Third");var glue=LiveDrops(match.Snapshot).Single(d=>d.Item.Id==ours[M4bKind.Glue]);Seed(left,0,glue.Position+Vector3.back*.86f);await Delay(.15);
            match.GetComponent<M0dBallState>().RequestPickup();await Delay(.3);
            Check(LiveDrops(match.Snapshot).Any(d=>d.Item.Id==glue.Item.Id)&&match.Snapshot.Utilities.Left.Q.Id==ours[M4bKind.Heal]&&match.Snapshot.Utilities.Left.E.Id==ours[M4bKind.Glove],"full slots keep third floor model and inventory");await ItemPeers("full inventory rejection");
            Mark("SupportItems_Heal_Use_2point5seconds");Check(authority.TestHp(0),"fixture HP2");authority.Request(0,M4bAction.Use);
            await Wait(()=>match.Snapshot.Utilities.Left.Healing,"actual heal began");await Wait(()=>match.Snapshot.Left.Hp==3&&!match.Snapshot.Utilities.Left.Q.Exists,"actual heal completion/consumption",5);await ItemPeers("heal consumed, E unchanged");
            Mark("SupportItems_Glove_Use_Then_Throw");authority.Request(1,M4bAction.Use);await Wait(()=>match.Snapshot.Utilities.Left.Glove&&!match.Snapshot.Utilities.Left.E.Exists,"actual glove use");await ItemPeers("glove buff, no pickup model attached to hand");
            await Pickup(0);Seed(left,0,new Vector3(-7,0,-6));drive.Input.Aim=Vector3.right;await Delay(.5);ulong shot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,M0dShotKind.Low,.5f);
            await Wait(()=>match.Snapshot.Ball.ShotId>shot,"existing glove throw accepted");Check(match.Snapshot.Ball.GloveApplied&&Mathf.Abs(match.Snapshot.Ball.LaunchSpeed-28.6f)<.01f&&!match.Snapshot.Utilities.Left.Glove,"unchanged glove .5s charge/+30 percent consumed by accepted shot");await Delay(.65);
            Mark("SupportItems_Glue_Pickup_And_Place");await ItemPickup(0,ours[M4bKind.Glue],true);authority.Request(0,M4bAction.PlaceGlue,new Vector3(4,0,-7));
            await Wait(()=>!match.Snapshot.Utilities.Left.Q.Exists&&match.Snapshot.Utilities.Zone(0).Id!=0,"existing glue placement RPC consumes item and creates zone");await ItemPeers("glue placement");await Delay(.8);
            Mark("SupportItems_Peer_Pickup_Use");var theirs=LiveDrops(match.Snapshot).Where(d=>d.Side==1).ToDictionary(d=>d.Item.Kind,d=>d.Item.Id);
            capture.RemoteView=true;await ItemPickup(1,theirs[M4bKind.Glue],true);remoteState.Request(0,M4bAction.PlaceGlue,new Vector3(-4,0,-5));
            await Wait(()=>!match.Snapshot.Utilities.Right.Q.Exists,"remote glue request consumed");await ItemPeers("peer use through owner authority");await Delay(.6);capture.RemoteView=false;
            // Pause via the existing heartbeat lease, no gameplay pause shim.
            Mark("SupportItems_Pause_Resume_Snapshot");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"real recovery pause");var paused=match.Snapshot.Utilities;await Delay(.3);Check(match.Snapshot.Utilities.Equals(paused),"pause freezes utility state");await ItemPeers("paused");
            using(var writer=new FastBufferWriter(65536,Allocator.Temp))
            {var saved=match.Snapshot;writer.WriteValueSafe(saved);using(var reader=new FastBufferReader(writer,Allocator.Temp)){reader.ReadValueSafe(out M0bMatchSnapshot restored);Check(restored.Utilities.Equals(saved.Utilities),"full match snapshot serializes utility identity/lifetime");typeof(M4bPrototype).GetMethod("Render",F).Invoke(itemRemote,new object[]{restored});}}
            peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"actual resume",9);await ItemPeers("resume no ghosts");
            Mark("SupportItems_Hit_Recover_Generation");await HitShot(M0dShotKind.Low,false);await ItemPeers("respawn new body generation");
            Mark("SupportItems_RealSpawnWave");await Wait(()=>match.Snapshot.Utilities.Wave>=1,"normal timed utility spawn",22);await ItemPeers("normal wave");await Delay(.6);
            capture.RecordFrames=false;
            // Idempotent rebuilding from a live snapshot, not a claim of a real disconnect/rejoin.
            typeof(M4bPrototype).GetMethod("Clear",F).Invoke(itemRemote,null);typeof(M4bPrototype).GetMethod("Render",F).Invoke(itemRemote,new object[]{peer.Snapshot});typeof(M4bPrototype).GetMethod("Render",F).Invoke(itemRemote,new object[]{peer.Snapshot});
            CheckItemVisuals(itemRemote,peer.Snapshot,"snapshot rebuild twice");
            var prior=match.Snapshot;M4bRules.Reset(ref prior.Utilities,prior.Round+1,prior.Loop.MatchGeneration,0,prior.Utilities.Parameters);typeof(M4bPrototype).GetMethod("Render",F).Invoke(itemRemote,new object[]{prior});Check(ItemObjects(itemRemote).Count==0,"round reset removes all obsolete pickup visuals");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"support_items_checks.txt"),results);Mark("Complete");
        }
    }
    [DefaultExecutionOrder(90)] public sealed class SupportItemsPeerRenderer:MonoBehaviour
    {
        public M4bPrototype Owner,Remote;public M0bMatchState Peer;
        static readonly System.Reflection.MethodInfo Render=typeof(M4bPrototype).GetMethod("Render",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        void Update(){if(!Peer||!Peer.Ready)return;Render.Invoke(Remote,new object[]{Peer.Snapshot});Layer(Owner.gameObject,30);Layer(Remote.gameObject,31);}
        static void Layer(GameObject root,int value){foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=value;}
    }
}
