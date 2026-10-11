using UnityEngine;
namespace DodgeDislodge.M2 {
 [CreateAssetMenu(menuName="Dodge Dislodge/M2 ball loop")]
 public sealed class M2BallSettings:ScriptableObject {
  [Min(.1f)] public float PickupRange=1.2f;
  [Min(.01f)] public float ChargeSeconds=1;
  [Min(.1f)] public float MinimumSpeed=12,MaximumSpeed=22;
  [Min(.1f)] public float ControlSeconds=30,OutsideSeconds=1;
  [Tooltip("Gameplay seconds available to the receiver while the Free ball is pickup-ready.")]
  [Min(.1f)] public float PickupSeconds=15;
  [Min(.1f)] public float SpawnDistance=4,WarningSeconds=10;
  [Tooltip("Free ball on the wrong side sleeps on the floor below this speed (m/s).")]
  [Min(.001f)] public float RetrievalStopSpeed=.1f;
  [Tooltip("Continuous stationary gameplay seconds before wrong-side retrieval.")]
  [Min(.01f)] public float RetrievalWaitSeconds=2;
 }
}