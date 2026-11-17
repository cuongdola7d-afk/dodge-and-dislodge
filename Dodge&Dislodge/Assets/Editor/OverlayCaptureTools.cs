using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 // Before/after stills of the match overlays and the Settings screens.
 // Temp/OverlayCapture.request = "<change folder> <truoc|sau|A..D|nhap_ten> [all|shot,shot,...]" -> Temp/OverlayCapture.result
 //   Shots: menu leave settings round-won victory defeat get-ready reconnecting lost restored controls (in a match),
 //   settings-main controls-main (main menu). Recovery screens set the recovery snapshot copy (stage, deadline, missing
 //   slot); nothing is disconnected. controls/controls-main open CONTROLS through reflection (skipped when absent).
 //   "<shot>-720p" (victory, defeat, round-won, settings, settings-main): the UI panel alone rendered at 1280x720 over a
 //   flat grey (no 3D scene), for the small-window check. Every shot also runs a layout check (text clipped or wrapped,
 //   card/bar outside the screen) that is written to the result file.
 // Images: <Previews root>/<change folder>/<phase>_overlay-<shot>.png, 1920x1080, never overwritten; SO-SANH rebuilt after.
 // Editor Play Mode, host view of the one-process loopback fixture. Match overlays are the production M6bMatchUi tree
 // rendered into its own panel target and composited over the gameplay camera; the production Update is paused and the
 // overlay is driven from a COPY of the live snapshot with the result fields set for the shot (round/match end are not
 // played out). settings-main renders the real frontend through a temporary PanelSettings copy (the asset is untouched).
 // No asset or scene write; PlayerPrefs (appearance) and Low/High are restored.
 public static partial class M1MaleGameplayChecks {
  const string OverlayPending="dd.overlaycapture.pending",OverlayArgs="dd.overlaycapture.args",OverlayRequest="Temp/OverlayCapture.request",OverlayResult="Temp/OverlayCapture.result";
  static readonly string[] OverlayShots={"menu","leave","settings","round-won","victory","defeat","settings-main","victory-720p","defeat-720p","round-won-720p","settings-720p","settings-main-720p",
   "get-ready","reconnecting","lost","restored","controls","controls-main","get-ready-720p","reconnecting-720p","lost-720p","restored-720p","controls-720p","controls-main-720p"};
  static bool MainShot(string s)=>s.StartsWith("settings-main")||s.StartsWith("controls-main");
  static bool OpenControls(object settingsView){var m=settingsView?.GetType().GetMethod("OpenControls");if(m==null)return false;m.Invoke(settingsView,null);return true;}
  const int SmallWidth=1280,SmallHeight=720;
  static Color32[] ReadSized(RenderTexture rt){
   var previous=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();RenderTexture.active=previous;
   var p=t.GetPixels32();UnityEngine.Object.DestroyImmediate(t);for(int i=0;i<p.Length;i++)p[i].a=255;return p;
  }
  static void SaveSized(Color32[] pixels,int w,int h,string path){var texture=new Texture2D(w,h,TextureFormat.RGB24,false);texture.SetPixels32(pixels);texture.Apply();using(var stream=new FileStream(path,FileMode.CreateNew)){var bytes=texture.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}UnityEngine.Object.DestroyImmediate(texture);}
  static bool Shown(VisualElement e){for(var v=e;v!=null;v=v.parent)if(v.resolvedStyle.display==DisplayStyle.None||v.resolvedStyle.visibility==Visibility.Hidden||v.resolvedStyle.opacity<.01f)return false;return true;}
  // Text that does not fit on one line in its box (wrapped or clipped) and cards/bars that leave the screen.
  static string LayoutIssues(VisualElement root,string where){
   var screen=root.panel.visualTree.layout;var issues=new List<string>();int texts=0;
   foreach(var e in root.Query<TextElement>().ToList()){
    if(string.IsNullOrEmpty(e.text)||!Shown(e)||e.worldBound.width<1)continue;texts++;
    var one=e.MeasureTextSize(e.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
    if(e.contentRect.width+1<one.x)issues.Add("text '"+e.text+"' needs "+one.x.ToString("0")+" > "+e.contentRect.width.ToString("0")+" (wraps/clips)");
    var b=e.worldBound;if(b.xMin<screen.xMin-1||b.yMin<screen.yMin-1||b.xMax>screen.xMax+1||b.yMax>screen.yMax+1)issues.Add("text '"+e.text+"' outside screen "+b);
   }
   foreach(var cls in new[]{"overlay-card","trophy-tab","dd-card","dd-settings-title","dd-settings-strip","dd-keep-card"})
    foreach(var e in root.Query(className:cls).ToList()){if(!Shown(e))continue;var b=e.worldBound;if(b.xMin<screen.xMin-1||b.yMin<screen.yMin-1||b.xMax>screen.xMax+1||b.yMax>screen.yMax+1)issues.Add(cls+" outside screen "+b+" (screen "+screen.width.ToString("0")+"x"+screen.height.ToString("0")+")");}
   foreach(var strip in root.Query(className:"dd-settings-strip").ToList()){if(!Shown(strip))continue;
    foreach(var cardEl in strip.parent.Query(className:"dd-card").ToList())if(Shown(cardEl)&&cardEl.worldBound.yMax>strip.worldBound.yMin+2)issues.Add("card bottom "+cardEl.worldBound.yMax.ToString("0")+" runs into the bottom strip (top "+strip.worldBound.yMin.ToString("0")+")");}
   return "LAYOUT "+where+": "+(issues.Count==0?"OK ("+texts+" text boxes fit on one line, all cards on screen)":"ISSUES "+string.Join("; ",issues));
  }
  static bool overlayRunning;static readonly List<string> overlayLog=new List<string>();
  [InitializeOnLoadMethod]static void OverlayHook(){EditorApplication.update+=OverlayTick;}
  static void OverlayTick(){
   if(overlayRunning||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(OverlayRequest)){
    AssetDatabase.Refresh();if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
    var parts=File.ReadAllText(OverlayRequest).Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);File.Delete(OverlayRequest);
    string shots=parts.Length>2&&parts[2]!="all"?parts[2]:string.Join(",",OverlayShots);
    if(parts.Length<2||!PreviewFolders.ValidFolder(parts[0])||!PreviewFolders.ValidPhase(parts[1])||shots.Split(',').Any(s=>!OverlayShots.Contains(s))){File.WriteAllText(OverlayResult,"FAIL request: expected "+PreviewFolders.Usage+" [all|"+string.Join(",",OverlayShots)+"]; nothing was run\n");return;}
    var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(OverlayResult,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+"; nothing was run\n");return;}
    File.WriteAllText(OverlayResult,"ENTERING PLAY MODE\n");SessionState.SetString(OverlayArgs,parts[0]+" "+parts[1]+" "+shots);SessionState.SetBool(OverlayPending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(OverlayPending,false)){SessionState.SetBool(OverlayPending,false);overlayRunning=true;OverlayRun(SessionState.GetString(OverlayArgs,"").Split(' '));}
  }
  static void OverlayNote(string s){overlayLog.Add(s);File.WriteAllText(OverlayResult,"RUNNING\n"+string.Join("\n",overlayLog)+"\n");}

  static async void OverlayRun(string[] args){
   string task=args[0],phase=args[1],outcome;var wanted=args[2].Split(',');overlayLog.Clear();results.Clear();int written=0,skipped=0;
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   var graphics=M6bGraphics.Instance;bool originalHigh=graphics&&graphics.High;M1Prototype framing=null;
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/OverlayCapture");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
   string folder=PreviewFolders.Ensure(task);
   bool Exists(string shot,out string path){path=PreviewFolders.ImagePath(folder,phase,"overlay-"+shot);if(!File.Exists(path))return false;skipped++;OverlayNote("SKIPPED "+shot+": "+Path.GetFileName(path)+" exists (never overwritten)");return true;}
   try{
    File.WriteAllText(OverlayResult,"RUNNING\n");await Delay(3);
    var frontend=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();if(!frontend||frontend.Current!=M6aFrontend.View.Main)throw new Exception("actual M6bFrontend Main not shown");
    graphics=M6bGraphics.Instance;if(graphics){originalHigh=graphics.High;graphics.SetQuality(true,false);}
    OverlayNote("folder="+task+" phase="+phase+" shots="+args[2]+" quality=High");
    // 1. Main-menu Settings: the real frontend document through a temporary panel copy.
    foreach(string mainShot in wanted.Where(MainShot).ToArray()){
     if(Exists(mainShot,out string mainPath))continue;bool small=mainShot.EndsWith("-720p");int w=small?SmallWidth:VisualWidth,h=small?SmallHeight:VisualHeight;
     var doc=frontend.GetComponent<UIDocument>();var original=doc.panelSettings;var copy=UnityEngine.Object.Instantiate(original);
     var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();copy.targetTexture=rt;copy.clearColor=true;copy.colorClearValue=Color.black;
     try{
      doc.panelSettings=copy;await Delay(.5);
      typeof(M6aFrontend).GetMethod("OpenModal",F).Invoke(frontend,new object[]{"settings"});await Delay(1.2);
      if(mainShot.StartsWith("controls-main")){if(!OpenControls(typeof(M6aFrontend).GetField("settingsView",F).GetValue(frontend))){OverlayNote("SKIPPED "+mainShot+": this build has no Controls screen");typeof(M6aFrontend).GetMethod("CloseModal",F).Invoke(frontend,null);continue;}await Delay(.8);}
      OverlayNote(LayoutIssues(doc.rootVisualElement,mainShot+" "+w+"x"+h));
      SaveSized(ReadSized(rt),w,h,mainPath);written++;OverlayNote("IMAGE "+mainPath);
      typeof(M6aFrontend).GetMethod("CloseModal",F).Invoke(frontend,null);await Delay(.3);
     }finally{doc.panelSettings=original;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(copy);await Delay(.5);}
    }
    var matchShots=wanted.Where(s=>!MainShot(s)).ToArray();
    if(matchShots.Length>0){
     Warmup();await Setup(true);capture.RecordFrames=false;capture.StopCapture();
     foreach(var label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(label.name=="TEST_EVIDENCE_HUD")label.gameObject.SetActive(false);
     foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
     var camera=capture.GameplayCamera;framing=M1Prototype.Instance;framing.enabled=false;
     M1CameraControls.FrameBroadcast(camera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin,framing.BroadcastHorizontalFill,framing.BroadcastVerticalFill,framing.BroadcastTargetHeight);
     capture.Width=VisualWidth;capture.Height=VisualHeight;await GymSourceHud();capture.UiRefresh=null;capture.UiOverlay=null;
     var ui=UnityEngine.Object.FindAnyObjectByType<M6bMatchUi>(FindObjectsInactive.Include);var target=ui.GetComponent<UIDocument>().panelSettings.targetTexture;
     ui.enabled=false; // overlays below are driven explicitly from a snapshot copy
     var names=(string[])typeof(M6bMatchUi).GetField("names",F).GetValue(ui);names[0]="PlayerOne";names[1]="PlayerTwo";
     Seed(left,0,new Vector3(-left.Settings.InitialSpawnX,0,0));Seed(right,1,new Vector3(left.Settings.InitialSpawnX,0,0));await Delay(.5);
     for(int i=0;i<3;i++){RenderGameplay(camera);await Task.Yield();}
     foreach(string shot in matchShots){
      if(Exists(shot,out string path))continue;
      var s=match.Snapshot;double now=match.ClockNow;var screen=M6bScreen.Hud;
      object liveBefore=null,recoveryBefore=null;bool swapped=false;
      s.Left.Wins=1;s.Right.Wins=0;s.Round=2;bool small=shot.EndsWith("-720p");
      switch(small?shot.Substring(0,shot.Length-5):shot){
       case "menu":screen=M6bScreen.Menu;break;
       case "leave":screen=M6bScreen.Leave;break;
       case "settings":case "controls":screen=M6bScreen.Settings;break;
       case "get-ready":screen=M6bScreen.Preparing;s.Phase=M0bPhase.Preparing;s.PhaseStartedAt=now-.4;s.GameplayPaused=false;
        // The UI's own match lookup is not Ready in this one-process fixture (room context), so point it at the fixture's real
        // host match/recovery objects for this shot; restored below.
        liveBefore=typeof(M6bMatchUi).GetField("live",F).GetValue(ui);recoveryBefore=typeof(M6bMatchUi).GetField("liveRecovery",F).GetValue(ui);
        Set(ui,"live",match);Set(ui,"liveRecovery",recovery);swapped=true;break;
       case "lost":screen=M6bScreen.Lost;break;
       case "reconnecting":case "restored":{
        var rec=(M0cRecoverySnapshot)typeof(M6bMatchUi).GetField("recovery",F).GetValue(ui);
        if(shot.StartsWith("reconnecting")){screen=M6bScreen.Reconnecting;rec.Stage=M0cRecoveryStage.Reconnecting;rec.MissingMask=1;rec.Deadline=now+12.4;Set(ui,"recoveryRemaining",12.4);}
        else{screen=M6bScreen.Resume;rec.Stage=M0cRecoveryStage.ResumeCountdown;rec.MissingMask=0;rec.ResumeAt=now+2.6;}
        Set(ui,"recovery",rec);break;}
       case "round-won":screen=M6bScreen.RoundEnd;s.Phase=M0bPhase.RoundEnd;s.PhaseStartedAt=now-.2;s.Loop.RoundWinner=0;s.Left.Wins=2;s.Right.Wins=1;s.Round=3;s.GameplayPaused=false;break;
       case "victory":case "defeat":screen=M6bScreen.MatchEnd;s.Phase=M0bPhase.MatchEnd;s.Loop.Reason=DodgeDislodge.M4a.M4aEndReason.Score;s.Loop.ResultMatch=s.Loop.MatchGeneration;
        s.Loop.ResultWinner=shot.StartsWith("victory")?0:1;s.Loop.FinalLeftWins=shot.StartsWith("victory")?3:1;s.Loop.FinalRightWins=shot.StartsWith("victory")?1:3;s.Loop.RematchMask=0;s.Left.Present=s.Right.Present=true;break;
      }
      Set(ui,"snapshot",s);Set(ui,"now",now);Set(ui,"game",s.MatchElapsed(now));Set(ui,"roundClock",s.RoundElapsed(now));Set(ui,"localSlot",0);Set(ui,"rematchPending",false);Set(ui,"actionMessage","");
      typeof(M6bMatchUi).GetProperty("ScreenState").SetValue(ui,screen);
      if(screen==M6bScreen.Settings)typeof(M6bMatchUi).GetMethod("PrepareSettings",F)?.Invoke(ui,null);
      typeof(M6bMatchUi).GetMethod("RenderHud",F).Invoke(ui,null);typeof(M6bMatchUi).GetMethod("RenderOverlay",F).Invoke(ui,new object[]{false});
      if(shot.StartsWith("get-ready")){var lv=(M0bMatchState)typeof(M6bMatchUi).GetField("live",F).GetValue(ui);var lr=(M0cRecoveryState)typeof(M6bMatchUi).GetField("liveRecovery",F).GetValue(ui);
       OverlayNote("NOTE "+shot+": live.Ready="+(lv?lv.Ready:false)+" recovery.Ready="+(lr?lr.Ready:false)+" recovery.Paused="+(lr?lr.GameplayPaused:true)+" copy.Paused="+s.GameplayPaused+" now-start="+(now-s.PhaseStartedAt).ToString("0.00"));}
      if(shot.StartsWith("controls")&&!OpenControls(typeof(M6bMatchUi).GetProperty("SettingsView")?.GetValue(ui))){OverlayNote("SKIPPED "+shot+": this build has no Controls screen");continue;}
      // The snapshot copy is not the live sealed match, so CanRematch() is false; a real match end enables PLAY AGAIN.
      if(screen==M6bScreen.MatchEnd){ui.Root.Q<Button>("primary").SetEnabled(true);OverlayNote("NOTE "+shot+": PLAY AGAIN shown enabled (as in a real sealed match end)");}
      ui.Root.Q<Button>("primary")?.Focus();
      await Delay(.6);
      try{
      if(small){
       var doc=ui.GetComponent<UIDocument>();var original=doc.panelSettings;var copy=UnityEngine.Object.Instantiate(original);
       var rt=new RenderTexture(SmallWidth,SmallHeight,24,RenderTextureFormat.ARGB32);rt.Create();copy.targetTexture=rt;copy.clearColor=true;copy.colorClearValue=new Color(.36f,.36f,.38f,1);
       try{doc.panelSettings=copy;await Delay(.6);ui.Root.Q<Button>("primary")?.Focus();await Delay(.2);OverlayNote(LayoutIssues(ui.Root,shot+" "+SmallWidth+"x"+SmallHeight));SaveSized(ReadSized(rt),SmallWidth,SmallHeight,path);written++;OverlayNote("IMAGE "+path);}
       finally{doc.panelSettings=original;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(copy);await Delay(.5);}
       continue;
      }
      OverlayNote(LayoutIssues(ui.Root,shot+" "+VisualWidth+"x"+VisualHeight));
      var still=RenderGameplay(camera);Composite(still,target);SavePng(still,path);written++;OverlayNote("IMAGE "+path);
      }finally{if(swapped){Set(ui,"live",liveBefore);Set(ui,"liveRecovery",recoveryBefore);}}
     }
     typeof(M6bMatchUi).GetProperty("ScreenState").SetValue(ui,M6bScreen.Hud);
    }
    OverlayNote(PreviewFolders.BuildSheets(folder));
    outcome="COMPLETE images="+written+" skipped="+skipped+"; Editor Play Mode, 1920x1080, production overlay tree driven from a snapshot copy (result fields set for the shot), host view of the loopback fixture; not the Player exe";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{
    try{if(framing)framing.enabled=true;if(graphics)graphics.SetQuality(originalHigh,false);}catch(Exception e){Debug.LogException(e);}
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
    try{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);}catch(Exception e){Debug.LogException(e);}
    M1MaleIntegrationTools.EvidenceOverride=null;
   }
   File.WriteAllText(OverlayResult,string.Join("\n",overlayLog)+"\n"+outcome+"\n");overlayRunning=false;EditorApplication.ExitPlaymode();
  }
 }
}
