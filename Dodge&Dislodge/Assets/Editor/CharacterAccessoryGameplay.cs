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
  public static async Task AccessoryGameplay(){
   M1MaleIntegrationTools.EvidenceOverride=Path.GetFullPath("Temp/AccessoryGameplay");Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);results.Clear();File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"results.txt"),"RUNNING\n");
   try{
    Warmup();await Setup(true);var own=left.GetComponent<M1CharacterVisual>();var remote=reader.GetComponent<M1CharacterVisual>();
    foreach(var v in UnityEngine.Object.FindObjectsByType<M1CharacterVisual>())v.ShowCapsuleWire=false;
    capture.AuditMeshes=false;capture.ReadNormalGameplayFrame=true;capture.Width=1280;capture.Height=720;capture.FastJpeg=true;capture.Side=true;capture.RemoteView=false;capture.RecordFrames=false;
    bool refit=File.Exists("Temp/AccessoryRefit.request");string subset=refit?File.ReadAllText("Temp/AccessoryRefit.request"):"";if(refit)File.Delete("Temp/AccessoryRefit.request");
    foreach(byte sex in new byte[]{0,1})foreach(string style in CharacterAccessoryTools.Ids.Where(s=>!refit||subset.Contains(s))){
     bool belt=style=="champion_belt",cape=style=="short_cape";
     var data=M1AppearanceStore.Load();data.Character=sex;data.SetAccessory(sex,"accessory."+style+".v1");data.SetHair(sex,cape?(sex==0?"hair.soft_mullet.brown.v1":"hair.double_bubble_braids.brown.v1"):sex==0?"hair.default.male":"hair.default.female");data.SetOutfit(sex,belt?"outfit.navy_tracksuit."+(sex==0?"male":"female")+".v1":cape||style=="gold_chain"?"outfit.coral_hoodie."+(sex==0?"male":"female")+".v1":M1OutfitCatalog.Default(sex));M1AppearanceStore.Save(data,out _);
     left.GetComponent<M0aCapsule>().SetCharacterChoice(sex);await Wait(()=>own.PresentedCharacter==sex&&remote.PresentedCharacter==sex,"accessory character replicated");
     Seed(left,0,new Vector3(-4,0,0));Seed(right,1,new Vector3(4,0,4));drive.Input=default;opponent.Input=default;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.25);
     var binding=own.Character.GetComponent<M1AccessoryPresentation>();Check(binding&&binding.ActiveId==data.AccessoryFor(sex)&&binding.VisibleCount==1,"owner single accessory "+style+" / "+sex);await Wait(()=>remote.RequestedAccessoryId==data.AccessoryFor(sex),"accessory id replicated "+style+" / "+sex);await Delay(.1);var remoteBinding=remote.Character.GetComponent<M1AccessoryPresentation>();Check(remoteBinding&&remoteBinding.ActiveId==data.AccessoryFor(sex)&&remoteBinding.VisibleCount==1,"remote shows owner applied accessory "+style+" / "+sex);Check(remoteBinding.Visual.bones.All(b=>b.IsChildOf(remote.Character.transform)),"remote accessory on remote skeleton");Check(binding.Visual.bones.All(b=>b.IsChildOf(own.Character.transform)),"accessory correct current skeleton");
     capture.Side=!(belt||cape);capture.EvidenceSideYaw=cape?45:0;capture.RecordFrames=true;Mark("Accessory_"+style+"_"+sex+"_Run_Crouch");await Delay(.3);drive.Input.Direction=Vector3.forward;drive.Input.Sprint=true;await Delay(.8);drive.Input=default;drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);drive.Input.Crouch=true;await Delay(.8);drive.Input.Crouch=false;await Delay(.35);
     capture.Side=true;Mark("Accessory_"+style+"_"+sex+"_Hold_Throw");Seed(right,1,new Vector3(4,0,4));await Pickup(0);drive.Input.Aim=Vector3.right;left.SetAcceptedChargeFacing(Vector3.right);await Delay(.2);AimStart(false);await AimHold(false,.45f);Check(own.GripActive,"accessory preserves grip");
     var charge=DodgeDislodge.M2.M2Prototype.Instance.Charge;float full=DodgeDislodge.M4b.M4bRules.ChargeSeconds(match.Snapshot,0);bool fired=charge.Update(false,false,false,false,false,true,left.Snapshot.CanThrow,false,true,match.Snapshot.Ball.ResetGeneration,0,full,out var kind,out float seconds);Check(fired,"accessory release accepted");ulong shot=match.Snapshot.Ball.ShotId;left.SetAcceptedChargeFacing(Vector3.right);match.GetComponent<M0dBallState>().RequestThrow(Vector3.right,kind,seconds);ChargeFlag(false);await Wait(()=>match.Snapshot.Ball.ShotId>shot,"actual accessory throw");await Delay(.7);
     Mark("Accessory_"+style+"_"+sex+"_Ragdoll_Recovery");match.TryDebug(M0bDebugOperation.Hp,0,3);var hit=HitShot(M0dShotKind.Low,false);bool bad=false;int samples=0;
     while(!hit.IsCompleted){var model=match.GetComponent<DodgeDislodge.M3.M3State>().Model(0);if(model!=null&&model.Root&&model.Root.activeInHierarchy){var acc=model.Root.GetComponent<M1AccessoryPresentation>();samples++;if(!acc||acc.ActiveId!=data.AccessoryFor(sex)||acc.VisibleCount!=1||acc.Visual.bones.Any(b=>!b.IsChildOf(model.Root.transform)))bad=true;}await Task.Yield();}
     await hit;await Delay(.35);Check(samples>0&&!bad,"ragdoll replacement accessory attached");Check(own.Character.GetComponent<M1AccessoryPresentation>().ActiveId==data.AccessoryFor(sex),"recovery retains accessory");capture.RecordFrames=false;
    }
    File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"results.txt"),results);
   }finally{if(capture)capture.StopCapture();session?.Recovery?.Cancel();if(client)await M0aNetworkShutdown.StopAsync(client,null);if(host)await M0aNetworkShutdown.StopAsync(host,null);M1MaleIntegrationTools.EvidenceOverride=null;}
  }
 }
}
