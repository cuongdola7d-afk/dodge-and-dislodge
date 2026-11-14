using System;
using UnityEngine;
using UnityEngine.UIElements;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
namespace DodgeDislodge.M6b {
 // Screen-space labels project the final rendered head after animation/ragdoll presentation.
 [DefaultExecutionOrder(1200)]public sealed class M6bPlayerNameTags:MonoBehaviour {
  sealed class Anchor {
   public GameObject Root;public Transform Head;public SkinnedMeshRenderer Body;public SkinnedMeshRenderer[] Skins;public int Key;public Bounds Bounds;public bool HasBounds;
  }
  readonly Anchor[] anchors={new Anchor(),new Anchor()};readonly Label[] labels=new Label[2];VisualElement layer;M0aSessionController controller;
  public bool Visible{get;private set;}
  public void Initialize(VisualElement parent,M0aSessionController controller){
   this.controller=controller;layer=new VisualElement{name="player-name-tags",pickingMode=PickingMode.Ignore};layer.style.position=Position.Absolute;layer.style.left=layer.style.right=layer.style.top=layer.style.bottom=0;parent.Add(layer);
   for(int i=0;i<2;i++){
    var label=new Label{name="player-name-"+i,pickingMode=PickingMode.Ignore,focusable=false};label.style.position=Position.Absolute;label.style.width=320;label.style.height=36;label.style.fontSize=26;label.style.color=new Color(.015f,.02f,.025f);label.style.unityTextAlign=TextAnchor.MiddleCenter;
    M6bHudTypography.Apply(label,Resources.Load<M6bHudStyle>("HudStyle")?.HeadingFont);
    label.style.unityTextOutlineColor=new Color(1,.98f,.91f,.92f);label.style.unityTextOutlineWidth=.35f;label.style.whiteSpace=WhiteSpace.NoWrap;label.style.textOverflow=TextOverflow.Ellipsis;layer.Add(label);labels[i]=label;
   }
  }
  static int MeshKey(Renderer r){if(r is SkinnedMeshRenderer skin)return skin.sharedMesh?skin.sharedMesh.GetEntityId().GetHashCode():0;if(r){var filter=r.GetComponent<MeshFilter>();return filter&&filter.sharedMesh?filter.sharedMesh.GetEntityId().GetHashCode():0;}return 0;}
  static void Encapsulate(Anchor a,Vector3 p){if(!a.HasBounds){a.Bounds=new Bounds(p,Vector3.zero);a.HasBounds=true;}else a.Bounds.Encapsulate(p);}
  static void Cache(Anchor a,GameObject root){
   if(a.Root!=root){a.Root=root;a.Skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);a.Body=Array.Find(a.Skins,r=>r.name.Contains("Body"));a.Head=a.Body?Array.Find(a.Body.bones,b=>b&&b.name=="Head"):null;a.Key=int.MinValue;}
   if(!a.Head)return;var hair=root.GetComponent<M1HairPresentation>();var accessory=root.GetComponent<M1AccessoryPresentation>();int key=MeshKey(a.Body)*397^MeshKey(hair?hair.ActiveRenderer:null)^MeshKey(accessory?accessory.Visual:null);
   if(key==a.Key)return;a.Key=key;a.HasBounds=false;a.Skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   foreach(var skin in a.Skins){
    if(!skin.enabled||!skin.gameObject.activeInHierarchy||!skin.sharedMesh||!skin.sharedMesh.isReadable)continue;
    int head=Array.IndexOf(skin.bones,a.Head);if(head<0)continue;var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes[head];
    for(int i=0;i<vertices.Length&&i<weights.Length;i++){var w=weights[i];float amount=(w.boneIndex0==head?w.weight0:0)+(w.boneIndex1==head?w.weight1:0)+(w.boneIndex2==head?w.weight2:0)+(w.boneIndex3==head?w.weight3:0);if(amount>.98f)Encapsulate(a,bind.MultiplyPoint3x4(vertices[i]));}
   }
   if(hair&&hair.ActiveRenderer is MeshRenderer rigid){var filter=rigid.GetComponent<MeshFilter>();if(filter&&filter.sharedMesh){var bounds=filter.sharedMesh.bounds;for(int i=0;i<8;i++){var p=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));Encapsulate(a,a.Head.InverseTransformPoint(rigid.transform.TransformPoint(p)));}}}
  }
  void LateUpdate(){
   if(layer==null||controller==null)return;var match=M0bMatchState.FindFor(controller.Netcode);var camera=M1Prototype.Instance?.CourtCamera?M1Prototype.Instance.CourtCamera:Camera.main;
   Visible=!controller.FrontendVisible&&match?.Ready==true&&match.Snapshot.Phase!=M0bPhase.Waiting&&camera;
   layer.style.display=Visible?DisplayStyle.Flex:DisplayStyle.None;if(!Visible)return;for(int i=0;i<2;i++)labels[i].style.display=DisplayStyle.None;
   float width=layer.resolvedStyle.width,height=layer.resolvedStyle.height;if(width<=0||height<=0)return;
   foreach(var obj in controller.Netcode.SpawnManager.SpawnedObjects.Values){
    var identity=obj.GetComponent<M0aCapsule>();var visual=obj.GetComponent<M1CharacterVisual>();if(!identity||!visual)continue;int slot=match.FindSlot(identity.AuthenticationId);if(slot<0)continue;
    GameObject root=visual.ModelVisible?visual.Character.gameObject:match.GetComponent<M3State>()?.Model(slot)?.Root;if(!root||!root.activeInHierarchy)continue;
    var a=anchors[slot];Cache(a,root);if(!a.Head||!a.HasBounds)continue;float top=float.NegativeInfinity;
    for(int i=0;i<8;i++){var p=a.Bounds.center+Vector3.Scale(a.Bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));top=Mathf.Max(top,a.Head.TransformPoint(p).y);}
    var point=a.Head.position;point.y=top+.10f;var screen=camera.WorldToViewportPoint(point);if(screen.z<=0)continue;
    var label=labels[slot];label.text=identity.NetworkDisplayName;label.tooltip=identity.NetworkDisplayName;label.style.fontSize=label.text.Length>18?22:26;label.style.left=screen.x*width-160;label.style.top=(1-screen.y)*height-36;label.style.display=DisplayStyle.Flex;
   }
  }
 }
}
