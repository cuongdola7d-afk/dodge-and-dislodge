using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool CherryBall=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="cherry-ball";
  public static void RunCherryBallBatch(){batch=true;SessionState.SetBool("dd.male.batch",true);
   try{CherryBallTools.Validate();CameraControlsChecks.Run();ChargeMoveJumpChecks.Run();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();}catch(Exception e){Fail(e);}}
  static void CheckBallView(M0dArena a,string who){
   var go=a.RenderedBall;Check(go&&go.activeInHierarchy,who+" ball visible");var f=go.GetComponent<MeshFilter>();var r=go.GetComponent<MeshRenderer>();
   Check(f.sharedMesh.name.Contains("Dodgeball")&&f.sharedMesh.GetIndexCount(0)/3==1224,who+" imported 1224 triangle sphere");
   // Lần sửa 016: plus one navy outline renderer (inverted hull child, Resources/BallOutline shader).
   var outlines=go.GetComponentsInChildren<Renderer>(true).Where(x=>x.name=="M0d ball outline").ToArray();
   Check(go.GetComponentsInChildren<Renderer>(true).Length-outlines.Length==1&&r.sharedMaterials.Length==1,who+" one ball mesh renderer/material");
   Check(outlines.Length==1&&outlines[0].sharedMaterial&&outlines[0].sharedMaterial.shader.name=="DodgeDislodge/BallOutline"&&outlines[0].shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,who+" one navy outline renderer, no shadow");
   Check(go.GetComponentsInChildren<Collider>(true).Length==0&&go.GetComponentsInChildren<Rigidbody>(true).Length==0&&go.GetComponentsInChildren<Animator>(true).Length==0,who+" visual has no physics or rig");
   Check(Vector3.Distance(go.transform.lossyScale,Vector3.one*a.Settings.Diameter)<.00001f&&Vector3.Distance(r.bounds.size,Vector3.one*a.Settings.Diameter)<.00001f&&Vector3.Distance(r.bounds.center,go.transform.position)<.00001f,who+" diameter .30m and centered pivot, scaled exactly once");
   // Lần sửa 015: BallSettings.BallVisualMaterialOverride (a ball colour variant) replaces the cherry material when set.
   var expected=a.Settings.BallVisualMaterialOverride?a.Settings.BallVisualMaterialOverride:a.Settings.BallVisualPrefab.GetComponent<MeshRenderer>().sharedMaterial;
   Check(r.sharedMaterial==expected&&r.sharedMaterial.GetColor("_BaseColor")==Color.white&&(a.Settings.BallVisualMaterialOverride||r.sharedMaterial.GetTexture("_BaseMap").name.Contains("Cherry")),who+" configured ball albedo preserved ("+expected.name+"), no LOW/HIGH material tint");
  }
  static async Task CherryBallSuite(){
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>(FindObjectsSortMode.None))v.ShowCapsuleWire=false;
   var ownerArena=M0dArena.Instance;ownerArena.gameObject.layer=30;Layers(ownerArena.RenderedBall,30);((GameObject)typeof(M0dArena).GetField("_shadow",F).GetValue(ownerArena)).layer=30;((LineRenderer)typeof(M0dArena).GetField("_trail",F).GetValue(ownerArena)).gameObject.layer=30;
   var peerObject=new GameObject("TEST peer-only ball view");peerObject.SetActive(false);peerObject.layer=31;var peerArena=peerObject.AddComponent<M0dArena>();peerArena.Settings=ownerArena.Settings;peerArena.EditorViewManager=client;peerObject.SetActive(true);
   await Wait(()=>peerArena.RenderedBall!=null,"peer view initialized from actual peer snapshot");Check(M0dArena.Instance==ownerArena,"peer fixture does not replace production singleton");
   var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6b.M6bMatchUi>();var doc=ui.GetComponent<UnityEngine.UIElements.UIDocument>();var panel=UnityEngine.Object.Instantiate(doc.panelSettings);var uiTarget=new RenderTexture(960,540,0,RenderTextureFormat.ARGB32);uiTarget.Create();panel.targetTexture=uiTarget;panel.clearColor=true;panel.colorClearValue=Color.clear;
   typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("Unsubscribe",F).Invoke(ui,null);doc.panelSettings=panel;doc.enabled=true;doc.rootVisualElement.Add((UnityEngine.UIElements.VisualElement)typeof(DodgeDislodge.M6b.M6bMatchUi).GetField("tree",F).GetValue(ui));Set(ui,"documentRoot",doc.rootVisualElement);
   var frontTree=doc.rootVisualElement.Q("frontend");if(frontTree!=null)frontTree.style.display=DisplayStyle.None;
   // Presentation-only HUD evidence: bind the actual native snapshot to existing source render methods.
   // The fixture keeps frontend/input polling disabled; this does not claim end-to-end UI input coverage.
   Set(ui,"snapshot",match.Snapshot);Set(ui,"recovery",recovery.Snapshot);Set(ui,"motion",left.Snapshot);Set(ui,"localSlot",0);Set(ui,"now",match.ClockNow);Set(ui,"game",match.Snapshot.MatchElapsed(match.ClockNow));Set(ui,"roundClock",match.Snapshot.RoundElapsed(match.ClockNow));
   typeof(DodgeDislodge.M6b.M6bMatchUi).GetProperty("ScreenState").SetValue(ui,DodgeDislodge.M6b.M6bScreen.Hud);
   ui.Root.style.display=DisplayStyle.Flex;typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderHud",F).Invoke(ui,null);typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderOverlay",F).Invoke(ui,new object[]{false});
   await Delay(.2);capture.UiOverlay=uiTarget;Debug.Log("[Evidence UI] bound presentation root="+ui.Root.resolvedStyle.display+" rect="+ui.Root.worldBound);Check(ui.Root.resolvedStyle.display==DisplayStyle.Flex&&ui.Root.worldBound.width>0,"source HUD presentation bound to real snapshot; no UI input claim");
   capture.UiRefresh=()=>{Set(ui,"snapshot",match.Snapshot);Set(ui,"recovery",recovery.Snapshot);Set(ui,"motion",left.Snapshot);Set(ui,"now",match.ClockNow);Set(ui,"game",match.Snapshot.MatchElapsed(match.ClockNow));Set(ui,"roundClock",match.Snapshot.RoundElapsed(match.ClockNow));typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderHud",F).Invoke(ui,null);typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderCharge",F).Invoke(ui,null);};
   drive.Input=default;drive.Input.Aim=Vector3.right;Seed(left,0,new Vector3(-7,0,-3));Seed(right,1,new Vector3(6,0,6));
   for(int view=0;view<3;view++){
    capture.Side=view>0;capture.BallCloseup=view>0;capture.RemoteView=view==2;capture.BallArena=view==2?peerArena:ownerArena;
    Mark("CherryBall_Reset_Free_"+view);await Receiver(0);Seed(left,0,new Vector3(-7,0,-3));await Delay(.35);CheckBallView(ownerArena,"owner reset");CheckBallView(peerArena,"reader reset");
    Mark("CherryBall_Held_"+view);await Pickup(0);Seed(left,0,new Vector3(-7,0,-3));await Delay(.5);CheckBallView(ownerArena,"owner held");CheckBallView(peerArena,"reader held");
    foreach(var kind in new[]{M0dShotKind.Low,M0dShotKind.High})foreach(float charge in new[]{0f,1f}){
     Mark("CherryBall_Setup");drive.Input.Crouch=false;await Pickup(0);Seed(left,0,new Vector3(-8,0,-3));Seed(right,1,new Vector3(6,0,6));await Delay(.15);var rotation=ownerArena.RenderedBall.transform.rotation;
     capture.TestCharge=charge;Mark("CherryBall_"+kind+"_Charge"+charge+"_"+view);ulong shot=match.Snapshot.Ball.ShotId;
     match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,charge);await Wait(()=>match.Snapshot.Ball.ShotId>shot&&peer.Snapshot.Ball.ShotId==match.Snapshot.Ball.ShotId,"accepted and replicated shot");
     CheckBallView(ownerArena,"owner flight");CheckBallView(peerArena,"reader flight");
     Check(Mathf.Abs(match.Snapshot.Ball.LaunchSpeed-(charge==0?match.Snapshot.Ball.Loop.MinimumSpeed:match.Snapshot.Ball.Loop.MaximumSpeed))<.001f,"charge still changes configured launch speed only");
     if(kind==M0dShotKind.High){Check(match.Snapshot.Ball.HoldsHighHeight&&Mathf.Abs(match.Snapshot.Ball.Position.y-1.6f)<.001f,"HIGH first phase remains level");await Wait(()=>match.Snapshot.Ball.WallBounces>0,"real HIGH wall contact",3);await Wait(()=>match.Snapshot.Ball.Position.y<1.59f,"HIGH falls after real wall",2);}
     await Wait(()=>match.Snapshot.Ball.HasTouchedFloor,"real floor contact",4);await Delay(.2);CheckBallView(ownerArena,"owner after floor");CheckBallView(peerArena,"reader after floor");
     Check(Quaternion.Angle(rotation,ownerArena.RenderedBall.transform.rotation)<.0001f,"existing renderer has no ball spin; no physics added");await Receiver(0);
    }
    drive.Input.Crouch=true;Mark("CherryBall_Crouch_Held_"+view);await Pickup(0);await Delay(.4);CheckBallView(ownerArena,"owner crouch held");drive.Input.Crouch=false;
    if(view==0){ui.enabled=false;doc.enabled=false;capture.UiOverlay=null;capture.UiRefresh=null;}
   }
   capture.Side=false;capture.BallCloseup=false;capture.RemoteView=false;capture.BallArena=ownerArena;
   var floor=DodgeDislodge.M4c.M4cPrototype.Instance;floor.enabled=false;var palette=floor.Settings.Capture();var oldFloorScale=floor.Surface.localScale;
   await Pickup(0);Seed(left,0,new Vector3(-11,0,-4));drive.Input.Aim=Vector3.left;await Delay(.15);
   foreach(bool danger in new[]{false,true}){
    palette.Stage=danger?1:0;palette.Warning=!danger;float factor=Mathf.Sqrt(palette.FirstArea);palette.HalfWidth=danger?palette.InitialWidth*factor:palette.InitialWidth;palette.HalfDepth=danger?palette.InitialDepth*factor:palette.InitialDepth;
    typeof(DodgeDislodge.M4c.M4cPrototype).GetMethod("RenderFloor",F).Invoke(floor,new object[]{palette});
    Check(floor.Surface.localScale==oldFloorScale,"palette-only test preserves physical floor dimensions");
    for(int close=0;close<2;close++){capture.Side=close==1;capture.BallCloseup=close==1;Mark("CherryBall_"+(danger?"Danger":"Warning")+"_PaletteOnly_"+close);await Delay(.45);}
   }
   typeof(DodgeDislodge.M4c.M4cPrototype).GetMethod("RenderFloor",F).Invoke(floor,new object[]{floor.Settings.Capture()});floor.enabled=true;capture.Side=false;capture.BallCloseup=false;
   Mark("CherryBall_Absent_Reset_NoDuplicate");var ballId=ownerArena.RenderedBall;var next=match.Snapshot;next.Ball.Mode=M0dBallMode.Absent;next.Ball.CanDamage=false;
   Check(match.TryCommitBall(next,match.Snapshot.Revision),"fixture absence snapshot committed");await Wait(()=>!ownerArena.RenderedBall.activeSelf&&!peerArena.RenderedBall.activeSelf,"absence hides both views");
   await Receiver(0);await Wait(()=>ownerArena.RenderedBall.activeSelf&&peerArena.RenderedBall.activeSelf,"reset shows both views");Check(ownerArena.RenderedBall==ballId,"reset reuses sole ball visual");
   Mark("CherryBall_LOW_Damage_Ragdoll_Regression");match.TryDebug(M0bDebugOperation.Hp,0,3);await HitShot(M0dShotKind.Low,false);CheckBallView(ownerArena,"owner after damage");
   Check(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r=>r.gameObject.name=="M0d ball - LOCAL SNAPSHOT VISUAL")==2,"one ball per isolated owner/peer view; no old sphere copies");
   UnityEngine.Object.Destroy(peerObject);uiTarget.Release();UnityEngine.Object.Destroy(uiTarget);UnityEngine.Object.Destroy(panel);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"ball_native_results.txt"),results);Mark("Complete");
  }
 }
}
