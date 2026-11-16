#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
namespace DodgeDislodge.M6b {
 // Debug-only F12 screenshot of the real screen (HUD and post-processing included).
 // Local file only: nothing is sent over the network and no gameplay or network state is read for writing.
 // Folder: -dd-capture-dir <path>, else PreviewFolder/F12 when PreviewFolder exists, else persistentDataPath/Captures.
 public sealed class M6bDebugCapture:MonoBehaviour {
  // Root of the per-change preview folders (see Editor/PreviewFolders.cs). F12 shots go to its F12 subfolder.
  public const string PreviewFolder="F:/Dodge&Dislodge/DodgeDislodge_Art/Previews/Current";
  public static string LastPath{get;private set;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){
   if(!Application.isEditor&&!Debug.isDebugBuild)return;
   var go=new GameObject("Debug F12 screenshot - local file only");DontDestroyOnLoad(go);go.AddComponent<M6bDebugCapture>();
  }
  public static string Folder(){
   string custom=M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-capture-dir","");
   if(custom.Length>0)return custom;
   return Directory.Exists(PreviewFolder)?Path.Combine(PreviewFolder,"F12"):Path.Combine(Application.persistentDataPath,"Captures");
  }
  // <yyyyMMdd_HHmmss>_F12_<editor|exe>_<low|high|unmanaged>_<match time or nomatch>_<width>x<height>.png
  public static string FileName(DateTime now,bool editor,string quality,double matchSeconds,int width,int height){
   string clock=matchSeconds<0?"nomatch":"t"+((int)(matchSeconds/60)).ToString("00")+"m"+((int)(matchSeconds%60)).ToString("00")+"s";
   return now.ToString("yyyyMMdd_HHmmss")+"_F12_"+(editor?"editor":"exe")+"_"+quality+"_"+clock+"_"+width+"x"+height+".png";
  }
  void Update(){
   var keyboard=Keyboard.current;if(keyboard==null||!keyboard.f12Key.wasPressedThisFrame)return;
   try{
    string folder=Folder();Directory.CreateDirectory(folder);
    var graphics=M6bGraphics.Instance;string quality=graphics?(graphics.High?"high":"low"):"unmanaged";
    var session=M0a.M0aSessionController.Instance;var match=M0b.M0bMatchState.FindFor(session?session.Netcode:null);
    double seconds=match&&match.Ready?match.Snapshot.MatchElapsed(match.ClockNow):-1;
    string name=FileName(DateTime.Now,Application.isEditor,quality,seconds,Screen.width,Screen.height),path=Path.Combine(folder,name);
    for(int i=2;File.Exists(path);i++)path=Path.Combine(folder,Path.GetFileNameWithoutExtension(name)+"_"+i+".png");
    ScreenCapture.CaptureScreenshot(path);LastPath=path;Debug.Log("[Debug capture] F12 screenshot -> "+path);
   }catch(Exception e){Debug.LogWarning("[Debug capture] F12 screenshot failed: "+e.Message);}
  }
 }
}
#endif
