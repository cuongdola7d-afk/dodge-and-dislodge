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
 // Temp/VisualCapture.request = "<task> <before|after> [low|high|both] [all|state,state,...]"  ->  Temp/VisualCapture.result
 // Defaults: high and the three states 1start,3highflight,5items. States: 1start 2holdrun 3highflight 4ragdoll 5items.
 // Images: M6bDebugCapture.PreviewFolder/YYYYMMDD_<task>_<before|after>_gameplay-<low|high>-<state>_vNNN.png (never overwritten).
 // No Prepare, no asset or scene write, saved appearance (PlayerPrefs) and Low/High choice restored.
 // LIMITS: Editor Play Mode, off-screen 1920x1080 render request of the gameplay camera, NO HUD, host view of the
 // one-process host+client loopback fixture (simulated Auth/Lobby). Not the Player exe and not a cloud room.
 public static partial class M1MaleGameplayChecks {
  const string VisualPending="dd.visualcapture.pending",VisualArgs="dd.visualcapture.args",VisualRequest="Temp/VisualCapture.request",VisualResult="Temp/VisualCapture.result";
  const int VisualWidth=1920,VisualHeight=1080;const string DefaultStates="1start,3highflight,5items";static readonly string[] AllStates={"1start","2holdrun","3highflight","4ragdoll","5items"};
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
    string quality=parts.Length>2?parts[2]:"high",states=parts.Length>3?parts[3]:DefaultStates;if(states=="all")states=string.Join(",",AllStates);
    if(parts.Length<2||parts.Length>4||!Regex.IsMatch(parts[0],"^[a-z0-9][a-z0-9-]{0,39}$")||(parts[1]!="before"&&parts[1]!="after")||(quality!="low"&&quality!="high"&&quality!="both")||states.Split(',').Any(s=>!AllStates.Contains(s))){File.WriteAllText(VisualResult,"FAIL request: expected <task a-z0-9-> <before|after> [low|high|both] [all|"+string.Join(",",AllStates)+"], got: "+text+"; nothing was run\n");return;}
    parts=new[]{parts[0],parts[1],quality,states};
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
  static void SavePng(Color32[] pixels,string path){var texture=new Texture2D(VisualWidth,VisualHeight,TextureFormat.RGB24,false);texture.SetPixels32(pixels);texture.Apply();using(var stream=new FileStream(path,FileMode.CreateNew)){var bytes=texture.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}UnityEngine.Object.DestroyImmediate(texture);}
  static double MeanDifference(Color32[] a,Color32[] b){double sum=0;for(int i=0;i<a.Length;i+=7)sum+=(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b))/765.0;return sum/((a.Length+6)/7);}
  static async void VisualRun(string[] args){
   string task=args[0],phase=args[1],which=args[2],outcome;var wanted=args[3].Split(',');visualLog.Clear();results.Clear();
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   var graphics=DodgeDislodge.M6b.M6bGraphics.Instance;bool originalHigh=graphics&&graphics.High;M1Prototype framing=null;int written=0,skipped=0;
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/VisualCapture");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
   try{
    File.WriteAllText(VisualResult,"RUNNING\n");await Delay(3);
    var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6a.M6aFrontend>();if(!ui||ui.Current!=DodgeDislodge.M6a.M6aFrontend.View.Main)throw new Exception("actual M6bFrontend Main not shown");
    graphics=DodgeDislodge.M6b.M6bGraphics.Instance;if(!graphics)throw new Exception("M6bGraphics not installed; Low/High cannot be selected");originalHigh=graphics.High;
    string folder=DodgeDislodge.M6b.M6bDebugCapture.PreviewFolder;Directory.CreateDirectory(folder);
    string prefix=DateTime.Now.ToString("yyyyMMdd")+"_"+task+"_"+phase+"_";int version=1;
    foreach(var file in Directory.GetFiles(folder,prefix+"*.png")){var m=Regex.Match(Path.GetFileNameWithoutExtension(file),@"_v(\d{3})$");if(m.Success)version=Math.Max(version,int.Parse(m.Groups[1].Value)+1);}
    Note("request task="+task+" phase="+phase+" quality="+which+" states="+args[3]+" version=v"+version.ToString("000")+" folder="+folder);
    Warmup();await Setup(true);capture.RecordFrames=false;
    // The fixture recorder draws a TEST_EVIDENCE_HUD text label in front of the camera every LateUpdate. Stop it and hide the label: stills must show only the game.
    capture.StopCapture();foreach(var label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(label.name=="TEST_EVIDENCE_HUD")label.gameObject.SetActive(false);
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    var camera=capture.GameplayCamera;framing=M1Prototype.Instance;framing.enabled=false;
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
     void Shot(string state){string path=Path.Combine(folder,prefix+"gameplay-"+quality+"-"+state+"_v"+version.ToString("000")+".png");SavePng(RenderGameplay(camera),path);written++;Note("IMAGE "+path);}
     void Skip(string state,string why){skipped++;Note("SKIPPED "+quality+"-"+state+": "+why);}
     async Task Reset(){drive.Input=default;opponent.Input=default;drive.Input.Aim=Vector3.right;match.TryDebug(M0bDebugOperation.Hp,0,3);Seed(left,0,new Vector3(-spawn,0,0));Seed(right,1,new Vector3(spawn,0,0));left.SetAcceptedChargeFacing(Vector3.right);await Delay(.3);}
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
      next=match.Snapshot;for(int i=0;i<M4bSnapshot.DropCapacity;i++)next.Utilities.SetDrop(i,default);match.TryCommitLoop(next,match.Snapshot.Revision);await Delay(.5);
     }catch(Exception e){Skip("5items",e.Message);}
    }
    outcome="COMPLETE images="+written+" skipped="+skipped+"; Editor Play Mode, off-screen "+VisualWidth+"x"+VisualHeight+" render request, NO HUD, host view of one-process loopback fixture; not the Player exe, not a cloud room";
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
