using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M1;
using DodgeDislodge.M0d;
using DodgeDislodge.M4c;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  public static void FinishGym(){
   CleanupJumpFixture();
   var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();layout.ApplyGeometry();
   UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
   M6bProjectTools.Validate();
   Debug.Log("GYM_FINAL: source scene/prefab refs valid; cosmetic triangles="+layout.Gym.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3)+"; renderers="+layout.Gym.GetComponentsInChildren<Renderer>().Length+"; colliders="+layout.Gym.GetComponentsInChildren<Collider>().Length);
  }
  static bool GymCurrent=>DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="arena-current";
  static async Task GymSourceHud(){
   var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6b.M6bMatchUi>();var doc=ui.GetComponent<UIDocument>();var panel=UnityEngine.Object.Instantiate(doc.panelSettings);var uiTarget=new RenderTexture(capture.Width,capture.Height,0,RenderTextureFormat.ARGB32);uiTarget.Create();panel.targetTexture=uiTarget;panel.clearColor=true;panel.colorClearValue=Color.clear;
   typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("Unsubscribe",F).Invoke(ui,null);doc.panelSettings=panel;doc.enabled=true;doc.rootVisualElement.Add((VisualElement)typeof(DodgeDislodge.M6b.M6bMatchUi).GetField("tree",F).GetValue(ui));Set(ui,"documentRoot",doc.rootVisualElement);
   var front=doc.rootVisualElement.Q("frontend");if(front!=null)front.style.display=DisplayStyle.None;
   Set(ui,"localSlot",0);typeof(DodgeDislodge.M6b.M6bMatchUi).GetProperty("ScreenState").SetValue(ui,DodgeDislodge.M6b.M6bScreen.Hud);ui.Root.style.display=DisplayStyle.Flex;
   Action refresh=()=>{Set(ui,"snapshot",match.Snapshot);Set(ui,"recovery",recovery.Snapshot);Set(ui,"motion",left.Snapshot);Set(ui,"now",match.ClockNow);Set(ui,"game",match.Snapshot.MatchElapsed(match.ClockNow));Set(ui,"roundClock",match.Snapshot.RoundElapsed(match.ClockNow));typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderHud",F).Invoke(ui,null);typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderCharge",F).Invoke(ui,null);
    // The evidence HUD targets a texture, not the Editor Game View. Preserve source logic,
    // converting only the charge badge coordinates to that texture's panel viewport.
    if(DodgeDislodge.M2.M2Prototype.Instance.Charge.Active){var q=capture.GameplayCamera.WorldToViewportPoint(left.Snapshot.Feet+Vector3.up*.15f);var badge=ui.Root.Q("charge");badge.style.left=Mathf.Clamp(q.x*ui.Root.worldBound.width-61,0,ui.Root.worldBound.width-122);badge.style.top=Mathf.Clamp((1-q.y)*ui.Root.worldBound.height+20,0,ui.Root.worldBound.height-50);}
   };refresh();typeof(DodgeDislodge.M6b.M6bMatchUi).GetMethod("RenderOverlay",F).Invoke(ui,new object[]{false});capture.UiRefresh=refresh;await Delay(.25);capture.UiOverlay=uiTarget;
   Check(ui.Root.resolvedStyle.display==DisplayStyle.Flex&&ui.Root.worldBound.width>0,"existing gameplay HUD rendered with real snapshots; no physical UI input claim");
  }
  static async Task GymArenaSuite(){
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   capture.Side=false;capture.RemoteView=false;capture.Width=1280;capture.Height=720;capture.CompactArenaLabel=true;capture.FastJpeg=true;capture.AuditMeshes=false;M1ToyLook.SetTrial(true,true);
   var c=M1Prototype.Instance.Settings;var p=M0dArena.Instance.Settings;float w=c.CourtHalfWidth,d=c.CourtHalfDepth;
   await Wait(()=>match.Snapshot.Arena.Enabled&&peer.Snapshot.Arena.Enabled,"replicated arena dimensions");
   var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
   Check(Mathf.Abs(w-layout.Profile.Width*.5f)<.001f&&Mathf.Abs(d-layout.Profile.Depth*.5f)<.001f&&p.CourtHalfWidth==w&&p.CourtHalfDepth==d,"movement/ball size from measured room profile");
   Check(Mathf.Abs(w-17.14f)<.001f&&Mathf.Abs(d-14.55f)<.001f,"measured room faces replace old inner bounds");
   Check(!GameObject.Find("M0d West wall")&&!GameObject.Find("M0d East wall")&&!GameObject.Find("M0d North wall")&&!GameObject.Find("M0d South wall (low, full court outer boundary)"),"old four inner wall objects removed");
   for(int i=0;i<4;i++){var wall=layout.Walls[i];float face=i<2?Mathf.Abs(wall.position.x)-wall.localScale.x*.5f:Mathf.Abs(wall.position.z)-wall.localScale.z*.5f;Check(Mathf.Abs(face-(i<2?w:d))<.001f,"main room wall face matches ball plane "+i);}
   Check(match.Snapshot.Arena.InitialWidth==peer.Snapshot.Arena.InitialWidth&&peer.Snapshot.Arena.InitialWidth==w&&peer.Snapshot.Arena.InitialDepth==d,"owner and peer agree on initial bounds");
   Check(c.WalkSpeed==4.5f&&c.SprintSpeed==7&&c.DashDistance==2.5f&&p.Diameter==.42f&&p.SlowSpeed==12&&p.FastSpeed==22,"movement/ball tuning unchanged");
   if(layout.PresentationPipeline){Check(QualitySettings.renderPipeline==layout.PresentationPipeline,"scene uses its configured presentation URP asset in Play Mode");Check(((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)layout.PresentationPipeline).shadowDistance>=100,"shadow range includes telephoto camera and far court");Check(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.enabled)==1,"one real directional light, no crowd/window light spam");Check(layout.Gym.GetComponentsInChildren<ReflectionProbe>().All(r=>r.mode==UnityEngine.Rendering.ReflectionProbeMode.Custom&&r.customBakedTexture&&r.refreshMode==UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting),"prebaked architecture cubemap persists after loading; no runtime refresh");}
   var shell=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>().Gym;Check(shell.GetComponentsInChildren<Collider>(true).Length==0,"gym cosmetic shell has no colliders");
   foreach(float aspect in new[]{16f/9,16f/10,4f/3}){var cam=capture.GameplayCamera;var framing=M1Prototype.Instance;M1CameraControls.FrameBroadcast(cam,aspect,w,d,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);foreach(float x in new[]{-w,w})foreach(float z in new[]{-d,d}){var q=cam.WorldToViewportPoint(new Vector3(x,0,z));Check(q.x>0&&q.x<1&&q.y>0&&q.y<1,"camera corner visible aspect="+aspect);}}
   // Frame the evidence at its actual aspect, not the batch Editor's Game View aspect.
   var broadcast=M1Prototype.Instance;broadcast.enabled=false;M1CameraControls.FrameBroadcast(capture.GameplayCamera,16f/9,w,d,broadcast.BroadcastActionHeight,broadcast.BroadcastPitch,broadcast.BroadcastFov,broadcast.CameraMargin,broadcast.BroadcastHorizontalFill,broadcast.BroadcastVerticalFill,broadcast.BroadcastTargetHeight);
   float nearLeft=capture.GameplayCamera.WorldToViewportPoint(new Vector3(-w,0,-d)).x,nearRight=capture.GameplayCamera.WorldToViewportPoint(new Vector3(w,0,-d)).x;
   Check(nearRight-nearLeft>.85f,"court occupies at least 85 percent of recording width without cropping");
   Check(Vector3.Distance(M1CameraControls.WorldMove(Vector2.up,capture.GameplayCamera.transform.rotation),Vector3.forward)<.001f&&Vector3.Distance(M1CameraControls.WorldMove(Vector2.right,capture.GameplayCamera.transform.rotation),Vector3.right)<.001f,"WASD camera basis remains unchanged");
   foreach(var point in new[]{new Vector3(-w*.8f,0,-d*.8f),new Vector3(w*.8f,0,d*.8f)}){var pixel=capture.GameplayCamera.WorldToScreenPoint(point);Check(M1CameraControls.FloorAim(capture.GameplayCamera,pixel,Vector3.zero,w,d,out var aim)&&Vector3.Distance(aim,point.normalized)<.001f,"mouse floor aim round trip after camera change");}
   await Wait(()=>!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"both peers ready for movement after shader warmup",15);
   await GymSourceHud();
   drive.FaceMovement=true;Seed(left,0,new Vector3(-w*.5f,0,0));Seed(right,1,new Vector3(w*.5f,0,0));drive.Input=default;opponent.Input=default;
   Mark("Arena_Walk_Across");drive.Input.Direction=Vector3.back;await Delay(1.3);drive.Input.Direction=Vector3.left;await Delay(1.4);drive.Input.Direction=default;
   Mark("Arena_Bounds_All_Edges");
   foreach(int slot in new[]{0,1}){var body=slot==0?left:right;var input=slot==0?drive:opponent;foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward}){
    var pos=new Vector3(slot==0?-w*.5f:w*.5f,0,0);if(direction.x!=0)pos.x=direction.x<0?(slot==0?-w+c.Radius+.05f:c.Radius+.05f):(slot==0?-c.Radius-.05f:w-c.Radius-.05f);else pos.z=direction.z*(d-c.Radius-.05f);
    Seed(body,slot,pos);input.Input.Direction=direction;await Delay(.16);input.Input.Direction=default;var clamped=M1MovementRules.Clamp(body.Snapshot.Feet,slot,c);Check(Vector3.Distance(body.Snapshot.Feet,clamped)<.001f,"native edge clamp "+slot+"/"+direction);
   }}
   Seed(right,1,new Vector3(w*.6f,0,d*.65f));
   foreach(bool high in new[]{false,true}){
    await Pickup(0);Seed(left,0,new Vector3(-w*.55f,0,-d*.3f));drive.Input=default;drive.Input.Aim=Vector3.right;drive.FaceMovement=false;
    Mark(high?"Arena_HIGH_Charge_Wall_Gravity":"Arena_LOW_Charge_Wall");AimStart(high);await AimHold(high,.6f);var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);ulong shot=match.Snapshot.Ball.ShotId;
    if(charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);ChargeFlag(false);
    await Wait(()=>match.Snapshot.Ball.ShotId>shot,"throw accepted");
    bool crossedOld=false;double wallDeadline=Time.realtimeSinceStartupAsDouble+4;while(match.Snapshot.Ball.WallBounces==0&&Time.realtimeSinceStartupAsDouble<wallDeadline){var b=match.Snapshot.Ball;if(b.Position.x>14.5f){crossedOld=true;break;}await Delay(.01);}
    Check(crossedOld,"ball passes removed old east wall without early bounce "+(high?"HIGH":"LOW"));
    await Wait(()=>match.Snapshot.Ball.WallBounces>0,"ball hits actual outer wall",4);Check(match.Snapshot.Ball.WallBounces>0,"wall bounce "+(high?"HIGH":"LOW"));Check(Mathf.Abs(match.Snapshot.Ball.Position.x)<=w-p.Diameter*.5f+.02f,"bounce respects radius at main room face");if(high){await Delay(.25);Check(!match.Snapshot.Ball.HoldsHighHeight&&match.Snapshot.Ball.Velocity.y<0,"HIGH enters gravity after wall");}await Delay(.5);
   }
   foreach(var direction in new[]{Vector3.left,Vector3.forward,Vector3.back}){
    await Pickup(0);Seed(left,0,new Vector3(-w*.45f,0,0));drive.Input=default;drive.Input.Aim=direction;drive.FaceMovement=false;
    Mark(direction.x<0?"Arena_West_MainWall_Bounce":direction.z>0?"Arena_North_MainWall_Bounce":"Arena_Near_Cutaway_Bounce");
    ulong shot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(direction,direction.z>0?M0dShotKind.High:M0dShotKind.Low,1);
    await Wait(()=>match.Snapshot.Ball.ShotId>shot,"other wall throw accepted");
    bool passed=false;double deadline=Time.realtimeSinceStartupAsDouble+4;
    while(match.Snapshot.Ball.WallBounces==0&&Time.realtimeSinceStartupAsDouble<deadline){var pos=match.Snapshot.Ball.Position;if(direction.x<0?pos.x < -14.5f:Mathf.Abs(pos.z)>9.3f){passed=true;break;}await Delay(.01);}
    Check(passed,"passes removed inner wall "+direction);await Wait(()=>match.Snapshot.Ball.WallBounces>0,"new outer wall bounce",4);Check(match.Snapshot.Ball.WallBounces==1,"single bounce at main room/cutaway face "+direction);await Delay(.2);
   }
   Mark("Arena_Hit_Recovery_Spawn");await HitShot(M0dShotKind.Low,false);Check(M4cFloor.Physical(match.Snapshot.Arena,left.Snapshot.Feet,c.Radius),"recovery remains on physical court");
   Mark("Arena_Utility_Spawn");await Wait(()=>Enumerable.Range(0,DodgeDislodge.M4b.M4bSnapshot.DropCapacity).Any(i=>match.Snapshot.Utilities.Drop(i).Item.Exists),"production utility spawn on enlarged floor",24);
   Check(Enumerable.Range(0,DodgeDislodge.M4b.M4bSnapshot.DropCapacity).Any(i=>match.Snapshot.Utilities.Drop(i).Item.Exists),"actual utility drop spawned, not an empty bounds assertion");
   Mark("Arena_Shrink_Warning_And_SafeZone");Seed(left,0,new Vector3(-w*.35f,0,0));Seed(right,1,new Vector3(w*.35f,0,0));drive.Input=default;drive.Input.Aim=Vector3.right;
   Check(match.GetComponent<M4cState>().TestNear(0),"advance fixture clock to first warning; production shrink logic unchanged");await Wait(()=>match.Snapshot.Arena.Warning,"yellow warning",6);await Delay(.3);await Wait(()=>match.Snapshot.Arena.Stage==1&&peer.Snapshot.Arena.Stage==1,"both peers shrink",6);await Delay(.5);
   Check(Mathf.Abs(match.Snapshot.Arena.HalfWidth-w*Mathf.Sqrt(.8f))<.001f&&peer.Snapshot.Arena.HalfWidth==match.Snapshot.Arena.HalfWidth,"80 percent safe area synced, physical boundary unchanged");
   foreach(var drop in Enumerable.Range(0,DodgeDislodge.M4b.M4bSnapshot.DropCapacity).Select(i=>match.Snapshot.Utilities.Drop(i)).Where(x=>x.Item.Exists))Check(M4cFloor.Contains(match.Snapshot.Arena,drop.Position),"item spawn remains within safe area");
   for(int milestone=1;milestone<4;milestone++){
    int stage=milestone+1;float scale=Mathf.Sqrt(match.Snapshot.Arena.Area(stage));Seed(left,0,new Vector3(-w*scale*.25f,0,0));Seed(right,1,new Vector3(w*scale*.25f,0,0));drive.Input=default;opponent.Input=default;
    Mark("Arena_SafeZone_Stage"+stage);Check(match.GetComponent<M4cState>().TestNear(milestone),"advance existing fixture clock for safe stage "+stage);await Wait(()=>match.Snapshot.Arena.Warning,"next shrink warning",6);await Wait(()=>match.Snapshot.Arena.Stage==stage&&peer.Snapshot.Arena.Stage==stage,"both peers at safe stage "+stage,6);await Delay(.6);Check(Mathf.Abs(match.Snapshot.Arena.HalfWidth-w*scale)<.001f,"safe stage "+stage+" keeps physical room fixed");
   }
   File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"arena_checks.txt"),results);Mark("Complete");
  }
 }
}
