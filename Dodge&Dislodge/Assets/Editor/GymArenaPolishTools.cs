using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DodgeDislodge.M1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DodgeDislodge.Editor {
 // Rebuild only the cosmetic room and the shared size profile; no ball/movement tuning.
 public static class GymArenaPolishTools {
  const string Folder=GymArenaTools.Folder+"/Revision_v003";
  static GameObject room;static readonly List<MeshFilter> pieces=new List<MeshFilter>();
  static Material Mat(string name,Color color,float smooth=.25f){
   string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
   m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;
  }
  static GameObject Primitive(string name,PrimitiveType type,Vector3 pos,Vector3 size,Material material,bool batch=true){
   var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(room.transform,false);g.transform.localPosition=pos;g.transform.localScale=size;
   UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=material;if(batch)pieces.Add(g.GetComponent<MeshFilter>());return g;
  }
  static GameObject Box(string n,Vector3 p,Vector3 s,Material m,bool batch=true)=>Primitive(n,PrimitiveType.Cube,p,s,m,batch);
  static void Strip(string name,List<Vector3> points,float width,Material material){
   var verts=new List<Vector3>();var tris=new List<int>();
   for(int i=0;i<points.Count-1;i++){
    var tangent=(points[i+1]-points[i]).normalized;var cross=Vector3.Cross(Vector3.up,tangent)*width*.5f;int k=verts.Count;
    verts.Add(points[i]-cross);verts.Add(points[i]+cross);verts.Add(points[i+1]-cross);verts.Add(points[i+1]+cross);
    tris.AddRange(new[]{k,k+2,k+1,k+2,k+3,k+1});
   }
   var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();MeshObject(name,mesh,material,true);
  }
  static GameObject MeshObject(string name,Mesh mesh,Material material,bool batch){
   var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(room.transform,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=material;if(batch)pieces.Add(g.GetComponent<MeshFilter>());return g;
  }
  static void Arc(string name,float cx,float cz,float radius,float start,float end,Material material,float y=.003f){
   var pts=new List<Vector3>();for(int i=0;i<=64;i++){float a=Mathf.Lerp(start,end,i/64f)*Mathf.Deg2Rad;pts.Add(new Vector3(cx+Mathf.Cos(a)*radius,y,cz+Mathf.Sin(a)*radius));}Strip(name,pts,.15f,material);
  }
  static void Line(string name,Vector3 a,Vector3 b,float width,Material m)=>Strip(name,new List<Vector3>{a,b},width,m);
  static void SaveMesh(Mesh mesh,string name){
   string p=Folder+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);
   if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.tangents=mesh.tangents;old.uv=mesh.uv;old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetIndices(mesh.GetIndices(i),mesh.GetTopology(i),i);old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);}
   else AssetDatabase.CreateAsset(mesh,p);
  }
  static Texture2D Texture(string name,int width,int height,Func<int,int,Color> pixel,bool normal=false){
   var t=new Texture2D(width,height,TextureFormat.RGBA32,true);var colors=new Color[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++)colors[y*width+x]=pixel(x,y);t.SetPixels(colors);t.Apply();string path=Folder+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.wrapMode=TextureWrapMode.Repeat;imp.anisoLevel=8;imp.maxTextureSize=2048;if(normal){imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;}imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  }
  static Material BuildWood(){
   const int size=1024;var albedo=Texture("Maple_Staggered_1024",size,size,(x,y)=>{
    int row=y/64,offset=(row*101+row/3*47)%256,xx=(x+offset)%size,col=xx/256;float variation=((row*31+col*17)%23-11)*.0018f;
    float grain=Mathf.Sin(x*.10f+Mathf.Sin(y*.11f)*1.8f)*.0025f+Mathf.Sin(x*.029f+y*.18f)*.002f;
    bool seam=y%64<2||xx%256<3;var c=new Color(.735f+variation+grain,.535f+variation+grain,.31f+variation+grain);return seam?c*.82f:c;
   });
   var normal=Texture("Maple_MicroNormal_512",512,512,(x,y)=>{
    int row=y/32,xx=(x+(row*101+row/3*47)/2)%512;float nx=xx%128==0?-.045f:xx%128==1?.045f:0;float ny=y%32==0?-.055f:y%32==1?.055f:Mathf.Sin(x*.06f+y*.22f)*.006f;
    return new Color(.5f+nx,.5f+ny,1,1);
   },true);
   var wood=Mat("Maple_Satin_Clearcoat",new Color(1,.99f,.96f),.48f);wood.SetTexture("_BaseMap",albedo);wood.SetTexture("_BumpMap",normal);wood.SetFloat("_BumpScale",.22f);wood.EnableKeyword("_NORMALMAP");wood.SetFloat("_WorkflowMode",0);wood.EnableKeyword("_SPECULAR_SETUP");wood.SetColor("_SpecColor",new Color(.17f,.17f,.17f));wood.SetFloat("_EnvironmentReflections",1);wood.SetFloat("_SpecularHighlights",1);EditorUtility.SetDirty(wood);return wood;
  }
  static Mesh CrowdSphere(){
   var m=new Mesh{name="Shared cartoon crowd sphere"};var v=new List<Vector3>();var t=new List<int>();for(int r=0;r<=6;r++)for(int c=0;c<=10;c++){float a=r*Mathf.PI/6,b=c*Mathf.PI*2/10;v.Add(new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b))*.5f);}for(int r=0;r<6;r++)for(int c=0;c<10;c++){int k=r*11+c;t.AddRange(new[]{k,k+1,k+11,k+1,k+12,k+11});}m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();return m;
  }
  static void Ellipsoid(string n,Mesh m,Vector3 p,Vector3 s,Material material){var g=MeshObject(n,m,material,true);g.transform.localPosition=p;g.transform.localScale=s;}
  static void Beam(string n,Vector3 a,Vector3 b,float thick,Material m){var g=Box(n,(a+b)*.5f,new Vector3(thick,(b-a).magnitude,thick),m);g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
  static void SkyPane(string n,Vector3 center,float width,float height,Material material,int side=0){
   var axis=side==0?Vector3.right:Vector3.forward;var a=axis*width*.5f;var b=Vector3.up*height*.5f;var mesh=new Mesh{name="Upright outdoor opening"};mesh.vertices=new[]{center-a-b,center-a+b,center+a-b,center+a+b};mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one};mesh.triangles=side==1?new[]{0,2,1,2,3,1}:new[]{0,1,2,2,1,3};mesh.RecalculateNormals();MeshObject(n,mesh,material,true);
  }
  static void BuildArchitecture(M1ArenaLayout layout,float w,float d){
   var plaster=Mat("Warm_Ivory_Plaster",new Color(.88f,.85f,.75f));var navy=Mat("School_Navy_Padding",new Color(.115f,.235f,.37f),.25f);var trim=Mat("Ivory_Sills",new Color(.94f,.92f,.82f),.28f);
   var rail=Mat("Blue_Steel_Rails",new Color(.10f,.205f,.31f),.36f);var oak=Mat("Bleacher_Oak",new Color(.49f,.33f,.195f),.36f);var seat=Mat("Blue_Seats",new Color(.13f,.32f,.5f),.3f);
   var blue=Mat("School_Banner_Blue",new Color(.13f,.37f,.65f));var orange=Mat("School_Banner_Orange",new Color(.91f,.49f,.23f));
   var outdoors=Mat("Outdoor_Daylight",Color.white);outdoors.shader=Shader.Find("Universal Render Pipeline/Unlit");
   outdoors.SetTexture("_BaseMap",Texture("Outside_Sky_512",512,256,(x,y)=>{
    float u=x/511f,v=y/255f;var c=Color.Lerp(new Color(.85f,.89f,.74f),new Color(.43f,.70f,.89f),Mathf.Clamp01(v*1.1f));
    float tree=.13f+.035f*Mathf.Sin(u*19)+.035f*Mathf.Sin(u*37+1);if(v<tree)c=Color.Lerp(new Color(.34f,.49f,.29f),new Color(.59f,.67f,.42f),v/tree);
    float cloud=Mathf.Exp(-Mathf.Pow((u-.27f)/.17f,2)-Mathf.Pow((v-.73f)/.09f,2))+Mathf.Exp(-Mathf.Pow((u-.75f)/.2f,2)-Mathf.Pow((v-.47f)/.07f,2));return Color.Lerp(c,new Color(.94f,.96f,.93f),Mathf.Clamp01(cloud*.85f));
   }));EditorUtility.SetDirty(outdoors);
   // The same side ball planes remain at X=+/-w. Upper geometry is cut away toward the camera.
   layout.Walls=new Transform[4];
   for(int side=-1;side<=1;side+=2){
    var wall=Box(side<0?"West main room wall - actual ball plane":"East main room wall - actual ball plane",new Vector3(side*(w+.1f),4,0),new Vector3(.2f,8,d*2+.4f),plaster,false);layout.Walls[side<0?0:1]=wall.transform;
    var batches=new List<CombineInstance>();var materials=new List<Material>();var cube=wall.GetComponent<MeshFilter>().sharedMesh;
    void WallSection(float z,float depth,float y,float height,Material m){if(height<=0)return;batches.Add(new CombineInstance{mesh=cube,transform=wall.transform.worldToLocalMatrix*Matrix4x4.TRS(new Vector3(side*(w+.1f),y,z),Quaternion.identity,new Vector3(.2f,height,depth))});materials.Add(m);}
    // Extend the main interior vertically beyond the broadcast frustum: no exposed wall tops/outside floor.
    // This is visual architecture on the original collision plane, not a second enclosure.
    WallSection(0,d*2,1,2,navy);WallSection(0,d*2,3.2f,2.4f,plaster);WallSection(0,d*2,15.9f,12.2f,plaster);
    float[] centers={-12.3f,-8.2f,-4.1f,0,4.1f,8.2f,12.3f};foreach(float z in centers){
     WallSection(z-2.0f,.22f,7.2f,5.6f,plaster);WallSection(z+2.0f,.22f,7.2f,5.6f,plaster);
     SkyPane("Side outdoor view",new Vector3(side*(w+.22f),7.2f,z),3.65f,4.8f,outdoors,side);
     foreach(float dz in new[]{-1.87f,1.87f})Box("Side recessed jamb",new Vector3(side*(w-.02f),7.2f,z+dz),new Vector3(.42f,5.05f,.16f),trim);
     foreach(float y in new[]{4.7f,7.2f,9.7f})Box("Side window ledge",new Vector3(side*(w-.03f),y,z),new Vector3(.48f,.16f,3.95f),trim);
     Box("Side window mullion",new Vector3(side*(w-.13f),7.2f,z),new Vector3(.12f,4.9f,.10f),trim);
    }
    var groups=batches.Select((b,i)=>new{batch=b,material=materials[i]}).GroupBy(b=>b.material).ToArray();var combined=groups.Select(g=>{var part=new Mesh();part.CombineMeshes(g.Select(b=>b.batch).ToArray(),true,true);return part;}).ToArray();
    var mesh=new Mesh{name="Stepped cutaway main wall"};mesh.CombineMeshes(combined.Select(m=>new CombineInstance{mesh=m,transform=Matrix4x4.identity}).ToArray(),false,true);SaveMesh(mesh,side<0?"WestMainWall":"EastMainWall");foreach(var partMesh in combined)UnityEngine.Object.DestroyImmediate(partMesh);wall.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+(side<0?"WestMainWall":"EastMainWall")+".asset");wall.GetComponent<Renderer>().sharedMaterials=groups.Select(g=>g.Key).ToArray();
    for(int z=-2;z<=13;z+=5){float h=z<4?3.5f:z<9?7:12;Box("Wall pier",new Vector3(side*(w+.04f),h*.5f,z),new Vector3(.42f,h,.38f),trim);Box("Pier navy base",new Vector3(side*(w-.04f),.85f,z),new Vector3(.34f,1.7f,.42f),navy);}
    float doorZ=2.1f;Box("Gym double door",new Vector3(side*(w-.04f),1.45f,doorZ),new Vector3(.16f,2.8f,2.15f),blue);
    foreach(float dz in new[]{-1.14f,1.14f})Box("Door frame",new Vector3(side*(w-.12f),1.5f,doorZ+dz),new Vector3(.22f,3,.14f),trim);
    Box("Door lintel",new Vector3(side*(w-.12f),2.98f,doorZ),new Vector3(.22f,.15f,2.4f),trim);Box("Door push bars",new Vector3(side*(w-.15f),1.35f,doorZ),new Vector3(.13f,.09f,1.9f),trim);
    Box("Side school banner",new Vector3(side*(w-.19f),4.95f,7),new Vector3(.12f,2.6f,1.7f),side<0?blue:orange);
    Box("Decorative backboard",new Vector3(side*(w-.35f),5.1f,6.5f),new Vector3(.14f,1.35f,2.05f),trim);Box("Backboard inset",new Vector3(side*(w-.44f),5.02f,6.5f),new Vector3(.025f,.46f,.75f),orange);
   }
   // The rear wall is a supporting bleacher facade, with an explicit central stair cutaway.
   var north=Box("Main rear bleacher retaining face - ball plane",new Vector3(0,1.025f,d+.1f),new Vector3(w*2+.4f,2.05f,.2f),plaster,false);layout.Walls[3]=north.transform;
   var baseCube=north.GetComponent<MeshFilter>().sharedMesh;var rearMesh=new Mesh{name="Rear structural face with stair opening"};float gap=2.65f,part=(w*2+.4f-gap)*.5f;rearMesh.CombineMeshes(new[]{-1,1}.Select(side=>new CombineInstance{mesh=baseCube,transform=north.transform.worldToLocalMatrix*Matrix4x4.TRS(new Vector3(side*(gap*.5f+part*.5f),1.025f,d+.1f),Quaternion.identity,new Vector3(part,2.05f,.2f))}).ToArray(),true,true);SaveMesh(rearMesh,"RearMainWall");north.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/RearMainWall.asset");
   layout.Walls[2]=Box("Near room cutaway threshold - ball plane",Vector3.zero,Vector3.one,trim,false).transform;
   foreach(int side in new[]{-1,1}){
    Box("Bleacher front timber fascia",new Vector3(side*(w+1.4f)*.5f,1.35f,d-.018f),new Vector3(w-1.4f,1.05f,.07f),oak);
    for(int j=0;j<9;j++)Box("Fascia vertical trim",new Vector3(side*(2+j*1.7f),1,d-.06f),new Vector3(.10f,1.95f,.07f),trim);
    Box("Integrated bleacher base padding",new Vector3(side*(w+1.4f)*.5f,.38f,d-.035f),new Vector3(w-1.4f,.7f,.09f),navy);
   }
   for(int tier=0;tier<5;tier++)foreach(int side in new[]{-1,1}){
    float h=2.05f+tier*.55f,z=d+.75f+tier*.95f,cx=side*(w+1.4f)*.5f;
    Box("Bleacher supporting tier",new Vector3(cx,h*.5f,z),new Vector3(w-1.4f,h,.94f),oak);Box("Seat plank",new Vector3(cx,h+.10f,z+.23f),new Vector3(w-1.4f,.16f,.45f),seat);
   }
   for(int i=0;i<17;i++){float h=.25f*(i+1),z=d+.23f+i*.30f;Box("Center staircase down to floor",new Vector3(0,h*.5f,z),new Vector3(2.5f,h,.31f),trim);Box("Step nosing",new Vector3(0,h+.012f,z-.135f),new Vector3(2.5f,.025f,.055f),oak);}
   foreach(int side in new[]{-1,1}){
    for(int i=0;i<9;i++){float z=d+.22f+i*.6f,y=.45f+i*.5f;Beam("Aisle railing post",new Vector3(side*1.38f,y,z),new Vector3(side*1.38f,y+.8f,z),.075f,rail);}
    Beam("Aisle handrail",new Vector3(side*1.38f,1.25f,d+.22f),new Vector3(side*1.38f,5.25f,d+5.02f),.09f,rail);
    Beam("Front crowd rail",new Vector3(side*1.65f,2.93f,d+.55f),new Vector3(side*(w-.45f),2.93f,d+.55f),.085f,rail);
    for(int j=0;j<8;j++)Beam("Front rail post",new Vector3(side*(1.8f+j*1.95f),2.1f,d+.55f),new Vector3(side*(1.8f+j*1.95f),2.93f,d+.55f),.07f,rail);
   }
   var skin=new[]{Mat("Crowd_Peach",new Color(.86f,.62f,.42f)),Mat("Crowd_Tan",new Color(.59f,.36f,.23f))};var shirts=new[]{blue,orange,trim,seat,navy};var hair=Mat("Crowd_Chocolate_Hair",new Color(.20f,.10f,.064f));var sphere=CrowdSphere();
   for(int row=0;row<4;row++)for(int col=-14;col<=14;col++){
    if(Mathf.Abs(col)<2||(col+row*3+35)%13==0)continue;float x=col*1.08f+.10f*Mathf.Sin(col*3+row),z=d+1.02f+row*.95f,h=2.17f+row*.55f;
    float size=1+Mathf.Sin(col*13+row*7)*.065f;var shirt=shirts[(Mathf.Abs(col/3)+row)%shirts.Length];var flesh=skin[(col+row+30)%2];
    Ellipsoid("Crowd seated torso",sphere,new Vector3(x,h+.65f*size,z),new Vector3(.62f,.85f*size,.40f),shirt);Ellipsoid("Crowd head",sphere,new Vector3(x+.04f*Mathf.Sin(col),h+1.32f*size,z-.02f),Vector3.one*.56f*size,flesh);
    Ellipsoid("Crowd hair cap",sphere,new Vector3(x+.04f*Mathf.Sin(col),h+1.48f*size,z+.045f),new Vector3(.55f,.30f,.52f)*size,hair);
    foreach(int hand in new[]{-1,1}){
     Beam("Crowd relaxed arm",new Vector3(x+hand*.28f,h+.88f,z),new Vector3(x+hand*.32f,h+.46f,z-.17f),.14f,shirt);
     Ellipsoid("Crowd hand",sphere,new Vector3(x+hand*.26f,h+.40f,z-.25f),Vector3.one*.18f,flesh);
     Box("Crowd lap",new Vector3(x+hand*.17f,h+.22f,z-.17f),new Vector3(.22f,.23f,.50f),navy);
     Box("Crowd shin",new Vector3(x+hand*.17f,h-.06f,z-.38f),new Vector3(.16f,.48f,.18f),navy);
    }
   }
   // A complete high backdrop fills the frame; windows are genuine openings, not stickers.
   float back=d+6.35f;Box("Back wall lower structure",new Vector3(0,2.8f,back),new Vector3((w+10)*2,5.6f,.5f),plaster);Box("Back wall upper cornice",new Vector3(0,12,back),new Vector3((w+10)*2,3.0f,.5f),plaster);
   foreach(int side in new[]{-1,1})Box("Finished back wall outer bay",new Vector3(side*23.2f,8.05f,back),new Vector3(10.3f,4.9f,.5f),plaster);
   for(int bay=-4;bay<=4;bay++){
    float x=bay*4.1f;Box("Rear structural pier",new Vector3(x-2.05f,8.0f,back-.10f),new Vector3(.50f,5.0f,.7f),trim);
    SkyPane("Recess outdoor view",new Vector3(x,8.1f,back+.22f),3.65f,4.7f,outdoors);
    foreach(float dx in new[]{-1.87f,1.87f})Box("Deep window jamb",new Vector3(x+dx,8.1f,back-.1f),new Vector3(.18f,4.85f,.70f),trim);
    foreach(float y in new[]{5.72f,8.1f,10.48f})Box("Projecting window sill",new Vector3(x,y,back-.20f),new Vector3(3.95f,.17f,.82f),trim);
    foreach(float dx in new[]{-.64f,.64f})Box("Window thin mullion",new Vector3(x+dx,8.1f,back-.21f),new Vector3(.10f,4.68f,.16f),trim);
   }
   foreach(int side in new[]{-1,1}){
    Box("Tall school banner",new Vector3(side*11.3f,7.0f,back-.56f),new Vector3(2.4f,3.6f,.12f),side<0?blue:orange);
    foreach(float dx in new[]{-1.10f,1.10f})Box("Banner cream border",new Vector3(side*11.3f+dx,7.0f,back-.64f),new Vector3(.10f,3.45f,.06f),trim);
    Box("Banner badge",new Vector3(side*11.3f,7.35f,back-.65f),new Vector3(.9f,.9f,.05f),trim);
    Beam("Roof transverse support",new Vector3(-w,11.9f,d+4),new Vector3(w,11.9f,d+4),.30f,rail);
    Box("Suspended gym light",new Vector3(side*8,10.8f,d+3.8f),new Vector3(2.4f,.24f,.7f),rail);Box("Lamp diffuser",new Vector3(side*8,10.65f,d+3.8f),new Vector3(2.2f,.06f,.55f),trim);
   }
  }
  static void ConfigureDaylight(M1ArenaLayout layout){
   string pipelinePath=Folder+"/Gym_PC_RPAsset.asset";if(!AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(pipelinePath))AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset",pipelinePath);
   var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(pipelinePath);var pipelineData=new SerializedObject(pipeline);pipelineData.FindProperty("m_ShadowDistance").floatValue=110;pipelineData.FindProperty("m_MainLightShadowmapResolution").intValue=4096;pipelineData.ApplyModifiedPropertiesWithoutUndo();layout.PresentationPipeline=pipeline;
   var original=Resources.Load<M1ToyLookSettings>("MaleToyLookSettings");string path=Folder+"/Gym_Daylight.asset";var look=AssetDatabase.LoadAssetAtPath<M1ToyLookSettings>(path);if(!look){look=ScriptableObject.CreateInstance<M1ToyLookSettings>();AssetDatabase.CreateAsset(look,path);}
   look.Reflection=original.Reflection;look.KeyEuler=new Vector3(43,170,0);look.KeyColor=new Color(1,.965f,.92f);look.KeyIntensity=1.4f;look.ShadowStrength=.32f;look.ShadowBias=.025f;look.ShadowNormalBias=.08f;look.CustomShadowBias=true;look.Sky=new Color(.72f,.80f,.90f);look.Equator=new Color(.69f,.70f,.70f);look.Ground=new Color(.57f,.56f,.52f);look.ReflectionIntensity=1;
   // The cookie is a light-space mask of the rear window openings projected toward the floor.
   var rotation=Quaternion.Euler(look.KeyEuler);look.CookieOrigin=new Vector3(0,12,0);look.CookieSize=new Vector2(44,42);
   var windows=new List<Vector2>();for(int bay=-4;bay<=4;bay++){var local=Quaternion.Inverse(rotation)*(new Vector3(bay*4.1f,8.1f,20.9f)-look.CookieOrigin);windows.Add(new Vector2(local.x,local.y));}
   look.WindowCookie=Texture("Daylight_WindowCookie_512",512,512,(x,y)=>{
    var point=new Vector2((x/511f-.5f)*look.CookieSize.x,(y/511f-.5f)*look.CookieSize.y);float value=.60f;
    foreach(var win in windows){float dx=Mathf.Abs(point.x-win.x),dy=Mathf.Abs(point.y-win.y);float edgeX=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,1.85f,dx)),edgeY=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,2.15f,dy));float bars=Mathf.Abs(point.x-win.x)<.07f||Mathf.Abs(point.y-win.y)<.065f?.86f:1;value=Mathf.Max(value,.60f+.40f*edgeX*edgeY*bars);}return new Color(value,value,value,1);
   });
   var cookieImporter=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(look.WindowCookie));cookieImporter.sRGBTexture=false;cookieImporter.wrapMode=TextureWrapMode.Clamp;cookieImporter.SaveAndReimport();EditorUtility.SetDirty(look);layout.LightingOverride=look;
   var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);RenderSettings.sun=sun;M1ToyLook.ApplyEnvironment(look,sun);
  }
  static void BakeRoomReflection(){
   foreach(var renderer in room.GetComponentsInChildren<Renderer>())GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)|StaticEditorFlags.ReflectionProbeStatic);
   var probe=new GameObject("Baked architecture reflection - never updates per frame").AddComponent<ReflectionProbe>();probe.transform.SetParent(room.transform,false);probe.transform.localPosition=new Vector3(0,3,0);probe.size=new Vector3(42,20,48);probe.center=new Vector3(0,2,3);probe.boxProjection=true;probe.resolution=128;probe.intensity=.60f;probe.hdr=true;probe.mode=ReflectionProbeMode.Baked;probe.clearFlags=ReflectionProbeClearFlags.SolidColor;probe.backgroundColor=new Color(.6f,.70f,.80f);probe.cullingMask=1;
   string path=Folder+"/Gym_Reflection.exr";var preview=GameObject.Find("Offline preview - hidden while connected");bool wasActive=preview&&preview.activeSelf;if(preview)preview.SetActive(false);
   try{
    if(!Lightmapping.BakeReflectionProbe(probe,path))throw new Exception("Architecture reflection bake failed.");AssetDatabase.ImportAsset(path);
    // A texture reference alone is insufficient: verify the bake contains architecture,
    // not just the flat clear color (non-static renderers are excluded by baked probes).
    var importer=(TextureImporter)AssetImporter.GetAtPath(path);bool readable=importer.isReadable;var compression=importer.textureCompression;importer.isReadable=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
    var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);if(!cube)throw new Exception("Baked cubemap import missing.");float min=float.MaxValue,max=float.MinValue;
    foreach(CubemapFace face in new[]{CubemapFace.PositiveX,CubemapFace.NegativeX,CubemapFace.PositiveY,CubemapFace.NegativeY,CubemapFace.PositiveZ,CubemapFace.NegativeZ}){var pixels=cube.GetPixels(face);for(int i=0;i<pixels.Length;i+=17){float luminance=pixels[i].grayscale;min=Mathf.Min(min,luminance);max=Mathf.Max(max,luminance);}}
    importer.isReadable=readable;importer.textureCompression=compression;importer.SaveAndReimport();if(max-min<.06f)throw new Exception("Reflection bake contains no useful room contrast.");
    Debug.Log($"GYM_REFLECTION verified static architecture; luminance range {min:F3}..{max:F3}");probe.mode=ReflectionProbeMode.Custom;probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
   }finally{if(preview)preview.SetActive(wasActive);}
  }
  [Serializable]class Cost {public string label,gpu,api,quality,pipeline;public int width=1280,height=720,renderers,triangles;public double medianMs,p95Ms;public string metric="Synchronous URP render request + GPU readback wall time; not GPU frame time, Player FPS or gameplay benchmark";}
  static void Benchmark(string label,M1ArenaLayout layout){
   var previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=layout.PresentationPipeline?layout.PresentationPipeline:AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
   var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);M1ToyLook.ApplyEnvironment(layout.LightingOverride?layout.LightingOverride:Resources.Load<M1ToyLookSettings>("MaleToyLookSettings"),sun);
   var cam=layout.Movement.CourtCamera;var pos=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView,aspect=cam.aspect;
   M1CameraControls.FrameBroadcast(cam,16f/9,17.14f,14.55f,3.2f,29,24,.3f,.98f,.95f,3.4f);
   var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);var times=new List<double>();var previous=RenderTexture.active;
   for(int i=0;i<24;i++){var watch=System.Diagnostics.Stopwatch.StartNew();UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target});RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1280,720),0,0,false);watch.Stop();if(i>=8)times.Add(watch.Elapsed.TotalMilliseconds);}
   File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,label+".png"),texture.EncodeToPNG());times.Sort();var cost=new Cost{label=label,gpu=SystemInfo.graphicsDeviceName,api=SystemInfo.graphicsDeviceType.ToString(),quality=QualitySettings.names[QualitySettings.GetQualityLevel()],pipeline=GraphicsSettings.currentRenderPipeline?.name,renderers=layout.Gym.GetComponentsInChildren<Renderer>().Length,triangles=layout.Gym.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3),medianMs=times[times.Count/2],p95Ms=times[(int)((times.Count-1)*.95)]};
   File.WriteAllText(Path.Combine(M1MaleIntegrationTools.Evidence,label+"_cost.json"),JsonUtility.ToJson(cost,true));Debug.Log("GYM_COST "+JsonUtility.ToJson(cost));RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(texture);cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;cam.aspect=aspect;QualitySettings.renderPipeline=previousPipeline;
  }
  [MenuItem("Dodge & Dislodge/Arena/Restore saved v002 look")]
  public static void RestoreV002(){if(EditorApplication.isPlaying)throw new Exception("Stop Play before restoring the saved v002 scene.");string backup=Folder+"/M6bFrontend_v002_Rollback.unity";File.Copy(backup,M6bProjectTools.ScenePath,true);AssetDatabase.ImportAsset(M6bProjectTools.ScenePath);EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);}
  [MenuItem("Dodge & Dislodge/Arena/Use saved v003 look")]
  public static void ApplySavedV003(){
   if(EditorApplication.isPlaying)throw new Exception("Stop Play before switching the arena look.");var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/SchoolGym_v003.prefab");if(!prefab)throw new Exception("Generate v003 first.");
   if(Mathf.Abs(layout.Profile.Width-34.28f)>.001f||Mathf.Abs(layout.Profile.Depth-29.10f)>.001f)throw new Exception("This look requires the approved v002 bounds.");
   UnityEngine.Object.DestroyImmediate(layout.Gym);layout.Gym=(GameObject)PrefabUtility.InstantiatePrefab(prefab);var children=layout.Gym.GetComponentsInChildren<Transform>();layout.Walls=new[]{"West main room wall - actual ball plane","East main room wall - actual ball plane","Near room cutaway threshold - ball plane","Main rear bleacher retaining face - ball plane"}.Select(n=>children.Single(t=>t.name==n)).ToArray();
   layout.LightingOverride=AssetDatabase.LoadAssetAtPath<M1ToyLookSettings>(Folder+"/Gym_Daylight.asset");layout.PresentationPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Folder+"/Gym_PC_RPAsset.asset");layout.Shrink.HidePhysicalSurface=true;layout.Shrink.Surface.GetComponent<Renderer>().enabled=false;layout.Shrink.Surface.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Maple_Satin_Clearcoat.mat");
   var ivory=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Court_White.mat");foreach(var line in layout.Lines)line.GetComponent<Renderer>().sharedMaterial=ivory;layout.Shrink.CenterLine.GetComponent<Renderer>().sharedMaterial=ivory;
   layout.Movement.BroadcastPitch=29;layout.Movement.BroadcastFov=24;layout.Movement.BroadcastTargetHeight=3.4f;layout.Movement.BroadcastActionHeight=3.2f;layout.Movement.CameraMargin=.3f;layout.Movement.BroadcastHorizontalFill=.98f;layout.Movement.BroadcastVerticalFill=.95f;layout.Movement.CourtCamera.clearFlags=CameraClearFlags.SolidColor;layout.Movement.CourtCamera.backgroundColor=new Color(.10f,.19f,.28f);
   M1ToyLook.ApplyEnvironment(layout.LightingOverride,UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional));layout.ApplyGeometry();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  }
  public static void FinalizePolish(){
   RestoreV002();var old=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();if(old.LightingOverride||old.PresentationPipeline||Mathf.Abs(old.Profile.Width-34.28f)>.001f)throw new Exception("v002 rollback validation failed.");
   ApplySavedV003();var current=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();if(!current.LightingOverride||!current.PresentationPipeline||!current.Gym.GetComponentInChildren<ReflectionProbe>().customBakedTexture)throw new Exception("Saved v003 look validation failed.");
   M1MaleGameplayChecks.FinishGym();Debug.Log("GYM_POLISH_FINAL rollback v002 and reapply v003 PASS; no gameplay bounds changed; active camera and baked cubemap saved.");
  }
  public static void InspectSatin(){
   EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();var camera=layout.Movement.CourtCamera;var renderer=layout.Gym.GetComponentsInChildren<MeshRenderer>().Single(r=>r.sharedMaterial.name=="Maple_Satin_Clearcoat");var original=renderer.sharedMaterial;var candidate=new Material(original);var matte=new Material(original);var previousPipeline=QualitySettings.renderPipeline;
   var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView,aspect=camera.aspect;
   Color[] Picture(string label){var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);for(int warm=0;warm<4;warm++)UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0,false);var pixels=image.GetPixels();File.WriteAllBytes(Path.Combine(M1MaleIntegrationTools.Evidence,label+".png"),image.EncodeToPNG());RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(image);return pixels;}
   try{
    QualitySettings.renderPipeline=layout.PresentationPipeline;M1ToyLook.ApplyEnvironment(layout.LightingOverride,UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional));M1CameraControls.FrameBroadcast(camera,16f/9,17.14f,14.55f,3.2f,29,24,.3f,.98f,.95f,3.4f);
    var on=Picture("Satin_Current");candidate.SetColor("_SpecColor",new Color(.20f,.20f,.20f));candidate.SetFloat("_Smoothness",.52f);renderer.sharedMaterial=candidate;Picture("Satin_Stronger");
    matte.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");matte.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");matte.SetFloat("_SpecularHighlights",0);matte.SetFloat("_EnvironmentReflections",0);renderer.sharedMaterial=matte;var off=Picture("Satin_Disabled");double difference=0;float maximum=0;for(int i=0;i<on.Length;i++){float d=(Mathf.Abs(on[i].r-off[i].r)+Mathf.Abs(on[i].g-off[i].g)+Mathf.Abs(on[i].b-off[i].b))/3;difference+=d;maximum=Mathf.Max(maximum,d);}Debug.Log($"GYM_SATIN response mean={difference/on.Length:F5} max={maximum:F4}");
    renderer.sharedMaterial=original;camera.transform.RotateAround(new Vector3(0,3.4f,0),Vector3.up,9);Picture("Satin_Angle");
   }finally{renderer.sharedMaterial=original;UnityEngine.Object.DestroyImmediate(candidate);UnityEngine.Object.DestroyImmediate(matte);camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fov;camera.aspect=aspect;QualitySettings.renderPipeline=previousPipeline;}
  }
  public static void PrepareAndCheck(){Prepare();InspectSatin();M1MaleGameplayChecks.RunJumpResponseBatch();}
  public static void Prepare(){
   Directory.CreateDirectory(Folder);Directory.CreateDirectory(M1MaleIntegrationTools.Evidence);AssetDatabase.Refresh();pieces.Clear();
   var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
   if(!layout||!layout.Gym)throw new Exception("Expected current v002 arena.");
   const string backup=Folder+"/M6bFrontend_v002_Rollback.unity";
   if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(backup)){AssetDatabase.CopyAsset(M6bProjectTools.ScenePath,backup);AssetDatabase.SaveAssets();}
   EditorSceneManager.OpenScene(backup);Benchmark("Before_v002",UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>());
   scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
   float w=layout.Profile.Width*.5f,d=layout.Profile.Depth*.5f;var profile=layout.Profile;
   if(Mathf.Abs(w-17.14f)>.001f||Mathf.Abs(d-14.55f)>.001f)throw new Exception("Preserve approved v002 bounds.");
   foreach(var t in layout.Walls)if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);
   UnityEngine.Object.DestroyImmediate(layout.Gym);
   room=new GameObject("School gym v003 - daylight polish, unchanged v002 gameplay");layout.Gym=room;
   var wood=BuildWood();
   // One visible surface, world-space-sized UVs. The invisible legacy cube remains only the floor collider.
   float fx=w+.22f,fnear=-d-.1f,ffar=d+8;
   var floorMesh=new Mesh{name="Continuous wood floor - UV 14.4m x 4.48m"};
   floorMesh.vertices=new[]{new Vector3(-fx,0,fnear),new Vector3(-fx,0,ffar),new Vector3(fx,0,fnear),new Vector3(fx,0,ffar)};
   floorMesh.uv=floorMesh.vertices.Select(v=>new Vector2(v.x/14.4f,v.z/4.48f)).ToArray();floorMesh.triangles=new[]{0,1,2,2,1,3};floorMesh.RecalculateNormals();floorMesh.RecalculateTangents();
   SaveMesh(floorMesh,"ContinuousFloor");MeshObject("Single continuous maple surface Y=0",AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/ContinuousFloor.asset"),wood,false);
   layout.Shrink.HidePhysicalSurface=true;layout.Shrink.Surface.GetComponent<Renderer>().enabled=false;layout.Shrink.Surface.GetComponent<Renderer>().sharedMaterial=wood;
   var cream=Mat("Court_White",new Color(.98f,.96f,.86f),.28f);var coral=Mat("Flat_Coral_Border",new Color(.89f,.37f,.29f),.3f);
   var blue=Mat("Court_Blue",new Color(.12f,.35f,.58f));var amber=Mat("Court_Orange",new Color(.81f,.44f,.16f));
   for(int side=-1;side<=1;side+=2){
    Line("Flat coral side border",new Vector3(side*(w-.2f),.002f,-d),new Vector3(side*(w-.2f),.002f,d),.4f,coral);
    Line("Flat coral end border",new Vector3(-w,.002f,side*(d-.2f)),new Vector3(w,.002f,side*(d-.2f)),.4f,coral);
    var m=side<0?blue:amber;float x=side*(w-5.2f);
    Arc("Decorative half-court arc",side*w,0,8.8f,side<0?-90:90,side<0?90:270,m);
    Line("Decorative key",new Vector3(side*(w-.45f),.003f,-3.6f),new Vector3(x,.003f,-3.6f),.13f,m);
    Line("Decorative key",new Vector3(x,.003f,-3.6f),new Vector3(x,.003f,3.6f),.13f,m);
    Line("Decorative key",new Vector3(x,.003f,3.6f),new Vector3(side*(w-.45f),.003f,3.6f),.13f,m);
    Arc("Decorative free throw curve",x,0,2.1f,side<0?-90:90,side<0?90:270,m);
   }
   Arc("White center circle",0,0,2.8f,0,360,cream);
   foreach(var l in layout.Lines)l.GetComponent<Renderer>().sharedMaterial=cream;layout.Shrink.CenterLine.GetComponent<Renderer>().sharedMaterial=cream;
   BuildArchitecture(layout,w,d);
   int groupIndex=0;
   foreach(var group in pieces.GroupBy(f=>f.GetComponent<Renderer>().sharedMaterial).ToArray()){
    var mesh=new Mesh{name="Gym v003 material batch "+groupIndex,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(group.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=room.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);string mn="GymBatch_"+groupIndex;SaveMesh(mesh,mn);
    var g=MeshObject(group.Key.name,AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+mn+".asset"),group.Key,false);
    if(group.Key.shader.name.Contains("Unlit")){g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
    groupIndex++;
   }
   foreach(var f in pieces)UnityEngine.Object.DestroyImmediate(f.gameObject);pieces.Clear();
   layout.ApplyGeometry();layout.Movement.BroadcastPitch=29;layout.Movement.BroadcastFov=24;layout.Movement.BroadcastTargetHeight=3.4f;layout.Movement.BroadcastActionHeight=3.2f;layout.Movement.CameraMargin=.3f;layout.Movement.BroadcastHorizontalFill=.98f;layout.Movement.BroadcastVerticalFill=.95f;
   layout.Movement.CourtCamera.clearFlags=CameraClearFlags.SolidColor;layout.Movement.CourtCamera.backgroundColor=new Color(.10f,.19f,.28f);
   ConfigureDaylight(layout);BakeRoomReflection();
   PrefabUtility.SaveAsPrefabAssetAndConnect(room,Folder+"/SchoolGym_v003.prefab",InteractionMode.AutomatedAction);
   EditorUtility.SetDirty(wood);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   Benchmark("After_v003",layout);
   Debug.Log($"GYM_V003_READY width={profile.Width:F4} depth={profile.Depth:F4}; old inner walls destroyed; court floor collider hidden, continuous top visible; shell renderers={room.GetComponentsInChildren<Renderer>().Length}");
  }
 }
}
