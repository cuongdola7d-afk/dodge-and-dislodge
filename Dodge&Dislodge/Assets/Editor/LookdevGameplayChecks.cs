using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using DodgeDislodge.M1;
using DodgeDislodge.M0a;
using DodgeDislodge.M4b;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static async Task LookdevGameplayFrame(){
   Directory.CreateDirectory(LookdevFrameChecks.Folder);capture.RecordFrames=false;capture.Width=1920;capture.Height=1080;capture.enabled=false;
   foreach(var t in capture.GameplayCamera.GetComponentsInChildren<TextMesh>(true))t.gameObject.SetActive(false);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   M6bGraphics.Instance.SetQuality(true,false);M1HairPresentation.OverrideId="hair.default";
   await GymSourceHud();capture.UiRefresh=null;
   var ui=UnityEngine.Object.FindAnyObjectByType<M6bMatchUi>(FindObjectsInactive.Include);ui.GetComponent<M6aFrontend>().Show(M6aFrontend.View.Gameplay);ui.enabled=true;
   await Wait(()=>ui.ScreenState==M6bScreen.Hud&&!recovery.GameplayPaused&&!peerRecovery.GameplayPaused,"live HUD for lookdev",25);
   right.GetComponent<M0aCapsule>().SetCharacterChoice(1);await Delay(.3);
   drive.Input=opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;
   Seed(left,0,new Vector3(-6,0,-2));Seed(right,1,new Vector3(6,0,-2));
   var authority=match.GetComponent<M4bState>();authority.TestSpawn(0,M4bKind.Heal,new Vector3(-8,0,-5));authority.TestSpawn(1,M4bKind.Glue,new Vector3(8,0,-5));
   await Delay(1);
   // Freeze at a reproducible presentation time without replacing animations or HUD rendering.
   Time.timeScale=0;var camera=capture.GameplayCamera;camera.aspect=16f/9;
   await Delay(.15);
   LookdevFrameChecks.Save(capture.UiOverlay,Path.Combine(LookdevFrameChecks.Folder,"Hud_Raw.png"));
   Debug.Log("LOOKDEV_HUD root="+ui.Root.worldBound+" display="+ui.Root.resolvedStyle.display+" opacity="+ui.Root.resolvedStyle.opacity+" panel="+ui.GetComponent<UIDocument>().panelSettings.targetTexture+" capture="+capture.UiOverlay);
   LookdevFrameChecks.Composite(camera,capture.UiOverlay,Path.Combine(LookdevFrameChecks.Folder,"Gameplay.png"));
   if(LookdevFrameChecks.Phase=="after"){
    var current=LookdevFrameChecks.Swap(LookdevFrameChecks.Baseline);LookdevFrameChecks.Composite(camera,capture.UiOverlay,Path.Combine(LookdevFrameChecks.Folder,"Gameplay_BeforeMatched.png"));LookdevFrameChecks.Swap(current);
   }
   File.WriteAllText(Path.Combine(LookdevFrameChecks.Folder,"game_config.txt"),"High / "+QualitySettings.renderPipeline.name+" camera="+camera.transform.position+" rotation="+camera.transform.eulerAngles+" fov="+camera.fieldOfView+" aspect="+camera.aspect+" HUD="+ui.ScreenState+"; source game objects and localhost snapshots");
   Time.timeScale=1;ui.enabled=true;
  }
 }
}
