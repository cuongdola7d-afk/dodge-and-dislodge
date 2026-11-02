using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using DodgeDislodge.M0a;
using DodgeDislodge.M6a;
using DodgeDislodge.M6b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor
{
    // Scripted events against the real frontend. No fake success/error status writes.
    public static class PlayUiChecks
    {
        const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
        static bool Guest=>Array.IndexOf(Environment.GetCommandLineArgs(),"-dd-play-guest")>=0;
        static string Shared=>Path.GetFullPath("../Shared");
        static string Folder=>Path.GetFullPath(Guest?"../GuestEvidence":"../Evidence");
        static M6aFrontend ui;static RoomLobbyRecorder recorder;static List<string> results=new();
        static void Check(bool ok,string label){if(!ok)throw new Exception(label);results.Add("PASS "+label);}
        static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
        static async Task Wait(Func<bool> test,string what,double seconds=90){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!test()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Yield();}Check(true,what);}
        public static void Begin(){Directory.CreateDirectory(Folder);Directory.CreateDirectory(Shared);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorApplication.playModeStateChanged+=Entered;EditorApplication.EnterPlaymode();}
        static async void Entered(PlayModeStateChange s)
        {
            if(s!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;
            try{await Run();File.WriteAllLines(Path.Combine(Folder,"results.txt"),results);Debug.Log("PLAY_UI_PASS "+results.Count);EditorApplication.Exit(0);}
            catch(Exception e){if(M0aSessionController.Instance?.Session!=null)try{await M0aSessionController.Instance.RequestUiLeaveAsync();}catch{} Debug.LogException(e);File.WriteAllText(Path.Combine(Folder,"failure.txt"),e+"\n"+string.Join("\n",results));EditorApplication.Exit(1);}
        }
        static void Press(string id){var b=ui.B(id);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);}
        static void EnterCode(){var code=ui.Root.Q<TextField>("room-code");code.Focus();using(var e=KeyDownEvent.GetPooled('\n',KeyCode.Return,EventModifiers.None))code.SendEvent(e);}
        static async Task Viewport(int w,int h)
        {
            var old=recorder.Ui;var target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);target.Create();recorder.Panel.targetTexture=target;recorder.Ui=target;await Delay(.5);old.Release();UnityEngine.Object.Destroy(old);
            var a=ui.Root.Q("create-card").worldBound;var b=ui.Root.Q("join-card").worldBound;
            Check(Mathf.Abs(a.width-b.width)<1&&Mathf.Abs(a.y-b.y)<1&&Mathf.Abs(a.yMax-b.yMax)<1,"equal cards "+w);
            Check(Mathf.Abs(ui.B("create-action").worldBound.y-ui.B("join-action").worldBound.y)<1,"aligned actions "+w);
            Check(ui.Root.Q("player-name").worldBound.yMax<a.yMin,"name above cards "+w);
            Check(a.xMax<b.xMin&&a.yMax<ui.Root.worldBound.yMax,"cards contained "+w);
            foreach(var id in new[]{"create-action","join-action"}){var button=ui.B(id);Check(button.worldBound.yMax<a.yMax,"button inside card "+id+" "+w);}
            foreach(var label in ui.Root.Q("play-screen").Query<Label>().ToList())if(!string.IsNullOrEmpty(label.text)&&label.resolvedStyle.whiteSpace==WhiteSpace.NoWrap)
            {var size=label.MeasureTextSize(label.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);Check(size.x<=label.contentRect.width+2,"text width "+label.text+" "+w);}
            recorder.Snapshot(Path.Combine(Folder,"Play_"+w+".png"));
        }
        static async Task Run()
        {
            await Delay(1);ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();await Wait(()=>ui?.Root!=null,"frontend ready");var c=M0aSessionController.Instance;
            var doc=ui.GetComponent<UIDocument>();var front=ui.Root;var match=ui.GetComponent<M6bMatchUi>();var tree=(VisualElement)typeof(M6bMatchUi).GetField("tree",F).GetValue(match);
            var panel=UnityEngine.Object.Instantiate(doc.panelSettings);var target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);target.Create();panel.targetTexture=target;panel.clearColor=true;panel.colorClearValue=Color.clear;
            typeof(M6bMatchUi).GetMethod("Unsubscribe",F).Invoke(match,null);doc.panelSettings=panel;doc.rootVisualElement.Clear();doc.rootVisualElement.Add(front);doc.rootVisualElement.Add(tree);typeof(M6bMatchUi).GetField("documentRoot",F).SetValue(match,doc.rootVisualElement);
            recorder=new GameObject("TEST PLAY recorder").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=target;recorder.Camera=Camera.main;recorder.Folder=Folder;
            Press("play");await Delay(1);Check(ui.Current==M6aFrontend.View.Play,"Main PLAY callback");
            var name=ui.Root.Q<TextField>("player-name");var code=ui.Root.Q<TextField>("room-code");
            Check(name.value==c.UiPlayerName,"current profile name loaded");
            if(Guest){await JoinPeer(c,name,code);return;}
            name.value="Nguyễn Minh An";
            var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");
            Check(ui.Root.Q(className:"play-heading").resolvedStyle.unityFontDefinition.font==style.HeadingFont,"actual heading font matches Lobby");
            Check(name.resolvedStyle.unityFontDefinition.font==style.BodyFont,"actual input font matches Lobby");
            foreach(int width in new[]{1280,1920,2560})await Viewport(width,width==1280?720:1080);
            await Viewport(1280,720);recorder.Record=true;await Delay(2);
            name.value="";Press("create-action");await Delay(1);Check(ui.Root.Q<Label>("name-error").text=="Enter a player name."&&!c.UiBusy,"blank name rejects before SDK");
            name.value="\u0001\u0002";Press("create-action");Check(!c.UiBusy,"control-only name rejected");
            name.value="";foreach(char ch in "Nguyễn Minh An"){name.value+=ch;await Delay(.06);}await Delay(.6);
            Check(M0aLocalSettings.CleanDisplayName(name.value)==name.value,"Vietnamese name accepted unchanged");
            code.value="";EnterCode();await Delay(.6);Check(ui.Root.Q<Label>("join-feedback").text=="Enter a room code."&&!c.UiBusy,"empty code Enter validation");
            code.value="bad!";EnterCode();await Delay(1.5);Check(ui.Root.Q<Label>("join-feedback").text.Contains("letters and numbers")&&!c.UiBusy,"invalid code error is actual validation");recorder.Snapshot(Path.Combine(Folder,"Error.png"));
            code.value="";GUIUtility.systemCopyBuffer=" ab12cd ";code.Focus();using(var e=ExecuteCommandEvent.GetPooled("Paste"))code.SendEvent(e);await Delay(.4);
            Check(code.value==" ab12cd ","native TextField clipboard Paste event");Check(M6aRoomPresenter.Validate(name.value,code.value,false)=="","source accepts trim/case input");
            name.value=new string('A',24);await Delay(.5);Check(name.value.Length==24,"max length name");name.value="Nguyễn Minh An";
            for(int i=0;i<3;i++){Press("back");Check(ui.Current==M6aFrontend.View.Main,"Back "+i);Press("play");await Delay(.1);Check(name.value=="Nguyễn Minh An","draft survives reopen "+i);}
            using(var e=KeyDownEvent.GetPooled('\n',KeyCode.Return,EventModifiers.None))name.SendEvent(e);Check(!c.UiBusy&&!c.UiConnectPending,"Enter name does not create");
            Check(M6aFrontend.FriendlyPlayFailure("Session error (SessionNotFound): secret").Contains("not found"),"friendly not-found");Check(!M6aFrontend.FriendlyPlayFailure("Session error (NetworkManagerStartFailed): secret").Contains("secret"),"SDK details not rendered");
            await Delay(1);recorder.Record=false;
            M6bGraphics.Instance.SetQuality(false,false);await Delay(.3);recorder.Snapshot(Path.Combine(Folder,"Low.png"));
            M6bGraphics.Instance.SetQuality(true,false);await Delay(.3);recorder.Snapshot(Path.Combine(Folder,"High.png"));
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-dd-play-cloud")>=0)
            {
                recorder.Record=true;code.value="";Press("create-action");for(int i=0;i<5;i++)Press("create-action");
                await Delay(.3);Check(!ui.B("create-action").enabledInHierarchy&&!ui.B("join-action").enabledInHierarchy,"busy locks both operations");
                await Wait(()=>!c.UiBusy&&!c.UiConnectPending,"cloud create finished",100);await Delay(2);
                if(c.Session==null){File.WriteAllText(Path.Combine(Folder,"cloud-unverified.txt"),"Actual Create failed; no success fabricated. UI: "+ui.Root.Q<Label>("create-feedback").text);await Delay(2);}
                else{Check(ui.Current==M6aFrontend.View.Lobby,"real Create enters Lobby");Check(new M6aRoomPresenter(c).Player(0).Name=="Nguyễn Minh An","created name arrives in Lobby");File.WriteAllText(Path.Combine(Shared,"room-code.txt"),c.Session.Code);await Wait(()=>File.Exists(Path.Combine(Shared,"guest-joined.txt")),"second cloud peer joined",120);Check(c.Session.Players.Count==2,"two actual session members");await Delay(3);Press("leave");Press("modal-confirm");await Wait(()=>c.Session==null&&!c.UiBusy,"leave created room",40);await Delay(1);}
                recorder.Record=false;
                if(!c.UiBusy&&c.Session==null)
                {
                    ui.Show(M6aFrontend.View.Play);Press("create-action");await Delay(.05);Press("back");
                    await Wait(()=>!c.UiConnectPending&&!c.UiBusy&&ui.Current==M6aFrontend.View.Main,"Back drains cancelled real request",100);
                    await Delay(2);Check(c.Session==null&&ui.Current==M6aFrontend.View.Main,"late callback does not reopen lobby");
                    Press("play");await Delay(.2);Check(ui.Root.Q<Label>("create-feedback").text=="","reentry clears previous request feedback");
                }
            }
            ui.Show(M6aFrontend.View.Gameplay);Check(!c.FrontendVisible&&!c.ExternalUiBlocksInput&&ui.Root.style.display==DisplayStyle.None,"gameplay input released");
        }
        static async Task JoinPeer(M0aSessionController c,TextField name,TextField code)
        {
            File.WriteAllText(Path.Combine(Shared,"guest-ready.txt"),"READY");
            await Wait(()=>File.Exists(Path.Combine(Shared,"room-code.txt")),"creator publishes actual session code",220);
            name.value="Linh Trần";await Delay(1);recorder.Record=true;await Delay(1);
            GUIUtility.systemCopyBuffer=File.ReadAllText(Path.Combine(Shared,"room-code.txt")).Trim().ToLowerInvariant();
            code.Focus();using(var e=ExecuteCommandEvent.GetPooled("Paste"))code.SendEvent(e);await Delay(1);
            Check(code.value==GUIUtility.systemCopyBuffer,"paste actual code via native TextField");
            EnterCode();EnterCode();await Delay(.3);Check(c.UiConnectPending||c.UiBusy,"Enter invokes real Join once");
            await Wait(()=>!c.UiBusy&&!c.UiConnectPending,"Join completes",100);await Delay(1);
            Check(c.Session!=null&&ui.Current==M6aFrontend.View.Lobby,"actual Join success enters lobby");
            Check(c.DisplayName=="Linh Trần"&&c.Session.Players.Count==2,"guest name and two members from SDK");
            File.WriteAllText(Path.Combine(Shared,"guest-joined.txt"),"PASS");await Delay(8);recorder.Record=false;
            await c.RequestUiLeaveAsync();
        }
    }
}
