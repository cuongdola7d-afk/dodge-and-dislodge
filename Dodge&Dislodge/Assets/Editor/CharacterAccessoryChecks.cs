using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
namespace DodgeDislodge.Editor {
 [InitializeOnLoad] public static class CharacterAccessoryChecks {
  const string Pending="dd.accessory.pending";static bool running;
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  static CharacterAccessoryChecks(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/Accessory.request")){
    File.Delete("Temp/Accessory.request");try{CharacterAccessoryTools.Prepare();SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}catch(Exception e){File.WriteAllText("Temp/Accessory.result","FAIL import "+e);}return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(Pending,false)){running=true;Run();}
  }
  static object Field(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
  static void Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Flags).Invoke(o,args);
  static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Check(bool pass,string name){File.AppendAllText("Temp/Accessory.result",(pass?"PASS ":"FAIL ")+name+"\n");if(!pass)throw new Exception(name);}
  static void Press(M6aFrontend ui,string id){var b=ui.B(id);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);}
  static async void Run(){
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   PanelSettings panel=null;RenderTexture previous=null,output=null;RoomLobbyRecorder recorder=null;
   try{
    File.WriteAllText("Temp/Accessory.result","RUNNING\n");await Delay(3);var ui=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();Check(ui&&ui.Current==M6aFrontend.View.Main,"actual M6bFrontend Main");
    var catalog=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");Check(catalog&&catalog.Items.Length==14,"None plus six per sex");
    var old=M1AppearanceStore.Validate(JsonUtility.FromJson<M1AppearanceStore.Data>("{\"Version\":1,\"MaleOutfit\":\"outfit.navy_tracksuit.male.v1\"}"));Check(old.AccessoryFor(0)==M1AccessoryCatalog.None&&old.AccessoryFor(1)==M1AccessoryCatalog.None,"legacy save defaults None");
    ui.Show(M6aFrontend.View.Character);await Delay(.3);var preview=(M6aLobbyPreview)Field(ui,"characterPreview");
    foreach(var item in catalog.Items.Where(i=>i.Mesh)){
     preview.SetPlayer(0,"accessory-thumbnail",item.Character,false,item.Character==0?"hair.default.male":"hair.default.female",M1OutfitCatalog.Default(item.Character),item.Id);preview.HeadFraming=false;preview.ViewYaw=item.Id.Contains("helix")?-45:15;
     var slot=((Array)Field(preview,"slots")).GetValue(0);slot.GetType().GetField("Clock").SetValue(slot,0f);slot.GetType().GetField("IdlePhase").SetValue(slot,1.5f);slot.GetType().GetField("BlinkAt").SetValue(slot,10000f);slot.GetType().GetField("BlinkAge").SetValue(slot,-1f);typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
     string path=CharacterAccessoryTools.Folder+"/"+item.Id+"_"+item.Character+".png";LookdevFrameChecks.Save(preview.PreviewTexture,path);AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.maxTextureSize=512;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();item.Thumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
     var model=(GameObject)Field(slot,"Model");var binding=model.GetComponent<M1AccessoryPresentation>();Check(binding.ActiveId==item.Id&&binding.VisibleCount==1,"single accessory "+item.Id+" / "+item.Character);Check(binding.Visual.bones.All(b=>b.IsChildOf(model.transform)),"same skeleton "+item.Id);Check(binding.GetComponentsInChildren<Collider>().Length==0,"visual no collider");
     foreach(float yaw in new[]{0f,90f,180f}){preview.ViewYaw=yaw;typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);Directory.CreateDirectory("Temp/AccessoryViews");LookdevFrameChecks.Save(preview.PreviewTexture,"Temp/AccessoryViews/"+item.Character+"_"+item.Id+"_"+yaw+".png");}
    }
    EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
    panel=ui.GetComponent<UIDocument>().panelSettings;previous=panel.targetTexture;output=new RenderTexture(1280,720,24);output.Create();panel.targetTexture=output;
    Directory.CreateDirectory("Temp/AccessoryCapture");recorder=new GameObject("Accessory evidence").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=output;recorder.Camera=Camera.main;recorder.Folder="Temp/AccessoryCapture";
    Press(ui,"character-accessories");await Delay(.3);recorder.Record=true;
    foreach(byte sex in new byte[]{0,1}){
     Call(ui,"ChooseCharacter",sex);var draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");draft.SetAccessory(sex,M1AccessoryCatalog.None);Call(ui,"RefreshCharacter");preview.ViewYaw=0;await Delay(.6);
     if(sex==0){
      var sc=ui.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>("character-accessory-scroll");sc.scrollOffset=Vector2.zero;await Delay(.3);
      SaveNone(recorder,ui,"Selected");Press(ui,"choice-accessory.gold_chain.v1");sc.scrollOffset=Vector2.zero;await Delay(.35);SaveNone(recorder,ui,"Unselected");Press(ui,"choice-"+M1AccessoryCatalog.None);
     }
     string hair=draft.Hair(sex),outfit=draft.Outfit(sex);
     foreach(var choice in catalog.Items.Where(i=>i.Character==sex)){
      var scroll=ui.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>("character-accessory-scroll");var button=ui.B("choice-"+choice.Id);scroll.ScrollTo(button);await Delay(.15);Press(ui,"choice-"+choice.Id);preview.ViewYaw=choice.Id.Contains("helix")?-45:0;await Delay(.65);
      var slot=((Array)Field(preview,"slots")).GetValue(0);var binding=(M1AccessoryPresentation)Field(slot,"Accessory");Check(binding.ActiveId==choice.Id&&binding.VisibleCount==(choice.Mesh?1:0),"A to B to None "+choice.Id+" / "+sex);Check(draft.Hair(sex)==hair&&draft.Outfit(sex)==outfit,"accessory retains hair outfit");
      if(choice.Id.Contains("belt")||choice.Id.Contains("cape")){foreach(float yaw in new[]{90f,180f,0f}){preview.ViewYaw=yaw;await Delay(.4);}}
      if(choice.Id.Contains("cape")){var sc=ui.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>("character-accessory-scroll");var tile=ui.B("choice-"+choice.Id);Check(tile.worldBound.yMin>=sc.contentViewport.worldBound.yMin-2&&tile.worldBound.yMax<=sc.contentViewport.worldBound.yMax+2,"seventh tile fully scroll-reachable");}
     }
     // Explicitly remove a worn object, then restore it. Last tile must be scroll-reachable.
     Press(ui,"choice-"+M1AccessoryCatalog.None);await Delay(.4);Check(draft.AccessoryFor(sex)==M1AccessoryCatalog.None,"None removes worn item");Press(ui,"choice-accessory.champion_belt.v1");await Delay(.25);Press(ui,"character-apply");await Delay(.3);Check(M1AppearanceStore.Load().AccessoryFor(sex)=="accessory.champion_belt.v1","Apply persists accessory "+sex);
     ui.Show(M6aFrontend.View.Main);await Delay(.5);var main=(M6aLobbyPreview)Field(ui,"mainPreview");var mainSlot=((Array)Field(main,"slots")).GetValue(0);Check(((M1AccessoryPresentation)Field(mainSlot,"Accessory")).ActiveId=="accessory.champion_belt.v1","Main wears applied accessory");
     M1AppearanceStore.Reload();ui.Show(M6aFrontend.View.Character);await Delay(.4);draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");Check(draft.AccessoryFor(sex)=="accessory.champion_belt.v1","reopen retains accessory");
     Press(ui,"choice-accessory.black_shades.v1");await Delay(.25);Press(ui,"character-back");await Delay(.2);Check((string)Field(ui,"modalKind")=="character-dirty","dirty Back");Press(ui,"character-discard");await Delay(.3);Check(M1AppearanceStore.Load().AccessoryFor(sex)=="accessory.champion_belt.v1","Discard retains applied accessory");ui.Show(M6aFrontend.View.Character);await Delay(.2);
     // Change the other fields after saving an accessory; do not overwrite its slot.
     draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");draft.SetHair(sex,sex==0?"hair.soft_mullet.brown.v1":"hair.double_bubble_braids.brown.v1");draft.SetOutfit(sex,"outfit.coral_hoodie."+(sex==0?"male":"female")+".v1");Call(ui,"RefreshCharacter");Press(ui,"character-apply");await Delay(.3);Check(M1AppearanceStore.Load().AccessoryFor(sex)=="accessory.champion_belt.v1","hair outfit Apply preserves accessory");
     var fitSlot=((Array)Field(preview,"slots")).GetValue(0);var fit=(M1AccessoryPresentation)Field(fitSlot,"Accessory");var outfitBinding=(M1OutfitPresentation)Field(fitSlot,"Outfit");
     Check(outfitBinding.Shirt.sharedMaterials.SequenceEqual(outfitBinding.SourceMaterials.Select(DodgeDislodge.M6b.M6bGraphics.Resolve)),"preview outfit keeps its own materials after accessory change");
     Check(fit.Visual.sharedMesh.GetBlendShapeIndex("BeltClothFit")>=0&&fit.Visual.GetBlendShapeWeight(fit.Visual.sharedMesh.GetBlendShapeIndex("BeltClothFit"))==100,"belt hoodie fit morph applied");
     foreach(float yaw in new[]{0f,90f,180f}){preview.ViewYaw=yaw;typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);LookdevFrameChecks.Save(preview.PreviewTexture,"Temp/AccessoryViews/BeltHoodie_"+sex+"_"+yaw+".png");}
    }
    recorder.Record=false;UnityEngine.Object.DestroyImmediate(recorder.gameObject);recorder=null;panel.targetTexture=previous;
    // Focused combination snapshots, not merely ID assertions.
    foreach(byte sex in new byte[]{0,1})foreach(string acc in new[]{"silver_helix","black_shades","headphones","gold_chain","champion_belt","short_cape"})foreach(string hairId in (sex==0?new[]{"hair.default.male","hair.soft_mullet.brown.v1"}:new[]{"hair.default.female","hair.hime_cut.brown.v1","hair.double_bubble_braids.brown.v1"})){
     string outfitId="outfit."+(acc=="champion_belt"?"navy_tracksuit":"coral_hoodie")+"."+(sex==0?"male":"female")+".v1";
     preview.SetPlayer(0,"combination",sex,false,hairId,outfitId,"accessory."+acc+".v1");preview.ViewYaw=acc=="short_cape"?150:acc=="silver_helix"?-45:35;typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
     LookdevFrameChecks.Save(preview.PreviewTexture,"Temp/AccessoryViews/Combo_"+sex+"_"+acc+"_"+hairId+".png");
    }
    foreach(byte sex in new byte[]{0,1})foreach(string acc in new[]{"silver_helix","black_shades","headphones"})foreach(var hair in Resources.Load<M1HairCatalog>("HairCosmeticCatalog").Items.Where(h=>h.CharacterSelectable&&(sex==0?h.Male:h.Female))){
     preview.SetPlayer(0,"ear-combination",sex,false,hair.Id,M1OutfitCatalog.Default(sex),"accessory."+acc+".v1");preview.ViewYaw=-45;typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
     LookdevFrameChecks.Save(preview.PreviewTexture,"Temp/AccessoryViews/Ear_"+sex+"_"+acc+"_"+hair.Id+".png");
    }
    if(File.Exists("Temp/AccessoryGameplay.request")){File.Delete("Temp/AccessoryGameplay.request");await M1MaleGameplayChecks.AccessoryGameplay();}
    File.AppendAllText("Temp/Accessory.result","COMPLETE Unity scripted UI; no physical input or online two machines claim\n");
   }catch(Exception e){File.AppendAllText("Temp/Accessory.result","FAIL "+e);Debug.LogException(e);}
   finally{if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();if(recorder)UnityEngine.Object.DestroyImmediate(recorder.gameObject);if(panel)panel.targetTexture=previous;if(output){output.Release();UnityEngine.Object.DestroyImmediate(output);}running=false;SessionState.SetBool(Pending,false);EditorApplication.ExitPlaymode();}
  }
  static void SaveNone(RoomLobbyRecorder recorder,M6aFrontend ui,string state){
   var scene=(Texture2D)Field(recorder,"scene");if(!scene)throw new Exception("UI capture unavailable");
   File.WriteAllBytes("Temp/AccessoryCapture/None_"+state+"_1280.png",scene.EncodeToPNG());
   var tile=ui.B("choice-"+M1AccessoryCatalog.None);File.WriteAllText("Temp/AccessoryCapture/None_"+state+".json",JsonUtility.ToJson(tile.worldBound));
  }
 }
}
