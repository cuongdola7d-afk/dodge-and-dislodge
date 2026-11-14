using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor {
 [InitializeOnLoad]public static class SessionFlowTrialTools {
  [Serializable]sealed class Request{public string folder,mode;}
  static SessionFlowTrialTools(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
   if(File.Exists("Temp/SessionFlowBuild.request")){
    string assembly="Library/ScriptAssemblies/Assembly-CSharp.dll";
    if(!File.Exists(assembly)||Directory.GetFiles("Assets/Scripts","*.cs",SearchOption.AllDirectories).Any(p=>File.GetLastWriteTimeUtc(p)>File.GetLastWriteTimeUtc(assembly))){AssetDatabase.Refresh();return;}
    string output=File.ReadAllText("Temp/SessionFlowBuild.request").Trim();File.Delete("Temp/SessionFlowBuild.request");
    try{WriteRevision();M6bCurrentBuildTools.BuildTo(output);File.WriteAllText("Temp/SessionFlowBuild.result","PASS "+Path.GetFullPath(output));}catch(Exception e){File.WriteAllText("Temp/SessionFlowBuild.result","FAIL "+e);Debug.LogException(e);}return;
   }
   if(File.Exists("Temp/SessionFlowTrial.request")){
    SessionState.SetString("dd.session.flow.request",File.ReadAllText("Temp/SessionFlowTrial.request"));File.Delete("Temp/SessionFlowTrial.request");EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.EnterPlaymode();
   }
  }
  static void OnPlay(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode)return;EditorApplication.playModeStateChanged-=OnPlay;StartPending();}
  [InitializeOnLoadMethod]static void Restore(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
  static void StartPending(){string json=SessionState.GetString("dd.session.flow.request","");if(json.Length==0)return;SessionState.EraseString("dd.session.flow.request");var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();var request=JsonUtility.FromJson<Request>(json);DodgeDislodge.M6b.M6bSessionFlowTrial.StartTrial("host",request.folder,request.mode);}
  static void WriteRevision(){
   var files=Directory.GetFiles("Assets/Scripts","*.cs",SearchOption.AllDirectories).Concat(new[]{"Assets/Scenes/M6bFrontend.unity","Assets/M6a/UI/Frontend.uxml","Assets/M6a/UI/Character.uss","Assets/M6b/UI/Match.uxml","Assets/M6b/UI/Match.uss","Assets/Resources/OutfitCatalog.asset","Assets/Resources/AccessoryCatalog.asset","Assets/Resources/HairCosmeticCatalog.asset","Assets/Resources/HudStyle.asset","Assets/Art/UI/Fonts/Baloo2/Baloo2-ExtraBold.ttf"}).OrderBy(s=>s,StringComparer.Ordinal);
   var text=new StringBuilder();using(var hash=SHA256.Create()){foreach(var path in files)text.Append(path.Replace('\\','/')).Append(':').Append(BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","")).Append('\n');
    string revision=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-","").ToLowerInvariant();File.WriteAllText("Assets/Resources/SessionFlowRevision.txt",revision+"\n");AssetDatabase.ImportAsset("Assets/Resources/SessionFlowRevision.txt");Debug.Log("[SessionFlow] BUILD SOURCE REVISION "+revision);}
  }
 }
}
