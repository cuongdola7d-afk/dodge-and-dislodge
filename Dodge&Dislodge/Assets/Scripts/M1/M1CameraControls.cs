using UnityEngine;
using UnityEngine.InputSystem;
namespace DodgeDislodge.M1 {
 public static class M1CameraControls {
  public static bool DashPressed(Keyboard k)=>k?.cKey.wasPressedThisFrame==true;
  public static Vector3 WorldMove(Vector2 input,Quaternion cameraRotation){
   Vector3 forward=cameraRotation*Vector3.forward;forward.y=0;
   if(forward.sqrMagnitude<.0001f){forward=cameraRotation*Vector3.up;forward.y=0;}
   forward.Normalize();Vector3 right=Vector3.Cross(Vector3.up,forward);
   return Vector3.ClampMagnitude(right*input.x+forward*input.y,1);
  }
  public static Vector3 Facing(Vector3 previous,Vector3 move,bool charging,bool special){
   move.y=0;return !charging&&!special&&move.sqrMagnitude>.001f?move.normalized:previous;
  }
  public static bool FloorAim(Camera camera,Vector2 pixel,Vector3 feet,float width,float depth,out Vector3 aim){
   aim=default;if(!camera||!camera.pixelRect.Contains(pixel))return false;
   if(!new Plane(Vector3.up,Vector3.zero).Raycast(camera.ScreenPointToRay(pixel),out float distance))return false;
   Vector3 point=camera.ScreenPointToRay(pixel).GetPoint(distance);
   if(Mathf.Abs(point.x)>width+.001f||Mathf.Abs(point.z)>depth+.001f)return false;
   aim=point-feet;aim.y=0;if(aim.sqrMagnitude<.01f)return false;aim.Normalize();return true;
  }
  // Fit the complete court plus a vertical action envelope, independent of any player.
  public static void FrameBroadcast(Camera camera,float aspect,float width,float depth,float height,float pitch,float fov,float margin,float horizontalFill=.92f,float verticalFill=.80f,float targetHeight=-1){
   var rotation=Quaternion.Euler(pitch,0,0);var center=new Vector3(0,targetHeight>=0?targetHeight:height*.5f,0);
   float tan=Mathf.Tan(fov*.5f*Mathf.Deg2Rad),distance=1;
   foreach(float x in new[]{-width-margin,width+margin})foreach(float z in new[]{-depth-margin,depth+margin})foreach(float y in new[]{0f,height}){
    Vector3 q=Quaternion.Inverse(rotation)*(new Vector3(x,y,z)-center);
    distance=Mathf.Max(distance,Mathf.Abs(q.x)/(tan*Mathf.Max(.1f,aspect)*Mathf.Clamp(horizontalFill,.5f,.99f))-q.z,Mathf.Abs(q.y)/(tan*Mathf.Clamp(verticalFill,.5f,.99f))-q.z);
   }
   camera.rect=new Rect(0,0,1,1);camera.orthographic=false;camera.aspect=aspect;camera.fieldOfView=fov;
   camera.transform.SetPositionAndRotation(center-rotation*Vector3.forward*distance,rotation);
  }
 }
}
