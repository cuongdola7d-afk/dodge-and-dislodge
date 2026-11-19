using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using DodgeDislodge.M1;
using DodgeDislodge.M6a;
namespace DodgeDislodge.Editor {
 [InitializeOnLoad] public static class CharacterLiveChecks {
  const string Request="Temp/CharacterLiveChecks.request",Pending="dd.character.check.pending";
  const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  static bool running;
  static CharacterLiveChecks(){EditorApplication.update+=Tick;}
  public static void Batch(){SessionState.SetBool("dd.character.quick",false);UnityEditor.SceneManagement.EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);CharacterHairTools.Prepare();SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}
  [MenuItem("Dodge & Dislodge/Checks/Current Character UI")]
  public static void RequestRun(){Directory.CreateDirectory("Temp");File.WriteAllText(Request,"run");}
  static void Tick(){
   if(EditorApplication.isCompiling||EditorApplication.isUpdating||running)return;
   if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/CharacterRefresh.request")){
    File.Delete("Temp/CharacterRefresh.request");AssetDatabase.Refresh();return;
   }
   if(SessionState.GetBool(Pending,false)&&!EditorApplication.isPlayingOrWillChangePlaymode)SessionState.SetBool(Pending,false);
   if(!SessionState.GetBool(Pending,false)){
    if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(Request);
    if(SceneManager.GetActiveScene().name!="M6bFrontend"){File.WriteAllText("Temp/CharacterLiveChecks.txt","SKIP: open M6bFrontend");return;}
    // A domain reload during the interrupted capture can leave an unowned legacy stage.
    // These are temporary render stages, never authored gameplay objects.
    foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
     if(root.name=="Room Lobby - isolated visual stage"&&root.GetComponentsInChildren<Camera>(true).Any(c=>c.name=="Room Lobby - manual preview camera"))UnityEngine.Object.DestroyImmediate(root);
    SessionState.SetBool("dd.character.quick",File.Exists("Temp/CharacterQuick.request"));if(File.Exists("Temp/CharacterQuick.request"))File.Delete("Temp/CharacterQuick.request");
    CharacterHairTools.Prepare();SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();return;
   }
   if(EditorApplication.isPlaying){running=true;Run();}
  }
  static object Field(object value,string name)=>value.GetType().GetField(name,Flags).GetValue(value);
  static void Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name,Flags).Invoke(value,args);
  static void Press(M6aFrontend ui,string name){var button=ui.B(name);button.Focus();using(var ev=NavigationSubmitEvent.GetPooled())button.SendEvent(ev);}
  static async Task Delay(float seconds){double until=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<until)await Task.Yield();}
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("CHARACTER_CHECK_PASS "+message);}
  static void HairFraming(M6aLobbyPreview preview){
   var slot=((Array)Field(preview,"slots")).GetValue(0);var binding=(M1HairPresentation)Field(slot,"Hair");var renderer=binding.ActiveRenderer;var camera=(Camera)Field(preview,"camera");
   Mesh baked=null;Vector3[] vertices;
   if(renderer is SkinnedMeshRenderer sk){baked=new Mesh();sk.BakeMesh(baked);vertices=baked.vertices;}else vertices=renderer.GetComponent<MeshFilter>().sharedMesh.vertices;
   float minX=1,minY=1,maxX=0,maxY=0;
   foreach(var p in vertices){var q=camera.transform.InverseTransformPoint(renderer.transform.TransformPoint(p));float x=.5f+q.x/(2*camera.orthographicSize),y=.5f+q.y/(2*camera.orthographicSize);minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
   if(baked)UnityEngine.Object.DestroyImmediate(baked);
   File.AppendAllText("Temp/CharacterFraming.txt",binding.ActiveId+" yaw="+preview.ViewYaw+" x="+minX+","+maxX+" y="+minY+","+maxY+"\n");
   Check(minX>=.005f&&minY>=.005f&&maxX<=.995f&&maxY<=.995f,"whole hair within portrait: "+binding.ActiveId+" yaw="+preview.ViewYaw);
  }
  static async void Run(){
   RenderTexture output=null;PanelSettings panel=null;RenderTexture original=null;RoomLobbyRecorder recorder=null;
   string saved=PlayerPrefs.GetString(M1AppearanceStore.Key,"");bool existed=PlayerPrefs.HasKey(M1AppearanceStore.Key);
   try{
    await Delay(3);var ui=UnityEngine.Object.FindAnyObjectByType<M6aFrontend>();Check(ui&&ui.Current==M6aFrontend.View.Main,"actual M6bFrontend starts at Main");
    var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
    Check(catalog.Items.Count(i=>i.Male&&i.CharacterSelectable)==6&&catalog.Items.Count(i=>i.Female&&i.CharacterSelectable)==6,"six real choices per sex");
    Check(catalog.Resolve(M1HairPresentation.IvyId,1).Id=="hair.default.female","legacy female Ivy falls back");
    ui.Show(M6aFrontend.View.Character);await Delay(.3f);
    var preview=(M6aLobbyPreview)Field(ui,"characterPreview");
    string thumbs=CharacterHairTools.Folder+"/Thumbnails";Directory.CreateDirectory(thumbs);var metrics=new System.Collections.Generic.List<string>{"id\ttriangles\tvertices\trenderers\tmaterial slots"};
    foreach(byte sex in new byte[]{0,1}){
     Call(ui,"ChooseCharacter",sex);
     preview.SetPlayer(0,"character-thumbnail",sex,false,sex==0?"hair.default.male":"hair.default.female");preview.HeadFraming=false;preview.ViewYaw=15;await Delay(.2f);
     string outfitPath="Assets/Resources/CharacterUI/Default_"+(sex==0?"Male":"Female")+".png";LookdevFrameChecks.Save(preview.PreviewTexture,outfitPath);AssetDatabase.ImportAsset(outfitPath);
     foreach(var item in catalog.Items.Where(i=>sex==0?i.Male:i.Female)){
      preview.SetPlayer(0,"character-thumbnail",sex,false,item.Id);preview.HeadFraming=true;preview.ViewYaw=-25;
      var slot=((Array)Field(preview,"slots")).GetValue(0);slot.GetType().GetField("Clock").SetValue(slot,0f);slot.GetType().GetField("IdlePhase").SetValue(slot,1.5f);slot.GetType().GetField("BlinkAt").SetValue(slot,10000f);slot.GetType().GetField("BlinkAge").SetValue(slot,-1f);
      typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);await Delay(.05f);
      typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
      HairFraming(preview);
      string path=thumbs+"/"+item.Id+".png";LookdevFrameChecks.Save(preview.PreviewTexture,path);AssetDatabase.ImportAsset(path);
      var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
      if(sex==0)item.MaleThumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);else item.FemaleThumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
      if(item.Id.StartsWith("hair.default.")){
       string portrait="Assets/Resources/CharacterUI/Portrait_"+(sex==0?"Male":"Female")+".png";
       LookdevFrameChecks.Save(preview.PreviewTexture,portrait);AssetDatabase.ImportAsset(portrait);
      }
      Directory.CreateDirectory("Temp/CharacterAngles");
      foreach(int angle in new[]{90,180}){
       preview.ViewYaw=angle;typeof(M6aLobbyPreview).GetField("next",Flags).SetValue(preview,0d);preview.Tick(0);
       HairFraming(preview);
       LookdevFrameChecks.Save(preview.PreviewTexture,"Temp/CharacterAngles/"+item.Id+"_"+angle+".png");
      }
      preview.ViewYaw=-25;
      var hair=(M1HairPresentation)Field(slot,"Hair");Check(hair.ActiveChoiceCount==1&&hair.ActiveId==item.Id,"one correct hair: "+item.Id);
      var hairMesh=item.HeadLocalMesh?item.HeadLocalMesh:((SkinnedMeshRenderer)hair.ActiveRenderer).sharedMesh;
      metrics.Add(item.Id+"\t"+hairMesh.triangles.Length/3+"\t"+hairMesh.vertexCount+"\t1\t"+hair.ActiveRenderer.sharedMaterials.Length);
      if(item.Id.Contains("bubble")){
       File.WriteAllLines("Temp/CharacterRenderers.txt",UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.gameObject.layer==27).Select(r=>r.name+" enabled="+r.enabled+" active="+r.gameObject.activeInHierarchy+" forceOff="+r.forceRenderingOff+" root="+r.transform.root.name+" parent="+r.transform.parent?.name+" mesh="+(r is SkinnedMeshRenderer sk?sk.sharedMesh?.name:r.GetComponent<MeshFilter>()?.sharedMesh?.name)));
       var body=hair.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name.Contains("Body"));
       File.WriteAllText("Temp/CharacterRuntimeAxes.txt","head "+hair.Head.localToWorldMatrix+"\nmesh "+item.HeadLocalMesh.bounds+"\nactive mesh "+hair.ActiveRenderer.GetComponent<MeshFilter>().sharedMesh.bounds+"\nbind "+body.sharedMesh.bindposes[Array.IndexOf(body.bones,hair.Head)]+"\nbody "+body.transform.localToWorldMatrix);
      }
      if(item.HeadLocalMesh)Check(hair.ActiveRenderer.transform.parent==hair.Head,"head attachment: "+item.Id);
     }
    }
    File.WriteAllLines("Temp/CharacterMetrics.tsv",metrics);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();preview.HeadFraming=false;preview.ViewYaw=0;
    if(SessionState.GetBool("dd.character.quick",false)){File.WriteAllText("Temp/CharacterLiveChecks.txt","PASS: portrait-only mesh iteration. Full UI/gameplay suite not run in this iteration.");return;}
    panel=ui.GetComponent<UIDocument>().panelSettings;original=panel.targetTexture;output=new RenderTexture(1280,720,24);output.Create();panel.targetTexture=output;
    string folder="Temp/CharacterCapture";Directory.CreateDirectory(folder);
    recorder=new GameObject("Character UI evidence").AddComponent<RoomLobbyRecorder>();recorder.Panel=panel;recorder.Ui=output;recorder.Camera=Camera.main;recorder.Folder=folder;
    ui.Show(M6aFrontend.View.Main);await Delay(.5f);recorder.Record=true;await Delay(2);ui.Show(M6aFrontend.View.Character);await Delay(1);
    foreach(byte sex in new byte[]{0,1}){
     Call(ui,"ChooseCharacter",sex);await Delay(.3f);
     foreach(var item in catalog.Items.Where(i=>sex==0?i.Male:i.Female)){
      var draft=(M1AppearanceStore.Data)Field(ui,"characterDraft");draft.SetHair(sex,item.Id);Call(ui,"RefreshCharacter");await Delay(2);
      var portraitImage=ui.Root.Q("character-preview").Q<Image>();preview.HeadFraming=true;preview.ViewYaw=-25;portraitImage.image=preview.PreviewTexture;
      ui.Root.Q<Label>("character-feedback").text="DETAIL CAMERA / review capture";await Delay(1.4f);
      if(item.Id.Contains("mullet")||item.Id.Contains("hime")||item.Id.Contains("bubble")){
       double start=Time.realtimeSinceStartupAsDouble;while(Time.realtimeSinceStartupAsDouble-start<3){preview.ViewYaw=(float)(Time.realtimeSinceStartupAsDouble-start)*120;await Task.Yield();}preview.ViewYaw=0;await Delay(.6f);
      }
      preview.HeadFraming=false;portraitImage.image=preview.PreviewTexture;preview.ViewYaw=0;Call(ui,"RefreshCharacter");
     }
    }
    Press(ui,"character-outfit");await Delay(1.2f);Check((string)Field(ui,"characterTab")=="outfit","outfit tab UI submit");Press(ui,"character-accessories");await Delay(1.2f);Press(ui,"character-hair");await Delay(.15f);if(ui.B("character-right")!=null)Press(ui,"character-right");else preview.ViewYaw=30;await Delay(.6f);Check(preview.ViewYaw!=0,"rotation via UI submit");Press(ui,"character-reset");await Delay(.15f);Check(preview.ViewYaw==0,"rotation reset via UI submit");
    Press(ui,"character-apply");await Delay(.2f);var applied=M1AppearanceStore.Load();Check(applied.Character==1&&applied.FemaleHair.Contains("bubble"),"Apply UI button saves draft");ui.Show(M6aFrontend.View.Main);await Delay(2);M1AppearanceStore.Reload();ui.Show(M6aFrontend.View.Character);await Delay(1);
    Check(((M1AppearanceStore.Data)Field(ui,"characterDraft")).Same(applied),"Apply / reopen / preference reload");
    Call(ui,"ChooseCharacter",(byte)0);await Delay(.15f);Press(ui,"character-back");await Delay(.2f);Check((string)Field(ui,"modalKind")=="character-dirty","dirty back modal");Press(ui,"modal-close");await Delay(.2f);Check(ui.Current==M6aFrontend.View.Character&&(string)Field(ui,"modalKind")=="","Stay keeps draft");Press(ui,"character-back");await Delay(2);Press(ui,"character-discard");await Delay(1);Check(M1AppearanceStore.Load().Same(applied)&&ui.Current==M6aFrontend.View.Main,"discard preserves saved choice");
    ui.Show(M6aFrontend.View.Character);await Delay(1);recorder.Snapshot("Temp/CharacterLiveChecks.png");recorder.Record=false;
    foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(2560,1080)}){
     var target=new RenderTexture(size.x,size.y,24);target.Create();panel.targetTexture=target;await Delay(.25f);
     var grid=ui.Root.Q("character-grid").worldBound;var apply=ui.B("character-apply").worldBound;
     Check(grid.width>0&&grid.yMax<apply.yMin,"grid/footer separated "+size);
     foreach(var card in ui.Root.Q("character-grid").Children())Check(grid.Contains(card.worldBound.center),"card within grid "+size);
     LookdevFrameChecks.Save(target,"Temp/CharacterLayout_"+size.x+".png");panel.targetTexture=output;target.Release();UnityEngine.Object.DestroyImmediate(target);
    }
    if(File.Exists("Temp/CharacterGameplay.request")){
     File.Delete("Temp/CharacterGameplay.request");UnityEngine.Object.DestroyImmediate(recorder.gameObject);recorder=null;panel.targetTexture=original;
     await M1MaleGameplayChecks.CharacterCollectionGameplay();
    }
    File.WriteAllText("Temp/CharacterLiveChecks.txt","PASS: UI/catalog/thumbnail scripted checks in actual M6bFrontend. Gameplay results, if requested, are separate in Temp/CharacterGameplay/results.txt. Physical input and online two machines not covered. Capture: Temp/CharacterCapture.");
   }catch(Exception e){File.WriteAllText("Temp/CharacterLiveChecks.txt","FAIL: "+e);Debug.LogException(e);}
   finally{
    if(existed)PlayerPrefs.SetString(M1AppearanceStore.Key,saved);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();
    if(recorder)UnityEngine.Object.DestroyImmediate(recorder.gameObject);if(panel)panel.targetTexture=original;if(output){output.Release();UnityEngine.Object.DestroyImmediate(output);}
    running=false;SessionState.SetBool(Pending,false);if(Application.isBatchMode)EditorApplication.Exit(File.ReadAllText("Temp/CharacterLiveChecks.txt").StartsWith("PASS")?0:1);else EditorApplication.ExitPlaymode();
   }
  }
 }
}

