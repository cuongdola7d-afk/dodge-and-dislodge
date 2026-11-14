#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6b {
 // Real camera and real runtime UI readback after rendering, independent of window occlusion.
 public sealed class SessionFlowCapture:MonoBehaviour {
  static SessionFlowCapture current;Camera camera;PanelSettings panel;RenderTexture world,ui,oldCamera,oldUi;Texture2D read,scene;StreamWriter timeline;string folder;double next;int frame;bool oldClear;Color oldClearValue;GameObject display;
  public void Begin(PanelSettings panel,Camera camera,string folder,StreamWriter timeline){
   this.panel=panel;this.camera=camera;this.folder=folder;this.timeline=timeline;oldCamera=camera.targetTexture;oldUi=panel.targetTexture;oldClear=panel.clearColor;oldClearValue=panel.colorClearValue;panel.clearColor=true;panel.colorClearValue=Color.clear;
   world=new RenderTexture(1280,720,24);world.Create();ui=new RenderTexture(1280,720,24);ui.Create();camera.targetTexture=world;camera.aspect=16f/9;panel.targetTexture=ui;
   read=new Texture2D(1280,720,TextureFormat.RGBA32,false);scene=new Texture2D(1280,720,TextureFormat.RGBA32,false);
   display=new GameObject("Capture display only / no input",typeof(RectTransform),typeof(Canvas));var canvas=display.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
   var image=new GameObject("Captured pixels",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));image.transform.SetParent(display.transform,false);var rect=image.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;var graphic=image.GetComponent<UnityEngine.UI.RawImage>();graphic.texture=scene;graphic.raycastTarget=false;
   current=this;var loop=PlayerLoop.GetCurrentPlayerLoop();Remove(ref loop);Add(ref loop);PlayerLoop.SetPlayerLoop(loop);
  }
  static bool Add(ref PlayerLoopSystem loop){if(loop.subSystemList==null)return false;var list=loop.subSystemList.ToList();for(int i=0;i<list.Count;i++){if(list[i].type?.Name=="FinishFrameRendering"){list.Insert(i+1,new PlayerLoopSystem{type=typeof(SessionFlowCapture),updateDelegate=After});loop.subSystemList=list.ToArray();return true;}var child=list[i];if(Add(ref child)){list[i]=child;loop.subSystemList=list.ToArray();return true;}}return false;}
  static void Remove(ref PlayerLoopSystem loop){if(loop.subSystemList==null)return;var list=loop.subSystemList.Where(s=>s.type!=typeof(SessionFlowCapture)).ToArray();for(int i=0;i<list.Length;i++)Remove(ref list[i]);loop.subSystemList=list;}
  static void After(){if(current&&Time.realtimeSinceStartupAsDouble>=current.next){current.next=Time.realtimeSinceStartupAsDouble+.1;current.Frame();}}
  void Frame(){
   if(!ui||!world)return;
   // Occluded standalone windows can skip automatic camera submission. Render the
   // same live camera/scene explicitly; never sample animation or alter visibility.
   RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=world});
   var prev=RenderTexture.active;RenderTexture.active=ui;read.ReadPixels(new Rect(0,0,1280,720),0,0);read.Apply();RenderTexture.active=world;scene.ReadPixels(new Rect(0,0,1280,720),0,0);scene.Apply();
   var overlay=read.GetPixels32();var pixels=scene.GetPixels32();for(int i=0;i<pixels.Length;i++){int inv=255-overlay[i].a;pixels[i]=new Color32((byte)Mathf.Min(255,overlay[i].r+pixels[i].r*inv/255),(byte)Mathf.Min(255,overlay[i].g+pixels[i].g*inv/255),(byte)Mathf.Min(255,overlay[i].b+pixels[i].b*inv/255),255);}scene.SetPixels32(pixels);scene.Apply();RenderTexture.active=prev;
   string name=(frame++).ToString("D6")+".jpg";File.WriteAllBytes(Path.Combine(folder,"Frames",name),scene.EncodeToJPG(90));timeline.WriteLine(name+" "+DateTime.UtcNow.ToString("O"));
  }
  public void Stop(){if(current!=this)return;current=null;var loop=PlayerLoop.GetCurrentPlayerLoop();Remove(ref loop);PlayerLoop.SetPlayerLoop(loop);if(camera)camera.targetTexture=oldCamera;if(panel){panel.targetTexture=oldUi;panel.clearColor=oldClear;panel.colorClearValue=oldClearValue;}if(display)Destroy(display);if(world){world.Release();Destroy(world);}if(ui){ui.Release();Destroy(ui);}if(read)Destroy(read);if(scene)Destroy(scene);}
  void OnDestroy()=>Stop();
 }
}
#endif
