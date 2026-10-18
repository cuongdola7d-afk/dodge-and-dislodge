using System;
using System.IO;
using System.Collections.Generic;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace DodgeDislodge.Editor {
 public static class CameraControlsChecks {
  public static void Run(){
   var log=new List<string>();void Check(bool ok,string msg){if(!ok)throw new Exception(msg);log.Add("PASS "+msg);}
   var go=new GameObject("camera geometry checks");var cam=go.AddComponent<Camera>();
   try{
    foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768),new Vector2Int(1280,800),new Vector2Int(1024,768)}){
     var rt=new RenderTexture(size.x,size.y,24);cam.targetTexture=rt;
     M1CameraControls.FrameBroadcast(cam,(float)size.x/size.y,12,8,4.2f,35,48,.8f);
     foreach(float x in new[]{-12f,12})foreach(float z in new[]{-8f,8})foreach(float y in new[]{0f,4.2f}){
      var v=cam.WorldToViewportPoint(new Vector3(x,y,z));Check(v.z>0&&v.x>.035f&&v.x<.965f&&v.y>.08f&&v.y<.92f,"court/action envelope "+size+" "+new Vector3(x,y,z));
     }
     foreach(var point in new[]{new Vector3(-11.9f,0,-7.9f),new Vector3(11.9f,0,7.9f),new Vector3(11.9f,0,-7.9f),new Vector3(-11.9f,0,7.9f),Vector3.zero}){
      Vector3 feet=new Vector3(-4,0,0);var pixel=cam.WorldToScreenPoint(point);
      Check(M1CameraControls.FloorAim(cam,pixel,feet,12,8,out var a)&&Vector3.Dot(a,(point-feet).normalized)>.9999f,"floor ray "+size+point);
     }
     log.Add("CAMERA "+size+" position="+cam.transform.position+" pitch=35 FOV=48");cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);
    }
    foreach(float yaw in new[]{0f,45,90,180}){
     var rotation=Quaternion.Euler(35,yaw,0);var w=M1CameraControls.WorldMove(Vector2.up,rotation);var d=M1CameraControls.WorldMove(Vector2.right,rotation);
     Check(Mathf.Abs(w.y)<1e-6&&Mathf.Abs(Vector3.Dot(w,d))<1e-5&&Mathf.Abs(M1CameraControls.WorldMove(Vector2.one,rotation).magnitude-1)<1e-5,"camera planar orthonormal input "+yaw);
    }
    Check(M1CameraControls.Facing(Vector3.right,Vector3.zero,false,false)==Vector3.right,"idle retains facing without mouse");
    Check(M1CameraControls.Facing(Vector3.right,Vector3.back,false,false)==Vector3.back,"movement facing");
    Check(M1CameraControls.Facing(Vector3.right,Vector3.back,true,false)==Vector3.right,"charge decouples facing from movement");
    Check(M1CameraControls.Facing(Vector3.right,Vector3.back,false,true)==Vector3.right,"ongoing special action retains facing");
    log.Add("Input binding reviewed in runtime source: C edge, no Alt binding. Physical key input remains untested.");
    var charge=new M2ChargeState();
    Check(!charge.Update(true,false,true,false,false,true,false,false,true,1,0,1,out _,out _)&&!charge.Active,"rejected charge cannot enable mouse facing");
    charge.Update(false,false,false,false,false,true,true,false,true,1,0,1,out _,out _);
    charge.Update(true,false,true,false,false,true,true,false,true,1,0,1,out _,out _);Check(charge.Active,"valid charge accepted");
    Check(charge.Update(false,false,false,false,false,true,true,false,true,1,.1f,1,out _,out _),"release allowed before movement-facing restore");
    M1CrouchRegressionChecks.Run();M2RegressionChecks.Run();HighFlightChecks.Run();
    Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);File.WriteAllLines(Path.Combine(M1MaleIntegrationTools.Evidence,"camera_controls_checks.txt"),log);
    Debug.Log("CAMERA_CONTROLS_CHECKS_PASS");
   } finally {UnityEngine.Object.DestroyImmediate(go);}
  }
 }
}
