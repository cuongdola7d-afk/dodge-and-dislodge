using System;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEditor;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
 static bool GlueTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="glue-animation";
 static M4bGlueVisual remoteGlue;static M4bPrototype glueUi;
 static double GlueClock=>match.Snapshot.MatchElapsed(match.ClockNow);
 static M4bZone LatestGlue(int slot)=>Enumerable.Range(0,16).Select(i=>match.Snapshot.Utilities.Zone(i)).Where(z=>z.Id!=0&&z.Placer==slot).OrderByDescending(z=>z.Id).FirstOrDefault();
 static int GlueCell(int slot)=>match.Snapshot.Utilities.Peer(slot).Q.Kind==M4bKind.Glue?0:1;
 static void GlueAudit(){remoteGlue.Draw(peer.Snapshot,peer.Snapshot.MatchElapsed(peer.ClockNow));}
 static async Task GlueAim(int slot,Vector3 target){
 await Wait(()=>HealState(slot).Playable&&!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"playable before aim",16);var p=match.Snapshot.Utilities.Peer(slot);if(p.Q.Kind!=M4bKind.Glue&&p.E.Kind!=M4bKind.Glue)Check(match.GetComponent<M4bState>().TestGrant(slot,M4bKind.Glue),"grant glue fixture");await Wait(()=>peer.Snapshot.Utilities.Equals(match.Snapshot.Utilities),"inventory synchronized");
 HealState(slot).Request(GlueCell(slot),M4bAction.AimGlue);await Wait(()=>match.Snapshot.Utilities.Peer(slot).GlueAiming,"aim accepted");await Delay(.20);
 var view=HealView(slot);var display=(slot==0?left:right).PresentationSnapshot;display.Feet=(slot==0?left:right).PresentationFeet;Check(Vector3.Distance(view.GluePropPosition,M4bGlueTrajectory.Start(display,view.HasPowerGlove))<.045f,"raised palm reaches authority launch socket without stretching");
 Check(HealView(slot).GluePropVisible&&HealView(slot,true).GluePropVisible,"male/female owner and remote raised prop");
 // Scripted pointer enters the same private rendering function; no second trajectory algorithm.
 if(slot==0){Set(glueUi,"preview",true);Set(glueUi,"cell",GlueCell(slot));Set(glueUi,"previewItem",match.Snapshot.Utilities.Peer(slot).Item(GlueCell(slot)).Id);Set(glueUi,"center",target);Set(glueUi,"legal",true);var args=new object[]{typeof(M4bPrototype).GetField("previewRing",F).GetValue(glueUi),"PRIVATE glue target",target,match.Snapshot.Utilities.Parameters.GlueRadius,new Color(1,.12f,.1f,.5f)};typeof(M4bPrototype).GetMethod("Circle",F).Invoke(glueUi,args);Set(glueUi,"previewRing",args[0]);}
 }
 static async Task GlueThrowCase(int slot,Vector3 target,string label){
 Mark(label+"_Aim");await GlueAim(slot,target);await Delay(1.15);HealClose(slot,"Glue"+label);await Wait(()=>HealState(slot).Playable,"resume after diagnostic camera",16);var before=match.Snapshot.Utilities.Peer(slot).Item(GlueCell(slot)).Id;
 var source=HealView(slot).GluePropPosition;var preview=new M4bZone{Start=source,Center=target};M4bGlueTrajectory.Configure(ref preview,match.Snapshot.Utilities.Parameters);Check(Vector3.Distance(M4bGlueTrajectory.Evaluate(preview,1),target)<.00001,"preview endpoint exact");
 await Wait(()=>HealState(slot).Playable,"playable before confirm",16);HealState(slot).Request(GlueCell(slot),M4bAction.PlaceGlue,target);if(slot==0)glueUi.CancelPreview("Scripted accepted click");await Wait(()=>LatestGlue(slot).Id!=0&&LatestGlue(slot).Center==target,"accepted fixed destination");var z=LatestGlue(slot);Mark(label+"_Throw");
 Check(match.Snapshot.Utilities.Peer(slot).Q.Id!=before&&match.Snapshot.Utilities.Peer(slot).E.Id!=before,"consumed once at acceptance");Check(!z.Active(GlueClock),"no glue before impact");
 await Wait(()=>LatestGlue(slot).Released,"authority release");z=LatestGlue(slot);Check(z.ImpactAt>z.ReleaseAt&&Math.Abs(z.ExpiresAt-z.ImpactAt-match.Snapshot.Utilities.Parameters.GlueSeconds)<.00001,"lifetime begins at landing");
 Check(Vector3.Distance(source,z.Start)<.10f,"stationary release starts at held grenade");await Wait(()=>peer.Snapshot.Utilities.Zone(Enumerable.Range(0,16).First(i=>match.Snapshot.Utilities.Zone(i).Id==z.Id)).Equals(LatestGlue(slot)),"peer receives same trajectory state");
 int index=Enumerable.Range(0,16).First(i=>match.Snapshot.Utilities.Zone(i).Id==z.Id);Check(!M4bRules.InGlue(match.Snapshot.Utilities,target,z.ImpactAt-.001),"target no slow before impact");
 if(label=="Glue_Held_Long"){
 recovery.enabled=peerRecovery.enabled=false;match.SetGameplayPaused(true);await Delay(.1);var frozenClock=GlueClock;var frozen=M4bGlueTrajectory.At(z,frozenClock);await Delay(.3);Check(Math.Abs(GlueClock-frozenClock)<.0001&&Vector3.Distance(frozen,M4bGlueTrajectory.At(z,GlueClock))<.00001,"production paused match clock freezes flight");match.SetGameplayPaused(false);recovery.enabled=peerRecovery.enabled=true;
 }
 await Wait(()=>GlueClock>=z.ImpactAt+.08,"real flight lands");Check(M4bRules.InGlue(match.Snapshot.Utilities,target,GlueClock),"landed circle activates");Check(remoteGlue.PuddleVisible(index),"remote public puddle visible");Check(!remoteGlue.FlightVisible(index),"landed grenade hidden");
 Check(!M4bRules.InGlue(match.Snapshot.Utilities,target+Vector3.forward*(match.Snapshot.Utilities.Parameters.GlueRadius+.01f),GlueClock),"irregular visual does not enlarge circle");
 Mark(label+"_Puddle");await Delay(.35);HealClose(slot,"GlueLand"+label);
 }
 static async Task GlueSuite(){
 M4bRegressionChecks.Run();foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
 M1ToyLook.SetTrial(true,true);capture.Width=1280;capture.Height=720;capture.Side=false;capture.RemoteView=false;capture.FastJpeg=true;capture.AuditMeshes=false;capture.CompactArenaLabel=true;capture.CompactTrialLabel="GLUE v001";
 var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);
 var peerBall=new GameObject("TEST remote ball render view");peerBall.layer=31;peerBall.SetActive(false);healPeerArena=peerBall.AddComponent<M0dArena>();healPeerArena.EditorViewManager=client;healPeerArena.Settings=M0dArena.Instance.Settings;peerBall.SetActive(true);
 remoteGlue=new GameObject("TEST remote glue snapshot view").AddComponent<M4bGlueVisual>();remoteGlue.gameObject.layer=31;capture.FrameAudit=GlueAudit;
 await GymSourceHud();Check(right.GetComponent<M0aCapsule>().SetCharacterChoice(1),"female shares glue clips");await Delay(.3);await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"initial render warmup resume",16);
 glueUi=M4bPrototype.Instance;glueUi.enabled=false; // pointer is injected below; no focus/UI automation during user's work
 Seed(left,0,new Vector3(-3,0,-5));Seed(right,1,new Vector3(3,0,-5));drive.FaceMovement=opponent.FaceMovement=false;drive.Input=opponent.Input=default;drive.Input.Aim=Vector3.right;opponent.Input.Aim=Vector3.left;
 capture.FrameAudit=()=>{GlueAudit();typeof(M4bPrototype).GetMethod("Render",F).Invoke(glueUi,new object[]{match.Snapshot});if((bool)typeof(M4bPrototype).GetField("preview",F).GetValue(glueUi))typeof(M4bPrototype).GetMethod("DrawGlueArc",F).Invoke(glueUi,new object[]{match.Snapshot,left,true});};
 Mark("Glue_Move_Target_Cancel");await GlueAim(0,new Vector3(4,0,-5));drive.Input.Direction=Vector3.forward;await Delay(.5);Set(glueUi,"center",new Vector3(6,0,-3));await Delay(.5);drive.Input.Direction=default;
 Check(left.Snapshot.Feet.z>-4,"aim keeps existing movement gates");glueUi.CancelPreview("Scripted right click");await Delay(.25);Check(!HealView(0).GluePropVisible,"cancel clears own and remote held prop");
 foreach(int slot in new[]{0,1}){
 var driver=slot==0?drive:opponent;driver.Input.Crouch=true;await Delay(.4);Mark("Glue_Crouch_Check");await GlueAim(slot,new Vector3(slot==0?4:-4,0,-4));HealClose(slot,"GlueCrouch"+slot);HealState(slot).Request(GlueCell(slot),M4bAction.CancelGlue);glueUi.CancelPreview("Scripted crouch cancel");driver.Input.Crouch=false;await Delay(.4);
 }
 Seed(left,0,new Vector3(-3,0,-5));Seed(right,1,new Vector3(3,0,-5));await Delay(.2);
 await GlueThrowCase(0,new Vector3(3,0,-5),"Glue_Male");glueUi.CancelPreview("Scripted cancel/confirm");
 Mark("Glue_Female_EnterExit");opponent.Input.Direction=Vector3.forward;await Delay(1.6);opponent.Input.Direction=default;Check(!M4bRules.InGlue(match.Snapshot.Utilities,right.Snapshot.Feet,GlueClock),"female walks out of region");opponent.Input.Direction=Vector3.back;await Delay(.9);opponent.Input.Direction=default;Check(M4bRules.InGlue(match.Snapshot.Utilities,right.Snapshot.Feet,GlueClock),"female walks back into active region");
 await GlueThrowCase(1,new Vector3(-3,0,-5),"Glue_Female");
 Mark("Glue_Invalid_Cancel");await GlueAim(0,new Vector3(5,0,-4));ulong token=match.Snapshot.Utilities.Left.Item(GlueCell(0)).Id;HealState(0).Request(GlueCell(0),M4bAction.PlaceGlue,new Vector3(-4,0,0));await Delay(.12);Check(match.Snapshot.Utilities.Left.Item(GlueCell(0)).Id==token,"invalid own-floor target retains item");HealState(0).Request(GlueCell(0),M4bAction.CancelGlue);glueUi.CancelPreview("Scripted cancel/confirm");await Delay(.35);Check(!HealView(0).GluePropVisible&&match.Snapshot.Utilities.Left.Item(GlueCell(0)).Id==token,"cancel retains item and clears prop");
 await Pickup(0);await Delay(.3);Mark("Glue_HeldBall");await GlueAim(0,new Vector3(6,0,0));Check(!M0dArena.Instance.BallVisualVisible&&!healPeerArena.BallVisualVisible,"both peers hide only held ball renderer during glue");Check(match.Snapshot.Ball.Mode==M0dBallMode.Held,"ball stays held");HealState(0).Request(GlueCell(0),M4bAction.CancelGlue);glueUi.CancelPreview("Scripted cancel/confirm");await Wait(()=>M0dArena.Instance.BallVisualVisible&&HealView(0).GripActive,"cancel restores current grip and held renderer");
 await GlueThrowCase(0,new Vector3(8,0,0),"Glue_Held_Long");glueUi.CancelPreview("Scripted cancel/confirm");await Wait(()=>M0dArena.Instance.BallVisualVisible,"ball visible after throw recovery");
 var saved=match.Snapshot;var active=LatestGlue(0);
 var shrunk=saved;shrunk.Utilities.Parameters.HalfWidth=1;shrunk.Utilities.Parameters.HalfDepth=1;Check(LatestGlue(0).Center==active.Center&&!M4bRules.InGlue(shrunk.Utilities,active.Center,active.ImpactAt+.1),"shrink clips effect to surviving floor without steering destination (snapshot fixture)");
 var beforeCount=Enumerable.Range(0,16).Count(i=>saved.Utilities.Zone(i).Id!=0);HealState(0).Request(0,M4bAction.PlaceGlue,new Vector3(4,0,0));await Delay(.15);Check(Enumerable.Range(0,16).Count(i=>match.Snapshot.Utilities.Zone(i).Id!=0)<=beforeCount,"repeated consumed item cannot create second flight");
 var copy=saved;M4bRules.End(ref copy.Utilities);Check(Enumerable.Range(0,16).All(i=>copy.Utilities.Zone(i).Id==0),"round end clears all pending flights/zones");
 foreach(float t in new[]{0,.25f,.5f,.75f,1})Check(Vector3.Distance(M4bGlueTrajectory.Evaluate(active,t),M4bGlueTrajectory.At(active,active.ReleaseAt+t*active.FlightSeconds))<.00001,"preview actual same calculation");
 var late=new GameObject("TEST late glue snapshot").AddComponent<M4bGlueVisual>();late.gameObject.layer=31;late.Draw(saved,active.ImpactAt+.10);late.Draw(saved,active.ImpactAt+.15);Check(late.SplashCount==0,"late reconstruction does not replay impact");UnityEngine.Object.Destroy(late.gameObject);
 
 Mark("Glue_Female_Held");await Pickup(1);opponent.Input.Aim=Vector3.left;await Delay(.15);await GlueThrowCase(1,new Vector3(-8,0,0),"Glue_Female_Held");await Wait(()=>M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible,"female current held ball restored both peers");
 Mark("Glue_Hit_During_Flight");Seed(left,0,new Vector3(-1,0,0));Seed(right,1,new Vector3(1,0,0));drive.Input.Aim=Vector3.right;opponent.Input.Aim=Vector3.left;await Delay(.2);await GlueAim(0,new Vector3(14,0,5));Check(M0dArena.Instance.BallVisualVisible&&healPeerArena.BallVisualVisible,"aim never hides other player's held ball");
 HealState(0).Request(GlueCell(0),M4bAction.PlaceGlue,new Vector3(14,0,5));glueUi.CancelPreview("Scripted confirm");await Wait(()=>LatestGlue(0).Center==new Vector3(14,0,5)&&LatestGlue(0).Released,"hit test grenade released");var flying=LatestGlue(0);
 var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="TEST collider across grenade flight";obstacle.GetComponent<Renderer>().enabled=false;obstacle.transform.position=M4bGlueTrajectory.Evaluate(flying,.5f);obstacle.transform.localScale=Vector3.one*.8f;
 int hp=match.Snapshot.Left.Hp;peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.Low,1);await Wait(()=>match.Snapshot.Left.Hp==hp-1,"real hit while grenade airborne",3);Check(GlueClock<flying.ImpactAt&&LatestGlue(0).Id==flying.Id,"hit cannot cancel released grenade");await Wait(()=>GlueClock>flying.ImpactAt+.05,"grenade survives collider and player hit");Check(M4bRules.InGlue(match.Snapshot.Utilities,flying.Center,GlueClock),"grenade ignores blocking collider and activates original target");UnityEngine.Object.Destroy(obstacle);
 await Wait(()=>match.Snapshot.Bodies.Left.Phase==DodgeDislodge.M3.M3Phase.Playing&&HealView(0).ModelVisible,"recover after native hit",18);Check(!HealView(0).GluePropVisible&&!HealView(0,true).GluePropVisible,"respawn/body lifecycle retires old aim/prop");
 Mark("Glue_Final");await Delay(1);System.IO.File.WriteAllLines(System.IO.Path.Combine(M1MaleIntegrationTools.Evidence,"glue_results.txt"),results);Debug.Log("GLUE_NATIVE_PASS assertions="+results.Count+" scripted local NGO UTP two peers; physical pointer and online NOT tested");
 }
 }
}
