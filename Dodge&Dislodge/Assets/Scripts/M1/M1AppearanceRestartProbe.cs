#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
namespace DodgeDislodge.M1 {
 // Opt-in QA only: a separate Player process proves persistence across application restarts.
 // No behavior is installed without both explicit command-line arguments.
 public sealed class M1AppearanceRestartProbe:MonoBehaviour {
  string mode,folder;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){
   var args=Environment.GetCommandLineArgs();string mode=DodgeDislodge.M0a.M0aLocalSettings.Argument(args,"-dd-outfit-restart","");
   string folder=DodgeDislodge.M0a.M0aLocalSettings.Argument(args,"-dd-outfit-probe-folder","");
   if((mode!="write"&&mode!="read"&&mode!="restore")||string.IsNullOrEmpty(folder))return;
   var p=new GameObject("Opt-in outfit persistence QA").AddComponent<M1AppearanceRestartProbe>();p.mode=mode;p.folder=Path.GetFullPath(folder);DontDestroyOnLoad(p.gameObject);
  }
  [Serializable] class Backup {public bool existed;public string json;public string maleHair,femaleHair;}
  async void Start(){
   int exit=1;Backup backup=null;Directory.CreateDirectory(folder);string file=Path.Combine(folder,"original-preferences.json");
   try{
    if(mode=="write"){
     if(File.Exists(file))throw new Exception("Preference backup already exists; restore before running again");
     var data=M1AppearanceStore.Load();backup=new Backup{existed=PlayerPrefs.HasKey(M1AppearanceStore.Key),json=PlayerPrefs.GetString(M1AppearanceStore.Key,""),maleHair=data.MaleHair,femaleHair=data.FemaleHair};File.WriteAllText(file,JsonUtility.ToJson(backup));
     data.Character=1;data.MaleOutfit="outfit.coral_hoodie.male.v1";data.FemaleOutfit="outfit.navy_tracksuit.female.v1";
     if(!M1AppearanceStore.Save(data,out var error))throw new Exception(error);
    }else backup=JsonUtility.FromJson<Backup>(File.ReadAllText(file));
    if(mode!="restore"){
     // Wait for the normal scene/Main preview initialization, without driving or replacing it.
     double end=Time.realtimeSinceStartupAsDouble+20;M1OutfitPresentation main=null;
     while(Time.realtimeSinceStartupAsDouble<end){main=FindObjectsByType<M1OutfitPresentation>(FindObjectsSortMode.None).FirstOrDefault(p=>p.ActiveId=="outfit.navy_tracksuit.female.v1"&&p.Shirt&&p.Shirt.gameObject.activeInHierarchy);if(main)break;await Task.Yield();}
     var actual=M1AppearanceStore.Load();
     if(actual.MaleOutfit!="outfit.coral_hoodie.male.v1"||actual.FemaleOutfit!="outfit.navy_tracksuit.female.v1"||actual.MaleHair!=backup.maleHair||actual.FemaleHair!=backup.femaleHair||!main||!main.LowerGarmentHidden)throw new Exception("Persisted appearance/Main mismatch after "+mode);
     File.WriteAllText(Path.Combine(folder,mode+".txt"),"PASS separate Player process "+mode+"; Hoodie male / Tracksuit female; hair unchanged; actual Main shirt visible\n"+JsonUtility.ToJson(actual));
    }
    exit=0;
   }catch(Exception e){File.WriteAllText(Path.Combine(folder,mode+".txt"),"FAIL "+e);Debug.LogException(e);}
   finally{
    if(backup!=null&&(mode!="write"||exit!=0)){
     if(backup.existed)PlayerPrefs.SetString(M1AppearanceStore.Key,backup.json);else PlayerPrefs.DeleteKey(M1AppearanceStore.Key);PlayerPrefs.Save();M1AppearanceStore.Reload();File.Delete(file);
    }
    Application.Quit(exit);
   }
  }
 }
}
#endif
