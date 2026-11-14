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
  public Item Resolve(string id,byte sex){
   foreach(var item in Items)if(item.Character==sex&&item.Id==id)return item;
   foreach(var item in Items)if(item.Character==sex&&item.Id==None)return item;
   return null;
  }
 }
}
