using UnityEngine;
namespace DodgeDislodge.M4b {
 [DefaultExecutionOrder(280)] public sealed class M4bGluePreviewLate:MonoBehaviour {
 public M4bPrototype Owner;
 void LateUpdate(){if(Owner)Owner.RefreshGluePreview();}
 }
}
