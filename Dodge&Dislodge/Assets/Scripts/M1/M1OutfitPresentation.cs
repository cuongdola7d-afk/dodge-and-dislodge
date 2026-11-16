using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace DodgeDislodge.M1 {
 // Local visual selection, bound to the displayed skeleton (also the ragdoll replacement).
 // No Animator, collider or gameplay transforms are created here.
 public sealed class M1OutfitPresentation:MonoBehaviour {
  M1OutfitCatalog catalog; byte sex; SkinnedMeshRenderer body,shirt;
  bool replacesLower;int[] lowerSlots;
  static readonly Dictionary<Mesh,Mesh> lowerHidden=new Dictionary<Mesh,Mesh>();
  static readonly Dictionary<Mesh,Mesh> originals=new Dictionary<Mesh,Mesh>();
  public bool LowerGarmentHidden=>replacesLower;
  public static Mesh OriginalMesh(Mesh mesh)=>mesh&&originals.TryGetValue(mesh,out var original)?original:mesh;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetMasks(){
   foreach(var mesh in originals.Keys)if(mesh)Destroy(mesh);lowerHidden.Clear();originals.Clear();
  }
  public Mesh BodyMesh(Mesh mesh){
   mesh=OriginalMesh(mesh);if(!replacesLower||!mesh)return mesh;
   if(lowerHidden.TryGetValue(mesh,out var result))return result;
   result=Instantiate(mesh);result.name=mesh.name+" / outfit lower hidden";
   foreach(int slot in lowerSlots)if(slot<result.subMeshCount)result.SetTriangles(System.Array.Empty<int>(),slot);
   result.UploadMeshData(false);lowerHidden[mesh]=result;originals[result]=mesh;return result;
  }
  public void SyncBody(){if(body){var mesh=BodyMesh(body.sharedMesh);if(mesh!=body.sharedMesh)body.sharedMesh=mesh;}}
  public string ActiveId{get;private set;}
  public SkinnedMeshRenderer Shirt=>shirt;
  public Material[] SourceMaterials=>catalog?catalog.Resolve(ActiveId,sex)?.Materials:null;
  public static string RequestedFor(byte sex,bool local)=>local?M1AppearanceStore.SavedOutfit(sex):M1OutfitCatalog.Default(sex);
  public static M1OutfitPresentation Ensure(GameObject root,byte sex){
   var p=root.GetComponent<M1OutfitPresentation>();if(p)return p;
   p=root.AddComponent<M1OutfitPresentation>();p.sex=sex;p.catalog=Resources.Load<M1OutfitCatalog>("OutfitCatalog");
   p.body=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name.Contains("Body"));
   if(p.body)p.lowerSlots=p.body.sharedMaterials.Select((m,i)=>new{m,i}).Where(x=>x.m&&(x.m.name.Contains("Shorts")||x.m.name.Contains("Waistband")||x.m.name.Contains("HemCream"))).Select(x=>x.i).ToArray();
   return p;
  }
  public void Apply(string requested){
   if(!catalog||!body)return;var item=catalog.Resolve(requested,sex);if(item==null)return;
   replacesLower=item.ReplacesLowerGarment;SyncBody();if(item.Id==ActiveId)return;
   if(!item.Mesh){if(shirt)shirt.gameObject.SetActive(false);ActiveId=item.Id;return;}
   var bones=item.Bones.Select(n=>body.bones.FirstOrDefault(b=>b&&b.name==n)).ToArray();
   if(bones.Any(b=>!b)){Debug.LogError("[Outfit] Skeleton binding failed: "+item.Id);return;}
   if(!shirt){var go=new GameObject("Outfit / visual only");go.layer=body.gameObject.layer;
    go.transform.SetParent(body.transform,false);shirt=go.AddComponent<SkinnedMeshRenderer>();
    shirt.updateWhenOffscreen=true;shirt.forceMatrixRecalculationPerRender=true;shirt.quality=SkinQuality.Bone4;
    shirt.shadowCastingMode=body.shadowCastingMode;shirt.receiveShadows=body.receiveShadows;shirt.renderingLayerMask=body.renderingLayerMask;
   }
   shirt.sharedMesh=item.Mesh;shirt.bones=bones;shirt.rootBone=body.rootBone;shirt.sharedMaterials=item.Materials.Select(M1ToyLook.Present).ToArray();
   shirt.localBounds=new Bounds(Vector3.up,Vector3.one*4);shirt.gameObject.SetActive(true);ActiveId=item.Id;
  }
 }
}
