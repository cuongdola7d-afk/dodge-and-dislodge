using System;
using System.IO;
using System.Threading.Tasks;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  public static async Task OutfitHighOnly(){
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/OutfitHighGameplay");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);results.Clear();
   try{Warmup();await Setup(true);capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=true;
    await OutfitHighVerification();File.WriteAllLines("Temp/OutfitHighGameplay/results.txt",results);
   }finally{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(client,null);if(host)await DodgeDislodge.M0a.M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;}
  }
  static async Task OutfitHighVerification(){
   capture.TestCharge=1;capture.RecordFrames=true;capture.HighFlightView=true;capture.TraceBall=true;capture.Side=true;
   foreach(bool shooterCrouch in new[]{false,true}){
    Mark("HIGH_PreWall_Max_FullCrouch_ShooterCrouch_"+shooterCrouch);
    await HighReady(true,new Vector3(-5,0,0),new Vector3(5,0,0));opponent.Input.Crouch=shooterCrouch;
    await Wait(()=>left.Snapshot.Crouch.Progress==1&&(!shooterCrouch||right.Snapshot.Crouch.Progress==1),"victim full crouch before HIGH");
    int hp=match.Snapshot.Left.Hp;ulong shot=match.Snapshot.Ball.ShotId;
    peer.GetComponent<M0dBallState>().RequestThrow(Vector3.left,M0dShotKind.High,1);
    await Wait(()=>match.Snapshot.Ball.ShotId>shot,"HIGH max accepted");
    float height=match.Snapshot.Ball.Position.y;double end=Time.realtimeSinceStartupAsDouble+1.2;bool passed=false,level=true;
    while(Time.realtimeSinceStartupAsDouble<end){var b=match.Snapshot.Ball;if(b.WallBounces>0)break;if(b.Position.x<-6)passed=true;if(!b.HoldsHighHeight||Mathf.Abs(b.Position.y-height)>.002f)level=false;await Task.Yield();}
    Check(passed&&level&&match.Snapshot.Left.Hp==hp,"HIGH first pass misses full crouch; shooter crouched="+shooterCrouch);
    results.Add($"HIGH_OBSERVATION prewall shooterCrouch={shooterCrouch} launchY={height:R} diameter={M0dArena.Instance.Settings.Diameter:R} capsule={left.Snapshot.Height:R} HP={hp}->{match.Snapshot.Left.Hp}");await Receiver(1);
   }
   Mark("HIGH_PostWall_Max_FullCrouch_Hit");opponent.Input.Crouch=false;
   await HighReady(true,new Vector3(-4,0,0),new Vector3(5,0,0));
   await Wait(()=>left.Snapshot.Crouch.Progress==1&&right.Snapshot.Crouch.Progress==0,"full crouch victim and standing HIGH shooter");
   int before=match.Snapshot.Left.Hp;ulong count=match.Snapshot.Ball.HitCount;float lowest=10;uint walls=0;
   peer.GetComponent<M0dBallState>().RequestThrow(Vector3.right,M0dShotKind.High,1);
   double deadline=Time.realtimeSinceStartupAsDouble+4;
   while(Time.realtimeSinceStartupAsDouble<deadline&&match.Snapshot.Left.Hp==before){var b=match.Snapshot.Ball;walls=Math.Max(walls,b.WallBounces);if(b.WallBounces>0)lowest=Math.Min(lowest,b.Position.y);await Task.Yield();}
   Check(match.Snapshot.Left.Hp==before-1&&match.Snapshot.Ball.HitCount==count+1&&walls>0,"fallen HIGH after real wall hits full crouch once");
   var body=match.Snapshot.Bodies.Left;results.Add($"HIGH_OBSERVATION postwall walls={walls} lowestSampleY={lowest:R} impact={body.ImpactPosition:F6} velocity={body.ImpactVelocity:F6} HP={before}->{match.Snapshot.Left.Hp}");
   await Wait(()=>match.Snapshot.Bodies.Left.Phase==M3Phase.Playing,"HIGH test recovery",18);
   capture.RecordFrames=false;capture.HighFlightView=false;capture.TraceBall=false;
  }
 }
}
