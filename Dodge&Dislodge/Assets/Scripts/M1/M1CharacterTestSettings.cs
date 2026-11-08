using UnityEngine;
namespace DodgeDislodge.M1 {
 public enum M1CharacterChoice:byte {Male=0,Female=1}
 [CreateAssetMenu(menuName="Dodge & Dislodge/Character test selection")]
 public sealed class M1CharacterTestSettings:ScriptableObject {
  [Tooltip("Local choice for a new player. Command line -dd-character male/female overrides this. Replicated by existing player identity.")]
  public M1CharacterChoice LocalCharacter=M1CharacterChoice.Male;
  [Tooltip("Local display only for Main, Lobby and gameplay on this machine; not networked. -dd-hair overrides. Invalid ID falls back to the model default.")]
  public string HairId="hair.default";
 }
}
