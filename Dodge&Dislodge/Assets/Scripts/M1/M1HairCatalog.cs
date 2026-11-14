using System;
using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Hair catalog")]
 public sealed class M1HairCatalog:ScriptableObject {
  [Serializable] public sealed class Item {
   public string Id; public bool Male=true,Female=true;
   public string DisplayName;
   public bool CharacterSelectable;
   public Texture2D MaleThumbnail,FemaleThumbnail;
   public Mesh HeadLocalMesh; public Material Material;
   public string MaleRenderer,FemaleRenderer;
  }
  public Item[] Items=Array.Empty<Item>();
  public static string Default(byte sex)=>sex==1?"hair.default.female":"hair.default.male";
  public static string ValidId(string id,byte sex){var catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");return catalog?catalog.Selectable(id,sex)?.Id??Default(sex):Default(sex);}
  public Item Selectable(string id,byte sex){
   foreach(var item in Items)if(item.Id==id&&item.CharacterSelectable&&(sex==1?item.Female:item.Male))return item;
   return Resolve("hair.default",sex);
  }
  public Item Resolve(string id,byte sex){
   string fallback=sex==1?"hair.default.female":"hair.default.male";
   if(string.IsNullOrEmpty(id)||id=="hair.default")id=fallback;
   foreach(var item in Items)if(item.Id==id&&(sex==1?item.Female:item.Male))return item;
   foreach(var item in Items)if(item.Id==fallback)return item;
   return null;
  }
 }
}
