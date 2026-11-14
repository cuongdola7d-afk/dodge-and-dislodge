using System.Linq;
using DodgeDislodge.M1;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a {
 public sealed partial class M6aFrontend {
  M6aLobbyPreview characterPreview;
  M1AppearanceStore.Data characterDraft, characterSaved;
  M1HairCatalog characterCatalog;M1OutfitCatalog outfitCatalog;M1AccessoryCatalog accessoryCatalog;
  string characterTab="hair";
  int characterPointer=-1;
  float characterPointerX;
  bool characterSaving;
  void InitializeCharacter(){
   characterCatalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");outfitCatalog=Resources.Load<M1OutfitCatalog>("OutfitCatalog");
   accessoryCatalog=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");
   var screen=root.Q("character-screen");
   var backdrop=Resources.Load<Texture2D>("CharacterUI/LockerRoom");
   if(backdrop)screen.style.backgroundImage=new StyleBackground(backdrop);
   var style=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle");
   if(style){screen.style.unityFontDefinition=FontDefinition.FromFont(style.HeadingFont);screen.Query<Label>().ForEach(x=>x.style.unityFont=style.HeadingFont);screen.Query<Button>().ForEach(x=>x.style.unityFont=style.HeadingFont);}
   screen.Q(className:"character-brand").style.backgroundImage=new StyleBackground(Resources.Load<Texture2D>("CharacterUI/Brand"));
   if(style){
    var panel=screen.Q(className:"character-panel");
    var shadow=new VisualElement{pickingMode=PickingMode.Ignore};shadow.AddToClassList("character-panel-shadow");shadow.style.backgroundImage=new StyleBackground(style.Shadow);screen.Insert(screen.IndexOf(panel),shadow);
    foreach(string id in new[]{"character-male","character-female"}){
     var button=B(id);bool female=id.EndsWith("female");button.text="";
     var image=new Image{image=Resources.Load<Texture2D>("CharacterUI/Portrait_"+(female?"Female":"Male")),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};image.AddToClassList("character-sex-portrait");button.Add(image);
     var text=new Label(female?"FEMALE":"MALE"){pickingMode=PickingMode.Ignore};text.AddToClassList("character-sex-label");button.Add(text);
    }
   }
   foreach(string tab in new[]{"hair","outfit","accessories"}){string captured=tab;Wire("character-"+tab,()=>{characterTab=captured;RefreshCharacter();});}
   Wire("character-male",()=>ChooseCharacter(0));Wire("character-female",()=>ChooseCharacter(1));
   Wire("character-apply",()=>ApplyCharacter());
   Wire("character-reset",()=>{if(characterPreview!=null)characterPreview.ViewYaw=0;});
   Wire("character-left",()=>{if(characterPreview!=null)characterPreview.ViewYaw-=30;});
   Wire("character-right",()=>{if(characterPreview!=null)characterPreview.ViewYaw+=30;});
   var discard=new Button(()=>Show(View.Main)){name="character-discard",text="DISCARD"};discard.AddToClassList("secondary");
   B("modal-close").parent.Insert(B("modal-close").parent.IndexOf(B("modal-close")),discard);discard.style.display=DisplayStyle.None;
   var preview=root.Q("character-preview");
   preview.RegisterCallback<PointerDownEvent>(e=>{if(e.button!=0||modalKind.Length!=0)return;characterPointer=e.pointerId;characterPointerX=e.position.x;preview.CapturePointer(e.pointerId);e.StopPropagation();});
   preview.RegisterCallback<PointerMoveEvent>(e=>{if(characterPointer!=e.pointerId||!preview.HasPointerCapture(e.pointerId)||characterPreview==null)return;characterPreview.ViewYaw+=(e.position.x-characterPointerX)*.35f;characterPointerX=e.position.x;e.StopPropagation();});
   preview.RegisterCallback<PointerUpEvent>(e=>{if(characterPointer==e.pointerId){preview.ReleasePointer(e.pointerId);characterPointer=-1;e.StopPropagation();}});
   preview.RegisterCallback<PointerCaptureOutEvent>(e=>characterPointer=-1);
   screen.RegisterCallback<GeometryChangedEvent>(e=>{
    float s=Mathf.Min(e.newRect.width/1600f,e.newRect.height/900f);
    screen.Query<Button>().ForEach(x=>x.style.fontSize=24*s);
    screen.Q<Label>(className:"character-title").style.fontSize=65*s;
    screen.Q<Label>(className:"character-customize").style.fontSize=43*s;
    screen.Query<Label>(className:"character-sex-label").ForEach(x=>x.style.fontSize=24*s);
    root.Q("character-item-name").style.fontSize=25*s;root.Q("character-feedback").style.fontSize=17*s;
   });
  }
  void CharacterVisible(bool visible){
   if(root==null)return;
   root.EnableInClassList("character-active",visible);
   if(!visible){var host=root.Q("character-preview");if(characterPointer>=0)host?.ReleasePointer(characterPointer);characterPointer=-1;characterPreview?.SetVisible(false);return;}
   characterSaved=M1AppearanceStore.Load();characterDraft=characterSaved.Copy();
   if(characterPreview==null)characterPreview=new M6aLobbyPreview(Resources.Load<M6aLobbyStyle>("RoomLobbyStyle"),root,false,true);
   characterPreview.ViewYaw=0;characterPreview.SetVisible(true);RefreshCharacter();
  }
  void ChooseCharacter(byte sex){if(characterDraft==null)return;characterDraft.Character=sex;RefreshCharacter();}
  void RefreshCharacter(){
   if(characterDraft==null)return;
   byte sex=characterDraft.Character;var item=characterCatalog.Selectable(characterDraft.Hair(sex),sex);
   foreach(string id in new[]{"character-male","character-female"}){
    var portrait=B(id).Q<Image>();if(portrait!=null&&!portrait.image)portrait.image=Resources.Load<Texture2D>("CharacterUI/Portrait_"+(id.EndsWith("female")?"Female":"Male"));
   }
   characterPreview.SetPlayer(0,"character-preview",sex,false,item.Id,characterDraft.Outfit(sex),characterDraft.AccessoryFor(sex));
   B("character-male").EnableInClassList("selected",sex==0);B("character-female").EnableInClassList("selected",sex==1);
   foreach(string tab in new[]{"hair","outfit","accessories"})B("character-"+tab).EnableInClassList("selected",characterTab==tab);
   var grid=root.Q("character-grid");grid.Clear();
   if(characterTab=="hair"){
    foreach(var choice in characterCatalog.Items.Where(x=>x.CharacterSelectable&&(sex==1?x.Female:x.Male))){
     var captured=choice;var button=new Button(()=>{characterDraft.SetHair(sex,captured.Id);RefreshCharacter();}){name="choice-"+choice.Id,tooltip=choice.DisplayName};
     button.AddToClassList("character-choice");button.EnableInClassList("selected",item.Id==choice.Id);
     var thumb=new Image{image=sex==1?choice.FemaleThumbnail:choice.MaleThumbnail,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};thumb.AddToClassList("character-thumbnail");button.Add(thumb);
     var label=new Label(choice.DisplayName??choice.Id){pickingMode=PickingMode.Ignore};label.AddToClassList("character-choice-name");button.Add(label);grid.Add(button);
     if(item.Id==choice.Id){var check=new Image{image=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle").Tick,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore,tooltip="Preview selection"};check.AddToClassList("character-check");button.Add(check);}
    }
   }else if(characterTab=="outfit"&&outfitCatalog){
    foreach(var choice in outfitCatalog.Items.Where(x=>x.Character==sex)){
     var captured=choice;bool selected=characterDraft.Outfit(sex)==choice.Id;
     var button=new Button(()=>{characterDraft.SetOutfit(sex,captured.Id);RefreshCharacter();}){name="choice-"+choice.Id,tooltip=choice.DisplayName};
     button.AddToClassList("character-choice");button.AddToClassList("character-outfit-choice");button.EnableInClassList("selected",selected);
     var thumb=new Image{image=choice.Thumbnail,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};thumb.AddToClassList("character-thumbnail");button.Add(thumb);
     var label=new Label(choice.DisplayName){pickingMode=PickingMode.Ignore};label.AddToClassList("character-choice-name");button.Add(label);grid.Add(button);
     if(selected){var check=new Image{image=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle").Tick,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};check.AddToClassList("character-check");button.Add(check);}
    }
   }else if(characterTab=="accessories"&&accessoryCatalog){
    var scroll=new ScrollView(ScrollViewMode.Vertical){name="character-accessory-scroll",verticalScrollerVisibility=ScrollerVisibility.AlwaysVisible};scroll.style.flexGrow=1;scroll.style.width=Length.Percent(100);grid.Add(scroll);
    scroll.contentContainer.style.flexDirection=FlexDirection.Row;scroll.contentContainer.style.flexWrap=Wrap.Wrap;
    foreach(var choice in accessoryCatalog.Items.Where(x=>x.Character==sex)){
     var captured=choice;bool selected=characterDraft.AccessoryFor(sex)==choice.Id;
     var button=new Button(()=>{characterDraft.SetAccessory(sex,captured.Id);RefreshCharacter();}){name="choice-"+choice.Id,tooltip=choice.DisplayName};
     button.AddToClassList("character-choice");button.AddToClassList("character-accessory-choice");button.EnableInClassList("selected",selected);button.style.height=155*Mathf.Max(.5f,root.resolvedStyle.width/1600f);
     if(choice.Id==M1AccessoryCatalog.None){
      var host=new VisualElement{pickingMode=PickingMode.Ignore};host.AddToClassList("character-none-host");
      var circle=new VisualElement{pickingMode=PickingMode.Ignore};circle.AddToClassList("character-none-circle");
      var slash=new VisualElement{pickingMode=PickingMode.Ignore};slash.AddToClassList("character-none-slash");circle.Add(slash);host.Add(circle);button.Add(host);
     }else{var thumb=new Image{image=choice.Thumbnail,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};thumb.AddToClassList("character-thumbnail");button.Add(thumb);}
     var label=new Label(choice.DisplayName){pickingMode=PickingMode.Ignore};label.AddToClassList("character-choice-name");button.Add(label);scroll.Add(button);
     if(selected)scroll.schedule.Execute(()=>scroll.ScrollTo(button));
     if(selected){var check=new Image{image=Resources.Load<M6aLobbyStyle>("RoomLobbyStyle").Tick,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};check.AddToClassList("character-check");button.Add(check);}
    }
   }else{
    var button=new Button();button.AddToClassList("character-choice");button.AddToClassList("selected");
    var image=Resources.Load<Texture2D>("CharacterUI/Default_"+(sex==0?"Male":"Female"));
    var thumb=new Image{image=image,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};thumb.AddToClassList("character-thumbnail");button.Add(thumb);
    var label=new Label(characterTab=="outfit"?"DEFAULT SPORT OUTFIT":"NO EXTRA ACCESSORIES"){pickingMode=PickingMode.Ignore};label.AddToClassList("character-choice-name");button.Add(label);grid.Add(button);
   }
   root.Q<Label>("character-item-name").text=characterTab=="hair"?item.DisplayName:characterTab=="outfit"?(outfitCatalog?outfitCatalog.Resolve(characterDraft.Outfit(sex),sex)?.DisplayName:"DEFAULT"):(accessoryCatalog?accessoryCatalog.Resolve(characterDraft.AccessoryFor(sex),sex)?.DisplayName:"NONE");
   root.Q<Label>("character-feedback").text=characterDraft.Same(characterSaved)?"Saved look · Drag to rotate":"Preview · APPLY to save";
   B("character-apply").SetEnabled(!characterSaving&&!characterDraft.Same(characterSaved));
  }
  bool ApplyCharacter(){
   if(characterDraft==null||characterSaving)return false;characterSaving=true;
   try{
    if(!M1AppearanceStore.Save(characterDraft,out string error)){root.Q<Label>("character-feedback").text=error;if(modalKind=="character-dirty")root.Q<Label>("modal-message").text=error;return false;}
    characterSaved=M1AppearanceStore.Load();characterDraft=characterSaved.Copy();RefreshCharacter();root.Q<Label>("character-feedback").text="LOOK SAVED";return true;
   }finally{characterSaving=false;B("character-apply").SetEnabled(!characterDraft.Same(characterSaved));}
  }
  void RequestCharacterBack(){if(characterDraft!=null&&!characterDraft.Same(characterSaved))OpenModal("character-dirty");else Show(View.Main);}
  void DisposeCharacter(){characterPreview?.Dispose();characterPreview=null;}
 }
}
