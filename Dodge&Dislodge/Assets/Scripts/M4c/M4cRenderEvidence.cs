using System;using System.IO;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;
namespace DodgeDislodge.M4c {
 // Explicit development probe only. Render the real camera even when the test window is hidden.
 public static class M4cRenderEvidence {
 public static void Save(Camera camera,string path){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
 if(camera==null)throw new InvalidOperationException("Missing M4c evidence camera");
 var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;Texture2D texture=null;
 try{var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
 if(!RenderPipeline.SupportsRenderRequest(camera,request))throw new InvalidOperationException("Installed URP cannot render requested camera");
 RenderPipeline.SubmitRenderRequest(camera,request);RenderTexture.active=target;texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
 }finally{RenderTexture.active=previous;if(texture!=null)UnityEngine.Object.Destroy(texture);RenderTexture.ReleaseTemporary(target);}
#endif
 }
 }
}
