using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using DodgeDislodge.M4b;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  static bool SmoothMovement=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="move-smooth";
  static bool GraphicsTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="graphics";
  static bool CrowdTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="crowd";
  static bool AirShrinkTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="air-shrink";
  static bool HudTrial=>M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="hud";
  static bool JumpResponse=>RefinementTrial||HairTrial||HudTrial||AirShrinkTrial||CrowdTrial||GraphicsTrial||SmoothMovement||M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-male-check","")=="jump-response";
  const string JumpMatchPath="Assets/Editor/JumpResponseFixture.prefab";
  public static void RunJumpResponseBatch(){Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);batch=true;SessionState.SetBool("dd.male.batch",true);try{
   if(SmoothMovement)MovementSmoothChecks.Run();if(GraphicsTrial)GraphicsQualityTools.PreparePeerFixture();EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   if(AirShrinkTrial){AirShrinkChecks.Run();MovementSmoothChecks.Run();M4cRegressionChecks.Run();}
   // Current scene's full network behaviour set, including M4b jump RPC, not the old M0b-only prefab.
   var source=UnityEngine.Object.FindFirstObjectByType<DodgeDislodge.M0b.M0bMatchState>();var clone=UnityEngine.Object.Instantiate(source.gameObject);
   PrefabUtility.SaveAsPrefabAsset(clone,JumpMatchPath);UnityEngine.Object.DestroyImmediate(clone);
   SessionState.SetBool("dd.male.human",false);SessionState.SetBool("dd.male.pending",true);EditorApplication.EnterPlaymode();
  }catch(Exception e){Fail(e);}}
  public static void BuildJumpResponse(){PenetrationTools.Build();}
  static void CleanupJumpFixture(){
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(JumpMatchPath);if(!prefab)return;
   var defaults=AssetDatabase.LoadAssetAtPath<Unity.Netcode.NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
   if(defaults){foreach(var entry in defaults.PrefabList.ToArray())if(entry.Prefab==prefab)defaults.Remove(entry);EditorUtility.SetDirty(defaults);AssetDatabase.SaveAssets();}
   AssetDatabase.DeleteAsset(JumpMatchPath);
  }
  static async Task StartJumpMatch(){
   var next=match.Snapshot;DodgeDislodge.M4a.M4aRules.Enable(ref next);next.Loop.LeftReady=next.Loop.RightReady=true;
   Check(DodgeDislodge.M4a.M4aRules.StartMatch(ref next,true,0,match.ClockNow,left.Settings,DodgeDislodge.M2.M2Prototype.Instance.Settings,DodgeDislodge.M0d.M0dArena.Instance.Settings,DodgeDislodge.M3.M3Prototype.Instance.Settings,recovery.Snapshot.Epoch),"current match rules start from ready Lobby");
   Check(match.TryCommitLoop(next,match.Snapshot.Revision),"commit current match start");
   await Wait(()=>match.Snapshot.Phase==DodgeDislodge.M0b.M0bPhase.Playing,"actual preparation to Playing",12);
  }
  [Serializable]class JumpRow {public string test;public int frame;public double time;public float feetY,elapsed,duration,sample,shinAngle;public bool jumping,preview,pending;public Vector3 aim,direction,modelForward;}
  static readonly List<JumpRow> jumpRows=new List<JumpRow>();static Transform jumpShin;static Quaternion neutralShin;
  static void JumpAudit(){var v=left.GetComponent<M1CharacterVisual>();var s=left.PresentationSnapshot;jumpRows.Add(new JumpRow{test=capture.Case,frame=Time.frameCount,time=Time.realtimeSinceStartupAsDouble,feetY=s.Feet.y,elapsed=s.JumpElapsed,duration=s.JumpSeconds,sample=v.PresentedJumpSample,shinAngle=Quaternion.Angle(neutralShin,jumpShin.localRotation),jumping=s.Jumping,preview=v.PresentedJumpPreview,pending=left.JumpGate.Pending,aim=s.Aim,direction=drive.Input.Direction,modelForward=v.Character.transform.forward});}
  static async Task JumpResponseSuite(){
   if(HudTrial){await HudSuite();return;}
   if(AirShrinkTrial){await AirShrinkSuite();return;}
   if(CrowdTrial){await CrowdSuite();return;}
   if(GraphicsTrial){await GraphicsSuite();return;}
   if(SmoothMovement){await SmoothMovementSuite();return;}
   var framing=M1Prototype.Instance;framing.enabled=false;M1CameraControls.FrameBroadcast(framing.CourtCamera,16f/9,framing.Settings.CourtHalfWidth,framing.Settings.CourtHalfDepth,framing.BroadcastActionHeight,framing.BroadcastPitch,framing.BroadcastFov,framing.CameraMargin);
   foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
   drive.FaceMovement=drive.UseJumpGate=true;drive.Input=default;Seed(left,0,new Vector3(-6,0,0));
   capture.Side=true;capture.CaptureEveryFrame=true;Mark("Jump_Idle");await Delay(.25);
   var visual=left.GetComponent<M1CharacterVisual>();jumpShin=visual.Character.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Shin.L");neutralShin=jumpShin.localRotation;capture.FrameAudit=JumpAudit;
   var m=match.Snapshot;var gate=left.JumpGate;var epoch=recovery.Snapshot.Epoch;var owner=match.OwnerClientId;double now=Time.realtimeSinceStartupAsDouble;
   Check(M4bRules.JumpAllowed(m,0,left.Snapshot,m.MatchElapsed(match.ClockNow)),"native standing body allows jump");
   gate.Begin(m,0,999,epoch,owner,now);
   Check(gate.TryPreview(m,epoch,owner,now,left.Snapshot,true,m.MatchElapsed(match.ClockNow),out _)&&!gate.Approved,"pending leg preview never approves movement");
   Check(!gate.TryPreview(m,epoch,owner,now,left.Snapshot,false,0,out _),"menu input block forbids preview");
   Check(!gate.TryPreview(m,epoch+1,owner,now,left.Snapshot,true,0,out _),"stale epoch forbids preview");
   var air=left.Snapshot;air.Grounded=false;air.Jumping=true;
   Check(!gate.TryPreview(m,epoch,owner,now,air,true,0,out _),"airborne repeated press cannot preview a second jump");
   Check(!gate.TryPreview(m,epoch,owner,now+1.01,left.Snapshot,true,0,out _),"expired request cannot preview");
   Mark("Space_Pending_Legs_Immediate_No_Physics");int count=jumpRows.Count;
   await Wait(()=>jumpRows.Count>count&&jumpRows.Last().preview,"first pending presentation render");
   var first=jumpRows.Last();Check(first.sample>.1f&&first.shinAngle>1&&!first.jumping&&Mathf.Abs(first.feetY)<.0001f,"first pending render moves legs while physics waits for authority");
   await Delay(.08);gate.Decide(999,false,match.Snapshot,epoch,owner,Time.realtimeSinceStartupAsDouble);
   Mark("Jump_Rejected_No_Takeoff");await Delay(.15);Check(left.Snapshot.Grounded&&!left.Snapshot.Jumping&&!visual.PresentedJumpPreview,"rejected request fades without gameplay jump");
   Check(!gate.TryPreview(match.Snapshot,epoch,owner,Time.realtimeSinceStartupAsDouble,left.Snapshot,true,0,out _),"rejected request cannot restart preview");
   foreach(bool side in new[]{true,false}){
    capture.Side=side;drive.Input=default;Seed(left,0,new Vector3(-6,0,0));Mark("Jump_Idle");await Delay(.2);
    Mark(side?"Space_Real_RPC_Side_Turns":"Space_Real_RPC_Gameplay_Turns");drive.Input.Direction=Vector3.right;drive.Input.JumpPressed=true;
    await Wait(()=>left.Snapshot.Jumping,"actual jump RPC approved and consumed");
    Check(left.Snapshot.Feet.y>0,"approved jump moves feet upward without gameplay windup");
    await Delay(.06);
    foreach(var direction in new[]{Vector3.forward,Vector3.left,Vector3.back,Vector3.right}){
     drive.Input.Direction=direction;await Delay(.065);
     Check(left.Snapshot.Jumping&&Vector3.Dot(left.Snapshot.Aim,direction)>.999f,"airborne WASD changes facing "+direction+" side="+side);
    }
    drive.Input.Direction=Vector3.zero;var facing=left.Snapshot.Aim;await Delay(.04);Check(Vector3.Dot(left.Snapshot.Aim,facing)>.999f,"airborne key release preserves last facing");
    await Wait(()=>!left.Snapshot.Jumping&&left.Snapshot.Grounded,"unchanged jump landing");await Delay(.15);
    Check(Vector3.Dot(reader.PresentationSnapshot.Aim,facing)>.999f,"reader receives updated airborne facing");
   }
   Check(jumpRows.Where(r=>r.jumping).All(r=>Mathf.Abs(r.duration-.7f)<.0001f),"gameplay duration remains 0.7s");
   Check(jumpRows.Where(r=>r.jumping&&r.elapsed<.084f).Any(r=>r.sample>r.elapsed/r.duration+.03f),"takeoff leg sample advances faster than original linear clip timing");
   Check(jumpRows.Where(r=>r.jumping).All(r=>Vector3.Dot(r.aim,r.modelForward)>.999f),"actual model faces the presented aim throughout jump");
   Check(M1CharacterVisual.JumpClipPhase(.5f)==.5f&&M1CharacterVisual.JumpClipPhase(1)==1,"apex and landing clip phases preserved");
   Check(M1CameraControls.Facing(Vector3.right,Vector3.forward,false,true)==Vector3.right,"dash still locks facing");
   Check(M1CameraControls.Facing(Vector3.right,Vector3.forward,true,false)==Vector3.right,"charge facing remains aim controlled");
   capture.FrameAudit=null;File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"jump_results.txt"),results);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"jump_frames.jsonl"),jumpRows.Select(JsonUtility.ToJson));
  }
 }
}
