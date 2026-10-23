using System;using System.IO;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.UIElements;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M4a;using DodgeDislodge.M6a;
namespace DodgeDislodge.M6b {
 public sealed class M6bCloudProbe:MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 bool host;string output;double until;M0aSessionController c;M6aFrontend front;M6bMatchUi ui;
 string Role=>host?"host":"guest";string Peer=>host?"guest":"host";
 M0bMatchState Match=>M0bMatchState.FindFor(c.Netcode);M4aMatchLoop Loop=>Match.GetComponent<M4aMatchLoop>();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();var role=M0aLocalSettings.Argument(args,"-dd-m6b-cloud-probe","");if(role!="host"&&role!="guest")return;var p=new GameObject("Opt-in M6b Cloud scripted UI check").AddComponent<M6bCloudProbe>();p.host=role=="host";p.output=M0aLocalSettings.Argument(args,"-dd-m6b-evidence",Application.temporaryCachePath+"/m6b-cloud");p.Run();}
 string FileFor(string id)=>Path.Combine(output,id);
 void Record(string text){Directory.CreateDirectory(output);File.AppendAllText(FileFor(Role+".txt"),DateTime.UtcNow.ToString("O")+" "+text+"\n");Debug.Log("[M6b Cloud scripted] "+Role+" "+text);}
 void Check(bool condition,string why){if(!condition)throw new Exception(why);}
 async Task Wait(Func<bool> condition,string why){while(!condition()){if(Time.realtimeSinceStartupAsDouble>until||File.Exists(FileFor(Peer+"-FAIL")))throw new Exception("Wait failed: "+why);await Task.Yield();}}
 void Signal(string id,string value="ok"){Directory.CreateDirectory(output);File.WriteAllText(FileFor(id),value);}
 async Task Barrier(string id){Signal(Role+"-"+id);await Wait(()=>File.Exists(FileFor(Peer+"-"+id)),"barrier "+id);}
 async Task Settle(){double at=Time.realtimeSinceStartupAsDouble+.25;await Wait(()=>Time.realtimeSinceStartupAsDouble>=at,"UI refresh");}
 void Press(Button b){Check(b.enabledInHierarchy,"Button disabled "+b.name);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);}
 void MatchPress(string id){var b=ui.Root.Q<Button>(id);if(id!="match-menu"){Press(b);return;}
 Check(b.enabledInHierarchy,"Button disabled "+id);
 using(var e=PointerDownEvent.GetPooled(new Event{type=EventType.MouseDown,button=0,mousePosition=b.worldBound.center}))b.SendEvent(e);
 using(var e=PointerUpEvent.GetPooled(new Event{type=EventType.MouseUp,button=0,mousePosition=b.worldBound.center}))b.SendEvent(e);
 }
 async Task Begin(){await Wait(()=>front.Current==M6aFrontend.View.Lobby&&new M6aRoomPresenter(c).CanReady,"Ready enabled");Record("Sending Ready via UI; can="+new M6aRoomPresenter(c).CanReady);Press(front.B("ready-action"));await Wait(()=>ui.ScreenState==M6bScreen.Preparing&&Match.Snapshot.Phase==M0bPhase.Preparing,"Preparing binding");Check(Camera.main.cullingMask!=0,"covered court");Record("Preparing reads actual phase and camera restored");await Wait(()=>ui.ScreenState==M6bScreen.Hud&&Match.Snapshot.Phase==M0bPhase.Playing,"Playing HUD");await Settle();Check(ui.Root.Q<Label>("left-name").text=="PlayerA"&&ui.Root.Q<Label>("right-name").text=="PlayerB","HUD names binding");await Barrier("playing-"+Match.Snapshot.Loop.MatchGeneration);}
 async Task Menu(){MatchPress("match-menu");await Wait(()=>ui.ScreenState==M6bScreen.Menu,"open menu");Check(c.InputBlocked&&Time.timeScale==1,"menu must block local input without global pause");Check(!ui.Root.Q("hud").enabledInHierarchy,"HUD keyboard behind modal");MatchPress("secondary");await Wait(()=>ui.ScreenState==M6bScreen.Settings,"Settings");float old=AudioListener.volume;ui.Root.Q<Slider>("match-volume").value=.42f;Check(Mathf.Abs(AudioListener.volume-.42f)<.001,"volume binding");ui.Root.Q<Slider>("match-volume").value=old;MatchPress("primary");await Wait(()=>ui.ScreenState==M6bScreen.Menu,"Settings back");MatchPress("tertiary");await Wait(()=>ui.ScreenState==M6bScreen.Leave,"Leave confirmation");MatchPress("primary");await Wait(()=>ui.ScreenState==M6bScreen.Hud,"Keep playing");Record("Menu/Settings/Leave-cancel through actual UI events; timeScale1; volume binding; HUD focus trap");}
 async void Run(){int exit=1;try{
 until=Time.realtimeSinceStartupAsDouble+240;
 await Wait(()=>(c=M0aSessionController.Instance)!=null&&(front=FindAnyObjectByType<M6aFrontend>())?.Root!=null&&(ui=M6bMatchUi.Instance)?.Ready==true,"startup");
 front.Show(M6aFrontend.View.Play);if(!host)await Wait(()=>File.Exists(FileFor("code")),"room code");
 await c.RequestUiConnectAsync(host?"PlayerA":"PlayerB",host?"":File.ReadAllText(FileFor("code")),host);Check(c.Session!=null,"connection "+c.UiStatus);if(host)Signal("code",c.Session.Code);
 await Wait(()=>c.GameReadyCount==2&&Match?.Ready==true,"two snapshots");await Begin();await Menu();await Barrier("menu");
 for(int r=1;r<=3;r++){await Wait(()=>Match.Snapshot.Phase==M0bPhase.Playing&&Match.Snapshot.Round==r,"round");await Barrier("round-"+r);if(Match.CanWrite)Check(Loop.TestResult(0),"authority result fixture");await Wait(()=>ui.ScreenState==M6bScreen.RoundEnd,"RoundEnd UI");Check(ui.Root.Q<Label>("overlay-title").text==(host?"ROUND WON":"ROUND LOST"),"round perspective");Record("RoundEnd actual snapshot score "+Match.Snapshot.Left.Wins+"/"+Match.Snapshot.Right.Wins);await Barrier("round-ui-"+r);}
 await Wait(()=>ui.ScreenState==M6bScreen.MatchEnd,"MatchEnd UI");Check(ui.Root.Q<Label>("overlay-title").text==(host?"VICTORY!":"DEFEAT"),"match perspective");Check(ui.Root.Q<Label>("result-left-score").text=="3","final score");await Barrier("result");
 if(host){MatchPress("primary");await Wait(()=>Match.Snapshot.Loop.RematchMask==1,"rematch ACK");Signal("one-rematch");}else{await Wait(()=>File.Exists(FileFor("one-rematch")),"one rematch");await Settle();Check(ui.ScreenState==M6bScreen.MatchEnd,"peer rematch erased local result");MatchPress("primary");}
 await Wait(()=>front.Current==M6aFrontend.View.Lobby,"Rematch Lobby");Record("Rematch real RPC/ACK returns both to Lobby");await Begin();await Barrier("recovery-start");
 if(host)c.Recovery.BeginRecovery(6);
 await Wait(()=>ui.ScreenState==M6bScreen.Reconnecting,"Reconnecting binding");Record("Reconnecting overlay from actual recovery state");
 await Wait(()=>ui.ScreenState==M6bScreen.Resume||ui.ScreenState==M6bScreen.Lost||ui.ScreenState==M6bScreen.MatchEnd,"recovery outcome");Check(ui.ScreenState==M6bScreen.Resume,"recovery did not reach Resume "+ui.ScreenState);Check(c.InputBlocked,"Resume leaked input");Record("Resume reads shared countdown");
 await Wait(()=>ui.ScreenState==M6bScreen.Hud&&Match?.Ready==true&&!c.Recovery.IsRecovering,"resumed HUD");await Barrier("resumed");
 if(!host){MatchPress("match-menu");await Wait(()=>ui.ScreenState==M6bScreen.Menu,"leave menu");MatchPress("tertiary");await Wait(()=>ui.ScreenState==M6bScreen.Leave,"leave confirm");MatchPress("secondary");await Wait(()=>c.Session==null&&!c.UiBusy&&front.Current==M6aFrontend.View.Play,"confirmed Leave cleanup");Signal("guest-left");}else{await Wait(()=>File.Exists(FileFor("guest-left"))&&ui.ScreenState==M6bScreen.MatchEnd,"forfeit result");Check(Match.Snapshot.Loop.Reason==M4aEndReason.VoluntaryLeave,"forfeit reason");MatchPress("secondary");await Wait(()=>c.Session==null&&!c.UiBusy&&front.Current==M6aFrontend.View.Play,"result Leave cleanup");}
 Record("PASS actual Cloud snapshots/UI events: HUD/results/rematch/menu/Leave/recovery. Synthetic round elimination and NGO TEST disconnect; NOT physical GUI, two PCs, real network loss or input-hold acceptance.");exit=0;
 }catch(Exception e){Record("FAIL "+e);Signal(Role+"-FAIL");}finally{if(c?.Session!=null)await c.RequestUiLeaveAsync();Application.Quit(exit);}}
#endif
 }
}
