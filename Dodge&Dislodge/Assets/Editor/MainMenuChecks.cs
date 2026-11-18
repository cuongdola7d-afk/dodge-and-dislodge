using System;
using System.IO;
using System.Reflection;
using System.Linq;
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
    public static class MainMenuChecks
    {
        const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
        static string Folder=>Path.GetFullPath("../Evidence");
        static M6aFrontend ui;static RoomLobbyRecorder recorder;static List<string> results=new();
        static void Check(bool ok,string label){if(!ok)throw new Exception(label);results.Add("PASS "+label);}
        static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
        static async Task Wait(Func<bool> test,string what,double seconds=90){double end=Time.realtimeSinceStartupAsDouble+seconds;while(!test()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Yield();}Check(true,what);}
        public static void Regression(){M6aProjectTools.Validate();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);M6aUiChecks.Begin();}
        public static void Begin(){Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorApplication.playModeStateChanged+=Entered;EditorApplication.EnterPlaymode();}
        static async void Entered(PlayModeStateChange s)
        {
            if(s!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=Entered;
            try{await Run();File.WriteAllLines(Path.Combine(Folder,"results.txt"),results);Debug.Log("MAIN_MENU_PASS "+results.Count);EditorApplication.Exit(0);}
            catch(Exception e){if(M0aSessionController.Instance?.Session!=null)try{await M0aSessionController.Instance.RequestUiLeaveAsync();}catch{} Debug.LogException(e);File.WriteAllText(Path.Combine(Folder,"failure.txt"),e+"\n"+string.Join("\n",results));EditorApplication.Exit(1);}
        }
        static void Press(string id){var b=ui.B(id);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);}
        static void EnterCode(){var code=ui.Root.Q<TextField>("room-code");code.Focus();using(var e=KeyDownEvent.GetPooled('\n',KeyCode.Return,EventModifiers.None))code.SendEvent(e);}
        static M6aLobbyPreview Preview => (M6aLobbyPreview)typeof(M6aFrontend).GetField("mainPreview",F).GetValue(ui);
        static async Task Viewport(int w,int h)
        {
            var old=recorder.Ui;var target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);target.Create();recorder.Panel.targetTexture=target;recorder.Ui=target;await Delay(.6);old.Release();UnityEngine.Object.Destroy(old);
            var bounds=ui.Root.worldBound;var hero=ui.Root.Q("hero").worldBound;
            Check(bounds.Contains(hero.min)&&bounds.Contains(hero.max),"preview contained "+w);
            Check(ui.B("play").worldBound.xMax<hero.xMin,"menu separate from model "+w);
            Check(ui.Root.Q("logo").worldBound.yMax<ui.B("play").worldBound.yMin,"logo clear of menu "+w);
            foreach(string id in new[]{"play","character","quit"}){var b=ui.B(id);var text=b.MeasureTextSize(b.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);Check(text.x<b.contentRect.width,"label fits "+id+" "+w);}
            recorder.Snapshot(Path.Combine(Folder,"Main_"+w+".png"));
        }
        static void AuditGrip()
        {
            var ball=GameObject.Find("Main cherry ball - visual prop only");Check(ball!=null,"grip prop visible");
            var body=ball.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Body"));
            var baked=new Mesh();body.BakeMesh(baked);var v=baked.vertices;var triangles=baked.triangles;var weights=body.sharedMesh.boneWeights;
            bool Torso(int vertex){var w=weights[vertex];var name=body.bones[w.boneIndex0].name;return w.weight0>.5f&&(name=="Head"||name=="Spine"||name=="Hips");}
            float minimum=float.PositiveInfinity;
            for(int i=0;i<triangles.Length;i+=3){int a=triangles[i],b=triangles[i+1],c=triangles[i+2];if(!Torso(a)||!Torso(b)||!Torso(c))continue;
                minimum=Mathf.Min(minimum,Vector3.Distance(ball.transform.position,Closest(ball.transform.position,body.transform.TransformPoint(v[a]),body.transform.TransformPoint(v[b]),body.transform.TransformPoint(v[c]))));}
            UnityEngine.Object.Destroy(baked);float gap=minimum-DodgeDislodge.M0d.M0dArena.Instance.Settings.Radius;
            Check(gap>=0,"ball clear of torso triangles, gap="+gap.ToString("F4"));
        }
        static Vector3 Closest(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            var ab=b-a;var ac=c-a;var ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);if(d1<=0&&d2<=0)return a;
            var bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);if(d3>=0&&d4<=d3)return b;
            float vc=d1*d4-d3*d2;if(vc<=0&&d1>=0&&d3<=0)return a+ab*(d1/(d1-d3));
            var cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);if(d6>=0&&d5<=d6)return c;
            float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0)return a+ac*(d2/(d2-d6));
            float va=d3*d6-d5*d4;if(va<=0&&d4-d3>=0&&d5-d6>=0)return b+(c-b)*((d4-d3)/(d4-d3+d5-d6));
            float inverse=1/(va+vb+vc);return a+ab*(vb*inverse)+ac*(vc*inverse);
        }
        static async Task Run()
        {
            await Delay(1);ui=UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();await Wait(()=>ui?.Root!=null,"frontend ready");var c=M0aSessionController.Instance;
            var doc=ui.GetComponent<UIDocument>();var front=ui.Root;var match=ui.GetComponent<M6bMatchUi>();var tree=(VisualElement)typeof(M6bMatchUi).GetField("tree",F).GetValue(match);
            var panel=UnityEngine.Object.Instantiate(doc.panelSettings);var target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);target.Create();panel.targetTexture=target;panel.clearColor=true;panel.colorClearValue=Color.clear;
            typeof(M6bMatchUi).GetMethod("Unsubscribe",F).Invoke(match,null);doc.panelSettings=panel;doc.rootVisualElement.Clear();doc.rootVisualElement.Add(front);doc.rootVisualElement.Add(tree);typeof(M6bMatchUi).GetField("documentRoot",F).SetValue(match,doc.rootVisualElement);
            recorder=new GameObject("TEST PLAY recorder").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=target;recorder.Camera=Camera.main;recorder.Folder=Folder;

            Check(ui.Current==M6aFrontend.View.Main,"actual Main");
            foreach(int width in new[]{1280,1920,2560})await Viewport(width,width==1280?720:1080);
            await Viewport(1280,720);recorder.Record=true;await Delay(7);
            var ball=GameObject.Find("Main cherry ball - visual prop only");Check(ball!=null,"cherry prop exists");Check(ball.GetComponentsInChildren<Collider>().Length==0&&ball.GetComponentsInChildren<Rigidbody>().Length==0,"prop no physics");Check(Mathf.Abs(ball.transform.localScale.x-DodgeDislodge.M0d.M0dArena.Instance.Settings.Diameter)<.0001f,"prop diameter matches gameplay");
            AuditGrip();
            Check(Preview.BlinkCount>0,"live blink");Check(Preview.MaximumIdleFootShift<.003f,"feet pinned");
            foreach(string id in new[]{"play","character","quit"}){using(var hover=MouseEnterEvent.GetPooled()){hover.target=ui.B(id);ui.B(id).SendEvent(hover);}await Delay(.3);Check(ui.B(id).ClassListContains("active"),"hover "+id);ui.B(id).Focus();await Delay(.7);Check(ui.B(id).ClassListContains("active"),"focus "+id);Check(ui.Root.Query<Button>(className:"main-item").ToList().FindAll(b=>b.ClassListContains("active")).Count==1,"single selection "+id);}
            Press("play");await Delay(1);Check(ui.Current==M6aFrontend.View.Play,"PLAY callback");int stopped=Preview.RenderCount;await Delay(.4);Check(Preview.RenderCount==stopped,"hidden preview stops");Press("back");await Delay(1);
            foreach(string id in new[]{"settings","help"}){Press(id);await Delay(1.2);Check(ui.Root.Q("modal").style.display==DisplayStyle.Flex,"modal "+id);stopped=Preview.RenderCount;await Delay(.3);Check(Preview.RenderCount==stopped,"modal stops preview "+id);Press("modal-close");await Delay(.7);Check(ui.Root.panel.focusController.focusedElement==ui.B(id),"modal return focus "+id);}
            Press("quit");Check(ui.Root.Q<Label>("modal-title").text=="Close Dodge & Dislodge?","actual Quit confirmation (lần sửa 018 title), do not close Editor");await Delay(.7);Press("modal-close");
            Press("character");await Delay(.6);Check(ui.Current==M6aFrontend.View.Character,"existing Character callback");Press("character-back");await Delay(.5);
            recorder.Record=false;
            var settings=Resources.Load<DodgeDislodge.M1.M1CharacterTestSettings>("CharacterTestSettings");var original=settings.LocalCharacter;
            try{settings.LocalCharacter=DodgeDislodge.M1.M1CharacterChoice.Female;await Delay(1);AuditGrip();recorder.Snapshot(Path.Combine(Folder,"Female.png"));Check(Preview.Motion(0).Present&&GameObject.Find("Lobby visual 0 female")!=null,"female model");recorder.Record=true;await Delay(6);recorder.Record=false;}
            finally{settings.LocalCharacter=original;}
            await Delay(1);int cameras=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            for(int i=0;i<5;i++){Press("play");await Delay(.1);Press("back");await Delay(.1);}await Delay(.5);
            Check(cameras==UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length,"reentry camera count");
            M6bGraphics.Instance.SetQuality(false,false);await Delay(.5);recorder.Snapshot(Path.Combine(Folder,"Low.png"));M6bGraphics.Instance.SetQuality(true,false);await Delay(.5);recorder.Snapshot(Path.Combine(Folder,"High.png"));
            ui.Show(M6aFrontend.View.Gameplay);Check(!c.FrontendVisible&&!c.ExternalUiBlocksInput,"gameplay input released");
        }
    }
}
