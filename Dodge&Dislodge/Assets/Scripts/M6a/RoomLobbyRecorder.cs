#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.UIElements;
namespace DodgeDislodge.Editor
{
    // Evidence only: reads the normal runtime panel after FinishFrameRendering.
    public sealed class RoomLobbyRecorder:MonoBehaviour
    {
        public PanelSettings Panel;
        public RenderTexture Ui;
        public Camera Camera;
        public string Folder;
        public bool Record;
        public Action FrameAudit;
        RenderTexture world,previous;
        Texture2D read,scene;
        StreamWriter timeline;
        double next;
        int frame;
        static RoomLobbyRecorder current;
        void Start()
        {
            Directory.CreateDirectory(Path.Combine(Folder,"Frames"));timeline=new StreamWriter(Path.Combine(Folder,"timeline.txt"));timeline.AutoFlush=true;
            previous=Camera.targetTexture;world=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);world.Create();Camera.targetTexture=world;Camera.aspect=16f/9;
            current=this;var loop=PlayerLoop.GetCurrentPlayerLoop();Remove(ref loop);Add(ref loop);PlayerLoop.SetPlayerLoop(loop);
        }
        static bool Add(ref PlayerLoopSystem loop)
        {
            if(loop.subSystemList==null)return false;var list=loop.subSystemList.ToList();
            for(int i=0;i<list.Count;i++){if(list[i].type?.Name=="FinishFrameRendering"){list.Insert(i+1,new PlayerLoopSystem{type=typeof(RoomLobbyRecorder),updateDelegate=After});loop.subSystemList=list.ToArray();return true;}var child=list[i];if(Add(ref child)){list[i]=child;loop.subSystemList=list.ToArray();return true;}}return false;
        }
        static void Remove(ref PlayerLoopSystem loop){if(loop.subSystemList==null)return;var list=loop.subSystemList.Where(s=>s.type!=typeof(RoomLobbyRecorder)).ToArray();for(int i=0;i<list.Length;i++)Remove(ref list[i]);loop.subSystemList=list;}
        static void After(){if(current&&current.Record&&Time.realtimeSinceStartupAsDouble>=current.next){current.next=Time.realtimeSinceStartupAsDouble+1.0/24;current.Frame();}}
        void Frame()
        {
            if(!Ui||Ui.width!=1280||Ui.height!=720)return;
            var previousTarget=RenderTexture.active;
            if(!read)read=new Texture2D(1280,720,TextureFormat.RGBA32,false);if(!scene)scene=new Texture2D(1280,720,TextureFormat.RGBA32,false);
            RenderTexture.active=Ui;read.ReadPixels(new Rect(0,0,1280,720),0,0);read.Apply();RenderTexture.active=world;scene.ReadPixels(new Rect(0,0,1280,720),0,0);scene.Apply();
            var ui=read.GetPixels32();var pixels=scene.GetPixels32();for(int i=0;i<pixels.Length;i++){int inv=255-ui[i].a;pixels[i]=new Color32((byte)Mathf.Min(255,ui[i].r+pixels[i].r*inv/255),(byte)Mathf.Min(255,ui[i].g+pixels[i].g*inv/255),(byte)Mathf.Min(255,ui[i].b+pixels[i].b*inv/255),255);}scene.SetPixels32(pixels);scene.Apply();
            string name=(frame++).ToString("D6")+".jpg";File.WriteAllBytes(Path.Combine(Folder,"Frames",name),scene.EncodeToJPG(93));timeline.WriteLine(name+" "+Time.realtimeSinceStartupAsDouble.ToString("R",System.Globalization.CultureInfo.InvariantCulture));RenderTexture.active=previousTarget;FrameAudit?.Invoke();
        }
        public void Snapshot(string path)
        {
            var prev=RenderTexture.active;RenderTexture.active=Ui;var texture=new Texture2D(Ui.width,Ui.height,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,Ui.width,Ui.height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Destroy(texture);RenderTexture.active=prev;
        }
        void OnDestroy(){if(current==this)current=null;var loop=PlayerLoop.GetCurrentPlayerLoop();Remove(ref loop);PlayerLoop.SetPlayerLoop(loop);timeline?.Dispose();if(Camera)Camera.targetTexture=previous;if(world){world.Release();Destroy(world);}if(read)Destroy(read);if(scene)Destroy(scene);}
    }
}

#endif
