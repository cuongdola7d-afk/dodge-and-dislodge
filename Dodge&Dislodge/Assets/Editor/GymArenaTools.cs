using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DodgeDislodge.M1;
using DodgeDislodge.M0d;
using DodgeDislodge.M4c;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DodgeDislodge.Editor {
 public static class GymArenaTools {
  public const string Folder="Assets/Art/Arena/SchoolGym";
  static Material Mat(string name,Color color,float smooth=.2f){string p=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;}
  static M1ArenaProfile Profile(string name,float w,float d){string p=Folder+"/"+name+".asset";var a=AssetDatabase.LoadAssetAtPath<M1ArenaProfile>(p);if(!a){a=ScriptableObject.CreateInstance<M1ArenaProfile>();AssetDatabase.CreateAsset(a,p);}a.Width=w;a.Depth=d;EditorUtility.SetDirty(a);return a;}
  public static void PrepareAndCheck(){Prepare();M1MaleGameplayChecks.RunJumpResponseBatch();}
  public static void Prepare(){
   Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(M6bProjectTools.ScenePath);
   var movement=UnityEngine.Object.FindFirstObjectByType<M1Prototype>();var shrink=UnityEngine.Object.FindFirstObjectByType<M4cPrototype>();var ball=UnityEngine.Object.FindFirstObjectByType<M0dArena>();
   var layout=UnityEngine.Object.FindFirstObjectByType<M1ArenaLayout>();if(layout)throw new Exception("Gym already prepared; preserve scene and use profile selection.");
   Debug.Log($"ARENA_BEFORE size={movement.Settings.CourtHalfWidth*2}x{movement.Settings.CourtHalfDepth*2} floor={shrink.Surface.position}/{shrink.Surface.localScale}");
   var wallNames=new[]{"M0d West wall","M0d East wall","M0d South wall (low, full court outer boundary)","M0d North wall"};var walls=wallNames.Select(n=>GameObject.Find(n).transform).ToArray();
   foreach(var t in walls)Debug.Log("ARENA_BEFORE wall "+t.name+" position="+t.position+" scale="+t.localScale+" collider="+(t.GetComponent<Collider>()!=null));
   var old=Profile("Original_24x16",24,16);var trial=Profile("Trial_28_8x18_4",28.8f,18.4f);trial.WallHeight=old.WallHeight=walls[0].localScale.y;
   layout=new GameObject("Arena layout - profile is shared size source").AddComponent<M1ArenaLayout>();layout.Profile=trial;layout.Movement=movement;layout.Shrink=shrink;layout.Ball=ball;layout.Walls=walls;
   layout.Lines=new[]{"West boundary","East boundary","South boundary","North boundary"}.Select(n=>GameObject.Find(n).transform).ToArray();layout.ApplyGeometry();
   var wood=Mat("Honey_Maple",new Color(1,.96f,.86f),.26f);
   var texture=new Texture2D(512,512,TextureFormat.RGB24,true){name="Simple maple plank variation"};
   // One repeating texture, no plank objects and no baked light/shadow.
   var pixels=new Color[512*512];for(int y=0;y<512;y++)for(int x=0;x<512;x++){int row=y/32,offset=row%2*61,col=(x+offset)/128;bool seam=y%32==0||(x+offset)%128==0;float value=((row*17+col*11)%9-4)*.008f;pixels[y*512+x]=seam?new Color(.66f,.42f,.21f):new Color(.78f+value,.55f+value,.30f+value);}
   texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(Folder+"/Maple_512.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.Refresh();wood.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Maple_512.png"));wood.SetTextureScale("_BaseMap",new Vector2(4,3));EditorUtility.SetDirty(wood);
   shrink.Surface.GetComponent<Renderer>().sharedMaterial=wood;
   var cream=Mat("Court_Ivory",new Color(.97f,.94f,.81f));foreach(var t in layout.Lines)t.GetComponent<Renderer>().sharedMaterial=cream;shrink.CenterLine.GetComponent<Renderer>().sharedMaterial=cream;
   var barrier=Mat("Boundary_Slate",new Color(.14f,.23f,.31f));foreach(var t in walls)t.GetComponent<Renderer>().sharedMaterial=barrier;
   // Keep the original near-camera wall low; its analytical ball plane still has the same XZ boundary.
   var room=new GameObject("School gym - fixed cosmetic shell, no gameplay colliders");layout.Gym=room;
   var plaster=Mat("Warm_Plaster",new Color(.78f,.73f,.62f));var navy=Mat("School_Navy",new Color(.13f,.24f,.34f));var bench=Mat("Bleacher_Wood",new Color(.54f,.37f,.22f));var blue=Mat("Banner_Blue",new Color(.14f,.39f,.64f));var orange=Mat("Banner_Amber",new Color(.87f,.58f,.22f));var glass=Mat("Upper_Window",new Color(.7f,.83f,.84f));glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(.15f,.18f,.15f));
   void Box(string name,Vector3 pos,Vector3 size,Material m){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(room.transform,false);go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=m;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());}
   float w=trial.Width*.5f,d=trial.Depth*.5f;float rx=w+3,rz=d+5.5f;
   Box("Surround maple floor",new Vector3(0,-.22f,1.6f),new Vector3(2*rx,.12f,2*rz),wood);
   Box("Far wall",new Vector3(0,4,rz),new Vector3(rx*2,8,.3f),plaster);
   for(int side=-1;side<=1;side+=2){Box("Side wall",new Vector3(side*rx,4,3),new Vector3(.3f,8,2*(rz-3)),plaster);Box("Wall padding",new Vector3(side*(rx-.2f),1.1f,3),new Vector3(.12f,2.2f,2*(rz-3)),navy);}
   for(int tier=0;tier<4;tier++)Box("Rear bleacher tier",new Vector3(0,.25f+tier*.33f,d+1.3f+tier*.72f),new Vector3(trial.Width-2,.5f+tier*.66f,.65f),bench);
   for(int i=-4;i<=4;i++){float x=i*3.5f;Box("Upper window",new Vector3(x,5.7f,rz-.19f),new Vector3(2.9f,2.4f,.08f),glass);Box("Window mullion",new Vector3(x,5.7f,rz-.25f),new Vector3(.07f,2.4f,.10f),cream);Box("Window transom",new Vector3(x,5.7f,rz-.25f),new Vector3(2.9f,.07f,.10f),cream);Box("Roof support",new Vector3(x,7.8f,rz-.35f),new Vector3(.16f,.3f,.6f),navy);}
   foreach(int side in new[]{-1,1})for(int i=0;i<2;i++){float x=side*(6.8f+i*4);Box("School banner",new Vector3(x,3.6f,rz-.24f),new Vector3(1.5f,1.9f,.07f),i==0?blue:orange);Box("Banner cream stripe",new Vector3(x,3.1f,rz-.29f),new Vector3(1.3f,.1f,.06f),cream);}
   for(int i=-1;i<=1;i+=2){Box("Bench outside court",new Vector3(i*(w+1.2f),.45f,1),new Vector3(.6f,.2f,3),bench);Box("Equipment cabinet",new Vector3(i*(w+1.5f),.65f,d-2),new Vector3(1,1.3f,1),navy);}
   // Merge cosmetic cubes by shared material: a handful of renderers instead of individual planks/props.
   var filters=room.GetComponentsInChildren<MeshFilter>();int groupIndex=0;foreach(var group in filters.GroupBy(f=>f.GetComponent<Renderer>().sharedMaterial).ToArray()){
    var mesh=new Mesh{name="Gym static batch "+groupIndex};mesh.CombineMeshes(group.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=room.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);
    string mp=Folder+"/GymBatch_"+groupIndex+".asset";AssetDatabase.CreateAsset(mesh,mp);var go=new GameObject(group.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(room.transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=group.Key;groupIndex++;
   }foreach(var f in filters)UnityEngine.Object.DestroyImmediate(f.gameObject);
   PrefabUtility.SaveAsPrefabAssetAndConnect(room,Folder+"/SchoolGym_v001.prefab",InteractionMode.AutomatedAction);
   EditorUtility.SetDirty(trial);EditorUtility.SetDirty(old);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("GYM_PREPARED: trial size 28.8x18.4; room renderers="+groupIndex+" colliders="+room.GetComponentsInChildren<Collider>(true).Length);
  }
 }
}
