using System;using System.IO;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using DodgeDislodge.M0b;using DodgeDislodge.M4b;
namespace DodgeDislodge.Editor {
 // Explicit native renderer fixture; no Auth, Lobby, network, gameplay input or online assertions.
 public static class M4bVisualFixture {
 public static void Run(){M4bProjectTools.Prepare();EditorSceneManager.OpenScene(M4bProjectTools.ScenePath);EditorApplication.playModeStateChanged+=OnPlay;
 var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();EditorApplication.isPlaying=true;}
 static void OnPlay(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=OnPlay;new GameObject("OFFLINE M4b renderer fixture (no network)").AddComponent<M4bVisualRunner>();}
 }
 public sealed class M4bVisualRunner:MonoBehaviour {
 M0bMatchSnapshot s;string directory;M4bPrototype ui;
 System.Collections.IEnumerator Start(){
 directory=Environment.GetCommandLineArgs().Length>0?DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-m4b-render-evidence",Path.Combine(Application.temporaryCachePath,"m4b-render")):"";
 Directory.CreateDirectory(directory);ui=M4bPrototype.Instance;ui.enabled=false;
 s=new M0bMatchSnapshot{RoomId=new Unity.Collections.FixedString64Bytes("OFFLINE-FIXTURE"),Revision=1,Phase=M0bPhase.Playing,Round=1};
 M4bRules.Reset(ref s.Utilities,1,1,0,ui.Settings.Capture(10,6));
 for(int page=0;page<2;page++){
 for(int i=0;i<4;i++)s.Utilities.SetDrop(i,new M4bDrop{Item=new M4bItem{Id=(ulong)(page*4+i+1),Kind=(M4bKind)(1+(page+i)%3)},Side=i/2,Position=new Vector3(i<2?-5:5,0,i%2==0?-2:2),ExpiresAt=30});
 s.Utilities.Zone0=new M4bZone{Id=100,Center=new Vector3(.8f,0,0),ExpiresAt=5};s.Utilities.Zone1=new M4bZone{Id=101,Center=new Vector3(-.8f,0,0),ExpiresAt=5};
 typeof(M4bPrototype).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{s});
 yield return null;yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(directory,"offline-native-page"+page+".png"),texture.EncodeToPNG());Destroy(texture);
 }
 File.WriteAllText(Path.Combine(directory,"PASS.txt"),"Native Editor camera/primitive/material/region renderer inspected separately. OFFLINE FIXTURE; NOT Cloud or manual input.");
 Debug.Log("[M4b native renderer] PASS captured two offline fixture pages, no network/input claims");EditorApplication.Exit(0);
 }
 void OnGUI(){GUI.Box(new Rect(12,Screen.height-66,500,54),"OFFLINE M4b RENDERER FIXTURE ? no Auth/network/input");
 if(Camera.main!=null)for(int i=0;i<4;i++){var d=s.Utilities.Drop(i);var p=Camera.main.WorldToScreenPoint(d.Position+Vector3.up*.7f);GUI.Label(new Rect(p.x-40,Screen.height-p.y,90,22),d.Item.Kind.ToString().ToUpperInvariant());}}
 }
}
