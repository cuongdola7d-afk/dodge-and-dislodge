using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor {
 // Before/after stills of the real gameplay camera for visual changes.
 // Temp/VisualCapture.request = "<change folder> <truoc|sau|A..D|nhap_ten> [low|high|both] [all|state,state,...] [hud]"  ->  Temp/VisualCapture.result
 // "hud" (any position after the phase): the production match HUD (M6bMatchUi, real snapshots of the host view) is rendered
 // into its own 1920x1080 panel target and composited over the gameplay still; images are named <phase>_hud-<state>.png.
 // Defaults: high and the three states 1start,3highflight,5items. States: 1start 2holdrun 3highflight 4ragdoll 5items.
 // Ball survey states (2026-11-18): b1floor b1edge b1far (free ball resting: centre honey floor / red border corner / far side),
 // b2held, b3charge (real charge via the M2 charge state, aim line shown), b4low (real LOW in flight), b5high (real HIGH
 // at the centre line), b6highfall (HIGH falling after its first wall), b7dead (Free after a floor contact: no damage,
 // still moving), b8fire (glove fixture grant, real fire throw), b9pickup (thrown ball at rest, PICKUP window running).
 // Every ball still also writes "BALLPX <state> x y r" (1920x1080 image pixels, y down) for contrast measurement.
 // b1line (2026-11-18, lần sửa 015): free ball resting ON the red three-point arc (floor point under image pixel 1312,700).
 // Phase A / B / C: the ball visual uses Art/Props/DodgeballVariants_v001/DD_Dodgeball_Variant<phase>.mat for the run
 // (renderer materials only, the BallSettings asset is not written). LANDPX notes the HIGH landing ring when it is shown.
 // Images: <Previews root>/<change folder>/<phase>_tran-<state>.png (tran-low-<state> for Low); existing names are skipped,
 // never overwritten. SO-SANH sheets are rebuilt afterwards (PreviewFolders.BuildSheets).
 // No Prepare, no asset or scene write, saved appearance (PlayerPrefs) and Low/High choice restored.
 // LIMITS: Editor Play Mode, off-screen 1920x1080 render request of the gameplay camera, HUD only with "hud", host view of the
 // one-process host+client loopback fixture (simulated Auth/Lobby). Not the Player exe and not a cloud room.
 public static partial class M1MaleGameplayChecks {
  const string VisualPending="dd.visualcapture.pending",VisualArgs="dd.visualcapture.args",VisualRequest="Temp/VisualCapture.request",VisualResult="Temp/VisualCapture.result";
  const int VisualWidth=1920,VisualHeight=1080;const string DefaultStates="1start,3highflight,5items";static readonly string[] AllStates={"1start","2holdrun","3highflight","4ragdoll","5items","b1floor","b1edge","b1far","b2held","b3charge","b4low","b5high","b6highfall","b7dead","b8fire","b9pickup","b1line"};
  // Fixed look so before/after pairs match. Left = host owner (slot 0), right = loopback client (slot 1).
  const string LeftHair="hair.soft_mullet.brown.v1",LeftOutfit="outfit.navy_tracksuit.male.v1",LeftAccessory="accessory.headphones.v1";
  const string RightHair="hair.double_bubble_braids.brown.v1",RightOutfit="outfit.coral_hoodie.female.v1",RightAccessory="accessory.gold_chain.v1";
  static bool visualRunning;static readonly List<string> visualLog=new List<string>();
  [InitializeOnLoadMethod]static void VisualHook(){EditorApplication.update+=VisualTick;}
  static void VisualTick(){
   if(visualRunning||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(VisualRequest)){
    // Import files changed on disk first (an Editor in the background does not auto-refresh); wait if that started a compile.
    AssetDatabase.Refresh();if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
    string text=File.ReadAllText(VisualRequest).Trim();File.Delete(VisualRequest);var parts=text.Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    bool hud=parts.Skip(2).Contains("hud");parts=parts.Take(2).Concat(parts.Skip(2).Where(s=>s!="hud")).ToArray();
    string quality=parts.Length>2?parts[2]:"high",states=parts.Length>3?parts[3]:DefaultStates;if(states=="all")states=string.Join(",",AllStates);
    if(parts.Length<2||parts.Length>4||!PreviewFolders.ValidFolder(parts[0])||!PreviewFolders.ValidPhase(parts[1])||(quality!="low"&&quality!="high"&&quality!="both")||states.Split(',').Any(s=>!AllStates.Contains(s))){File.WriteAllText(VisualResult,"FAIL request: expected "+PreviewFolders.Usage+" [low|high|both] [all|"+string.Join(",",AllStates)+"], got: "+text+"; nothing was run\n");return;}
    parts=new[]{parts[0],parts[1],quality,states,hud?"hud":"nohud"};
    var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(VisualResult,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+" (active="+scene.path+", dirty="+scene.isDirty+"); nothing was run\n");return;}
    File.WriteAllText(VisualResult,"ENTERING PLAY MODE\n");UnityEditor.SessionState.SetString(VisualArgs,string.Join(" ",parts));UnityEditor.SessionState.SetBool(VisualPending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&UnityEditor.SessionState.GetBool(VisualPending,false)){UnityEditor.SessionState.SetBool(VisualPending,false);visualRunning=true;VisualRun(UnityEditor.SessionState.GetString(VisualArgs,"").Split(' '));}
  }
  static void Note(string line){visualLog.Add(line);File.WriteAllText(VisualResult,"RUNNING\n"+string.Join("\n",visualLog)+"\n");}
  static Color32[] RenderGameplay(Camera camera){
   int samples=GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p?Mathf.Max(1,p.msaaSampleCount):1;
   var target=RenderTexture.GetTemporary(VisualWidth,VisualHeight,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,samples);
   camera.aspect=(float)VisualWidth/VisualHeight;camera.cullingMask=(camera.cullingMask&~(1<<28)&~(1<<31))|(1<<30); // host view: layer 30 = host objects, 31 = client copies
   RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
   RenderTexture resolved=null;if(samples>1){resolved=RenderTexture.GetTemporary(VisualWidth,VisualHeight,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Graphics.Blit(target,resolved);}
   var previous=RenderTexture.active;RenderTexture.active=resolved?resolved:target;var texture=new Texture2D(VisualWidth,VisualHeight,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,VisualWidth,VisualHeight),0,0);texture.Apply();
   var pixels=texture.GetPixels32();RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(texture);if(resolved)RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(target);return pixels;
  }
  // Premultiplied UI over the scene, as M1GameplayTrialCapture does for its UiOverlay.
  static void Composite(Color32[] scene,RenderTexture ui){
   var previous=RenderTexture.active;RenderTexture.active=ui;var texture=new Texture2D(VisualWidth,VisualHeight,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,VisualWidth,VisualHeight),0,0);texture.Apply();RenderTexture.active=previous;
   var top=texture.GetPixels32();UnityEngine.Object.DestroyImmediate(texture);
   for(int i=0;i<scene.Length;i++){int inv=255-top[i].a;scene[i]=new Color32((byte)Mathf.Min(255,top[i].r+scene[i].r*inv/255),(byte)Mathf.Min(255,top[i].g+scene[i].g*inv/255),(byte)Mathf.Min(255,top[i].b+scene[i].b*inv/255),255);}
  }
  static void SavePng(Color32[] pixels,string path){var texture=new Texture2D(VisualWidth,VisualHeight,TextureFormat.RGB24,false);texture.SetPixels32(pixels);texture.Apply();using(var stream=new FileStream(path,FileMode.CreateNew)){var bytes=texture.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}UnityEngine.Object.DestroyImmediate(texture);}
  static double MeanDifference(Color32[] a,Color32[] b){double sum=0;for(int i=0;i<a.Length;i+=7)sum+=(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b))/765.0;return sum/((a.Length+6)/7);}
  // Prediction check (lần sửa 015): predicted point (now, from the authority snapshot) vs the authority's real first floor
  // contact, solved inside the last snapshot interval before HasTouchedFloor turned true. Kept out of VisualRun (stack size).
  static async Task<string> LandingCheck(){
   if(!M0dBallRules.PredictFloorContact(match.Snapshot,M0dArena.Instance.Settings,out var predicted))return "LANDCHECK no prediction at capture time";
   var last=match.Snapshot.Ball;double end=Time.realtimeSinceStartupAsDouble+4;
   while(!match.Snapshot.Ball.HasTouchedFloor&&match.Snapshot.Ball.Mode==M0dBallMode.Attack&&Time.realtimeSinceStartupAsDouble<end){last=match.Snapshot.Ball;await Task.Yield();}
   var hit=match.Snapshot.Ball;if(!hit.HasTouchedFloor)return "LANDCHECK ball never touched the floor (mode "+hit.Mode+")";
   float g=last.Gravity,h=last.Position.y-M0dArena.Instance.Settings.Radius,vy=last.Velocity.y,s=(vy+Mathf.Sqrt(Mathf.Max(0,vy*vy+2*g*h)))/g;
   var real=last.Position+new Vector3(last.Velocity.x,0,last.Velocity.z)*s;real.y=0;
   return "LANDCHECK predicted="+predicted.ToString("F2")+" actual="+real.ToString("F2")+" error="+Vector3.Distance(predicted,real).ToString("F3")+" m (last pre-contact "+last.Position.ToString("F2")+" v="+last.Velocity.ToString("F1")+"; first contact snapshot "+hit.Position.ToString("F2")+")";
  }
  static async void VisualRun(string[] args){
   string task=args[0],phase=args[1],which=args[2],outcome;var wanted=args[3].Split(',');bool withHud=args.Length>4&&args[4]=="hud";RenderTexture hudTarget=null;visualLog.Clear();results.Clear();
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   var graphics=DodgeDislodge.M6b.M6bGraphics.Instance;bool originalHigh=graphics&&graphics.High;M1Prototype framing=null;int written=0,skipped=0;
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/VisualCapture");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
   try{
    File.WriteAllText(VisualResult,"RUNNING\n");await Delay(3);
    var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6a.M6aFrontend>();if(!ui||ui.Current!=DodgeDislodge.M6a.M6aFrontend.View.Main)throw new Exception("actual M6bFrontend Main not shown");
    graphics=DodgeDislodge.M6b.M6bGraphics.Instance;if(!graphics)throw new Exception("M6bGraphics not installed; Low/High cannot be selected");originalHigh=graphics.High;
    string folder=PreviewFolders.Ensure(task);
    Note("request folder="+task+" phase="+phase+" quality="+which+" states="+args[3]+" path="+folder);
    Warmup();await Setup(true);capture.RecordFrames=false;
    // The fixture recorder draws a TEST_EVIDENCE_HUD text label in front of the camera every LateUpdate. Stop it and hide the label: stills must show only the game.
    capture.StopCapture();foreach(var label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(label.name=="TEST_EVIDENCE_HUD")label.gameObject.SetActive(false);
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    var camera=capture.GameplayCamera;framing=M1Prototype.Instance;framing.enabled=false;
    Material variant=null;if(phase=="A"||phase=="B"||phase=="C"){variant=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/DodgeballVariants_v001/DD_Dodgeball_Variant"+phase+".mat");if(!variant)throw new Exception("ball variant material "+phase+" missing");Note("BALL VARIANT "+phase+": "+AssetDatabase.GetAssetPath(variant)+" (renderer materials for this run only)");}
    void ApplyVariant(){if(!variant||!M0dArena.Instance.RenderedBall)return;foreach(var r in M0dArena.Instance.RenderedBall.GetComponentsInChildren<Renderer>(true)){var list=r.sharedMaterials;for(int i=0;i<list.Length;i++)list[i]=variant;r.sharedMaterials=list;}}
    if(withHud){
     // Same route as the HUD suites: the HUD tree moves to a panel copy that renders into a 1920x1080 target, then the
     // production Update/LateUpdate drive it from the real match (no synthetic snapshots).
     capture.Width=VisualWidth;capture.Height=VisualHeight;await GymSourceHud();capture.UiRefresh=null;capture.UiOverlay=null;
     var hudUi=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6b.M6bMatchUi>(FindObjectsInactive.Include);hudUi.GetComponent<DodgeDislodge.M6a.M6aFrontend>().Show(DodgeDislodge.M6a.M6aFrontend.View.Gameplay);hudUi.enabled=true;
     hudTarget=hudUi.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings.targetTexture;
     await Wait(()=>hudUi.ScreenState==DodgeDislodge.M6b.M6bScreen.Hud&&hudUi.Root.resolvedStyle.display==UnityEngine.UIElements.DisplayStyle.Flex,"production HUD shown",25);
     Note("HUD: production M6bMatchUi composited from a "+hudTarget.width+"x"+hudTarget.height+" panel target (host view)");
    }
    // Same broadcast framing as the game, evaluated at a fixed 16:9 instead of the Game view's current shape. No camera value is edited.
    M1CameraControls.FrameBroadcast(camera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);
    // Fixed appearance. The client owner is written first; only the host owner follows later store revisions.
    var rightCapsule=right.GetComponent<M0aCapsule>();var leftCapsule=left.GetComponent<M0aCapsule>();
    var look=M1AppearanceStore.Load();look.Character=1;look.SetHair(1,RightHair);look.SetOutfit(1,RightOutfit);look.SetAccessory(1,RightAccessory);if(!M1AppearanceStore.Save(look,out string error))throw new Exception("right look rejected: "+error);
    Check(rightCapsule.SetCharacterChoice(1),"client owner writes fixed female look");
    look=M1AppearanceStore.Load();look.Character=0;look.SetHair(0,LeftHair);look.SetOutfit(0,LeftOutfit);look.SetAccessory(0,LeftAccessory);if(!M1AppearanceStore.Save(look,out error))throw new Exception("left look rejected: "+error);
    Check(leftCapsule.SetCharacterChoice(0),"host owner writes fixed male look");
    var rightOnHost=host.SpawnManager.SpawnedObjects[right.NetworkObjectId];var rightSeen=rightOnHost.GetComponent<M0aCapsule>();var leftVisual=left.GetComponent<M1CharacterVisual>();var rightVisual=rightOnHost.GetComponent<M1CharacterVisual>();
    await Wait(()=>leftCapsule.CharacterChoice==0&&leftCapsule.HairId==LeftHair&&leftCapsule.OutfitId==LeftOutfit&&leftCapsule.AccessoryId==LeftAccessory&&rightSeen.CharacterChoice==1&&rightSeen.HairId==RightHair&&rightSeen.OutfitId==RightOutfit&&rightSeen.AccessoryId==RightAccessory,"fixed looks replicated to the host view");
    await Wait(()=>leftVisual.PresentedCharacter==0&&rightVisual.PresentedCharacter==1&&leftVisual.HairId==LeftHair&&rightVisual.HairId==RightHair,"fixed looks presented");await Delay(.5);
    Note("look left(host, slot 0): male / "+LeftHair+" / "+LeftOutfit+" / "+LeftAccessory);Note("look right(client, slot 1): female / "+RightHair+" / "+RightOutfit+" / "+RightAccessory);
    float spawn=left.Settings.InitialSpawnX,radius=M0dArena.Instance.Settings.Radius;var ballState=match.GetComponent<M0dBallState>();
    foreach(bool high in which=="both"?new[]{false,true}:new[]{which=="high"}){
     string quality=high?"high":"low";graphics.SetQuality(high,false);await Delay(.6);for(int i=0;i<4;i++){RenderGameplay(camera);await Task.Yield();}
     var data=camera.GetUniversalAdditionalCameraData();var pipeline=GraphicsSettings.currentRenderPipeline;
     void Shot(string state){ApplyVariant();string angle=(withHud?(high?"hud-":"hud-low-"):(high?"tran-":"tran-low-"))+state,path=PreviewFolders.ImagePath(folder,phase,angle);if(File.Exists(path)){skipped++;Note("SKIPPED "+angle+": "+Path.GetFileName(path)+" already exists (never overwritten)");return;}var still=RenderGameplay(camera);if(hudTarget)Composite(still,hudTarget);SavePng(still,path);written++;Note("IMAGE "+path);}
     void Skip(string state,string why){skipped++;Note("SKIPPED "+quality+"-"+state+": "+why);}
     async Task Reset(){drive.Input=default;opponent.Input=default;drive.Input.Aim=Vector3.right;match.TryDebug(M0bDebugOperation.Hp,0,3);Seed(left,0,new Vector3(-spawn,0,0));Seed(right,1,new Vector3(spawn,0,0));left.SetAcceptedChargeFacing(Vector3.right);await Delay(.3);}
     // Ball survey: the rendered ball's screen position and radius (camera aspect is 16:9 after RenderGameplay).
     void BallPx(string state){
      if(!M0dArena.Instance.TryRenderedBall(out var pos)){Note("BALLPX "+state+" hidden");return;}
      var a=camera.WorldToViewportPoint(pos);var b=camera.WorldToViewportPoint(pos+camera.transform.right*radius);
      float x=a.x*VisualWidth,y=(1-a.y)*VisualHeight,r=Mathf.Abs(b.x-a.x)*VisualWidth;var s=match.Snapshot.Ball;
      if(M0dArena.Instance.LandingVisible){var l=camera.WorldToViewportPoint(M0dArena.Instance.LandingPoint);Note("LANDPX "+state+" "+(l.x*VisualWidth).ToString("0")+" "+((1-l.y)*VisualHeight).ToString("0")+" world="+M0dArena.Instance.LandingPoint.ToString("F2"));}
      {var l=match.Snapshot.Ball.Loop;double g=match.Snapshot.MatchElapsed(match.ClockNow);Note("RING "+state+": visible="+M0dArena.Instance.PickupRingVisible+" team="+M0dArena.Instance.PickupRingTeam+" fraction="+M0dArena.Instance.PickupRingFraction.ToString("F2")+" dimmed="+M0dArena.Instance.BallDimmed+" window="+l.PickupWindowStarted+" receiver="+l.ReceiverSlot+" remaining="+l.PickupRemaining(g).ToString("F2")+" of "+l.PickupSeconds.ToString("F1")+" timer="+l.PickupTimerRunning);}
      Note("BALLPX "+state+" "+x.ToString("0")+" "+y.ToString("0")+" "+r.ToString("0.0")+" world="+pos.ToString("F2")+" mode="+s.Mode+" kind="+s.Kind+" canDamage="+s.CanDamage+" fire="+s.FireActive+" speed="+s.Velocity.magnitude.ToString("0.0")+" pickupWindow="+s.Loop.PickupWindowStarted);
     }
     async Task FloorBall(string state,Vector3 at){await Reset();await Receiver(0);var next=match.Snapshot;var ball=next.Ball;ball.Position=new Vector3(at.x,radius,at.z);ball.Velocity=Vector3.zero;next.Ball=ball;Check(match.TryCommitBall(next,match.Snapshot.Revision),"fixture ball on the floor");await Delay(.6);Shot(state);BallPx(state);}
     if(wanted.Contains("b1floor"))try{await FloorBall("b1floor",new Vector3(2.5f,0,-2.5f));}catch(Exception e){Skip("b1floor",e.Message);}
     if(wanted.Contains("b1edge"))try{await FloorBall("b1edge",new Vector3(11.2f,0,-7.2f));}catch(Exception e){Skip("b1edge",e.Message);}
     if(wanted.Contains("b1line"))try{var ray=camera.ViewportPointToRay(new Vector3(1312f/VisualWidth,1-700f/VisualHeight,0));new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float hit);var onLine=ray.GetPoint(hit);await FloorBall("b1line",onLine);}catch(Exception e){Skip("b1line",e.Message);}
     if(wanted.Contains("b1far"))try{await FloorBall("b1far",new Vector3(-3f,0,7.2f));}catch(Exception e){Skip("b1far",e.Message);}
     if(wanted.Contains("b2held"))try{await Reset();await Pickup(0);await Delay(.5);Shot("b2held");BallPx("b2held");}catch(Exception e){Skip("b2held",e.Message);}
     if(wanted.Contains("b3charge"))try{await Reset();await Pickup(0);Seed(right,1,new Vector3(spawn,0,4));left.SetAcceptedChargeFacing(Vector3.right);await Delay(.3);AimStart(false);await AimHold(false,.55f);Shot("b3charge");BallPx("b3charge");
      Note("CHARGE b3charge: indicator visible="+(left.GetComponent<DodgeDislodge.M2.M2ChargeAimIndicator>()?.Visible??false));DodgeDislodge.M2.M2Prototype.Instance.Charge.Cancel("capture done");await Delay(.2);
     }catch(Exception e){DodgeDislodge.M2.M2Prototype.Instance?.Charge.Cancel("capture failed");Skip("b3charge",e.Message);}
     async Task<bool> Throw(M0dShotKind kind){await Reset();await Pickup(0);Seed(left,0,new Vector3(-spawn,0,0));Seed(right,1,new Vector3(spawn,0,4));await Delay(.3);left.SetAcceptedChargeFacing(Vector3.right);ulong id=match.Snapshot.Ball.ShotId;
      ballState.RequestThrow(Vector3.right,kind,1);await Wait(()=>match.Snapshot.Ball.ShotId>id,"actual "+kind+" throw accepted",3);return true;}
     if(wanted.Contains("b4low"))try{await Throw(M0dShotKind.Low);await Wait(()=>match.Snapshot.Ball.Position.x>=-spawn*.45f||match.Snapshot.Ball.Mode!=M0dBallMode.Attack,"LOW ball travelled",3);
      Shot("b4low");BallPx("b4low");await Delay(1.2);}catch(Exception e){Skip("b4low",e.Message);}
     if(wanted.Contains("b5high"))try{await Throw(M0dShotKind.High);await Wait(()=>match.Snapshot.Ball.Position.x>=0||match.Snapshot.Ball.Mode!=M0dBallMode.Attack,"HIGH ball reached centre",3);
      Shot("b5high");BallPx("b5high");
      if(wanted.Contains("b6highfall")){await Wait(()=>match.Snapshot.Ball.WallBounces>0&&match.Snapshot.Ball.Position.y<1.0f||match.Snapshot.Ball.HasTouchedFloor,"HIGH falling after the wall",4);Shot("b6highfall");BallPx("b6highfall");
       Note(await LandingCheck());}
      await Delay(1.2);}catch(Exception e){Skip("b5high",e.Message);}
     if(wanted.Contains("b7dead")||wanted.Contains("b9pickup"))try{await Throw(M0dShotKind.Low);
      if(wanted.Contains("b7dead")){await Wait(()=>match.Snapshot.Ball.Mode==M0dBallMode.Free&&!match.Snapshot.Ball.CanDamage,"ball dead (Free) after floor contact",4);await Delay(.08);Shot("b7dead");BallPx("b7dead");}
      if(wanted.Contains("b9pickup")){await Wait(()=>match.Snapshot.Ball.Mode==M0dBallMode.Free&&match.Snapshot.Ball.Velocity.magnitude<.05f&&match.Snapshot.Ball.Loop.PickupWindowStarted,"ball at rest with PICKUP window",8);await Delay(.4);Shot("b9pickup");BallPx("b9pickup");}
     }catch(Exception e){Skip("b7dead/b9pickup",e.Message);}
     if(wanted.Contains("b8fire"))try{await Reset();await Pickup(0);Seed(left,0,new Vector3(-spawn,0,0));Seed(right,1,new Vector3(spawn,0,4));await Delay(.3);bool granted=true;try{await Wear(0);}catch(Exception e){granted=false;Note("NOTE b8fire: glove grant unavailable in this fixture ("+e.GetType().Name+"); FireActive is set on the fixture snapshot after a real HIGH throw");}
      left.SetAcceptedChargeFacing(Vector3.right);ulong id=match.Snapshot.Ball.ShotId;
      ballState.RequestThrow(Vector3.right,M0dShotKind.High,1);await Wait(()=>match.Snapshot.Ball.ShotId>id,"HIGH throw accepted",3);
      if(!granted&&!match.Snapshot.Ball.FireActive){var lit=match.Snapshot;var fb=lit.Ball;fb.FireActive=true;lit.Ball=fb;Check(match.TryCommitBall(lit,match.Snapshot.Revision),"fixture lights the accepted shot");}
      if(!match.Snapshot.Ball.FireActive)Skip("b8fire","throw accepted but not lit (launch speed "+match.Snapshot.Ball.LaunchSpeed.ToString("0.0")+")");
      else{await Wait(()=>match.Snapshot.Ball.Position.x>=-1||!match.Snapshot.Ball.FireActive,"fireball travelled",3);Shot("b8fire");BallPx("b8fire");}await Delay(1.2);
     }catch(Exception e){Skip("b8fire",e.Message);}
     // 1. start: both at the initial spawn, free ball at centre court.
     if(wanted.Contains("1start"))try{await Reset();await Receiver(0);var next=match.Snapshot;var ball=next.Ball;ball.Position=new Vector3(0,radius,0);ball.Velocity=Vector3.zero;next.Ball=ball;Check(match.TryCommitBall(next,match.Snapshot.Revision),"fixture ball at centre court");await Delay(.6);Shot("1start");
      // Post-processing proof on this still frame: same render with the grading Volume off, then with camera post-processing off.
      var on=RenderGameplay(camera);var volume=GameObject.Find("Gym colour grading - local presentation");
      if(volume){volume.SetActive(false);await Task.Yield();var off=RenderGameplay(camera);volume.SetActive(true);bool post=data.renderPostProcessing;data.renderPostProcessing=false;await Task.Yield();var none=RenderGameplay(camera);data.renderPostProcessing=post;await Task.Yield();
       var volumeComponent=volume.GetComponent<Volume>();Note("POSTPROCESS "+quality+": pipeline="+pipeline.name+" camera.renderPostProcessing="+post+" profile="+(volumeComponent.sharedProfile?volumeComponent.sharedProfile.name:"none")+" meanDiff(volume on vs off)="+MeanDifference(on,off).ToString("F5")+" meanDiff(post on vs camera post off)="+MeanDifference(on,none).ToString("F5")+" meanDiff(two identical renders)="+MeanDifference(on,RenderGameplay(camera)).ToString("F5"));}
      else Note("POSTPROCESS "+quality+": grading Volume object not found; camera.renderPostProcessing="+data.renderPostProcessing);
     }catch(Exception e){Skip("1start",e.Message);}
     // 2. holder running with the ball, captured when the feet pass a fixed X.
     if(wanted.Contains("2holdrun"))try{await Reset();await Pickup(0);Seed(left,0,new Vector3(-8,0,0));Seed(right,1,new Vector3(spawn,0,3));await Delay(.3);drive.Input.Aim=Vector3.right;drive.Input.Direction=Vector3.right;drive.Input.Sprint=true;
      await Wait(()=>left.Snapshot.Feet.x>=-5.5f,"holder ran 2.5 m",4);Shot("2holdrun");drive.Input=default;drive.Input.Aim=Vector3.right;await Delay(.2);
     }catch(Exception e){drive.Input=default;Skip("2holdrun",e.Message);}
     // 3. real HIGH throw, captured when the ball crosses the centre line.
     if(wanted.Contains("3highflight"))try{await Reset();await Pickup(0);Seed(left,0,new Vector3(-spawn,0,0));Seed(right,1,new Vector3(spawn,0,4));await Delay(.3);left.SetAcceptedChargeFacing(Vector3.right);ulong shotId=match.Snapshot.Ball.ShotId;
      ballState.RequestThrow(Vector3.right,M0dShotKind.High,1);await Wait(()=>match.Snapshot.Ball.ShotId>shotId,"actual HIGH throw accepted",3);
      await Wait(()=>match.Snapshot.Ball.Position.x>=0||match.Snapshot.Ball.Mode!=M0dBallMode.Attack,"ball reached centre line",3);
      if(match.Snapshot.Ball.Mode!=M0dBallMode.Attack)Skip("3highflight","ball was no longer in flight at the centre line (mode "+match.Snapshot.Ball.Mode+")");else Shot("3highflight");await Delay(1.2);
     }catch(Exception e){Skip("3highflight",e.Message);}
     // 4. ragdoll: real LOW hit on the left player, captured 0.6 s after the replacement model appears.
     if(wanted.Contains("4ragdoll"))try{await Reset();var hit=HitShot(M0dShotKind.Low,false);double shownAt=-1;bool taken=false;
      while(!hit.IsCompleted){var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);bool shown=model!=null&&model.Root&&model.Root.activeInHierarchy;
       if(shown&&shownAt<0)shownAt=Time.realtimeSinceStartupAsDouble;
       if(shown&&!taken&&Time.realtimeSinceStartupAsDouble-shownAt>=.6){for(int slot=0;slot<2;slot++){var remoteRig=peer.GetComponent<DodgeDislodge.M3.M3State>()?.Rig(slot);if(remoteRig!=null)foreach(var part in remoteRig.Parts){var shape=part.GetComponentInChildren<Renderer>();if(shape)shape.forceRenderingOff=true;}}Shot("4ragdoll");taken=true;}
       await Task.Yield();}
      await hit;if(!taken)Skip("4ragdoll","ragdoll model was never visible for 0.6 s");await Delay(.4);
     }catch(Exception e){Skip("4ragdoll",e.Message);}
     // 5. floor items: real M4b drops written with the production spawn rule into the match snapshot and drawn by the
     // scene's M4bPrototype. The fixture match has no M4bState, so the timed spawner/pickup authority is NOT running.
     if(wanted.Contains("5items"))try{await Reset();await Receiver(0);var items=M4bPrototype.Instance;if(!items||!items.isActiveAndEnabled)throw new Exception("scene M4bPrototype presentation is not active");
      var next=match.Snapshot;if(!next.Utilities.Enabled)M4bRules.Reset(ref next.Utilities,next.Round,next.Loop.MatchGeneration,next.MatchElapsed(match.ClockNow),items.Settings.Capture(left.Settings.CourtHalfWidth,left.Settings.CourtHalfDepth));
      int placed=0;foreach(int side in new[]{0,1})foreach(var kind in new[]{M4bKind.Heal,M4bKind.Glove,M4bKind.Glue}){float x=(side==0?-1:1)*(6.4f-((int)kind-1)*1.6f);if(M4bRules.Spawn(ref next,side,kind,new Vector3(x,0,-4),next.MatchElapsed(match.ClockNow)))placed++;}
      if(placed!=6)throw new Exception("production spawn rule accepted only "+placed+"/6 drops");
      if(!match.TryCommitLoop(next,match.Snapshot.Revision))throw new Exception("authority rejected the snapshot with drops");
      await Wait(()=>items.VisualsMatch(match.Snapshot),"M4bPrototype rendered the drops",4);await Delay(1.2);Shot("5items");
      foreach(int side in new[]{0,1})foreach(var kind in new[]{M4bKind.Heal,M4bKind.Glove,M4bKind.Glue}){float x=(side==0?-1:1)*(6.4f-((int)kind-1)*1.6f);var w=new Vector3(x,0,-4);var a=camera.WorldToViewportPoint(w);Note("ITEMPX "+kind+" side"+side+" "+(a.x*VisualWidth).ToString("0")+" "+((1-a.y)*VisualHeight).ToString("0")+" world="+w.ToString("F1"));}
      next=match.Snapshot;for(int i=0;i<M4bSnapshot.DropCapacity;i++)next.Utilities.SetDrop(i,default);match.TryCommitLoop(next,match.Snapshot.Revision);await Delay(.5);
     }catch(Exception e){Skip("5items",e.Message);}
    }
    Note(PreviewFolders.BuildSheets(folder));
    outcome="COMPLETE images="+written+" skipped="+skipped+"; Editor Play Mode, off-screen "+VisualWidth+"x"+VisualHeight+" render request, "+(withHud?"production HUD composited":"NO HUD")+", host view of one-process loopback fixture; not the Player exe, not a cloud room";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{
    try{if(framing)framing.enabled=true;if(graphics)graphics.SetQuality(originalHigh,false);}catch(Exception e){Debug.LogException(e);}
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
    try{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);}catch(Exception e){Debug.LogException(e);}
    M1MaleIntegrationTools.EvidenceOverride=null;
   }
   File.WriteAllText(VisualResult,string.Join("\n",visualLog)+"\n"+string.Join("\n",results)+"\n"+outcome+"\n");visualRunning=false;EditorApplication.ExitPlaymode();
  }
 }
}
