using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace DodgeDislodge.Editor
{
    public static class PlayUiTools
    {
        // Separate antialiased icon assets, generated from editable shape definitions.
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Resources/PlayUI");
            Icon("CreateRoom",(p)=>{
                var c=new Color(0,0,0,0);var q=(p-new Vector2(.43f,.53f))/.34f;float r=q.magnitude;
                if(r<1.04f)c=Ink;
                if(r<.97f){float light=Mathf.Clamp01(.72f+.22f*(-q.x+q.y));c=new Color(.85f,.13f,.20f)*light;c.a=1;
                    if(Mathf.Abs(q.x+.23f*Mathf.Sin(q.y*2.6f))<.065f||Mathf.Abs(q.y-.35f*q.x*q.x)<.045f)c=new Color(1,.94f,.76f);}
                float badge=(p-new Vector2(.74f,.29f)).magnitude;
                if(badge<.215f)c=Ink;if(badge<.19f)c=new Color(.04f,.66f,.90f);
                var b=p-new Vector2(.74f,.29f);if((Mathf.Abs(b.x)<.032f&&Mathf.Abs(b.y)<.115f)||(Mathf.Abs(b.y)<.032f&&Mathf.Abs(b.x)<.115f))c=new Color(1,.99f,.93f);
                return c;
            });
            Icon("JoinRoom",p=>{
                var c=Color.clear;var q=p-new Vector2(.5f,.5f);q=new Vector2(q.x*.988f-q.y*.156f,q.x*.156f+q.y*.988f);
                float d=Rounded(q,new Vector2(.37f,.235f),.055f);
                if(d<.012f)c=Ink;
                if(d<-.012f)c=Color.Lerp(new Color(1,.62f,.19f),new Color(1,.90f,.56f),Mathf.Clamp01(q.y*2+ .6f));
                if(Mathf.Abs(q.x+.20f)<.012f&&Mathf.Abs(q.y)<.18f&&Mathf.Repeat(q.y+.2f,.075f)<.04f)c=Ink;
                if((q-new Vector2(-.37f,0)).magnitude<.05f||(q-new Vector2(.37f,0)).magnitude<.05f)c=Color.clear;
                for(int i=0;i<3;i++)if(Rounded(q-new Vector2(-.08f+i*.12f,0),new Vector2(.036f,.065f),.012f)<0)c=Ink;
                return c;
            });
            AssetDatabase.Refresh();Debug.Log("PLAY_UI_ASSETS_READY");
        }
        static Color Ink=>new Color(.035f,.15f,.27f);
        static float Rounded(Vector2 p,Vector2 b,float r){var q=new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y))-b+Vector2.one*r;return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-r;}
        static void Icon(string name,Func<Vector2,Color> sample)
        {
            const int n=256;var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){Color sum=Color.clear;for(int j=0;j<3;j++)for(int i=0;i<3;i++)sum+=sample(new Vector2((x+(i+.5f)/3)/n,(y+(j+.5f)/3)/n));pixels[y*n+x]=sum/9;}
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false);t.SetPixels(pixels);t.Apply();string path="Assets/Resources/PlayUI/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        public static void PrepareAndCheck(){Prepare();PlayUiChecks.Begin();}
    }
}
