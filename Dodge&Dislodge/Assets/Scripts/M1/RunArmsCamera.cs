#if UNITY_EDITOR
using UnityEngine;
namespace DodgeDislodge.M1 {
 [DefaultExecutionOrder(1200)] public sealed class RunArmsCamera:MonoBehaviour {
  public M1GameplayTrialCapture Capture;public bool Front,Back;
  void LateUpdate(){if(!Capture||!Capture.Owner)return;var feet=Capture.Owner.PresentationFeet;var q=Quaternion.LookRotation(Capture.Owner.PresentationSnapshot.Aim);var offset=q*(Front?new Vector3(0,.2f,2):Back?new Vector3(0,.2f,-2):new Vector3(2,.2f,0));var focus=feet+Vector3.up;Capture.SideCamera.orthographicSize=1.65f;Capture.SideCamera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));}
 }
}
#endif
