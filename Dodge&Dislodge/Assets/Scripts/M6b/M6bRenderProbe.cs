using System;using System.IO;using System.Collections;using System.Reflection;
using UnityEngine;using UnityEngine.UIElements;
using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M0c;using DodgeDislodge.M0d;using DodgeDislodge.M1;using DodgeDislodge.M4b;using DodgeDislodge.M6a;
namespace DodgeDislodge.M6b {
 // Opt-in real graphics/render fixture; synthetic snapshots, NOT Cloud/physical input evidence.
 [DefaultExecutionOrder(10000)] public sealed class M6bRenderProbe:MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 M6bMatchUi ui;M6aFrontend frontend;M0bMatchSnapshot snapshot;string output;int index=-1;bool drawing;float volumeBefore;
 readonly M6bScreen[] states={M6bScreen.Hud,M6bScreen.RoundEnd,M6bScreen.MatchEnd,M6bScreen.Menu,M6bScreen.Leave,M6bScreen.Reconnecting,M6bScreen.Resume,M6bScreen.Lost,M6bScreen.Settings,M6bScreen.Preparing};
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){
 var path=M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-m6b-render-probe","");if(path.Length==0)return;
 var probe=new GameObject("M6b explicit render fixture").AddComponent<M6bRenderProbe>();probe.output=path;}
 void Set(string name,object value)=>typeof(M6bMatchUi).GetField(name,Flags).SetValue(ui,value);
 void Call(string name,params object[] args)=>typeof(M6bMatchUi).GetMethod(name,Flags).Invoke(ui,args);
 IEnumerator Start(){
 Directory.CreateDirectory(output);float deadline=Time.realtimeSinceStartup+30;
 while((ui=M6bMatchUi.Instance)==null||!ui.Ready){if(Time.realtimeSinceStartup>deadline){Debug.LogError("[M6b render] UI startup timeout");Application.Quit(1);yield break;}yield return null;}
 frontend=ui.GetComponent<M6aFrontend>();volumeBefore=AudioListener.volume; ui.enabled=false; frontend.enabled=false; Call("Subscribe");
 snapshot=M0bMatchRules.Create("render-fixture","render-A",0);snapshot.Left.AuthenticationId="render-A";snapshot.Right.AuthenticationId="render-B";
 snapshot.Left.Present=snapshot.Right.Present=true;snapshot.Left.Hp=3;snapshot.Right.Hp=2;snapshot.Left.Wins=1;snapshot.Round=2;
 snapshot.Loop.Reason=DodgeDislodge.M4a.M4aEndReason.Score;snapshot.Loop.Enabled=true;snapshot.Loop.MatchGeneration=1;snapshot.Loop.ResultMatch=1;snapshot.Loop.ResultWinner=0;snapshot.Loop.RoundWinner=0;snapshot.Loop.FinalLeftWins=3;snapshot.Loop.FinalRightWins=1;
 snapshot.Utilities.Left.Q=new M4bItem{Id=1,Kind=M4bKind.Glue};snapshot.Utilities.Left.E=new M4bItem{Id=2,Kind=M4bKind.Heal};
 snapshot.Ball.Mode=M0dBallMode.Held;snapshot.Ball.Loop.HolderSlot=0;snapshot.Ball.Loop.ReceiverSlot=0;
 snapshot.Arena.Enabled=true;snapshot.Arena.NextAt=90;
 for(index=0;index<states.Length;index++){
 drawing=true;yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();
 try {
 if(!Camera.main||Camera.main.cullingMask==0)throw new Exception("Court camera remains covered");
 var bounds=ui.Root.worldBound;var card=ui.Root.Q("overlay-card");
 if(states[index]!=M6bScreen.Hud && (!bounds.Contains(card.worldBound.min)||!bounds.Contains(card.worldBound.max-Vector2.one)))throw new Exception("Overlay outside viewport "+states[index]);
 foreach(var button in ui.Root.Query<Button>().ToList())if(button.resolvedStyle.display!=DisplayStyle.None&&button.visible&&button.worldBound.height>0&&button.enabledInHierarchy&& !bounds.Contains(button.worldBound.center))throw new Exception("Button outside viewport "+button.name);
 if(states[index]==M6bScreen.Hud){
 foreach(var side in new[]{"left","right"}){var player=ui.Root.Q(side+"-card");var hp=ui.Root.Q(side+"-hp");if(hp.worldBound.yMax>player.worldBound.yMax+1)throw new Exception("HP overflow "+side);}
 if(ui.Root.Q<Label>("ball-message").resolvedStyle.color.r>.5f)throw new Exception("Lobby stylesheet leaked white text into HUD");
 }
 var texture=ScreenCapture.CaptureScreenshotAsTexture();
 var pixels=texture.GetPixels32();bool nonBlack=false;for(int i=0;i<pixels.Length;i+=97)if(pixels[i].r>40||pixels[i].g>40||pixels[i].b>40){nonBlack=true;break;}
 if(!nonBlack)throw new Exception("Black backbuffer capture is not render evidence");
 File.WriteAllBytes(Path.Combine(output,Screen.width+"x"+Screen.height+"-"+states[index]+".png"),texture.EncodeToPNG());Destroy(texture);
 File.AppendAllText(Path.Combine(output,"render.txt"),$"{states[index]} actual={Screen.width}x{Screen.height} panel={bounds} card={card.worldBound} camera={Camera.main.cullingMask}\n");
 if(states[index]==M6bScreen.Settings){ui.Root.Q<M6bSettingSlider>("match-volume").SetValue(.37f);if(Mathf.Abs(AudioListener.volume-.37f)>.001f)throw new Exception("Volume not bound");ui.Root.Q<M6bSettingSlider>("match-volume").SetValue(volumeBefore);}
 }catch(Exception e){Debug.LogException(e);File.AppendAllText(Path.Combine(output,"render.txt"),"FAIL "+e);Application.Quit(1);yield break;}
 }
 drawing=false;Debug.Log("[M6b render] PASS real rendered views, viewport bounds, camera restoration and volume binding. Snapshot fixture; NOT physical GUI/Cloud acceptance.");Application.Quit(0);
 }
 void LateUpdate(){if(!drawing||ui==null||index<0||index>=states.Length)return;
 frontend.Show(M6aFrontend.View.Gameplay);M0aSessionController.Instance.MatchUiOwnsOverlay=true;
 snapshot.Phase=states[index]==M6bScreen.RoundEnd?M0bPhase.RoundEnd:states[index]==M6bScreen.MatchEnd?M0bPhase.MatchEnd:states[index]==M6bScreen.Preparing?M0bPhase.Preparing:M0bPhase.Playing;
 snapshot.PhaseStartedAt=100;
 Set("snapshot",snapshot);Set("localSlot",0);Set("now",100d);Set("game",84d);Set("roundClock",84d);Set("recoveryRemaining",12d);
 Set("recovery",new M0cRecoverySnapshot{Stage=states[index]==M6bScreen.Resume?M0cRecoveryStage.ResumeCountdown:M0cRecoveryStage.Reconnecting,ResumeAt=103,Deadline=112});
 Set("motion",new M1MovementSnapshot{Enabled=true,Feet=new Vector3(-6,0,-2),Stamina=2,DashCooldown=1.2f});
 var names=(string[])typeof(M6bMatchUi).GetField("names",Flags).GetValue(ui);names[0]="PlayerOneLongName12345678";names[1]="PlayerTwo";
 typeof(M6bMatchUi).GetProperty("ScreenState").SetValue(ui,states[index]);ui.Root.style.display=DisplayStyle.Flex;
 Call("RenderHud");Call("RenderOverlay",false);ui.Root.Q("charge").style.display=DisplayStyle.None;
 }
#endif
 }
}
