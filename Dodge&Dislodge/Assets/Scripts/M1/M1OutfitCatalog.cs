using System;
using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Outfit catalog")]
 public sealed class M1OutfitCatalog:ScriptableObject {
  [Serializable] public sealed class Item {
   public string Id,DisplayName; public byte Character;
   public Mesh Mesh; public string[] Bones=Array.Empty<string>();
   public Material[] Materials=Array.Empty<Material>(); public Texture2D Thumbnail;
   public bool ReplacesLowerGarment;
  }
  public Item[] Items=Array.Empty<Item>();
  public static string Default(byte sex)=>sex==1?"outfit.default.female":"outfit.default.male";
  public static string ValidId(string id,byte sex){var catalog=Resources.Load<M1OutfitCatalog>("OutfitCatalog");return catalog?catalog.Resolve(id,sex)?.Id??Default(sex):Default(sex);}
  public Item Resolve(string id,byte sex){
   foreach(var i in Items)if(i.Character==sex&&i.Id==id)return i;
   foreach(var i in Items)if(i.Character==sex&&i.Id==Default(sex))return i;
   return null;
  }
 }
}
