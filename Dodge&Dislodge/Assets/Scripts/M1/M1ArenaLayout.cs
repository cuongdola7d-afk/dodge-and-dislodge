using UnityEngine;
using DodgeDislodge.M0d;
using DodgeDislodge.M4c;
namespace DodgeDislodge.M1 {
 // One scene-selected size source. Clones preserve original tuning assets and all non-size values.
 [DefaultExecutionOrder(-2000)]
 public sealed class M1ArenaLayout:MonoBehaviour {
  public M1ArenaProfile Profile;
  public M1ToyLookSettings LightingOverride;
  public UnityEngine.Rendering.RenderPipelineAsset PresentationPipeline;
  public M1Prototype Movement;public M0dArena Ball;public M4cPrototype Shrink;
  public Transform[] Walls,Lines;public GameObject Gym;
  M1MovementSettings movementCopy;M0dBallSettings ballCopy;M4cSettings shrinkCopy;
  float width,depth;
  UnityEngine.Rendering.RenderPipelineAsset previousPipeline;
  public UnityEngine.Rendering.RenderPipelineAsset PreviousPresentationPipeline=>previousPipeline;
  void Awake(){
   if(!Profile)return;
   if(PresentationPipeline){previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=PresentationPipeline;}
   movementCopy=Instantiate(Movement.Settings);ballCopy=Instantiate(Ball.Settings);shrinkCopy=Instantiate(Shrink.Settings);
   Movement.Settings=movementCopy;Ball.Settings=ballCopy;Shrink.Settings=shrinkCopy;
   SetSize(Profile.Width,Profile.Depth);
  }
  void SetSize(float w,float d){
   width=w;depth=d;
   movementCopy.CourtHalfWidth=ballCopy.CourtHalfWidth=w*.5f;
   movementCopy.CourtHalfDepth=ballCopy.CourtHalfDepth=d*.5f;
   movementCopy.InitialSpawnX=movementCopy.CourtHalfWidth*Profile.InitialSpawnFraction;movementCopy.RoundSpawnX=movementCopy.CourtHalfWidth*Profile.RoundSpawnFraction;
   shrinkCopy.CourtWidth=w;shrinkCopy.CourtDepth=d;
   ApplyGeometry();
  }
  void Update(){
   // Arena.Initial* is already part of the authoritative recovery/late-join snapshot.
   // Peers follow it instead of trusting a locally selected trial size.
   var session=DodgeDislodge.M0a.M0aSessionController.Instance;
   var match=DodgeDislodge.M0b.M0bMatchState.FindFor(session?session.Netcode:null);
   if(match?.Ready!=true||!match.Snapshot.Arena.Enabled){if(Profile&&(Mathf.Abs(width-Profile.Width)>.001f||Mathf.Abs(depth-Profile.Depth)>.001f))SetSize(Profile.Width,Profile.Depth);return;}
   var arena=match.Snapshot.Arena;
   if(arena.InitialWidth>0&&arena.InitialDepth>0&&(Mathf.Abs(width-arena.InitialWidth*2)>.001f||Mathf.Abs(depth-arena.InitialDepth*2)>.001f))SetSize(arena.InitialWidth*2,arena.InitialDepth*2);
  }
  void Start(){M1ToyLook.SetTrial(true,true);M1Crowd.Install(Gym);}
  public void ApplyGeometry(){
   if(!Profile||!Shrink)return;float fullW=Application.isPlaying?width:Profile.Width,fullD=Application.isPlaying?depth:Profile.Depth,w=fullW*.5f,d=fullD*.5f;
   if(Shrink.Surface)Shrink.Surface.localScale=new Vector3(fullW,.3f,fullD);
   if(Shrink.CenterLine){Shrink.CenterLine.localScale=new Vector3(.07f,.02f,fullD);Shrink.CenterLine.position=new Vector3(0,.012f,0);}
   for(int i=0;i<Walls.Length;i++){bool x=i<2;float sign=i%2==0?-1:1;var t=Walls[i];float h=x?Profile.WallHeight:i==2?Profile.NearWallHeight:Profile.NorthWallHeight;t.position=x?new Vector3(sign*(w+.1f),h*.5f,0):new Vector3(0,h*.5f,sign*(d+.1f));t.localScale=x?new Vector3(.2f,h,fullD+.4f):new Vector3(fullW+.4f,h,.2f);}
   for(int i=0;i<Lines.Length;i++){bool x=i<2;float sign=i%2==0?-1:1;var t=Lines[i];t.position=x?new Vector3(sign*(w-.035f),.018f,0):new Vector3(0,.018f,sign*(d-.035f));t.localScale=x?new Vector3(.07f,.012f,fullD):new Vector3(fullW,.012f,.07f);}
  }
  void OnDestroy(){if(PresentationPipeline&&QualitySettings.renderPipeline==PresentationPipeline)QualitySettings.renderPipeline=previousPipeline;if(movementCopy)Destroy(movementCopy);if(ballCopy)Destroy(ballCopy);if(shrinkCopy)Destroy(shrinkCopy);}
 }
}
