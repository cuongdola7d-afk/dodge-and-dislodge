using System.Linq;
using UnityEngine;
namespace DodgeDislodge.M1 {
 // One accessory, skinned to this displayed body (including replacement ragdoll). The ID is the owner's
 // applied choice published by player identity (M0aCapsule.AccessoryId); RequestedFor is the pre-spawn fallback.
 // This component has no colliders, rigidbodies, input, animation graph or network state of its own.
 public sealed class M1AccessoryPresentation:MonoBehaviour {
  M1AccessoryCatalog catalog;SkinnedMeshRenderer body,visual;byte sex;
  int hemShape=-1,beltShape=-1;float hemPhase,hemActivity;M1OutfitPresentation outfit;
  public string ActiveId{get;private set;}=M1AccessoryCatalog.None;
  public SkinnedMeshRenderer Visual=>visual;
  public Material[] SourceMaterials=>catalog?catalog.Resolve(ActiveId,sex)?.Materials:null;
  public int VisibleCount=>visual&&visual.enabled&&visual.gameObject.activeInHierarchy?1:0;
  public static string RequestedFor(byte sex,bool local)=>local?M1AppearanceStore.SavedAccessory(sex):M1AccessoryCatalog.None;
  public static M1AccessoryPresentation Ensure(GameObject root,byte sex){
   var p=root.GetComponent<M1AccessoryPresentation>();if(p)return p;
   p=root.AddComponent<M1AccessoryPresentation>();p.sex=sex;p.catalog=Resources.Load<M1AccessoryCatalog>("AccessoryCatalog");
   p.body=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name.Contains("Body"));p.outfit=root.GetComponent<M1OutfitPresentation>();return p;
  }
  public void Apply(string requested){
   if(!body||!catalog)return;var item=catalog.Resolve(requested,sex);if(item==null)return;
   if(item.Id==ActiveId&&(item.Id==M1AccessoryCatalog.None||visual)){FitOutfit();return;}
   if(!item.Mesh){if(visual)visual.gameObject.SetActive(false);ActiveId=item.Id;return;}
   var bones=item.Bones.Select(n=>body.bones.FirstOrDefault(b=>b&&b.name==n)).ToArray();
   if(bones.Any(b=>!b)){Debug.LogError("[Accessory] Missing bone: "+item.Id);return;}
   if(!visual){var go=new GameObject("Accessory / visual only");go.layer=body.gameObject.layer;go.transform.SetParent(body.transform,false);visual=go.AddComponent<SkinnedMeshRenderer>();
    visual.updateWhenOffscreen=true;visual.forceMatrixRecalculationPerRender=true;visual.quality=SkinQuality.Bone4;
    visual.shadowCastingMode=body.shadowCastingMode;visual.receiveShadows=body.receiveShadows;visual.renderingLayerMask=body.renderingLayerMask;
   }
   visual.sharedMesh=item.Mesh;visual.sharedMaterials=item.Materials.Select(M1ToyLook.Present).ToArray();visual.bones=bones;visual.rootBone=body.rootBone;
   hemShape=item.Mesh.GetBlendShapeIndex("CapeHemSway");beltShape=item.Mesh.GetBlendShapeIndex("BeltClothFit");hemActivity=hemPhase=0;
   for(int i=0;i<item.Mesh.blendShapeCount;i++)visual.SetBlendShapeWeight(i,0);
   visual.localBounds=new Bounds(Vector3.up,Vector3.one*4);visual.gameObject.SetActive(true);ActiveId=item.Id;FitOutfit();
  }
  void FitOutfit(){
   if(!visual||beltShape<0||!outfit)return;
   string id=outfit.ActiveId??"";visual.SetBlendShapeWeight(beltShape,id.Contains("default")?0:100);
  }
  // A small cloth-only morph after the approved skeleton pose. Uses the presentation clock.
  public void AnimateCape(float dt,float activity,bool paused,bool reset){
   if(!visual||hemShape<0||!visual.gameObject.activeSelf)return;
   if(reset){hemActivity=hemPhase=0;visual.SetBlendShapeWeight(hemShape,0);}
   if(paused||dt<=0)return;
   dt=Mathf.Min(dt,.1f);hemActivity=Mathf.MoveTowards(hemActivity,Mathf.Clamp01(activity),dt*5);
   hemPhase=Mathf.Repeat(hemPhase+dt*1.6f,1);visual.SetBlendShapeWeight(hemShape,hemActivity*(.5f+.5f*Mathf.Sin(hemPhase*Mathf.PI*2))*100);
  }
 }
}
