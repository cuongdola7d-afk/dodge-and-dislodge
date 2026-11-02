using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static readonly MethodInfo RenderItems=typeof(M4bPrototype).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly MethodInfo ClearItems=typeof(M4bPrototype).GetMethod("Clear",BindingFlags.Instance|BindingFlags.NonPublic);
        static int Retiring(M4bPrototype p)=>((System.Collections.ICollection)typeof(M4bPrototype).GetField("retiringDrops",F).GetValue(p)).Count;

        static async Task PickupEffectsSuite()
        {
            SupportItemsTools.Validate();
            foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
            capture.Width=1280;capture.Height=720;capture.Side=false;capture.RemoteView=false;
            capture.CompactArenaLabel=true;capture.CompactTrialLabel="ITEM PICKUP FX | Unity Play Mode / scripted / NGO+UTP localhost";
            capture.FastJpeg=true;capture.AuditMeshes=false;capture.CaptureEveryFrame=false;
            var f=M1Prototype.Instance;f.enabled=false;
            M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,f.Settings.CourtHalfWidth,f.Settings.CourtHalfDepth,f.BroadcastActionHeight,f.BroadcastPitch,f.BroadcastFov,f.CameraMargin,f.BroadcastHorizontalFill,f.BroadcastVerticalFill,f.BroadcastTargetHeight);
            await GymSourceHud();await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"initial item test ready",15);
            itemOwner=M4bPrototype.Instance;
            var remoteObject=new GameObject("TEST peer item presentation");itemRemote=remoteObject.AddComponent<M4bPrototype>();itemRemote.Settings=itemOwner.Settings;itemRemote.enabled=false;
            typeof(M4bPrototype).GetProperty("Instance").SetValue(null,itemOwner);
            itemPresentation=remoteObject.AddComponent<SupportItemsPeerRenderer>();itemPresentation.Owner=itemOwner;itemPresentation.Remote=itemRemote;itemPresentation.Peer=peer;
            var authority=match.GetComponent<M4bState>();
            Check(match.Snapshot.Utilities.Parameters.PickupRange==1.2f&&match.Snapshot.Utilities.Parameters.ItemRadius==.25f,"unchanged pickup range and item radius");
            Seed(left,0,new Vector3(-8,0,-6));Seed(right,1,new Vector3(8,0,-5));drive.Input=default;opponent.Input=default;
            var next=match.Snapshot;var ball=next.Ball;ball.Position=new Vector3(-9,.21f,-8);next.Ball=ball;Check(match.TryCommitBall(next,match.Snapshot.Revision),"move fixture ball away");
            await Delay(.2);
            Mark("Items_Appear_And_Idle");
            Check(authority.TestSpawn(0,M4bKind.Heal,new Vector3(-6,0,-2)),"spawn heal");
            Check(authority.TestSpawn(0,M4bKind.Glove,new Vector3(-4,0,0)),"spawn glove");
            Check(authority.TestSpawn(0,M4bKind.Glue,new Vector3(-2.5f,0,2)),"spawn glue");
            Check(authority.TestSpawn(1,M4bKind.Heal,new Vector3(9,0,6)),"spawn far peer item");
            await ItemPeers("both peers see four ground models");
            var ours=LiveDrops(match.Snapshot).Where(d=>d.Side==0).ToDictionary(d=>d.Item.Kind,d=>d.Item.Id);
            foreach(var d in LiveDrops(match.Snapshot))
            {
                var a=ItemObjects(itemOwner)[d.Item.Id].GetComponent<M4bGroundItemEffect>();
                var b=ItemObjects(itemRemote)[d.Item.Id].GetComponent<M4bGroundItemEffect>();
                Check(a.RingDiameter>.5f&&Mathf.Abs(a.RingDiameter-b.RingDiameter)<.0001f,"same item ring sizing on both peers "+d.Item.Kind);
                Check(Quaternion.Angle(a.transform.GetChild(1).localRotation,Quaternion.identity)<.001f,"floor ring does not rotate");
            }
            // Rebinding a newly visible snapshot must not replay the appearance animation.
            ClearItems.Invoke(itemRemote,null);RenderItems.Invoke(itemRemote,new object[]{peer.Snapshot});
            foreach(var obj in ItemObjects(itemRemote).Values)
                Check(Mathf.Abs(obj.GetComponent<M4bGroundItemEffect>().Model.localScale.x-1)<.001f,"rebind starts with stable model scale");
            await Delay(.65);
            var sample=ItemObjects(itemOwner)[ours[M4bKind.Glove]].GetComponent<M4bGroundItemEffect>();
            var position=sample.transform.position;var ringPosition=sample.transform.GetChild(1).position;var rotation=sample.Model.localRotation;var initialY=sample.Model.localPosition.y;
            await Delay(.5);
            Check(Vector3.Distance(sample.transform.position,position)<.0001f&&Vector3.Distance(sample.transform.GetChild(1).position,ringPosition)<.0001f,"root and ring stay at spawn");
            Check(Quaternion.Angle(rotation,sample.Model.localRotation)>15&&Mathf.Abs(sample.Model.localPosition.y-initialY)>.001f,"idle rotation and bob use gameplay clock");
            await Delay(2.1);
            Mark("Items_Pause_Resume");peerRecovery.TestMuteHeartbeat=true;await Wait(()=>recovery.GameplayPaused,"native pause",12);await Delay(.15);
            var frozen=sample.Model.localPosition;var frozenRotation=sample.Model.localRotation;await Delay(.3);
            Check(Vector3.Distance(frozen,sample.Model.localPosition)<.0001f&&Quaternion.Angle(frozenRotation,sample.Model.localRotation)<.001f,"pause freezes bob and rotation");
            peerRecovery.TestMuteHeartbeat=false;await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"native resume",12);await Delay(.2);
            Check(Quaternion.Angle(frozenRotation,sample.Model.localRotation)>1,"resume advances idle");
            // A snapshot-confirmed floor-to-inventory transfer hides the model immediately and retires the marker.
            var picked=peer.Snapshot;var pu=picked.Utilities;
            int pi=Enumerable.Range(0,M4bSnapshot.DropCapacity).First(i=>pu.Drop(i).Item.Id==ours[M4bKind.Glove]);
            var pickedItem=pu.Drop(pi).Item;pu.SetDrop(pi,default);var peerLeft=pu.Left;peerLeft.Q=pickedItem;pu.Left=peerLeft;picked.Utilities=pu;
            var retire=ItemObjects(itemRemote)[pickedItem.Id].GetComponent<M4bGroundItemEffect>();
            RenderItems.Invoke(itemRemote,new object[]{picked});
            Check(Retiring(itemRemote)==1&&!retire.Model.gameObject.activeSelf,"confirmed pickup hides model and begins marker exit");
            double tick=peer.Snapshot.MatchElapsed(match.ClockNow);float markerStart=retire.transform.GetChild(1).localScale.x;
            Check(retire.Draw(tick+.09)&&retire.transform.GetChild(1).localScale.x<markerStart,"pickup ring shrinks during 0.18 seconds");
            Check(!retire.Draw(tick+.20),"pickup marker completes before 0.20 seconds");
            ClearItems.Invoke(itemRemote,null);RenderItems.Invoke(itemRemote,new object[]{peer.Snapshot});
            // An expiration/removal without an inventory transfer must not produce pickup FX.
            var simulated=peer.Snapshot;var u=simulated.Utilities;int index=Enumerable.Range(0,M4bSnapshot.DropCapacity).First(i=>u.Drop(i).Item.Id==ours[M4bKind.Glove]);
            u.SetDrop(index,default);simulated.Utilities=u;RenderItems.Invoke(itemRemote,new object[]{simulated});Check(Retiring(itemRemote)==0,"non-pickup removal has no flash");
            RenderItems.Invoke(itemRemote,new object[]{peer.Snapshot});
            var reset=peer.Snapshot;u=reset.Utilities;M4bRules.Reset(ref u,u.Round+1,u.MatchGeneration,reset.MatchSeconds,u.Parameters);reset.Utilities=u;
            RenderItems.Invoke(itemRemote,new object[]{reset});Check(ItemObjects(itemRemote).Count==0&&Retiring(itemRemote)==0,"round reset clears ring and effects without pickup");
            await Delay(.2);await ItemPeers("peer rebind after reset fixture");
            Mark("Items_Pick_Glove");await ItemPickup(0,ours[M4bKind.Glove],true);authority.Request(0,M4bAction.Use);
            await Wait(()=>match.Snapshot.Utilities.Left.Glove&&!match.Snapshot.Utilities.Left.Q.Exists,"consume glove to free inventory");
            Mark("Items_Pick_Heal");await ItemPickup(0,ours[M4bKind.Heal],true);
            Mark("Items_Pick_Glue");await ItemPickup(0,ours[M4bKind.Glue],true);
            authority.Request(1,M4bAction.PlaceGlue,new Vector3(4,0,0));await Wait(()=>!match.Snapshot.Utilities.Left.E.Exists,"consume glue to free inventory");
            // Spawn and pickup in the first half-second; pickup remains authoritative.
            var p=new Vector3(-6,0,4);Seed(left,0,p+Vector3.back*1.08f);await Delay(.18);
            Mark("Items_Respawn_Immediate_Pick");Check(authority.TestSpawn(0,M4bKind.Glove,p),"respawn glove fixture");await Delay(.10);
            var fresh=LiveDrops(match.Snapshot).Single(d=>d.Side==0&&d.Item.Kind==M4bKind.Glove);
            Check(match.Snapshot.MatchElapsed(match.ClockNow)-(fresh.ExpiresAt-fresh.Item.DropRemaining)<M4bGroundItemEffect.SpawnSeconds,"pickup requested during appearance");
            match.GetComponent<M0dBallState>().RequestPickup();await Wait(()=>match.Snapshot.Utilities.Left.E.Id==fresh.Item.Id,"immediate appearance pickup accepted");
            await Delay(.3);await ItemPeers("immediate pickup has no ghost");
            File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"pickup_effects_results.txt"),results);
            Debug.Log("PICKUP_EFFECTS_NATIVE_PASS "+results.Count);
        }
    }
}
