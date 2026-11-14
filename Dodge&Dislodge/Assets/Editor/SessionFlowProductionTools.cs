using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using UnityEngine;
using DodgeDislodge.M0b;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 [InitializeOnLoad]public static class SessionFlowProductionTools {
  static SessionFlowProductionTools(){EditorApplication.update+=Tick;}
  static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/SessionFlowPrepare.request"))return;File.Delete("Temp/SessionFlowPrepare.request");try{Run();File.WriteAllText("Temp/SessionFlowPrepare.result","PASS clock/outfit/hair/accessory/font checks; M6b protocol"+M6bProjectTools.ProtocolVersion);}catch(Exception e){File.WriteAllText("Temp/SessionFlowPrepare.result","FAIL "+e);Debug.LogException(e);}}
  static void Check(bool valid,string message){if(!valid)throw new Exception(message);}
  public static void Run(){
   var clock=new M0bRoomClock();Check(clock.Sample("",70)==70,"unbound time");Check(clock.Sample("room-a",2)==2,"first room must not inherit uptime");Check(clock.Sample("room-a",1)==2,"monotonic same room");clock.Sample("",200);Check(clock.Sample("room-a",3)==3,"unbound observation must not poison room");Check(clock.Sample("room-b",.5)==.5,"new room resets clock");clock.Sample("room-b",8);clock.BindFresh("room-b",1);Check(clock.Sample("room-b",1)==1,"fresh SDK bind resets pre-binding sample");Check(clock.Sample("room-b",4)==4,"recovery timeline can advance");Check(clock.Sample("room-b",2)==4,"same room reconnect cannot rewind");
   Check(M1OutfitCatalog.ValidId(null,0)==M1OutfitCatalog.Default(0),"missing male outfit");Check(M1OutfitCatalog.ValidId("legacy-invalid",1)==M1OutfitCatalog.Default(1),"invalid female outfit");Check(M1OutfitCatalog.ValidId("outfit.navy_tracksuit.male.v1",1)==M1OutfitCatalog.Default(1),"wrong sex outfit");Check(M1OutfitCatalog.ValidId(new string('x',200),0)==M1OutfitCatalog.Default(0),"oversized ID resolves before FixedString");Check(M1OutfitCatalog.ValidId("outfit.coral_hoodie.female.v1",1)=="outfit.coral_hoodie.female.v1","valid stable ID");
   Check(DodgeDislodge.M0c.M0cRecoveryRules.ReconnectSeconds==15&&DodgeDislodge.M0c.M0cRecoveryRules.ResumeSeconds==3,"recovery durations unchanged");
   Check(M1HairCatalog.ValidId(null,0)==M1HairCatalog.Default(0),"missing male hair");Check(M1HairCatalog.ValidId("",1)==M1HairCatalog.Default(1),"missing female hair");Check(M1HairCatalog.ValidId("hair.mohawk.brown.v1",1)==M1HairCatalog.Default(1),"wrong sex hair");Check(M1HairCatalog.ValidId("legacy-invalid",1)==M1HairCatalog.Default(1),"invalid female hair");Check(M1HairCatalog.ValidId(new string('x',200),0)==M1HairCatalog.Default(0),"oversized hair ID");Check(M1HairCatalog.ValidId("hair.mohawk.brown.v1",0)=="hair.mohawk.brown.v1","valid Mohawk");Check(M1HairCatalog.ValidId("hair.double_bubble_braids.brown.v1",1)=="hair.double_bubble_braids.brown.v1","valid F05");
   Check(M1AccessoryCatalog.ValidId(null,0)==M1AccessoryCatalog.None,"missing male accessory");Check(M1AccessoryCatalog.ValidId("legacy-invalid",1)==M1AccessoryCatalog.None,"invalid female accessory");Check(M1AccessoryCatalog.ValidId(new string('x',200),0)==M1AccessoryCatalog.None,"oversized accessory ID");Check(M1AccessoryCatalog.ValidId("accessory.headphones.v1",0)=="accessory.headphones.v1"&&M1AccessoryCatalog.ValidId("accessory.headphones.v1",1)=="accessory.headphones.v1","valid accessory both sexes");
   var style=Resources.Load<DodgeDislodge.M6b.M6bHudStyle>("HudStyle");Check(style&&style.HeadingFont&&style.HeadingFont.name=="Baloo2-ExtraBold","scoreboard actual font asset");Check(style.HeadingFont.HasCharacter('Đ')&&style.HeadingFont.HasCharacter('ộ'),"Vietnamese name glyphs");
   var scene=EditorSceneManager.GetSceneByPath(M6bProjectTools.ScenePath);if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   var manager=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<NetworkManager>(true)).Single();manager.NetworkConfig.ProtocolVersion=M6bProjectTools.ProtocolVersion;EditorUtility.SetDirty(manager);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   Debug.Log("[SessionFlow] 27 offline clock/outfit/hair/accessory/font/duration checks PASS; protocol"+M6bProjectTools.ProtocolVersion+" serializes owner outfit/hair/accessory identity. Cloud acceptance separate.");
  }
 }
}
