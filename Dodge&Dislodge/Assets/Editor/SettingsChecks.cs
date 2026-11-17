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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
namespace DodgeDislodge.Editor {
 // Settings screen regression (Overlay v002). Temp/SettingsCheck.request -> Temp/SettingsCheck.result.
 // Play Mode scripted in the saved M6bFrontend scene, two Play Mode sessions:
 //  1. main-menu Settings: change every option through its control, check the live effect and PlayerPrefs; window mode
 //     asks "Keep these settings?" and reverts by itself after 10 s of REAL time (keys not written); KEEP writes them.
 //  2. a new Play Mode session (= restart): the saved values come back (controls, AudioListener, frame policy applied by
 //     M6aPerformance at startup) and the in-match Settings shows the same values. Then every touched key is restored.
 // LIMITS: in the Editor Screen.SetResolution does not resize the Game view, so window/resolution are checked through the
 // confirmation logic and PlayerPrefs, not an actual window change (that needs the Player exe).
 public static class SettingsChecks {
  const string Request="Temp/SettingsCheck.request",Result="Temp/SettingsCheck.result",Stage="dd.settingscheck.stage",Backup="dd.settingscheck.backup",Log="dd.settingscheck.log";
  static readonly string[] Keys={M6bUserSettings.VolumeKey,M6bUserSettings.SlideshowKey,M6bGraphics.PreferenceKey,M6bUserSettings.VSyncKey,M6bUserSettings.FpsKey,M6bUserSettings.WindowKey,M6bUserSettings.WidthKey,M6bUserSettings.HeightKey};
  static bool running;static int failures;
  [InitializeOnLoadMethod]static void Hook(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   int stage=SessionState.GetInt(Stage,0);
   if(!EditorApplication.isPlayingOrWillChangePlaymode){
    if(stage==0&&File.Exists(Request)){
     File.Delete(Request);var scene=EditorSceneManager.GetActiveScene();
     if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(Result,"FAIL precondition: open the saved scene\n");return;}
     SessionState.SetString(Backup,string.Join("\n",Keys.Select(Save)));SessionState.SetString(Log,"");SessionState.SetInt(Stage,1);
     File.WriteAllText(Result,"ENTERING PLAY MODE (session 1)\n");EditorApplication.EnterPlaymode();
    }
    else if(stage==2){SessionState.SetInt(Stage,3);Note("--- restart: new Play Mode session ---");EditorApplication.EnterPlaymode();}
    else if(stage==4){SessionState.SetInt(Stage,0);Restore();var log=SessionState.GetString(Log,"");int fails=log.Split('\n').Count(l=>l.StartsWith("FAIL"));
     File.WriteAllText(Result,log+(fails==0?"PASS":"FAIL")+" settings ("+fails+" failing checks); Play Mode scripted, two sessions; keys restored\n");}
    return;
   }
   if(EditorApplication.isPlaying&&(stage==1||stage==3)){running=true;_=stage==1?First():Second();}
  }
  static string Save(string key)=>key+"\t"+(PlayerPrefs.HasKey(key)?"1":"0")+"\t"+PlayerPrefs.GetString(key,"")+"\t"+PlayerPrefs.GetInt(key,int.MinValue)+"\t"+PlayerPrefs.GetFloat(key,float.NaN).ToString("R");
  static void Restore(){
   foreach(var line in SessionState.GetString(Backup,"").Split('\n')){var p=line.Split('\t');if(p.Length<5)continue;
    if(p[1]=="0"){PlayerPrefs.DeleteKey(p[0]);continue;}
    if(p[0]==M6bUserSettings.VolumeKey)PlayerPrefs.SetFloat(p[0],float.Parse(p[4]));else PlayerPrefs.SetInt(p[0],int.Parse(p[3]));}
   PlayerPrefs.Save();
  }
  static void Note(string s){SessionState.SetString(Log,SessionState.GetString(Log,"")+s+"\n");File.WriteAllText(Result,"RUNNING\n"+SessionState.GetString(Log,""));}
  static void Check(bool ok,string what){Note((ok?"PASS ":"FAIL ")+what);}
  // Real Button path: a NavigationSubmitEvent sent to the button runs its clickable (same as Enter / a click).
  static void Submit(Button b){using(var e=NavigationSubmitEvent.GetPooled()){e.target=b;b.SendEvent(e);}}
  // Escape through a virtual Input System keyboard (Keyboard.current), read by M6aFrontend.Update; device removed after.
  static async Task Escape(){
   var kb=InputSystem.AddDevice<Keyboard>("SettingsCheck virtual keyboard");
   try{kb.MakeCurrent();InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Escape));await Delay(.15);InputSystem.QueueStateEvent(kb,new KeyboardState());await Delay(.15);}
   finally{InputSystem.RemoveDevice(kb);}
  }
  static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static async Task<M6aFrontend> Main(){double end=Time.realtimeSinceStartupAsDouble+20;while(true){var f=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();if(f&&f.Current==M6aFrontend.View.Main)return f;if(Time.realtimeSinceStartupAsDouble>end)throw new Exception("Main not shown");await Task.Yield();}}
  static void Open(M6aFrontend f)=>typeof(M6aFrontend).GetMethod("OpenModal",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{"settings"});
  static void Close(M6aFrontend f)=>typeof(M6aFrontend).GetMethod("CloseModal",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);
  static M6bSettingsView View(M6aFrontend f)=>(M6bSettingsView)typeof(M6aFrontend).GetField("settingsView",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
  static async Task First(){
   try{
    var f=await Main();await Delay(1);Open(f);await Delay(.3);var root=f.Root;var view=View(f);
    Check(root.Q("settings-view").resolvedStyle.display==DisplayStyle.Flex&&!root.Q("main").enabledInHierarchy,"main-menu Settings screen open, menu behind disabled");
    Check(root.Q<Label>(className:"dd-settings-title-text")?.resolvedStyle.unityFontDefinition.font==Resources.Load<M6bHudStyle>("HudStyle").HeadingFont,"Settings text uses Baloo 2 ExtraBold");
    Check(root.Q("settings-reset")!=null&&root.Q("settings-back")!=null&&root.Q("settings-view").Query<Button>().ToList().All(b=>b.text!="APPLY"),"RESET and BACK present; no APPLY");
    // Lần sửa 012: CONTROLS (DISPLAY card) opens the view-only Controls screen; BACK and Esc return to Settings.
    var controlsButton=root.Q<Button>("controls");
    Check(controlsButton!=null&&controlsButton.text=="CONTROLS"&&controlsButton.Q<M6bGamepad>()!=null&&controlsButton.GetFirstAncestorOfType<VisualElement>()?.Q<Label>(className:"dd-section")?.text=="DISPLAY","CONTROLS button in the DISPLAY card, with gamepad icon");
    Submit(controlsButton);await Delay(.3);
    var cv=root.Q("controls-view");
    Check(view.ControlsOpen&&cv.resolvedStyle.display==DisplayStyle.Flex&&root.Q("settings-page").resolvedStyle.display==DisplayStyle.None,"CONTROLS opens the Controls screen (Settings page hidden)");
    var labels=cv.Query<Label>().ToList().Select(l=>l.text).ToList();
    Check(labels.Contains("CONTROLS")&&labels.Contains("KEYBOARD & MOUSE")&&labels.Contains("MOVEMENT")&&labels.Contains("ACTIONS"),"Controls title, KEYBOARD & MOUSE pill, MOVEMENT and ACTIONS cards");
    var rows=cv.Query(className:"dd-control-row").ToList();
    string RowKeys(string action){var r=rows.FirstOrDefault(x=>x.Q<Label>(className:"dd-control-action")?.text==action);return r==null?null:string.Join(" ",r.Q(className:"dd-control-keys").Children().Select(c=>c is Label l?l.text:c is M6bMouseIcon?"mouse":"?"));}
    Check(rows.Count==M6bControlsView.Movement.Length+M6bControlsView.Actions.Length&&rows.Count==14,"14 rows (6 movement, 8 actions): "+rows.Count);
    Check(RowKeys("Move")=="W A S D"&&RowKeys("Sprint")=="SHIFT"&&RowKeys("Crouch")=="CTRL"&&RowKeys("Jump")=="SPACE"&&RowKeys("Dash")=="C","movement keys are the game's (Dash = C): "+RowKeys("Dash"));
    Check(RowKeys("Pick up")=="F"&&RowKeys("Cancel charge")=="R"&&RowKeys("Use item")=="Q / E"&&RowKeys("Drop item")=="G + Q / E"&&RowKeys("Match menu")=="ESC","action keys are the game's (F, R, Q/E, G+Q/E, ESC)");
    Check(!labels.Contains("ALT")&&!labels.Contains("LMB")&&!labels.Contains("RMB")&&labels.All(l=>!l.StartsWith("Hold mouse")),"no ALT, no LMB/RMB text keys, no 'Hold mouse to charge' sentence");
    Check(cv.Query<M6bMouseIcon>().ToList().Count==5&&cv.Query<Label>(className:"dd-hold").ToList().Count==2&&RowKeys("Ground throw")=="mouse"&&RowKeys("Lob throw")=="mouse"&&RowKeys("Place / cancel glue")=="mouse / mouse"&&RowKeys("Aim")=="mouse","mouse icons: Aim, Ground/Lob throw (with HOLD tags), glue place/cancel");
    Check(cv.Query<Button>().ToList().Count==1&&cv.Q<Button>("controls-back")?.focusController?.focusedElement==cv.Q<Button>("controls-back"),"view only: BACK is the only button and has focus");
    await Escape();await Delay(.2);
    Check(!view.ControlsOpen&&cv.resolvedStyle.display==DisplayStyle.None&&root.Q("settings-page").resolvedStyle.display==DisplayStyle.Flex&&root.Q("settings-view").resolvedStyle.display==DisplayStyle.Flex,"Esc on Controls returns to Settings (Settings stays open)");
    Submit(controlsButton);await Delay(.2);Submit(cv.Q<Button>("controls-back"));await Delay(.2);
    Check(!view.ControlsOpen&&root.Q("settings-page").resolvedStyle.display==DisplayStyle.Flex&&controlsButton.focusController?.focusedElement==controlsButton,"BACK on Controls returns to Settings, focus on CONTROLS");
    Check(root.Q(className:"dd-settings").Query<Label>().ToList().All(l=>l.text!="UI Animations"&&l.text!="Music"&&l.text!="Sound Effects"),"only Master Volume and Background Slideshow on the left");
    var volume=root.Q<M6bSettingSlider>("volume");volume.SetValue(.37f);
    Check(Mathf.Abs(AudioListener.volume-.37f)<.001f&&Mathf.Abs(PlayerPrefs.GetFloat(M6bUserSettings.VolumeKey)-.37f)<.001f,"Master Volume applies at once and is saved (dd.m6a.volume)");
    var slide=root.Q<M6bSettingToggle>("slideshow");bool before=slide.Value;slide.SetValue(!before);
    bool field=(bool)typeof(M6aFrontend).GetField("slideshow",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
    Check(field==!before&&PlayerPrefs.GetInt(M6bUserSettings.SlideshowKey)==(!before?1:0),"Background Slideshow applies at once and is saved (dd.m6a.slideshow)");
    slide.SetValue(false);
    var quality=root.Q<M6bSettingChoice>("graphics-quality");quality.Select(M6bGraphics.Instance.High?0:1);bool high=quality.Index==1;
    Check(M6bGraphics.Instance.High==high&&PlayerPrefs.GetInt(M6bGraphics.PreferenceKey)==(high?1:0),"Quality applies at once and is saved ("+M6bGraphics.PreferenceKey+")");
    SessionState.SetBool("dd.settingscheck.high",high);
    var vsync=root.Q<M6bSettingChoice>("vsync");vsync.Select(0);Check(QualitySettings.vSyncCount>=1&&PlayerPrefs.GetInt(M6bUserSettings.VSyncKey)==1,"VSync On applies (vSyncCount "+QualitySettings.vSyncCount+") and is saved");
    vsync.Select(1);Check(QualitySettings.vSyncCount==0&&PlayerPrefs.GetInt(M6bUserSettings.VSyncKey)==0,"VSync Off applies and is saved");
    var fps=root.Q<M6bSettingChoice>("fps-limit");
    foreach(int i in new[]{0,3,2}){fps.Select(i);int want=M6bUserSettings.FpsChoices[i];Check(Application.targetFrameRate==(want==0?-1:want)&&PlayerPrefs.GetInt(M6bUserSettings.FpsKey)==want,"FPS Limit "+fps.Value+" applies (targetFrameRate "+Application.targetFrameRate+") and is saved");}
    var resolution=root.Q<M6bSettingChoice>("resolution");Check(resolution.Choices.Length>=1&&resolution.Choices.All(c=>c.Contains("×")),"Resolution lists the display's resolutions ("+resolution.Choices.Length+": "+string.Join(", ",resolution.Choices.Take(6))+")");
    // Window mode: confirmation, real 10 s timeout, nothing saved; then KEEP saves.
    PlayerPrefs.DeleteKey(M6bUserSettings.WidthKey);PlayerPrefs.DeleteKey(M6bUserSettings.HeightKey);PlayerPrefs.DeleteKey(M6bUserSettings.WindowKey);
    var window=root.Q<M6bSettingChoice>("window-mode");int original=window.Index;double started=Time.realtimeSinceStartupAsDouble;window.Select(1-original);await Delay(.2);
    Check(view.KeepPending&&root.Q("keep-dialog").resolvedStyle.display==DisplayStyle.Flex&&root.Q(className:"dd-keep-message") is Label m&&m.text.StartsWith("Reverting in 1"),"changing Window Mode shows Keep these settings? with a 10 s countdown");
    await Delay(5);Check(view.KeepPending,"still waiting after 5 s");
    while(view.KeepPending&&Time.realtimeSinceStartupAsDouble-started<12)await Task.Yield();double took=Time.realtimeSinceStartupAsDouble-started;
    Check(!view.KeepPending&&took>=9.9&&took<=10.6&&window.Index==original&&root.Q("keep-dialog").resolvedStyle.display==DisplayStyle.None,"no answer: reverted by itself after "+took.ToString("F2")+" s; Window Mode shows the previous value");
    Check(!PlayerPrefs.HasKey(M6bUserSettings.WindowKey)&&!PlayerPrefs.HasKey(M6bUserSettings.WidthKey),"reverted display choice was not saved");
    window.Select(1-original);await Delay(.2);
    typeof(M6bSettingsView).GetMethod("KeepDisplay",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
    Check(!view.KeepPending&&PlayerPrefs.GetInt(M6bUserSettings.WindowKey,-1)==(1-original)&&PlayerPrefs.HasKey(M6bUserSettings.WidthKey),"KEEP saves window mode + resolution (dd.settings.windowed/width/height)");
    // Resolution uses the same confirmation path.
    if(resolution.Choices.Length>1){resolution.Select(resolution.Index==0?1:0);await Delay(.1);Check(view.KeepPending,"changing Resolution asks for confirmation too");view.RevertPending();Check(!view.KeepPending,"REVERT closes the question");}
    // In-match Settings shares the values.
    var ui=UnityEngine.Object.FindAnyObjectByType<M6bMatchUi>(FindObjectsInactive.Include);ui.SettingsView.Refresh();
    ui.SettingsView.OpenControls();
    Check(ui.SettingsView.ControlsOpen&&ui.Root.Q("match-controls-view")!=null&&ui.Root.Q<Button>("match-controls")!=null&&ui.Root.Q("match-controls-view").Query(className:"dd-control-row").ToList().Count==14,"in-match Settings has CONTROLS and the same Controls screen");
    ui.SettingsView.CloseControls();Check(!ui.SettingsView.ControlsOpen,"in-match Controls closes back to Settings");
    Check(Mathf.Abs(ui.Root.Q<M6bSettingSlider>("match-volume").Value-.37f)<.001f&&ui.Root.Q<M6bSettingChoice>("match-fps-limit").Value=="120"&&ui.Root.Q("match-slideshow")==null&&ui.Root.Q<Label>(className:"dd-settings-live")?.text=="The match is still live.","in-match Settings: same values, no MENU section, 'The match is still live.'");
    Close(f);await Delay(.2);Check(root.Q("settings-view").resolvedStyle.display==DisplayStyle.None&&root.Q("main").enabledInHierarchy,"BACK closes Settings and restores the menu");
   }catch(Exception e){Note("FAIL "+e.GetType().Name+": "+e.Message);Debug.LogException(e);}
   SessionState.SetInt(Stage,2);running=false;EditorApplication.ExitPlaymode();
  }
  static async Task Second(){
   try{
    var f=await Main();await Delay(1);
    Check(Mathf.Abs(AudioListener.volume-.37f)<.001f,"restart: Master Volume restored ("+AudioListener.volume.ToString("F2")+")");
    Check(Application.targetFrameRate==120&&QualitySettings.vSyncCount==0,"restart: FPS 120 / VSync Off applied at startup (targetFrameRate "+Application.targetFrameRate+", vSyncCount "+QualitySettings.vSyncCount+")");
    Check(M6bGraphics.Instance.High==SessionState.GetBool("dd.settingscheck.high",false),"restart: Quality restored");
    Open(f);await Delay(.3);var root=f.Root;
    Check(!root.Q<M6bSettingToggle>("slideshow").Value&&(bool)typeof(M6aFrontend).GetField("slideshow",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f)==false,"restart: Background Slideshow off restored");
    Check(root.Q<M6bSettingChoice>("vsync").Value=="Off"&&root.Q<M6bSettingChoice>("fps-limit").Value=="120"&&Mathf.Abs(root.Q<M6bSettingSlider>("volume").Value-.37f)<.001f,"restart: controls show the saved values");
    root.Q<Button>("settings-reset");typeof(M6bSettingsView).GetMethod("Reset",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(View(f),null);await Delay(.2);
    View(f).RevertPending();
    Check(Mathf.Abs(AudioListener.volume-1)<.001f&&root.Q<M6bSettingToggle>("slideshow").Value&&!M6bGraphics.Instance.High&&PlayerPrefs.GetInt(M6bUserSettings.FpsKey)==M6bUserSettings.DefaultFps,"RESET returns to defaults (volume 100 %, slideshow on, Low, FPS "+M6bUserSettings.DefaultFps+")");
    Close(f);
   }catch(Exception e){Note("FAIL "+e.GetType().Name+": "+e.Message);Debug.LogException(e);}
   SessionState.SetInt(Stage,4);running=false;EditorApplication.ExitPlaymode();
  }
 }
}
