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
 public static class GymArenaRevisionTools {
  const string Folder=GymArenaTools.Folder+"/Revision_v002";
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
  public static void PrepareAndCheck(){Prepare();M1MaleGameplayChecks.RunJumpResponseBatch();}
  public static void Prepare(){
   Directory.CreateDirectory(Folder);AssetDatabase.Refresh();pieces.Clear();
   var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();
   if(!layout||!layout.Gym)throw new Exception("Expected existing v001 room to measure.");
   // Measure the inner padding face and the actual far plaster face in the existing mesh,
   // before deleting the old enclosure or creating the new architecture.
   var oldRoom=layout.Gym;
   var measurementRoom=oldRoom.GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterial.name=="School_Navy")?oldRoom:AssetDatabase.LoadAssetAtPath<GameObject>(GymArenaTools.Folder+"/SchoolGym_v001.prefab");
   var navy=measurementRoom.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.GetComponent<Renderer>().sharedMaterial.name=="School_Navy");
   var plaster=measurementRoom.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.GetComponent<Renderer>().sharedMaterial.name=="Warm_Plaster");
   if(!navy||!plaster)throw new Exception("Measurement requires the preserved v001 room materials.");
   var nv=navy.sharedMesh.vertices.Select(v=>navy.transform.TransformPoint(v)).Where(v=>Mathf.Abs(v.x)>16.9f&&v.y<2.3f).ToArray();
   var pv=plaster.sharedMesh.vertices.Select(v=>plaster.transform.TransformPoint(v)).Where(v=>v.z>13.7f).ToArray();
   float w=nv.Min(v=>Mathf.Abs(v.x)),d=pv.Min(v=>v.z);
   if(w<16||d<13)throw new Exception("Invalid measured room faces.");
   Debug.Log($"GYM_MEASURED existing side padding face X=+/-{w:F4}; far plaster face Z={d:F4}; near side open: symmetric cutaway Z={-d:F4}");
   foreach(var t in layout.Walls)if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);
   UnityEngine.Object.DestroyImmediate(oldRoom);
   string profilePath=Folder+"/RoomWalls_v002.asset";var profile=AssetDatabase.LoadAssetAtPath<M1ArenaProfile>(profilePath);if(!profile){profile=ScriptableObject.CreateInstance<M1ArenaProfile>();AssetDatabase.CreateAsset(profile,profilePath);}profile.Width=w*2;profile.Depth=d*2;profile.WallHeight=8;profile.NorthWallHeight=2.05f;profile.NearWallHeight=.055f;layout.Profile=profile;
   room=new GameObject("School gym v002 - court reaches room walls; cosmetic only");layout.Gym=room;
   var wood=Mat("Honey_Maple_Continuous",new Color(1,.98f,.92f),.48f);
   var tex=new Texture2D(512,512,TextureFormat.RGB24,true);var pixels=new Color[512*512];
   // A tile is 8 m by 2.56 m: planks 4 m long / .16 m wide, staggered by row.
   for(int y=0;y<512;y++)for(int x=0;x<512;x++){
    int row=y/32,xx=(x+(row%4)*67)%512,col=xx/256;float v=((row*13+col*19)%11-5)*.003f;
    float grain=Mathf.Sin(x*.13f+Mathf.Sin(y*.16f)*3)*.0025f;
    bool seam=y%32==0||xx%256==0;
    pixels[y*512+x]=new Color(.78f+v+grain,.60f+v+grain,.38f+v+grain)*(seam?.93f:1);
   }
   tex.SetPixels(pixels);tex.Apply();File.WriteAllBytes(Folder+"/Maple_LongPlanks_512.png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.Refresh();
   var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Maple_LongPlanks_512.png");importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=4;importer.SaveAndReimport();
   wood.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Maple_LongPlanks_512.png"));wood.SetTextureScale("_BaseMap",Vector2.one);
   // One visible surface, world-space-sized UVs. The invisible legacy cube remains only the floor collider.
   float fx=w+12,fnear=-d-15,ffar=d+8;
   var floorMesh=new Mesh{name="Continuous wood floor - UV 8m x 2.56m"};
   floorMesh.vertices=new[]{new Vector3(-fx,0,fnear),new Vector3(-fx,0,ffar),new Vector3(fx,0,fnear),new Vector3(fx,0,ffar)};
   floorMesh.uv=floorMesh.vertices.Select(v=>new Vector2(v.x/8,v.z/2.56f)).ToArray();floorMesh.triangles=new[]{0,1,2,2,1,3};floorMesh.RecalculateNormals();
   SaveMesh(floorMesh,"ContinuousFloor");MeshObject("Single continuous maple surface Y=0",AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/ContinuousFloor.asset"),wood,false);
   layout.Shrink.HidePhysicalSurface=true;layout.Shrink.Surface.GetComponent<Renderer>().enabled=false;layout.Shrink.Surface.GetComponent<Renderer>().sharedMaterial=wood;
   var cream=Mat("Court_White",new Color(.98f,.96f,.86f),.28f);var coral=Mat("Flat_Coral_Border",new Color(.81f,.43f,.33f),.3f);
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
   var plasterMat=Mat("Cream_Room_Walls",new Color(.91f,.84f,.69f));var pad=Mat("Integrated_Navy_Padding",new Color(.12f,.22f,.32f),.18f);
   var frame=Mat("Ivory_Frames",new Color(.9f,.86f,.72f));var bench=Mat("Bleacher_Wood",new Color(.48f,.32f,.19f));var metal=Mat("Navy_Railings",new Color(.11f,.18f,.25f),.3f);
   var glass=Mat("Warm_Upper_Windows",new Color(.84f,.86f,.70f),.35f);glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(.25f,.23f,.12f));
   layout.Walls=new Transform[4];
   for(int side=-1;side<=1;side+=2){
    var wall=Box(side<0?"West main room wall - actual ball plane":"East main room wall - actual ball plane",new Vector3(side*(w+.1f),4,0),new Vector3(.2f,8,d*2+.4f),plasterMat,false);layout.Walls[side<0?0:1]=wall.transform;
    // Two material regions of the SAME wall, exactly on the collision face; no overlay/fence.
    var cube=wall.GetComponent<MeshFilter>().sharedMesh;float split=2.04f/8;
    var wallMesh=new Mesh{name="Integrated cream and padded main wall"};wallMesh.CombineMeshes(new[]{
     new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(0,split*.5f,0),Quaternion.identity,new Vector3(1,1-split,1))},
     new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(0,-.5f+split*.5f,0),Quaternion.identity,new Vector3(1,split,1))}},false,true);
    SaveMesh(wallMesh,side<0?"WestMainWall":"EastMainWall");wall.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+(side<0?"WestMainWall":"EastMainWall")+".asset");wall.GetComponent<Renderer>().sharedMaterials=new[]{plasterMat,pad};
    for(int i=-2;i<=2;i++){
     float z=i*5.5f;Box("Wall structure",new Vector3(side*(w+.075f),4,z),new Vector3(.15f,8,.18f),frame);
     Box("High side window",new Vector3(side*(w-.025f),5.5f,z+2.1f),new Vector3(.08f,2.3f,3.7f),glass);
     Box("Side window transom",new Vector3(side*(w-.08f),5.5f,z+2.1f),new Vector3(.08f,.09f,3.8f),frame);
     Box("Side window mullion",new Vector3(side*(w-.08f),5.5f,z+2.1f),new Vector3(.08f,2.4f,.09f),frame);
    }
    Box("Flush gym double door",new Vector3(side*(w-.025f),1.5f,d-3),new Vector3(.05f,3,2.1f),blue);
    Box("Door vertical trim",new Vector3(side*(w-.07f),1.5f,d-3),new Vector3(.07f,3,.06f),frame);
    Box("Door push bars",new Vector3(side*(w-.08f),1.3f,d-3),new Vector3(.07f,.08f,1.8f),frame);
   }
   // Far main face becomes the front of recessed bleachers, with fixed steps outside play.
   layout.Walls[3]=Box("Main rear bleacher retaining face - ball plane",Vector3.zero,Vector3.one,pad,false).transform;
   // Camera cutaway is a 5.5 cm threshold at the same physical plane, not a standing fence.
   layout.Walls[2]=Box("Near room cutaway threshold - ball plane",Vector3.zero,Vector3.one,frame,false).transform;
   Box("Upper back wall behind recessed stands",new Vector3(0,4,d+5.6f),new Vector3(w*2+.4f,8,.2f),plasterMat);
   for(int tier=0;tier<5;tier++){
    float height=profile.NorthWallHeight+tier*.55f,z=d+.65f+tier*.92f;
    foreach(int side in new[]{-1,1}){
     float bw=w-1.2f,cx=side*(w+1.2f)*.5f;
     Box("Fixed bleacher riser",new Vector3(cx,height*.5f,z),new Vector3(bw,height,.9f),bench);
     Box("Bleacher seat",new Vector3(cx,height+.12f,z+.35f),new Vector3(bw,.13f,.35f),blue);
    }
    Box("Center aisle step",new Vector3(0,height*.5f,z),new Vector3(2.2f,height,.9f),plasterMat);
   }
   foreach(int side in new[]{-1,1}){
    for(int i=0;i<6;i++)Box("Aisle rail post",new Vector3(side*1.2f,profile.NorthWallHeight+.48f+i*.45f,d+.45f+i*.8f),new Vector3(.055f,.85f,.055f),metal);
    var rail=Box("Aisle hand rail",new Vector3(side*1.2f,profile.NorthWallHeight+1.66f,d+2.45f),new Vector3(.065f,.065f,4.7f),metal);rail.transform.localRotation=Quaternion.Euler(-29,0,0);
   }
   var shirts=new[]{blue,amber,frame,pad};var skin=Mat("Crowd_Warm_Skin",new Color(.72f,.48f,.31f));
   var sphere=new Mesh{name="Crowd low-poly sphere 12x6"};var sv=new List<Vector3>();var st=new List<int>();
   for(int r=0;r<=6;r++)for(int c=0;c<=12;c++){float a=r*Mathf.PI/6,b=c*Mathf.PI*2/12;sv.Add(new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b))*.5f);}
   for(int r=0;r<6;r++)for(int c=0;c<12;c++){int k=r*13+c;st.AddRange(new[]{k,k+1,k+13,k+1,k+14,k+13});}sphere.SetVertices(sv);sphere.SetTriangles(st,0);sphere.RecalculateNormals();
   for(int tier=0;tier<4;tier++)for(int col=-10;col<=10;col++){
    if(Mathf.Abs(col)<2||(col+tier*3)%7==0)continue;
    float x=col*1.42f,z=d+1.25f+tier*.92f,y=profile.NorthWallHeight+.60f+tier*.55f;
    // Low segment spheres shared by all static spectators; merged per material below.
    var torso=MeshObject("Seated spectator torso",sphere,shirts[(col+22+tier)%shirts.Length],true);torso.transform.localPosition=new Vector3(x,y+.17f,z);torso.transform.localScale=new Vector3(.48f,.68f,.35f);
    var head=MeshObject("Spectator head",sphere,skin,true);head.transform.localPosition=new Vector3(x,y+.68f,z);head.transform.localScale=Vector3.one*.4f;
   }
   for(int i=-4;i<=4;i++){
    float x=i*3.6f;Box("Back upper window",new Vector3(x,5.85f,d+5.47f),new Vector3(2.9f,2.5f,.08f),glass);
    Box("Window vertical frame",new Vector3(x,5.85f,d+5.4f),new Vector3(.08f,2.6f,.1f),frame);
    Box("Window crossbar",new Vector3(x,5.85f,d+5.4f),new Vector3(3,.08f,.1f),frame);
   }
   foreach(int side in new[]{-1,1}){
    Box("School banner",new Vector3(side*7.4f,5.3f,d+5.3f),new Vector3(1.9f,2.8f,.06f),side<0?blue:amber);
    Box("Banner trim",new Vector3(side*7.4f,4.2f,d+5.25f),new Vector3(1.7f,.12f,.06f),frame);
    // Non-interactive backboards integrated on side walls above player/ball action envelope.
    Box("Decorative backboard",new Vector3(side*(w-.3f),4.5f,0),new Vector3(.08f,1.3f,2.15f),frame);
    Box("Backboard target",new Vector3(side*(w-.36f),4.4f,0),new Vector3(.025f,.48f,.75f),blue);
    Box("Roof light housing",new Vector3(side*8,7.7f,4),new Vector3(2.5f,.15f,.6f),metal);
    Box("Roof light diffuser",new Vector3(side*8,7.6f,4),new Vector3(2.3f,.05f,.45f),glass);
   }
   // Soft, static translucent window pools. No real-time lights, baked floor lighting, or post effects.
   var pool=Mat("Soft_Window_Light",new Color(1,.88f,.58f,.1f));pool.shader=Shader.Find("Universal Render Pipeline/Unlit");pool.SetFloat("_Surface",1);pool.SetFloat("_ZWrite",0);pool.SetFloat("_SrcBlend",5);pool.SetFloat("_DstBlend",10);pool.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");pool.renderQueue=3000;pool.SetColor("_BaseColor",new Color(1,.88f,.58f,.1f));
   var soft=new Texture2D(128,128,TextureFormat.RGBA32,false);var softPixels=new Color[128*128];for(int y=0;y<128;y++)for(int x=0;x<128;x++){float a=Mathf.SmoothStep(0,.2f,Mathf.Min(Mathf.Min(x,127-x),Mathf.Min(y,127-y))/128f);softPixels[y*128+x]=new Color(1,1,1,a);}soft.SetPixels(softPixels);soft.Apply();File.WriteAllBytes(Folder+"/SoftWindow_128.png",soft.EncodeToPNG());UnityEngine.Object.DestroyImmediate(soft);AssetDatabase.Refresh();pool.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/SoftWindow_128.png"));
   for(int i=-2;i<=2;i++){
    var m=new Mesh{name="Window light pool"};float x=i*5.6f;
    m.vertices=new[]{new Vector3(x-1.8f,.001f,2),new Vector3(x-1,.001f,9),new Vector3(x+1.8f,.001f,2),new Vector3(x+2.6f,.001f,9)};m.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one};m.triangles=new[]{0,1,2,2,1,3};m.RecalculateNormals();MeshObject("Soft window pool",m,pool,true);
   }
   int groupIndex=0;
   foreach(var group in pieces.GroupBy(f=>f.GetComponent<Renderer>().sharedMaterial).ToArray()){
    var mesh=new Mesh{name="Gym v002 material batch "+groupIndex,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(group.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=room.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);string mn="GymBatch_"+groupIndex;SaveMesh(mesh,mn);
    var g=MeshObject(group.Key.name,AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+mn+".asset"),group.Key,false);
    if(group.Key==pool){g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;g.GetComponent<Renderer>().receiveShadows=false;}
    groupIndex++;
   }
   foreach(var f in pieces)UnityEngine.Object.DestroyImmediate(f.gameObject);pieces.Clear();
   layout.ApplyGeometry();layout.Movement.BroadcastPitch=30;layout.Movement.BroadcastFov=42;layout.Movement.CameraMargin=.3f;layout.Movement.BroadcastHorizontalFill=.98f;layout.Movement.BroadcastVerticalFill=.92f;
   layout.Movement.CourtCamera.clearFlags=CameraClearFlags.SolidColor;layout.Movement.CourtCamera.backgroundColor=new Color(.78f,.76f,.69f);
   PrefabUtility.SaveAsPrefabAssetAndConnect(room,Folder+"/SchoolGym_v002.prefab",InteractionMode.AutomatedAction);
   EditorUtility.SetDirty(profile);EditorUtility.SetDirty(wood);EditorUtility.SetDirty(pool);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   Debug.Log($"GYM_V002_READY width={profile.Width:F4} depth={profile.Depth:F4}; old inner walls destroyed; court floor collider hidden, continuous top visible; shell renderers={room.GetComponentsInChildren<Renderer>().Length}");
  }
 }
}
