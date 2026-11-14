using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
namespace DodgeDislodge.Editor {
 public static partial class M1MaleGameplayChecks {
  public static async Task OutfitGameplay(bool refitOnly=false){
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath(refitOnly?"Temp/OutfitRefitGameplay":"Temp/OutfitGameplay");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);results.Clear();File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"results.txt"),"RUNNING\n");
   try{
    Warmup();await Setup(true);
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=true;capture.RemoteView=false;capture.CompactArenaLabel=true;capture.CompactTrialLabel="VARSITY BLUE / scripted NGO localhost";capture.RecordFrames=false;
    var own=left.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();
    capture.FrameAudit=()=>{var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);if(model!=null&&model.Root&&model.Root.activeInHierarchy){OutfitPoseAudit.Save(model.Root,"ragdoll_"+own.PresentedCharacter+"_"+model.Phase+"_"+Time.frameCount);}if(own.PresentedReleaseWeight>.9f)OutfitPoseAudit.Save(own.Character.gameObject,"throw_"+own.PresentedCharacter+"_"+Time.frameCount);};
    foreach(byte sex in new byte[]{0,1})foreach(string style in (refitOnly?new[]{"navy_tracksuit","coral_hoodie"}:new[]{"varsity_blue","varsity_orange","cream_raglan","navy_tracksuit","coral_hoodie"})){
     var data=M1AppearanceStore.Load();data.Character=sex;data.SetOutfit(sex,"outfit."+style+"."+(sex==0?"male":"female")+".v1");M1AppearanceStore.Save(data,out _);
     left.GetComponent<M0aCapsule>().SetCharacterChoice(sex);await Wait(()=>own.PresentedCharacter==sex&&remote.PresentedCharacter==sex,"outfit character replicated");
     Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,0));drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;await Delay(.25);
     var binding=own.Character.GetComponent<M1OutfitPresentation>();Check(binding&&binding.ActiveId==data.Outfit(sex),"local outfit "+sex);Check(remote.Character.GetComponent<M1OutfitPresentation>().ActiveId==M1OutfitCatalog.Default(sex),"remote default outfit "+sex);
     capture.RecordFrames=true;Mark("Outfit_"+style+"_"+sex+"_Idle_Run");await Delay(.6);drive.Input.Direction=Vector3.forward;drive.Input.Sprint=true;await Delay(1.2);drive.Input=default;drive.Input.Aim=Vector3.back;
     if(style=="navy_tracksuit"){
      Check(binding.LowerGarmentHidden,"Tracksuit replaces original shorts/skirt "+sex);
      Mark("Outfit_"+style+"_"+sex+"_Jump");drive.Input.JumpPressed=true;await Delay(1);drive.Input=default;drive.Input.Aim=Vector3.back;
     }
     Mark("Outfit_"+style+"_"+sex+"_Crouch");drive.Input.Crouch=true;await Delay(1);drive.Input.Crouch=false;await Delay(.4);
     capture.EvidenceSideYaw=0;Mark("Outfit_"+style+"_"+sex+"_Charge_Throw");Seed(right,1,new Vector3(4,0,4));await Pickup(0);drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.2);AimStart(false);await AimHold(false,.45f);Check(own.GripActive,"outfit preserves grip "+sex);
     var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);
     bool fired=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds);Check(fired,"accepted charge release "+sex);ulong shot=match.Snapshot.Ball.ShotId;left.SetAcceptedChargeFacing(Vector3.right);match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);ChargeFlag(false);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"actual outfit throw accepted "+sex);await Delay(.6);
     Mark("Outfit_"+style+"_"+sex+"_Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);
     var hit=HitShot(M0dShotKind.Low,false);bool mismatch=false;int samples=0;
     while(!hit.IsCompleted){var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);if(model!=null&&model.Root&&model.Root.activeInHierarchy){var clothing=model.Root.GetComponent<M1OutfitPresentation>();samples++;if(!clothing||clothing.ActiveId!=data.Outfit(sex)||!clothing.Shirt||clothing.Shirt.bones.Any(b=>!b.IsChildOf(model.Root.transform))||clothing.LowerGarmentHidden!=(style=="navy_tracksuit"))mismatch=true;}await Task.Yield();}
     await hit;await Delay(.6);Check(samples>0&&!mismatch,"ragdoll same outfit/skeleton "+sex);Check(own.Character.GetComponent<M1OutfitPresentation>().ActiveId==data.Outfit(sex),"recovery outfit "+sex);capture.RecordFrames=false;
     if(sex==1&&style=="varsity_blue"){
      foreach(float angle in new[]{45f}){
       capture.EvidenceSideYaw=angle;capture.RecordFrames=true;Mark("Outfit_Varsity_Female_Throw_ThreeQuarter");Seed(right,1,new Vector3(4,0,4));await Pickup(0);drive.Input.Crouch=false;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.3);AimStart(false);await AimHold(false,.5f);float chargeSeconds=DodgeDislodge.M2.M2Prototype.Instance.Charge.Seconds;AimStop();ulong nextShot=match.Snapshot.Ball.ShotId;match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,M0dShotKind.Low,chargeSeconds);await Wait(()=>match.Snapshot.Ball.ShotId>nextShot,"3/4 throw accepted");await Delay(.7);capture.RecordFrames=false;
      }
      capture.EvidenceSideYaw=0;
     }
    }

    File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"results.txt"),results);
   }finally{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;}
  }
  public static async Task CharacterCollectionGameplay(){
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/CharacterGameplay");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);
   results.Clear();string oldOverride=M1HairPresentation.OverrideId;bool quality=DodgeDislodge.M6b.M6bGraphics.Instance.High;
   try{
    Warmup();await Setup(true);
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=false;capture.RemoteView=false;capture.CompactArenaLabel=true;capture.CompactTrialLabel="CHARACTER HAIR / scripted NGO localhost";capture.RecordFrames=false;
    var own=left.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
    foreach(byte sex in new byte[]{0,1}){
     left.GetComponent<M0aCapsule>().SetCharacterChoice(sex);await Wait(()=>own.PresentedCharacter==sex&&remote.PresentedCharacter==sex,"character choice replicated");
     foreach(var item in catalog.Items.Where(i=>sex==0?i.Male:i.Female)){
      Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,0));drive.Input=default;opponent.Input=default;drive.Input.Aim=opponent.Input.Aim=Vector3.back;
      M1HairPresentation.OverrideId=item.Id;await Delay(.25);
      Check(own.HairId==item.Id&&own.VisibleHairCount==1,"owner choice "+item.Id);
      Check(remote.HairId==(sex==1?"hair.default.female":"hair.default.male"),"remote does not inherit local preference "+item.Id);
      foreach(bool high in new[]{false,true}){
       DodgeDislodge.M6b.M6bGraphics.Instance.SetQuality(high,false);await Delay(.12);
       var binding=own.Character.GetComponent<M1HairPresentation>();
       Check(binding.ActiveId==item.Id&&binding.ActiveChoiceCount==1&&binding.ActiveRenderer.sharedMaterials.All(m=>m&&m.shader&&m.shader.name.Contains("Universal")),"Low/High material and one hair "+high+" "+item.Id);
      }
      capture.RecordFrames=item.Id.Contains("soft_mullet")||item.Id.Contains("bubble");Mark(item.Id+"_Run_Crouch_Jump");
      drive.Input.Direction=Vector3.forward*.4f;await Delay(.4);drive.Input.Sprint=true;drive.Input.Direction=Vector3.back;await Delay(.4);drive.Input=default;drive.Input.Aim=Vector3.back;
      drive.Input.Crouch=true;await Delay(.4);own.SetHairVisible(false);await Delay(.08);own.SetHairVisible(true);await Delay(.15);Check(own.VisibleHairCount==1,"crouch hide/show "+item.Id);
      drive.Input.Crouch=false;await Delay(.2);drive.Input.JumpPressed=true;await Delay(.8);drive.Input.Direction=Vector3.forward;drive.Input.DashPressed=true;await Delay(.4);drive.Input=default;drive.Input.Aim=Vector3.back;
      Mark(item.Id+"_Charge_Throw");await Pickup(0);AimStart(false);await AimHold(false,.4f);Check(own.GripActive,"grip preserved "+item.Id);
      var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);
      if(charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds))match.GetComponent<M0dBallState>().RequestThrow(Vector3.forward,kind,seconds);ChargeFlag(false);await Delay(.3);
      Mark(item.Id+"_Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);
      var hit=HitShot(M0dShotKind.Low,false);bool mismatch=false;int samples=0;
      while(!hit.IsCompleted){
       var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);
       if(model!=null&&model.Root&&model.Root.activeInHierarchy){
        var binding=model.Root.GetComponent<M1HairPresentation>();samples++;
        if(!binding||binding.ActiveId!=item.Id||binding.ActiveChoiceCount!=1||(item.HeadLocalMesh&&binding.ActiveRenderer.transform.parent!=binding.Head))mismatch=true;
       }
       await Task.Yield();
      }
      await hit;Check(samples>0&&!mismatch,"ragdoll hair follows replacement skeleton "+item.Id);
      Check(own.HairId==item.Id&&own.VisibleHairCount==1,"body generation/recovery retains local choice "+item.Id);capture.RecordFrames=false;
     }
    }
    File.WriteAllLines("Temp/CharacterGameplay/results.txt",results);
   }finally{
    M1HairPresentation.OverrideId=oldOverride;DodgeDislodge.M6b.M6bGraphics.Instance.SetQuality(quality,false);if(capture)capture.StopCapture();session?.Recovery?.Cancel();
    if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;
   }
  }
 }
}
