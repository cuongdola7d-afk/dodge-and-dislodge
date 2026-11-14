using System;
using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Accessory catalog")]
 public sealed class M1AccessoryCatalog:ScriptableObject {
  public const string None="accessory.none";
  [Serializable] public sealed class Item {
   public string Id,DisplayName;public byte Character;public Mesh Mesh;public string[] Bones=Array.Empty<string>();
   public Material[] Materials=Array.Empty<Material>();public Texture2D Thumbnail;
  }
  public Item[] Items=Array.Empty<Item>();
  static M1AccessoryCatalog cached;
  // Identity/network validation. Missing, unknown or wrong-sex IDs (and a missing catalog) resolve to None.
  public static string ValidId(string id,byte sex){if(!cached)cached=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");return cached?cached.Resolve(id,sex)?.Id??None:None;}
  public Item Resolve(string id,byte sex){
   foreach(var item in Items)if(item.Character==sex&&item.Id==id)return item;
   foreach(var item in Items)if(item.Character==sex&&item.Id==None)return item;
   return null;
  }
 }
}
