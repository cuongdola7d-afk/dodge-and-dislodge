using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DodgeDislodge.M4a;
using DodgeDislodge.M6b;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;

namespace DodgeDislodge.Editor
{
    public static partial class M1MaleGameplayChecks
    {
        static Color32[] ReadHudPixels()
        {
            var previous=RenderTexture.active;RenderTexture.active=capture.UiOverlay;
            var image=new Texture2D(capture.Width,capture.Height,TextureFormat.RGBA32,false);
            image.ReadPixels(new Rect(0,0,capture.Width,capture.Height),0,0);image.Apply();
            var pixels=image.GetPixels32();UnityEngine.Object.Destroy(image);RenderTexture.active=previous;return pixels;
        }
        // Diagnostic ink isolates actual glyph pixels while preserving font, text layout and geometry.
        // These frames never enter the delivered video. The normal full-colour raster is also inspected.
        static Rect InkBounds(Color32[] pixels,Rect panel,Rect search,Color ink)
        {
            float sx=capture.Width/panel.width,sy=capture.Height/panel.height;
            int minX=capture.Width,minY=capture.Height,maxX=-1,maxY=-1;
            for(int y=Mathf.Max(0,Mathf.FloorToInt((search.yMin-panel.yMin)*sy));y<Mathf.Min(capture.Height,Mathf.CeilToInt((search.yMax-panel.yMin)*sy));y++)
            for(int x=Mathf.Max(0,Mathf.FloorToInt((search.xMin-panel.xMin)*sx));x<Mathf.Min(capture.Width,Mathf.CeilToInt((search.xMax-panel.xMin)*sx));x++)
            {
                var p=pixels[(capture.Height-1-y)*capture.Width+x];float m=Mathf.Max(p.r,p.g,p.b);
                float error=Mathf.Abs(p.r-ink.r*m)+Mathf.Abs(p.g-ink.g*m)+Mathf.Abs(p.b-ink.b*m);
                if(m<100||error>45)continue;
                minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);
            }
            Check(maxX>=minX&&maxY>=minY,"rendered glyph pixels exist, ink="+ink);
            return new Rect(panel.xMin+minX/sx,panel.yMin+minY/sy,(maxX-minX+1)/sx,(maxY-minY+1)/sy);
        }
        static Rect Expanded(Rect rect,float amount)=>new Rect(rect.x-amount,rect.y-amount,rect.width+amount*2,rect.height+amount*2);
        static async Task HudTextRaster(M6bMatchUi ui,Vector2Int size,bool high)
        {
            var paper=ui.Root.Q("scoreboard").Q(className:"score-paper");var dash=ui.Root.Q(className:"dash");
            var labels=new[]{ui.Root.Q<Label>(className:"game-title"),ui.Root.Q<Label>("left-score"),ui.Root.Q<Label>(className:"score-divider"),ui.Root.Q<Label>("right-score"),ui.Root.Q<Label>("round"),dash.Q<Label>(className:"key"),dash.Q<Label>(className:"small-label"),ui.Root.Q<Label>("dash-time")};
            var inks=new[]{Color.green,Color.red,Color.blue,Color.magenta,Color.cyan,Color.yellow,new Color(.5f,0,1),new Color(1,.5f,0)};
            var oldColours=labels.Select(l=>l.style.color).ToArray();var oldText=labels.Select(l=>l.text).ToArray();
            float Width(Label label,string text)=>label.MeasureTextSize(text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
            var cooldowns=Enumerable.Range(1,Mathf.CeilToInt(left.Settings.DashCooldown*10)).Select(i=>(i*.1f).ToString("F1")+"s");
            string widestCooldown=cooldowns.OrderByDescending(t=>Width(labels[7],t)).First();
            string widestRound=Enumerable.Range(1,M4aRules.MaximumRounds).Select(i=>"ROUND "+i+"/"+M4aRules.MaximumRounds).OrderByDescending(t=>Width(labels[4],t)).First();
            string widestScore=Enumerable.Range(0,M4aRules.WinningScore+1).Select(i=>i.ToString()).OrderByDescending(t=>Width(labels[1],t)).First();
            Set(ui,"nextRefresh",float.PositiveInfinity); // Freeze text refresh only for legal-string diagnostic fixtures.
            try
            {
                labels[1].text=labels[3].text=widestScore;labels[4].text=widestRound;
                for(int i=0;i<labels.Length;i++)labels[i].style.color=inks[i];
                foreach(string value in new[]{"READY",widestCooldown})
                {
                    labels[7].text=value;await Delay(.18);
                    var pixels=ReadHudPixels();var root=ui.Root.worldBound;
                    var bounds=labels.Select((label,i)=>InkBounds(pixels,root,Expanded(i<5?paper.worldBound:dash.worldBound,12),inks[i])).ToArray();
                    float roundGap=paper.worldBound.yMax-paper.resolvedStyle.borderBottomWidth-bounds[4].yMax;
                    float dashGap=dash.worldBound.yMax-dash.resolvedStyle.borderBottomWidth-bounds[7].yMax;
                    Check(roundGap>=6,"ROUND raster bottom gap >=6 UI: "+roundGap+" / "+size+" / "+high);
                    Check(dashGap>=6,"dash "+value+" raster bottom gap >=6 UI: "+dashGap+" / "+size+" / "+high);
                    Check(bounds[0].yMin>=paper.worldBound.yMin+paper.resolvedStyle.borderTopWidth+3,"title raster top padding");
                    Check(bounds[0].yMax+2<=Mathf.Min(bounds[1].yMin,bounds[3].yMin)&&Mathf.Max(bounds[1].yMax,bounds[3].yMax)+2<=bounds[4].yMin,"all three actual glyph rows have clear vertical gaps");
                    for(int i=0;i<labels.Length;i++)
                    {
                        var owner=i<5?paper.worldBound:dash.worldBound;
                        Check(owner.Contains(bounds[i].min)&&owner.Contains(bounds[i].max-Vector2.one*.01f),"whole glyph raster stays within owner "+labels[i].text);
                        var measured=labels[i].MeasureTextSize(labels[i].text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                        var font=labels[i].resolvedStyle.unityFontDefinition.font;
                        string metrics="";
                        if(font&&FontEngine.LoadFontFace(font,Mathf.RoundToInt(labels[i].resolvedStyle.fontSize))==FontEngineError.Success)
                        {var face=FontEngine.GetFaceInfo();metrics=$" asc={face.ascentLine} desc={face.descentLine} line={face.lineHeight} cap={face.capLine}";}
                        File.AppendAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"hud_text_raster.txt"),$"{size} high={high} text={labels[i].text} size={labels[i].resolvedStyle.fontSize} measured={measured} label={labels[i].worldBound} content={labels[i].contentRect} align={labels[i].resolvedStyle.unityTextAlign} marginBottom={labels[i].resolvedStyle.marginBottom} paddingBottom={labels[i].resolvedStyle.paddingBottom} ink={bounds[i]} roundGap={roundGap:F2} dashGap={dashGap:F2}{metrics}\n");
                    }
                    Check(!ui.Root.Q("round-clock").worldBound.Overlaps(paper.worldBound)&&!ui.Root.Q("shrink").worldBound.Overlaps(ui.Root.Q("round-clock").worldBound),"timer and shrink outside score paper");
                    foreach(string slot in new[]{"q","e"})
                    {var icon=ui.Root.Q(slot+"-icon").worldBound;var inventory=ui.Root.Q(className:"inventory").worldBound;Check(inventory.Contains(icon.min)&&inventory.Contains(icon.max-Vector2.one*.1f),"full inventory icon layout "+slot);}
                }
            }
            finally
            {
                for(int i=0;i<labels.Length;i++){labels[i].style.color=oldColours[i];labels[i].text=oldText[i];}
                Set(ui,"nextRefresh",0f);await Delay(.16);
            }
            var rightHeart=ui.Root.Q("right-hp").Children().OfType<UnityEngine.UIElements.Image>().First();
            Check(rightHeart.tintColor==Color.white,"heart Image tint is white, no runtime dark multiplication");
            var style=Resources.Load<M6bHudStyle>("HudStyle");
            var coral=new Texture2D(2,2,TextureFormat.RGBA32,false);coral.LoadImage(File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(style.CoralHeart)));
            var empty=new Texture2D(2,2,TextureFormat.RGBA32,false);empty.LoadImage(File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(style.EmptyHeart)));
            Color32 source=coral.GetPixel(coral.width/2,coral.height/2);var actualPixels=ReadHudPixels();var point=rightHeart.worldBound.center-ui.Root.worldBound.min;
            int px=Mathf.Clamp(Mathf.FloorToInt(point.x/ui.Root.worldBound.width*capture.Width),0,capture.Width-1),py=Mathf.Clamp(Mathf.FloorToInt(point.y/ui.Root.worldBound.height*capture.Height),0,capture.Height-1);
            var actual=actualPixels[(capture.Height-1-py)*capture.Width+px];
            Check(source.r>240&&source.g>75&&source.b>50,"coral heart center has fresh colour without uniform darkening");
            Check(Mathf.Abs(source.r-actual.r)<6&&Mathf.Abs(source.g-actual.g)<6&&Mathf.Abs(source.b-actual.b)<6,"actual UI heart matches texture, independent of scene grading");
            Check(empty.GetPixel(empty.width/2,empty.height/2).a<.01f,"lost heart has an actually transparent center");
            File.AppendAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"hud_text_raster.txt"),$"Coral source={source} actualUI={actual} emptyCenterAlpha={empty.GetPixel(empty.width/2,empty.height/2).a}\n");
            UnityEngine.Object.Destroy(coral);UnityEngine.Object.Destroy(empty);
            File.AppendAllText(Path.Combine(M1MaleIntegrationTools.Evidence,"hud_text_raster.txt"),$"Heart tint={rightHeart.tintColor} opacity={rightHeart.resolvedStyle.opacity} widestCooldown={widestCooldown} widestRound={widestRound}\n");
        }
    }
}
