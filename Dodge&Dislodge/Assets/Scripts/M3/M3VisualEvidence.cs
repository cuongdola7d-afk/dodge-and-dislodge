#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.LowLevel;
using UnityEngine.Rendering.Universal;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
namespace DodgeDislodge.M3 {
 [DefaultExecutionOrder(2000)]
 public sealed class M3VisualEvidence : MonoBehaviour {
  string directory,fixture;
  readonly HashSet<string> captured=new HashSet<string>();
  readonly List<Action> pending=new List<Action>();
  void InstallRenderStage(){
   var loop=PlayerLoop.GetCurrentPlayerLoop();bool installed=false;
   for(int i=0;i<loop.subSystemList.Length;i++){
    var group=loop.subSystemList[i];if(group.type!=typeof(UnityEngine.PlayerLoop.PostLateUpdate))continue;
    var systems=group.subSystemList.ToList();systems.RemoveAll(x=>x.type==typeof(M3VisualEvidence));
    int anchor=systems.FindIndex(x=>x.type==typeof(UnityEngine.PlayerLoop.PostLateUpdate.UpdateAllRenderers));
    if(anchor<0)throw new InvalidOperationException("Renderer publication stage missing");
    systems.Insert(anchor+1,new PlayerLoopSystem{type=typeof(M3VisualEvidence),updateDelegate=Drain});
    group.subSystemList=systems.ToArray();loop.subSystemList[i]=group;installed=true;
   }
   if(!installed)throw new InvalidOperationException("PostLateUpdate missing");
   PlayerLoop.SetPlayerLoop(loop);
  }
  void Drain(){var work=pending.ToArray();pending.Clear();foreach(var item in work)item();}
  void OnDestroy(){
   var loop=PlayerLoop.GetCurrentPlayerLoop();
   for(int i=0;i<loop.subSystemList.Length;i++){
    var g=loop.subSystemList[i];if(g.type!=typeof(UnityEngine.PlayerLoop.PostLateUpdate))continue;
    g.subSystemList=g.subSystemList.Where(x=>x.type!=typeof(M3VisualEvidence)).ToArray();loop.subSystemList[i]=g;
   }
   PlayerLoop.SetPlayerLoop(loop);
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Install(){
   var args=Environment.GetCommandLineArgs();
   string directory=M0aLocalSettings.Argument(args,"-dd-m3-visual-evidence","");
   if(string.IsNullOrEmpty(directory))return;
   var probe=new GameObject("Opt-in M3 renderer evidence").AddComponent<M3VisualEvidence>();
   probe.directory=directory;probe.fixture=M0aLocalSettings.Argument(args,"-dd-m3-render-fixture","");
   Directory.CreateDirectory(directory);probe.InstallRenderStage();
   if(probe.fixture!="")probe.RunFixture();
  }
  [Serializable] public sealed class BoneEvidence {
   public string name;public Vector3 snapshot,rigidbody,transform,scale;public Quaternion snapshotRotation,transformRotation;
   public bool rendererEnabled,inCamera;public int layer;public float positionError,rotationError;
  }
  [Serializable] public sealed class FrameEvidence {
   public string peer,source,phase,stage,graphics,identity;public int slot,localSlot;public bool authority;
   public ulong generation;public Vector3 root;public float maxPositionError,maxRotationError;public int visibleParts;
   public BoneEvidence[] bones;public string image,utc,renderStage;public ulong matchRevision;public double bodyCursor;public int activePartsForSlot;
  }
  public static FrameEvidence Capture(string directory,string filename,M3PhysicsRig rig,M3Body body,string source,int localSlot,bool authority,string stage,bool nativeFrame=false){
   if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new InvalidOperationException("Renderer evidence requires real graphics; not headless.");
   var camera=M1.M1Prototype.Instance.CourtCamera;
   var planes=GeometryUtility.CalculateFrustumPlanes(camera);
   var frame=new FrameEvidence{peer=Application.isEditor?"Editor":"Windows",source=source,phase=body.Phase.ToString(),
    stage=stage,graphics=SystemInfo.graphicsDeviceType.ToString(),slot=body.Slot,localSlot=localSlot,authority=authority,
    identity=body.AuthenticationId.ToString(),generation=body.Generation,root=body.Torso.Position,bones=new BoneEvidence[M3RigDefinition.Count],image=filename+".png",
    utc=DateTime.UtcNow.ToString("O"),bodyCursor=body.SimulatedSeconds,matchRevision=M0bMatchState.FindFor(M0aSessionController.Instance?.Netcode)?.Snapshot.Revision??0,
    renderStage=nativeFrame?"Completed Game view/player frame (WaitForEndOfFrame)":"Camera request after UpdateAllRenderers",
    activePartsForSlot=FindObjectsByType<M3FloorContact>(FindObjectsSortMode.None).Count(x=>x.transform.parent!=null&&x.transform.parent.name.EndsWith("slot "+body.Slot))};
   for(int i=0;i<M3RigDefinition.Count;i++){
    var part=rig.Parts[i];var renderer=part.GetComponentInChildren<Renderer>();var bone=body.Bone(i);
    var v=new BoneEvidence{name=part.name,snapshot=bone.Position,rigidbody=part.position,transform=part.transform.position,
     snapshotRotation=bone.Rotation,transformRotation=part.transform.rotation,scale=part.transform.lossyScale,
     rendererEnabled=renderer.enabled&&part.gameObject.activeInHierarchy,layer=part.gameObject.layer,
     inCamera=GeometryUtility.TestPlanesAABB(planes,renderer.bounds)&&(camera.cullingMask&(1<<part.gameObject.layer))!=0,
     positionError=Vector3.Distance(part.transform.position,bone.Position),rotationError=Quaternion.Angle(part.transform.rotation,bone.Rotation)};
    frame.bones[i]=v;frame.maxPositionError=Mathf.Max(frame.maxPositionError,v.positionError);
    frame.maxRotationError=Mathf.Max(frame.maxRotationError,v.rotationError);if(v.rendererEnabled&&v.inCamera)frame.visibleParts++;
   }
   var target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);target.Create();
   var old=RenderTexture.active;Texture2D pixels=null;
   try{
    if(nativeFrame)pixels=ScreenCapture.CaptureScreenshotAsTexture();
    else{
     var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
     if(!RenderPipeline.SupportsRenderRequest(camera,request))throw new InvalidOperationException("URP camera render request unsupported");
     RenderPipeline.SubmitRenderRequest(camera,request);RenderTexture.active=target;
     pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
    }
    File.WriteAllBytes(Path.Combine(directory,frame.image),pixels.EncodeToPNG());
    File.WriteAllText(Path.Combine(directory,filename+".json"),JsonUtility.ToJson(frame,true));
   }finally{RenderTexture.active=old;if(pixels!=null)Destroy(pixels);target.Release();Destroy(target);}
   Debug.Log($"[M3 visual] {frame.peer} {source} slot={body.Slot} local={localSlot} gen={body.Generation} phase={body.Phase} stage={stage} renderer={frame.visibleParts}/{M3RigDefinition.Count} maxTransformError={frame.maxPositionError:F6} rotationError={frame.maxRotationError:F4} image={frame.image}");
   return frame;
  }
  IEnumerator CompleteFrame(Action action){yield return new WaitForEndOfFrame();action();}
  void LateUpdate(){
   if(fixture!="")return;
   var c=M0aSessionController.Instance;var m=M0bMatchState.FindFor(c?.Netcode);var state=m?.GetComponent<M3State>();var recovery=m?.GetComponent<M0cRecoveryState>();
   if(m?.Ready!=true||state==null||recovery?.Ready!=true||m.Snapshot.Phase==M0bPhase.MatchEnd)return;
   for(int slot=0;slot<2;slot++){
    var body=m.Snapshot.Bodies.Body(slot);if(!body.Enabled||body.Phase==M3Phase.Playing||body.Phase==M3Phase.Stopped)continue;
    var rig=state.Rig(slot);if(rig==null||rig.Generation!=body.Generation)continue;
    double age=body.SimulatedSeconds-body.PhaseAt;
    string sample=age>=.45?"mid":"entry";
    string key=$"{(Application.isEditor?"Editor":"Windows")}-slot{slot}-gen{body.Generation}-{body.Phase}-{recovery.Snapshot.Stage}-{sample}";
    if(!captured.Add(key))continue;
    int localSlot=c.LocalSide;bool authority=m.CanWrite;string stage=recovery.Snapshot.Stage.ToString();
    // Capture AFTER Unity publishes renderer proxies, not in LateUpdate with last-frame draw data.
    bool nativeFrame=!Application.isBatchMode;
    Action capture=()=>{
     try{
      var result=Capture(directory,key,rig,body,"Actual Cloud snapshot / scripted actions",localSlot,authority,stage,nativeFrame);
      if(result.visibleParts!=6||result.activePartsForSlot!=6||result.maxPositionError>.005f||result.maxRotationError>.1f)
       File.WriteAllText(Path.Combine(directory,key+".FAIL"),"Renderer, duplicate generation or transform mismatch");
     }catch(Exception e){File.WriteAllText(Path.Combine(directory,key+".FAIL"),e.ToString());Debug.LogException(e);}
    };
    if(nativeFrame)StartCoroutine(CompleteFrame(capture));else pending.Add(capture);
   }
  }
  async Task Delay(double seconds){double until=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<until)await Task.Yield();}
  async void RunFixture(){
   try{
    await Delay(.3);
    // Offline fixture owns only its probe meshes. Hide the scene's pre-network capsule previews.
    var controller=M0aSessionController.Instance;
    controller.enabled=false;
    var preview=(GameObject)typeof(M0aSessionController).GetField("previewCapsules",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(controller);
    if(preview!=null)preview.SetActive(false);
    var marker=M3Prototype.Instance;var p=M3Parameters.From(marker.Settings);
    foreach(int slot in new[]{0,1})foreach(var phase in new[]{M3Phase.Ragdoll,M3Phase.Falling,M3Phase.GettingUp}){
     var b=new M3Body{Enabled=true,Slot=slot,Generation=phase==M3Phase.Ragdoll?2UL:3UL,Phase=phase,SafeFeet=new Vector3(slot==0?-5:5,0,0)};
     b.AuthenticationId=new Unity.Collections.FixedString64Bytes(slot==0?"fixture-A":"fixture-B");
     var feet=b.SafeFeet+(phase==M3Phase.Falling?Vector3.up*4.5f:Vector3.zero);
     var rotation=phase==M3Phase.Ragdoll?Quaternion.Euler(0,35,75):phase==M3Phase.GettingUp?Quaternion.Euler(0,0,40):Quaternion.identity;
     M3Rules.Layout(ref b,feet,rotation,Vector3.zero,Vector3.zero);
     using(var rig=new M3PhysicsRig(b,p,10,6,slot==0?marker.LeftMaterial:marker.RightMaterial,false)){
      await Delay(.08);rig.Load(b);
      var task=new TaskCompletionSource<FrameEvidence>();
      var capturedBody=b;int capturedSlot=slot;
      pending.Add(()=>{try{task.SetResult(Capture(directory,$"{(Application.isEditor?"Editor":"Windows")}-{fixture}-slot{capturedSlot}-{capturedBody.Phase}",rig,capturedBody,"Offline render fixture (no Cloud)",capturedSlot,false,"Frozen"));}catch(Exception e){task.SetException(e);}});
      var result=await task.Task;
      if(fixture=="before"){
       if(result.maxPositionError<3)throw new Exception("Original collapsed-renderer fault was not reproduced");
      }else if(result.visibleParts!=6||result.maxPositionError>.001f||result.maxRotationError>.1f)throw new Exception("Six rendered blocks do not match snapshot world pose");
     }
     await Delay(.05);
    }
    File.WriteAllText(Path.Combine(directory,"fixture.PASS"),fixture=="before"?"Original visual defect reproduced; NOT fixed":"All six non-simulated reader render transforms and real images match; offline.");
    Debug.Log("[M3 visual] Render fixture complete "+fixture);Exit(0);
   }catch(Exception e){File.WriteAllText(Path.Combine(directory,"fixture.FAIL"),e.ToString());Debug.LogException(e);Exit(1);}
  }
  static void Exit(int code){
#if UNITY_EDITOR
   UnityEditor.EditorApplication.Exit(code);
#else
   Application.Quit(code);
#endif
  }
 }
}
#endif
