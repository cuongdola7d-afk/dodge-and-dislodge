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
 [InitializeOnLoad] public static class CharacterOutfitChecks {
  const string Pending="dd.outfit.pending";static bool running;
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  static CharacterOutfitChecks(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/Outfit.request")){
    File.Delete("Temp/Outfit.request");try{if(!File.Exists("Temp/OutfitMotionOnly.request"))CharacterOutfitTools.Prepare();SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}catch(Exception e){File.WriteAllText("Temp/Outfit.result","FAIL import "+e);}return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(Pending,false)){running=true;Run();}
  }
  static object Field(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
  static void Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Flags).Invoke(o,args);
  static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Check(bool pass,string name){File.AppendAllText("Temp/Outfit.result",(pass?"PASS ":"FAIL ")+name+"\n");if(!pass)throw new Exception(name);}
  static void Press(M6aFrontend ui,string id){var b=ui.B(id);b.Focus();using(var e=NavigationSubmitEvent.GetPooled())b.SendEvent(e);}
  static async void Run(){
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   PanelSettings panel=null;RenderTexture previous=null,output=null;RoomLobbyRecorder recorder=null;
   try{
    File.WriteAllText("Temp/Outfit.result","RUNNING\n");await Delay(3);
    if(File.Exists("Temp/OutfitHighOnly.request")){File.Delete("Temp/OutfitHighOnly.request");await M1MaleGameplayChecks.OutfitHighOnly();File.AppendAllText("Temp/Outfit.result","COMPLETE HIGH only\n");return;}
    if(File.Exists("Temp/OutfitMotionOnly.request")){File.Delete("Temp/OutfitMotionOnly.request");await M1MaleGameplayChecks.OutfitGameplay();File.AppendAllText("Temp/Outfit.result","COMPLETE motion only\n");return;}
    var ui=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();Check(ui&&ui.Current==M6aFrontend.View.Main,"M6bFrontend Main");
    var catalog=Resources.Load<M1OutfitCatalog>("OutfitCatalog");Check(catalog&&catalog.Items.Length==12,"six real outfits per sex");
    ui.Show(M6aFrontend.View.Character);await Delay(.3);var preview=(M6aLobbyPreview)Field(ui,"characterPreview");
    foreach(byte sex in new byte[]{0,1})foreach(var item in catalog.Items.Where(i=>i.Character==sex)){
     preview.SetPlayer(0,"outfit-thumbnail",sex,false,sex==0?"hair.default.male":"hair.default.female",item.Id);preview.HeadFraming=false;preview.ViewYaw=15;
     var slot=((Array)Field(preview,"slots")).GetValue(0);slot.GetType().GetField("Clock").SetValue(slot,0f);slot.GetType().GetField("IdlePhase").SetValue(slot,1.5f);slot.GetType().GetField("BlinkAt").SetValue(slot,10000f);slot.GetType().GetField("BlinkAge").SetValue(slot,-1f);
     typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
     string path=CharacterOutfitTools.Folder+"/"+item.Id+".png";LookdevFrameChecks.Save(preview.PreviewTexture,path);AssetDatabase.ImportAsset(path);
     var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.maxTextureSize=512;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();item.Thumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
     var model=(GameObject)Field(slot,"Model");var binding=model.GetComponent<M1OutfitPresentation>();Check(binding.ActiveId==item.Id,"preview outfit "+item.Id);
     var body=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));var original=M1OutfitPresentation.OriginalMesh(body.sharedMesh);
     Check(binding.LowerGarmentHidden==item.ReplacesLowerGarment,"correct lower outfit mode "+item.Id);
     Check(item.ReplacesLowerGarment?body.sharedMesh.triangles.Length<original.triangles.Length:body.sharedMesh==original,"only selected lower garment visible "+item.Id);
     Check(body.sharedMesh.blendShapeCount==original.blendShapeCount,"expressions preserved "+item.Id);
     if(item.Mesh){var baked=new Mesh();binding.Shirt.BakeMesh(baked);File.WriteAllText("Temp/OutfitBaked_"+sex+".txt","bounds "+baked.bounds+" transform "+binding.Shirt.transform.localToWorldMatrix+" enabled "+binding.Shirt.enabled+" active "+binding.Shirt.gameObject.activeInHierarchy);UnityEngine.Object.DestroyImmediate(baked);Check(binding.Shirt.bones.All(b=>b.IsChildOf(model.transform)),"shirt bound to same skeleton "+item.Id);Check(binding.Shirt.GetComponentsInChildren<Collider>().Length==0,"no outfit collider");}
    }
    foreach(byte sex in new byte[]{0,1}){var a=catalog.Items.First(i=>i.Character==sex&&!i.Mesh);foreach(var b in catalog.Items.Where(i=>i.Character==sex&&i.Mesh))Check(!File.ReadAllBytes(AssetDatabase.GetAssetPath(a.Thumbnail)).SequenceEqual(File.ReadAllBytes(AssetDatabase.GetAssetPath(b.Thumbnail))),"Default and outfit thumbnails differ "+b.Id);}
    EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
    panel=ui.GetComponent<UIDocument>().panelSettings;previous=panel.targetTexture;output=new RenderTexture(1280,720,24);output.Create();panel.targetTexture=output;
    Directory.CreateDirectory("Temp/OutfitCapture");recorder=new GameObject("Outfit evidence").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=output;recorder.Camera=Camera.main;recorder.Folder="Temp/OutfitCapture";
    Press(ui,"character-outfit");await Delay(.3);recorder.Record=true;
    foreach(byte sex in new byte[]{0,1}){
     Call(ui,"ChooseCharacter",sex);var draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");draft.SetOutfit(sex,M1OutfitCatalog.Default(sex));Call(ui,"RefreshCharacter");preview.ViewYaw=0;await Delay(1);
     string hair=draft.Hair(sex),id="outfit.coral_hoodie."+(sex==0?"male":"female")+".v1";
     foreach(var choice in catalog.Items.Where(i=>i.Character==sex)){
      Press(ui,"choice-"+choice.Id);await Delay(.65);Check(draft.Outfit(sex)==choice.Id&&draft.Hair(sex)==hair,"outfit selection retains hair "+choice.Id);
      if(choice.Id.Contains("tracksuit")||choice.Id.Contains("hoodie")){
       foreach(float yaw in new[]{90f,180f,270f,0f}){preview.ViewYaw=yaw;await Delay(.6);}
      }
     }
     recorder.Snapshot("Temp/Outfit_"+sex+".png");
     // Every supported hair can be combined with every outfit, without changing either ID.
     foreach(var choice in catalog.Items.Where(i=>i.Character==sex))foreach(var hairChoice in Resources.Load<M1HairCatalog>("HairCosmeticCatalog").Items.Where(h=>sex==0?h.Male:h.Female)){
      draft.SetOutfit(sex,choice.Id);draft.SetHair(sex,hairChoice.Id);Call(ui,"RefreshCharacter");
      var slot=((Array)Field(preview,"slots")).GetValue(0);var binding=(M1OutfitPresentation)Field(slot,"Outfit");
      Check(preview.PreviewHair==hairChoice.Id&&binding.ActiveId==choice.Id,"hair/outfit pair "+choice.Id+" / "+hairChoice.Id);
      if(choice.Id.Contains("hoodie")&&(hairChoice.Id.Contains("hime")||hairChoice.Id.Contains("mullet")||hairChoice.Id.Contains("bubble"))){
       preview.ViewYaw=180;await Delay(.45);recorder.Snapshot("Temp/HoodHair_"+hairChoice.Id+".png");preview.ViewYaw=90;await Delay(.45);preview.ViewYaw=0;
      }
     }
     draft.SetHair(sex,hair);draft.SetOutfit(sex,id);Call(ui,"RefreshCharacter");
     preview.ViewYaw=0;Press(ui,"character-apply");await Delay(.3);Check(M1AppearanceStore.Load().Outfit(sex)==id,"Apply persists "+id);
     ui.Show(M6aFrontend.View.Main);await Delay(.7);
     var main=(M6aLobbyPreview)Field(ui,"mainPreview");var mainSlot=((Array)Field(main,"slots")).GetValue(0);Check(((M1OutfitPresentation)Field(mainSlot,"Outfit")).ActiveId==id,"Main preview retains applied outfit "+sex);
     Call(ui,"RenderLobbyCard","left",new M6aRoomPresenter.Card{Name="Local outfit check",PlayerId="outfit-local",Character=sex,You=true,Synchronized=true,HasAppearance=true});
     Call(ui,"RenderLobbyCard","right",new M6aRoomPresenter.Card{Name="Remote outfit check",PlayerId="outfit-remote",Character=sex,You=false,Synchronized=true,HasAppearance=true});
     var lobby=(M6aLobbyPreview)Field(ui,"lobbyPreview");var lobbySlots=(Array)Field(lobby,"slots");
     Check(((M1OutfitPresentation)Field(lobbySlots.GetValue(0),"Outfit")).ActiveId==id,"Room Lobby local card uses saved outfit "+sex);
     Check(((M1OutfitPresentation)Field(lobbySlots.GetValue(1),"Outfit")).ActiveId==M1OutfitCatalog.Default(sex),"Room Lobby remote card does not inherit local outfit "+sex);
     M1AppearanceStore.Reload();ui.Show(M6aFrontend.View.Character);await Delay(.7);Check(((M1AppearanceStore.Data)Field(ui,"characterDraft")).Outfit(sex)==id,"reopen retains "+id);
    }
    Press(ui,"choice-outfit.default.female");await Delay(.1);Press(ui,"character-back");await Delay(.2);Check((string)Field(ui,"modalKind")=="character-dirty","outfit dirty Back");Press(ui,"character-discard");await Delay(.4);Check(M1AppearanceStore.Load().FemaleOutfit.Contains("coral_hoodie"),"Discard retains saved outfit");
    recorder.Record=false;UnityEngine.Object.DestroyImmediate(recorder.gameObject);recorder=null;panel.targetTexture=previous;
    if(File.Exists("Temp/OutfitGameplay.request")){File.Delete("Temp/OutfitGameplay.request");await M1MaleGameplayChecks.OutfitGameplay();}
    if(File.Exists("Temp/OutfitRefit.request")){File.Delete("Temp/OutfitRefit.request");await M1MaleGameplayChecks.OutfitGameplay(true);}
    File.AppendAllText("Temp/Outfit.result","COMPLETE: scripted Unity UI. No physical input / online two machines claim.\n");
   }catch(Exception e){File.AppendAllText("Temp/Outfit.result","FAIL "+e);Debug.LogException(e);}
   finally{
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
    if(recorder)UnityEngine.Object.DestroyImmediate(recorder.gameObject);if(panel)panel.targetTexture=previous;if(output){output.Release();UnityEngine.Object.DestroyImmediate(output);}
    running=false;SessionState.SetBool(Pending,false);EditorApplication.ExitPlaymode();
   }
  }
 }
}
