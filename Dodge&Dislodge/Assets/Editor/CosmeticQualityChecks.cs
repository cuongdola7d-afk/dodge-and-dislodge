using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 // Regression: cosmetics changed after a model was built must keep their own materials when Low/High changes.
 // Temp/CosmeticQualityCheck.request (any content) -> Temp/CosmeticQualityCheck.result (PASS/FAIL lines).
 // Play Mode scripted, host + client NGO loopback in one process (M1MaleGameplayChecks fixture). No asset or scene write;
 // saved appearance (PlayerPrefs) and the Low/High choice are restored.
 // Scenario: the host player's model is built wearing Silver Helix + Coral Hoodie, the owner then switches to
 // Headphones + Navy Tracksuit, Low/High is toggled, and the accessory and shirt renderers on BOTH the owner model and
 // the client's copy must show the new item's materials as presented now (ToyLook trial, then M6bGraphics.Resolve).
 public static partial class M1MaleGameplayChecks {
  const string CosmeticPending="dd.cosmeticquality.pending",CosmeticRequest="Temp/CosmeticQualityCheck.request",CosmeticResult="Temp/CosmeticQualityCheck.result";
  static bool cosmeticRunning;static readonly List<string> cosmeticLines=new List<string>();
  [InitializeOnLoadMethod]static void CosmeticHook(){EditorApplication.update+=CosmeticTick;}
  static void CosmeticTick(){
   if(cosmeticRunning||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(CosmeticRequest)){
    AssetDatabase.Refresh();if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
    File.Delete(CosmeticRequest);var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(CosmeticResult,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+"; nothing was run\n");return;}
    File.WriteAllText(CosmeticResult,"ENTERING PLAY MODE\n");UnityEditor.SessionState.SetBool(CosmeticPending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&UnityEditor.SessionState.GetBool(CosmeticPending,false)){UnityEditor.SessionState.SetBool(CosmeticPending,false);cosmeticRunning=true;CosmeticRun();}
  }
  static void Line(string text){cosmeticLines.Add(text);File.WriteAllText(CosmeticResult,"RUNNING\n"+string.Join("\n",cosmeticLines)+"\n");}
  // What a freshly applied material should look like right now (independent of the code under test).
  static Material Expected(Material material){
   var look=M1ToyLook.Settings;
   if(look&&material&&M1ToyLook.MaterialsEnabled){int i=Array.IndexOf(look.Originals,material);if(i>=0&&i<look.Trial.Length)material=look.Trial[i];}
   return DodgeDislodge.M6b.M6bGraphics.Resolve(material);
  }
  static string Names(IEnumerable<Material> materials)=>string.Join(",",materials.Select(m=>m?m.name:"null"));
  static int CosmeticCompare(string label,Renderer renderer,Material[] source){
   if(!renderer){Line("FAIL "+label+": renderer missing");return 1;}
   var expected=source.Select(Expected).ToArray();var actual=renderer.sharedMaterials;
   bool ok=actual.SequenceEqual(expected);Line((ok?"PASS ":"FAIL ")+label+": expected ["+Names(expected)+"] got ["+Names(actual)+"]");return ok?0:1;
  }
  static async void CosmeticRun(){
   cosmeticLines.Clear();results.Clear();int failures=0;string outcome;
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   var graphics=DodgeDislodge.M6b.M6bGraphics.Instance;bool originalHigh=graphics&&graphics.High;
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/CosmeticQualityCheck");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
   const string firstAccessory="accessory.silver_helix.v1",firstOutfit="outfit.coral_hoodie.male.v1",nextAccessory="accessory.headphones.v1",nextOutfit="outfit.navy_tracksuit.male.v1";
   try{
    File.WriteAllText(CosmeticResult,"RUNNING\n");double deadline=Time.realtimeSinceStartupAsDouble+15;
    while(true){var ui=UnityEngine.Object.FindAnyObjectByType<DodgeDislodge.M6a.M6aFrontend>();if(ui&&ui.Current==DodgeDislodge.M6a.M6aFrontend.View.Main)break;if(Time.realtimeSinceStartupAsDouble>deadline)throw new Exception("actual M6bFrontend Main not shown within 15 s");await Task.Yield();}
    await Delay(1);graphics=DodgeDislodge.M6b.M6bGraphics.Instance;if(!graphics)throw new Exception("M6bGraphics not installed");originalHigh=graphics.High;
    var look=M1AppearanceStore.Load();look.Character=0;look.SetAccessory(0,firstAccessory);look.SetOutfit(0,firstOutfit);if(!M1AppearanceStore.Save(look,out string error))throw new Exception("first look rejected: "+error);
    Warmup();await Setup(true);capture.StopCapture();
    var own=left.GetComponent<M1CharacterVisual>();var copy=reader.GetComponent<M1CharacterVisual>();var capsule=left.GetComponent<M0aCapsule>();
    M1AccessoryPresentation Acc(M1CharacterVisual v)=>v.Character?v.Character.GetComponent<M1AccessoryPresentation>():null;
    M1OutfitPresentation Fit(M1CharacterVisual v)=>v.Character?v.Character.GetComponent<M1OutfitPresentation>():null;
    await Wait(()=>Acc(own)?.ActiveId==firstAccessory&&Acc(copy)?.ActiveId==firstAccessory&&Fit(own)?.ActiveId==firstOutfit&&Fit(copy)?.ActiveId==firstOutfit,"models built with the first look");
    Line("built: "+firstAccessory+" + "+firstOutfit+" on owner and client copy");
    look=M1AppearanceStore.Load();look.SetAccessory(0,nextAccessory);look.SetOutfit(0,nextOutfit);if(!M1AppearanceStore.Save(look,out error))throw new Exception("next look rejected: "+error);
    Check(capsule.SetCharacterChoice(0),"owner publishes the changed look");
    await Wait(()=>Acc(own)?.ActiveId==nextAccessory&&Acc(copy)?.ActiveId==nextAccessory&&Fit(own)?.ActiveId==nextOutfit&&Fit(copy)?.ActiveId==nextOutfit,"changed look presented");await Delay(.3);
    Line("changed to: "+nextAccessory+" + "+nextOutfit);
    var accItem=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog").Resolve(nextAccessory,0);var fitItem=Resources.Load<M1OutfitCatalog>("OutfitCatalog").Resolve(nextOutfit,0);
    foreach(bool high in new[]{!originalHigh,originalHigh}){
     graphics.SetQuality(high,false);await Delay(.4);string q=high?"High":"Low";
     failures+=CosmeticCompare("owner accessory after switching to "+q,Acc(own)?.Visual,accItem.Materials);
     failures+=CosmeticCompare("client copy accessory after switching to "+q,Acc(copy)?.Visual,accItem.Materials);
     failures+=CosmeticCompare("owner shirt after switching to "+q,Fit(own)?.Shirt,fitItem.Materials);
     failures+=CosmeticCompare("client copy shirt after switching to "+q,Fit(copy)?.Shirt,fitItem.Materials);
    }
    outcome=(failures==0?"PASS":"FAIL")+" cosmetic materials after Low/High change ("+failures+" failing checks); Play Mode scripted, NGO loopback one process";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{
    try{if(graphics)graphics.SetQuality(originalHigh,false);}catch(Exception e){Debug.LogException(e);}
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
    try{session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);}catch(Exception e){Debug.LogException(e);}
    M1MaleIntegrationTools.EvidenceOverride=null;
   }
   File.WriteAllText(CosmeticResult,string.Join("\n",cosmeticLines)+"\n"+outcome+"\n");cosmeticRunning=false;EditorApplication.ExitPlaymode();
  }
 }
}
