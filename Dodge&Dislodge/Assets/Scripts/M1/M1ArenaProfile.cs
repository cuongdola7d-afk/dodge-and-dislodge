using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Arena layout")]
 public sealed class M1ArenaProfile:ScriptableObject {
  [Min(4)] public float Width=28.8f,Depth=18.4f;
  [Tooltip("Presentation/rigidbody wall height. Analytic ball walls remain vertical planes.")]
  public float WallHeight=2.5f;
  public float NorthWallHeight=2.5f,NearWallHeight=.15f;
  public float InitialSpawnFraction=5f/12,RoundSpawnFraction=.5f;
 }
}
