using UnityEngine;using DodgeDislodge.M0a;using DodgeDislodge.M0b;using DodgeDislodge.M4a;
namespace DodgeDislodge.M4c {
 [DefaultExecutionOrder(-200)]
 public sealed class M4cPrototype:MonoBehaviour {
 public static M4cPrototype Instance{get;private set;}public M4cSettings Settings;public Transform Surface,CenterLine;public GameObject[] BoundaryLines;
 public bool HidePhysicalSurface;
 string room="";M4cSnapshot rendered;bool expanded;Material warningMaterial,dangerMaterial,safeMaterial;Transform[] warnings,danger,safe;Mesh overlayMesh;
 public Rect Panel=>new Rect(12,Mathf.Max(190,Screen.height-(expanded?275:102)),M4aMatchLoop.ColumnWidth(350),expanded?255:82);
 void Awake(){Instance=this;}
 void OnDestroy(){if(Instance==this)Instance=null;if(warningMaterial!=null)Destroy(warningMaterial);if(dangerMaterial!=null)Destroy(dangerMaterial);if(safeMaterial!=null)Destroy(safeMaterial);if(overlayMesh!=null)Destroy(overlayMesh);}
 bool Read(out M0bMatchSnapshot s,out M0bMatchState m){
 var c=M0aSessionController.Instance;m=M0bMatchState.FindFor(c?.Netcode);
 s=c?.Recovery?.LocalStopped==true?c.Recovery.CachedMatch:m?.Ready==true?m.Snapshot:c?.Recovery?.CachedMatch??default;
 return c!=null&&(c.Session!=null||c.Recovery.IsRecovering||c.Recovery.LocalStopped)&&s.Arena.Enabled&&s.RoomId.ToString()==c.Recovery.RoomId;
 }
 void Update(){if(Read(out var s,out _))Render(s);else{RenderFloor(Settings.Capture());room="";rendered=default;}}
 Transform[] Strips(string name,Material material){
 var list=new Transform[4];for(int i=0;i<4;i++){var go=new GameObject(name+" / presentation only "+i);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=overlayMesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;list[i]=go.transform;}return list;
 }
 static void Ring(Transform[] strips,float outerW,float outerD,float innerW,float innerD,float y,bool show){
 for(int i=0;i<4;i++){bool vertical=i<2;float sign=i%2==0?-1:1;var strip=strips[i];float width=vertical?outerW-innerW:innerW*2,depth=vertical?outerD*2:outerD-innerD;
 strip.gameObject.SetActive(show&&width>1e-5f&&depth>1e-5f);strip.position=vertical?new Vector3(sign*(outerW+innerW)*.5f,y,0):new Vector3(0,y,sign*(outerD+innerD)*.5f);strip.localScale=new Vector3(Mathf.Max(.0001f,width),1,Mathf.Max(.0001f,depth));}
 }
 void RenderFloor(M4cSnapshot a){
 if(Surface==null)return;Surface.GetComponent<Collider>().enabled=true;Surface.GetComponent<Renderer>().enabled=!HidePhysicalSurface;Surface.localScale=new Vector3(a.InitialWidth*2,.3f,a.InitialDepth*2);
 if(CenterLine!=null){CenterLine.gameObject.SetActive(true);CenterLine.localScale=new Vector3(.07f,.02f,a.InitialDepth*2);}
 foreach(var line in BoundaryLines)if(line!=null)line.SetActive(true);
 if(overlayMesh==null){
 overlayMesh=new Mesh{name="M4c danger/warning plane"};overlayMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};overlayMesh.triangles=new[]{0,1,2,0,2,3};overlayMesh.RecalculateNormals();
 warningMaterial=new Material(Surface.GetComponent<Renderer>().sharedMaterial);warningMaterial.color=Color.yellow;
 dangerMaterial=new Material(Surface.GetComponent<Renderer>().sharedMaterial);dangerMaterial.color=new Color(.85f,.16f,.10f,1);
 warnings=Strips("WARNING next danger zone",warningMaterial);danger=Strips("DANGER physical floor retained",dangerMaterial);
 safeMaterial=new Material(Surface.GetComponent<Renderer>().sharedMaterial);safeMaterial.mainTexture=null;safeMaterial.color=new Color(.95f,.96f,.85f);safe=Strips("ACTIVE safe area boundary",safeMaterial);
 }
 Ring(danger,a.InitialWidth,a.InitialDepth,a.HalfWidth,a.HalfDepth,.005f,a.Stage>0);
 float scale=Mathf.Sqrt(a.Area(a.Stage+1));
 Ring(warnings,a.HalfWidth,a.HalfDepth,a.InitialWidth*scale,a.InitialDepth*scale,.009f,a.Warning&&a.Stage<5);
 Ring(safe,a.HalfWidth,a.HalfDepth,Mathf.Max(0,a.HalfWidth-.04f),Mathf.Max(0,a.HalfDepth-.04f),.014f,a.Stage>0&&a.Stage<5);
 Physics.SyncTransforms();
 }
 void Render(M0bMatchSnapshot s){if(room==s.RoomId.ToString()&&rendered.Equals(s.Arena))return;RenderFloor(s.Arena);room=s.RoomId.ToString();rendered=s.Arena;}
 public bool RestoreBeforeAck(M0bMatchSnapshot s){Render(s);return VisualsMatch(s);}
 public bool VisualsMatch(M0bMatchSnapshot s)=>room==s.RoomId.ToString()&&rendered.Equals(s.Arena)&&Surface!=null&&Surface.GetComponent<Collider>().enabled&&Mathf.Abs(Surface.localScale.x-s.Arena.InitialWidth*2)<.001f&&Mathf.Abs(Surface.localScale.z-s.Arena.InitialDepth*2)<.001f;
 void OnGUI(){
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
 if(!Read(out var s,out var m))return;var a=s.Arena;var l=s.Ball.Loop;
 GUILayout.BeginArea(Panel,GUI.skin.box);if(GUILayout.Button(expanded?"M4c DANGER / TEST [-]":"M4c DANGER [+]"))expanded=!expanded;
 GUILayout.Label($"Round {a.Clock:F1}s | stage {a.Stage}/5 | safe {a.HalfWidth*2:F2} x {a.HalfDepth*2:F2}m");
 GUILayout.Label(a.Stage>=5?"FULL DANGER / ROUND END":$"{(a.Warning?"WARNING: yellow becomes dangerous":"Next zone")}: {System.Math.Max(0,a.NextAt-a.Clock):F1}s");
 if(expanded){
 GUILayout.Label($"Physical floor {a.InitialWidth*2:F0}x{a.InitialDepth*2:F0} | danger 1HP / {a.DamageInterval:F1}s");
 GUILayout.Label($"A HP{s.Left.Hp} cd{System.Math.Max(0,a.LeftDamageAt-a.Clock):F2} ({a.LeftDamageCount}) / B HP{s.Right.Hp} cd{System.Math.Max(0,a.RightDamageAt-a.Clock):F2} ({a.RightDamageCount})");
 GUILayout.Label($"Free danger recall: {(l.DangerActive?l.DangerRemaining(s.Ball.SimulatedSeconds).ToString("F2")+"s":"inactive")} | receiver {l.ReceiverSlot}");
 GUI.enabled=m?.CanWrite==true&&s.Phase==M0bPhase.Playing&&!s.GameplayPaused;
 for(int row=0;row<2;row++){GUILayout.BeginHorizontal();for(int i=row*3;i<System.Math.Min(5,row*3+3);i++)if(GUILayout.Button("TEST near "+a.Milestone(i)))m.GetComponent<M4cState>().TestNear(i);GUILayout.EndHorizontal();}
 GUI.enabled=true;GUILayout.Label("TEST = round clock milestone -4s. Yellow warning / red danger. Floor stays.");
 }GUILayout.EndArea();
 }
 }
}
