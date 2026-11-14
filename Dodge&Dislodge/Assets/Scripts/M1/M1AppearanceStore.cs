using System;
using UnityEngine;
using DodgeDislodge.M0a;
namespace DodgeDislodge.M1 {
 // Draft stays local. Only applied sex/hair/outfit/accessory are published by player identity.
 public static class M1AppearanceStore {
  public const string Key="dd.appearance.v1";
  [Serializable] public sealed class Data {
   public int Version=1; public byte Character;
   public string MaleHair="hair.default.male",FemaleHair="hair.default.female";
   public string MaleOutfit="outfit.default.male",FemaleOutfit="outfit.default.female";
   public string Accessory="accessory.none";
   public string MaleAccessory="accessory.none",FemaleAccessory="accessory.none";
   public string AccessoryFor(byte sex)=>sex==1?FemaleAccessory:MaleAccessory;
   public void SetAccessory(byte sex,string id){if(sex==1)FemaleAccessory=id;else MaleAccessory=id;}
   public Data Copy()=>(Data)MemberwiseClone();
   public string Outfit(byte sex)=>sex==1?FemaleOutfit:MaleOutfit;
   public void SetOutfit(byte sex,string id){if(sex==1)FemaleOutfit=id;else MaleOutfit=id;}
   public string Hair(byte sex)=>sex==1?FemaleHair:MaleHair;
   public void SetHair(byte sex,string id){if(sex==1)FemaleHair=id;else MaleHair=id;}
   public bool Same(Data b)=>b!=null&&Character==b.Character&&MaleHair==b.MaleHair&&FemaleHair==b.FemaleHair&&MaleOutfit==b.MaleOutfit&&FemaleOutfit==b.FemaleOutfit&&MaleAccessory==b.MaleAccessory&&FemaleAccessory==b.FemaleAccessory;
  }
  static Data saved; static string characterArgument; public static int Revision{get;private set;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){saved=null;characterArgument=null;Revision=0;}
  public static Data Validate(Data data){
   var result=(data??new Data()).Copy();result.Version=1;result.Character=result.Character==1?(byte)1:(byte)0;
   var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
   result.MaleHair=catalog?catalog.Selectable(result.MaleHair,0)?.Id:"hair.default.male";
   result.FemaleHair=catalog?catalog.Selectable(result.FemaleHair,1)?.Id:"hair.default.female";
   var outfits=Resources.Load<M1OutfitCatalog>("OutfitCatalog");
   result.MaleOutfit=outfits?outfits.Resolve(result.MaleOutfit,0)?.Id:M1OutfitCatalog.Default(0);result.FemaleOutfit=outfits?outfits.Resolve(result.FemaleOutfit,1)?.Id:M1OutfitCatalog.Default(1);
   var accessories=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");result.MaleAccessory=accessories?accessories.Resolve(result.MaleAccessory,0)?.Id:M1AccessoryCatalog.None;result.FemaleAccessory=accessories?accessories.Resolve(result.FemaleAccessory,1)?.Id:M1AccessoryCatalog.None;
   result.Accessory=M1AccessoryCatalog.None;return result;
  }
  public static Data Load(){
   if(saved==null){
    var defaults=Resources.Load<M1CharacterTestSettings>("CharacterTestSettings");var data=new Data{Character=defaults?(byte)defaults.LocalCharacter:(byte)0};
    try{if(PlayerPrefs.HasKey(Key))data=JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key))??data;}catch(Exception e){Debug.LogWarning("[Appearance] Invalid local preference; using defaults. "+e.GetType().Name);}
    saved=Validate(data);
   }return saved.Copy();
  }
  public static byte EffectiveCharacter {
   get {if(characterArgument==null)characterArgument=M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-character","");if(saved==null)Load();return string.IsNullOrEmpty(characterArgument)?saved.Character:string.Equals(characterArgument,"female",StringComparison.OrdinalIgnoreCase)?(byte)1:(byte)0;}
  }
  public static string SavedOutfit(byte sex){if(saved==null)Load();return saved.Outfit(sex);}
  public static string SavedHair(byte sex){if(saved==null)Load();return saved.Hair(sex);}
  public static string SavedAccessory(byte sex){if(saved==null)Load();return saved.AccessoryFor(sex);}
  public static bool Save(Data draft,out string error){
   string old=PlayerPrefs.GetString(Key,"");bool existed=PlayerPrefs.HasKey(Key);
   try{var valid=Validate(draft);string json=JsonUtility.ToJson(valid);PlayerPrefs.SetString(Key,json);PlayerPrefs.Save();
    if(PlayerPrefs.GetString(Key)!=json)throw new InvalidOperationException("Preference readback mismatch");
    saved=valid;M1HairPresentation.OverrideId=M1HairPresentation.DebugOverrideId=null;Revision++;error="";return true;
   }catch(Exception e){if(existed)PlayerPrefs.SetString(Key,old);else PlayerPrefs.DeleteKey(Key);error="Could not save. Please try again.";Debug.LogError("[Appearance] Save failed: "+e.Message);return false;}
  }
  public static void Reload(){saved=null;}
 }
}
