using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
namespace DodgeDislodge.Editor {
 // Before/after stills of the CHARACTER screen preview (its own lights, camera and material chain).
 // Temp/CharacterCapture.request = "<change folder> <truoc|sau|A..D|nhap_ten> [all|band|shots=a,b,...] [low|high] [msaa]"  ->  Temp/CharacterCapture.result
 //   Shots: nam-truoc nam-34 nam-dau nu-truoc nu-34 nu-dau (default hair/outfit, no accessory), bangdo-sau bangdo-34,
 //   phukien-tainghe (male, default hair/outfit, Headphones, 3/4), outfit-hoodie (female, default hair, Coral Hoodie, front).
 //   all (default): every shot. shots=a,b: only those.
 //   band: only the two headband close-ups (male, Curls hair, no accessory; from behind and 3/4).
 //   low|high: render this run at that graphics quality (restored afterwards; not saved).
 //   msaa: TEST switch, renders this run with 4x MSAA regardless of the preview's own setting.
 // Images: <Previews root>/<change folder>/<phase>_<shot>.png; existing names are skipped, never overwritten.
 // SO-SANH sheets are rebuilt afterwards (PreviewFolders.BuildSheets).
 // No Prepare, no asset or scene write. Only the unsaved Character-screen draft is changed; PlayerPrefs are restored anyway.
 // LIMITS: Editor Play Mode; the preview's orthographic camera rendered off-screen at 1920x1080 on a flat backdrop
 // colour (the preview itself has a transparent background); idle animation and blinking are not frozen.
 [InitializeOnLoad]public static class CharacterCaptureTools {
  const string Pending="dd.charactercapture.pending",Args="dd.charactercapture.args",Request="Temp/CharacterCapture.request",Result="Temp/CharacterCapture.result";
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  const int Width=1920,Height=1080;const float ThreeQuarterYaw=35;
  static readonly Color32 Backdrop=new Color32(225,215,195,255);
  static string LastStats="";static bool running;static readonly string[] AllShots={"nam-truoc","nam-34","nam-dau","nu-truoc","nu-34","nu-dau","bangdo-sau","bangdo-34","phukien-tainghe","outfit-hoodie"};static readonly List<string> log=new List<string>();
  static CharacterCaptureTools(){EditorApplication.update+=Tick;}
  static void Tick(){
   if(running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists(Request)){
    AssetDatabase.Refresh();if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
    string text=File.ReadAllText(Request).Trim();File.Delete(Request);var parts=text.Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    var options=parts.Skip(2).ToArray();
    if(parts.Length<2||!PreviewFolders.ValidFolder(parts[0])||!PreviewFolders.ValidPhase(parts[1])||options.Any(o=>o!="all"&&o!="band"&&o!="msaa"&&o!="low"&&o!="high"&&!(o.StartsWith("shots=")&&o.Substring(6).Split(',').All(s=>AllShots.Contains(s))))){File.WriteAllText(Result,"FAIL request: expected "+PreviewFolders.Usage+" [all|band|shots="+string.Join(",",AllShots)+"] [low|high] [msaa], got: "+text+"; nothing was run\n");return;}
    var scene=EditorSceneManager.GetActiveScene();
    if(scene.path!=M6bProjectTools.ScenePath||scene.isDirty){File.WriteAllText(Result,"FAIL precondition: open the saved "+M6bProjectTools.ScenePath+" (active="+scene.path+", dirty="+scene.isDirty+"); nothing was run\n");return;}
    File.WriteAllText(Result,"ENTERING PLAY MODE\n");SessionState.SetString(Args,string.Join(" ",parts));SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);running=true;Run(SessionState.GetString(Args,"").Split(' '));}
  }
  static object Field(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
  static void Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Flags).Invoke(o,a);
  static async Task Delay(double s){double end=Time.realtimeSinceStartupAsDouble+s;while(Time.realtimeSinceStartupAsDouble<end)await Task.Yield();}
  static void Note(string line){log.Add(line);File.WriteAllText(Result,"RUNNING\n"+string.Join("\n",log)+"\n");}
  // Renders the live preview once into a private target by swapping its render target for the duration of one Tick.
  static Color32[] Render(M6aLobbyPreview preview,bool head,float yaw,int outWidth,int outHeight,bool forceMsaa){
   int ss=Mathf.Max(1,M6aLobbyPreview.Supersample),width=outWidth*ss,height=outHeight*ss;
   var slot=((Array)Field(preview,"slots")).GetValue(0);var targetField=slot.GetType().GetField("Target");var portraitField=typeof(M6aLobbyPreview).GetField("portraitTarget",Flags);var nextField=typeof(M6aLobbyPreview).GetField("next",Flags);
   var camera=(Camera)Field(preview,"camera");bool cameraMsaa=camera.allowMSAA;if(forceMsaa)camera.allowMSAA=true;
   var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="CharacterCapture target",antiAliasing=camera.allowMSAA?4:1};target.Create();int samples=target.antiAliasing;
   var oldTarget=targetField.GetValue(slot);var oldPortrait=portraitField.GetValue(preview);float oldYaw=preview.ViewYaw;bool oldHead=preview.HeadFraming;
   try{preview.ExternalTarget=true;preview.ViewYaw=yaw;preview.HeadFraming=head;if(head)portraitField.SetValue(preview,target);else targetField.SetValue(slot,target);nextField.SetValue(preview,0d);preview.Tick(0);}
   finally{targetField.SetValue(slot,oldTarget);portraitField.SetValue(preview,oldPortrait);preview.ViewYaw=oldYaw;preview.HeadFraming=oldHead;preview.ExternalTarget=false;camera.allowMSAA=cameraMsaa;nextField.SetValue(preview,0d);}
   var resolved=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);Graphics.Blit(target,resolved);
   var previous=RenderTexture.active;RenderTexture.active=resolved;var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
   var pixels=texture.GetPixels32();RenderTexture.active=previous;RenderTexture.ReleaseTemporary(resolved);UnityEngine.Object.DestroyImmediate(texture);target.Release();UnityEngine.Object.DestroyImmediate(target);
   long alpha=0,rgb=0;for(int i=0;i<pixels.Length;i+=13){alpha+=pixels[i].a;rgb+=pixels[i].r+pixels[i].g+pixels[i].b;}LastStats="supersample="+ss+" samples="+samples+" meanAlpha="+(alpha*13/pixels.Length)+" meanRgbSum="+(rgb*13/pixels.Length);
   for(int i=0;i<pixels.Length;i++){var p=pixels[i];int a=p.a,b=255-a;pixels[i]=new Color32((byte)((p.r*a+Backdrop.r*b)/255),(byte)((p.g*a+Backdrop.g*b)/255),(byte)((p.b*a+Backdrop.b*b)/255),255);}
   if(ss==1)return pixels;
   // Box-filter the supersampled render down to the output size, as the UI does when it minifies the preview target.
   var small=new Color32[outWidth*outHeight];int n=ss*ss;
   for(int y=0;y<outHeight;y++)for(int x=0;x<outWidth;x++){int cr=0,cg=0,cb=0;for(int dy=0;dy<ss;dy++){int row=(y*ss+dy)*width+x*ss;for(int dx=0;dx<ss;dx++){var c=pixels[row+dx];cr+=c.r;cg+=c.g;cb+=c.b;}}small[y*outWidth+x]=new Color32((byte)(cr/n),(byte)(cg/n),(byte)(cb/n),255);}
   return small;
  }
  static void Save(Color32[] pixels,int width,int height,string path){var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.SetPixels32(pixels);texture.Apply();using(var stream=new FileStream(path,FileMode.CreateNew)){var bytes=texture.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}UnityEngine.Object.DestroyImmediate(texture);}
  // Head framing rendered at 2x and cropped around the headband: real pixels, twice the on-screen magnification.
  static Color32[] BandCloseup(M6aLobbyPreview preview,float yaw,bool forceMsaa){
   int w=Width*2,h=Height*2;var big=Render(preview,true,yaw,w,h,forceMsaa);var crop=new Color32[Width*Height];int x0=(w-Width)/2,y0=(h-Height)/2-20; // texture rows start at the bottom
   for(int y=0;y<Height;y++)Array.Copy(big,(y0+y)*w+x0,crop,y*Width,Width);return crop;
  }
  static async void Run(string[] args){
   string task=args[0],phase=args[1],outcome;bool bandOnly=args.Contains("band"),forceMsaa=args.Contains("msaa");log.Clear();int written=0,skipped=0;
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);M6aFrontend ui=null;bool originalHigh=false,restoreQuality=false;
   try{
    File.WriteAllText(Result,"RUNNING\n");double deadline=Time.realtimeSinceStartupAsDouble+15;
    while(true){ui=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();if(ui&&ui.Current==M6aFrontend.View.Main)break;if(Time.realtimeSinceStartupAsDouble>deadline)throw new Exception("actual M6bFrontend Main not shown within 15 s");await Task.Yield();}
    await Delay(1);
    string folder=PreviewFolders.Ensure(task);string custom=args.FirstOrDefault(a=>a.StartsWith("shots="));
    var wanted=custom!=null?custom.Substring(6).Split(','):bandOnly?new[]{"bangdo-sau","bangdo-34"}:AllShots;
    var graphics=DodgeDislodge.M6b.M6bGraphics.Instance;if(graphics){originalHigh=graphics.High;restoreQuality=true;if(args.Contains("low"))graphics.SetQuality(false,false);else if(args.Contains("high"))graphics.SetQuality(true,false);await Delay(.6);}
    Note("request folder="+task+" phase="+phase+" shots="+string.Join(",",wanted)+" forceMsaa="+forceMsaa+" quality="+(graphics?(graphics.High?"high":"low"):"unmanaged")+" path="+folder);
    ui.Show(M6aFrontend.View.Character);await Delay(.8);var preview=(M6aLobbyPreview)Field(ui,"characterPreview");if(preview==null)throw new Exception("Character screen preview missing");
    var camera=(Camera)Field(preview,"camera");var refinement=DodgeDislodge.M6b.M6bGraphics.ActiveRefinement;
    Note("preview camera: orthographic="+camera.orthographic+" allowMSAA="+camera.allowMSAA+" postProcessing="+UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing+"; refinement="+(refinement?refinement.name:"none")+(refinement?" ground="+refinement.PreviewGround+" key="+refinement.PreviewKeyIntensity+" fill="+refinement.PreviewFillIntensity:""));
    async Task Look(byte sex,string hair,string outfit=null,string accessory=null){outfit=outfit??M1OutfitCatalog.Default(sex);accessory=accessory??M1AccessoryCatalog.None;var draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");draft.Character=sex;draft.SetHair(sex,hair);draft.SetOutfit(sex,outfit);draft.SetAccessory(sex,accessory);Call(ui,"RefreshCharacter");await Delay(.9);
     if(preview.PreviewHair!=hair)throw new Exception("preview hair is "+preview.PreviewHair+", expected "+hair);Note("look sex="+sex+" hair="+hair+" outfit="+M1OutfitCatalog.Default(sex)+" accessory=none");}
    void Shot(string name,Func<Color32[]> render){if(!wanted.Contains(name))return;string path=PreviewFolders.ImagePath(folder,phase,name);if(File.Exists(path)){skipped++;Note("SKIPPED "+name+": "+Path.GetFileName(path)+" already exists (never overwritten)");return;}Save(render(),Width,Height,path);written++;Note("IMAGE "+path+" ["+LastStats+"]");}
    foreach(byte sex in new byte[]{0,1}){
     string who=sex==0?"nam":"nu";if(!wanted.Any(w=>w.StartsWith(who+"-")))continue;await Look(sex,M1HairCatalog.Default(sex));
     Shot(who+"-truoc",()=>Render(preview,false,0,Width,Height,forceMsaa));Shot(who+"-34",()=>Render(preview,false,ThreeQuarterYaw,Width,Height,forceMsaa));Shot(who+"-dau",()=>Render(preview,true,0,Width,Height,forceMsaa));
    }
    if(wanted.Any(w=>w.StartsWith("bangdo-"))){await Look(0,"hair.curls.brown.v1");
     Shot("bangdo-sau",()=>BandCloseup(preview,180,forceMsaa));Shot("bangdo-34",()=>BandCloseup(preview,ThreeQuarterYaw,forceMsaa));}
    if(wanted.Contains("phukien-tainghe")){await Look(0,M1HairCatalog.Default(0),null,"accessory.headphones.v1");Shot("phukien-tainghe",()=>Render(preview,false,ThreeQuarterYaw,Width,Height,forceMsaa));}
    if(wanted.Contains("outfit-hoodie")){await Look(1,M1HairCatalog.Default(1),"outfit.coral_hoodie.female.v1");Shot("outfit-hoodie",()=>Render(preview,false,0,Width,Height,forceMsaa));}
    Note(PreviewFolders.BuildSheets(folder));
    outcome="COMPLETE images="+written+" skipped="+skipped+"; Editor Play Mode, Character-screen preview (orthographic, own lights), off-screen "+Width+"x"+Height+" on a flat backdrop; band close-ups are 2x renders cropped; not the Player exe";
   }catch(Exception e){outcome="FAIL "+e;Debug.LogException(e);}
   finally{
    try{if(restoreQuality&&DodgeDislodge.M6b.M6bGraphics.Instance)DodgeDislodge.M6b.M6bGraphics.Instance.SetQuality(originalHigh,false);}catch(Exception e){Debug.LogException(e);}
    try{if(ui){var savedDraft=M1AppearanceStore.Load();ui.GetType().GetField("characterDraft",Flags).SetValue(ui,savedDraft.Copy());ui.Show(M6aFrontend.View.Main);}}catch(Exception e){Debug.LogException(e);}
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
   }
   File.WriteAllText(Result,string.Join("\n",log)+"\n"+outcome+"\n");running=false;EditorApplication.ExitPlaymode();
  }
 }
}
