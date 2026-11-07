using System;
using System.Linq;
using UnityEngine;
namespace DodgeDislodge.M1 {
 // Local presentation trial. Selection is NOT replicated and never writes identity/network data.
 // All three presentation paths use this same binding, including the ragdoll replacement instance.
 public sealed class M1HairPresentation:MonoBehaviour {
  public const string IvyId="hair.ivy_league.brown.v1";
  public static string OverrideId;
  static M1CharacterTestSettings settings;static string argument;
  static M1HairCatalog catalog;
  public static string RequestedId {
   get {if(!settings)settings=Resources.Load<M1CharacterTestSettings>("CharacterTestSettings");
    if(argument==null)argument=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-hair","");
    return OverrideId??(!string.IsNullOrEmpty(argument)?argument:settings?settings.HairId:"hair.default");}
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void Reset(){OverrideId=null;settings=null;argument=null;catalog=null;}
  public string ActiveId {get;private set;}
  public Renderer ActiveRenderer {get;private set;}
  public Transform Head {get;private set;}
  public int ActiveChoiceCount=>known.Count(r=>r&&r.gameObject.activeSelf&&r.enabled);
  Renderer[] known=Array.Empty<Renderer>();MeshRenderer extra;byte sex;bool visible;bool bound;
  Vector3[] support=Array.Empty<Vector3>();
  public static M1HairPresentation Ensure(GameObject root,byte sex){
   var h=root.GetComponent<M1HairPresentation>();if(!h)h=root.AddComponent<M1HairPresentation>();
   if(!h.bound)h.Bind(sex);return h;
  }
  void Bind(byte choice){
   sex=choice;if(!catalog)catalog=Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
   var skins=GetComponentsInChildren<SkinnedMeshRenderer>(true);
   var body=skins.FirstOrDefault(r=>r.name.Contains("Body"));if(!body||!catalog)return;
   Head=body.bones.FirstOrDefault(t=>t.name=="Head");if(!Head)return;
   // These are audited exported object names, not a spatial/color vertex heuristic.
   known=skins.Where(r=>r.name=="DD_Female_Hair"||r.name=="DD_CurrentHair_Crouch_v011"||r.name=="DD_Mohawk_Crouch_v011"||r.name=="DD_TwinBuns_Crouch_v011"||r.name=="DD_Curls_Crouch_v011").Cast<Renderer>().ToArray();
   foreach(var s in known.OfType<SkinnedMeshRenderer>()){s.updateWhenOffscreen=true;s.forceMatrixRecalculationPerRender=true;}
   var item=catalog.Resolve(IvyId,sex);
   if(item!=null&&item.HeadLocalMesh){
    var go=new GameObject("Hair cosmetic / "+IvyId);go.transform.SetParent(Head,false);go.layer=body.gameObject.layer;
    go.AddComponent<MeshFilter>().sharedMesh=item.HeadLocalMesh;extra=go.AddComponent<MeshRenderer>();extra.sharedMaterial=item.Material;
    extra.shadowCastingMode=body.shadowCastingMode;extra.receiveShadows=body.receiveShadows;extra.renderingLayerMask=body.renderingLayerMask;
    known=known.Concat(new Renderer[]{extra}).ToArray();go.SetActive(false);
    var vertices=item.HeadLocalMesh.vertices;var points=new System.Collections.Generic.List<Vector3>(26);
    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(x!=0||y!=0||z!=0){
     var d=new Vector3(x,y,z);float score=float.NegativeInfinity;Vector3 best=default;
     foreach(var p in vertices){float a=Vector3.Dot(p,d);if(a>score){score=a;best=p;}}points.Add(best);
    }support=points.ToArray();
   }
   bound=true;Apply(RequestedId,true);
  }
  public void Apply(string requested,bool show){
   if(!bound)return;var item=catalog.Resolve(requested,sex);if(item==null)return;
   if(ActiveId==item.Id&&visible==show)return;
   ActiveId=item.Id;visible=show;ActiveRenderer=null;
   string name=sex==1?item.FemaleRenderer:item.MaleRenderer;
   foreach(var r in known){bool selected=item.HeadLocalMesh?r==extra:r.name==name;r.gameObject.SetActive(show&&selected);if(selected)ActiveRenderer=r;}

  }
  // Presentation floor/halo support only, matching the existing ragdoll skin samples.
  public void ExtendVisualBounds(ref float bottom,ref float top){
   if(!extra||!extra.gameObject.activeSelf)return;
   foreach(var p in support){float y=Head.TransformPoint(p).y;bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
  }
 }
}
