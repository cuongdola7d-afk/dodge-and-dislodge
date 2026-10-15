param([string]$ProjectRoot=(Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
public static class M6aArt {
 static Color ink=Color.FromArgb(9,39,70), orange=Color.FromArgb(255,137,46), blue=Color.FromArgb(0,162,228),paper=Color.FromArgb(255,247,228);
 static void Rect(Graphics g,Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void Line(Graphics g,Color c,float width,float x,float y,float xx,float yy){using(var p=new Pen(c,width)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,xx,yy);}}
 static void Ellipse(Graphics g,Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,w,h);}
 static void Round(Graphics g,Color c,float x,float y,float w,float h,float r, bool border=false){
 using(var path=new GraphicsPath()){path.AddArc(x,y,r*2,r*2,180,90);path.AddArc(x+w-r*2,y,r*2,r*2,270,90);path.AddArc(x+w-r*2,y+h-r*2,r*2,r*2,0,90);path.AddArc(x,y+h-r*2,r*2,r*2,90,90);path.CloseFigure();using(var b=new SolidBrush(c))g.FillPath(b,path);if(border)using(var p=new Pen(ink,5))g.DrawPath(p,path);}
 }
 static void Save(string dir,string name,int w,int h,Action<Graphics> draw){
 using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Transparent);draw(g);b.Save(Path.Combine(dir,name+".png"),ImageFormat.Png);}
 }
 public static void Make(string dir){
 Directory.CreateDirectory(dir);
 for(int n=0;n<2;n++){int day=n;Save(dir,n==0?"court-day":"court-evening",1920,1080,g=>{
 using(var brush=new LinearGradientBrush(new Point(0,0),new Point(0,1080),day==0?Color.FromArgb(239,225,201):Color.FromArgb(207,221,231),day==0?Color.FromArgb(251,205,139):Color.FromArgb(247,224,172)))g.FillRectangle(brush,0,0,1920,1080);
 foreach(int x in new[]{100,510,1020,1530}){Round(g,Color.FromArgb(211,170,118),x,30,255,425,18);Rect(g,Color.FromArgb(235,245,234),x+18,48,219,385);foreach(int y in new[]{125,245,355})Line(g,Color.FromArgb(211,170,118),10,x+18,y,x+237,y);Line(g,Color.FromArgb(211,170,118),10,x+127,48,x+127,433);}
 Rect(g,Color.FromArgb(135,155,170),0,500,1920,200);
 foreach(int y in new[]{535,582,640}){Line(g,Color.FromArgb(83,115,144),12,0,y,1920,y);for(int x=40;x<1900;x+=72)Ellipse(g,(x/72+day)%2==0?orange:blue,x,y-18,24,24);}
 Rect(g,paper,0,700,1920,10);
 for(int y=735;y<1080;y+=50)Line(g,Color.FromArgb(226,180,122),2,0,y,1920,y);
 for(int x=-1800;x<3600;x+=240)Line(g,Color.FromArgb(226,180,122),2,960,704,x,1080);
 using(var p=new Pen(paper,7)){g.DrawPolygon(p,new[]{new Point(700,810),new Point(1220,810),new Point(1560,1030),new Point(300,1030)});g.DrawEllipse(p,778,815,364,200);}Line(g,paper,6,960,810,960,1030);
 });}
 foreach(bool left in new[]{true,false})Save(dir,left?"player-blue":"player-orange",500,700,g=>{
 Color c=left?blue:orange;Ellipse(g,Color.FromArgb(30,9,39,70),68,617,360,49);
 Round(g,c,149,429,57,201,25,true);Round(g,c,283,429,57,201,25,true);
 Ellipse(g,ink,107,596,121,47);Ellipse(g,c,111,600,113,39);Ellipse(g,ink,268,596,113,47);Ellipse(g,c,272,600,105,39);
 Round(g,c,112,239,277,239,92,true);Round(g,c,60,266,76,178,35,true);Round(g,c,362,266,73,178,35,true);
 Round(g,Color.FromArgb(255,206,157),134,96,235,191,78,true);Round(g,left?orange:blue,137,89,230,44,17);
 Ellipse(g,ink,193,172,22,41);Ellipse(g,ink,286,172,22,41);using(var p=new Pen(ink,6))g.DrawArc(p,220,213,69,38,0,180);
 Round(g,ink,116,402,270,78,20);
 });
 Save(dir,"ball",160,160,g=>{Ellipse(g,ink,12,12,136,136);Ellipse(g,orange,18,18,124,124);using(var p=new Pen(Color.FromArgb(214,87,29),5)){g.DrawArc(p,30,14,101,132,78,203);g.DrawArc(p,14,30,132,105,170,180);}Ellipse(g,Color.FromArgb(255,184,75),32,28,33,19);});
 Save(dir,"settings",160,160,g=>{var pts=new PointF[48];for(int i=0;i<48;i++){double a=i*Math.PI/24;float r=i%6>=1&&i%6<=4?67:52;pts[i]=new PointF(80+(float)Math.Cos(a)*r,80+(float)Math.Sin(a)*r);}using(var b=new SolidBrush(ink))g.FillPolygon(b,pts);Ellipse(g,paper,52,52,56,56);});
 Save(dir,"info",160,160,g=>{Ellipse(g,ink,62,12,36,36);Round(g,ink,66,62,30,84,12);});
 Save(dir,"code",160,160,g=>{Round(g,orange,10,31,140,97,17,true);Round(g,paper,23,47,114,63,10);foreach(int x in new[]{39,70,101})Round(g,ink,x,72,20,11,5);});
 Save(dir,"copy",160,160,g=>{Round(g,ink,24,35,78,104,9);Round(g,paper,32,43,62,88,5);Round(g,ink,53,17,82,101,9);Round(g,paper,61,25,66,85,5);});
 Save(dir,"triangle",160,160,g=>{using(var b=new SolidBrush(orange))g.FillPolygon(b,new[]{new Point(28,16),new Point(146,80),new Point(28,144)});});
 Save(dir,"connector",380,570,g=>{using(var p=new Pen(orange,8)){p.StartCap=p.EndCap=LineCap.Round;g.DrawBezier(p,195,3,5,125,90,194,215,275);g.DrawBezier(p,215,275,288,340,134,510,18,566);}});
 }
}
"@
[M6aArt]::Make((Join-Path $ProjectRoot 'Assets\M6a\Art'))
Write-Output 'Generated separate temporary M6a art assets.'
