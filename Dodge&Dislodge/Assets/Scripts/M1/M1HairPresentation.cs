using System;
using System.Linq;
using UnityEngine;
namespace DodgeDislodge.M1 {
 // Binds the requested ID without writing network state. Spawned players get it from identity;
 // RequestedFor remains the offline/preview fallback, not a remote-player data source.
 // All three presentation paths use this same binding, including the ragdoll replacement instance.
 public sealed class M1HairPresentation:MonoBehaviour {
  public const string IvyId="hair.ivy_league.brown.v1";
  public static string OverrideId;
  public static string DebugOverrideId;
  static M1CharacterTestSettings settings;static string argument;
  static M1HairCatalog catalog;
  public static string RequestedId {
   get {if(!settings)settings=Resources.Load<M1CharacterTestSettings>("CharacterTestSettings");
    if(argument==null)argument=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-hair","");
    return OverrideId??(!string.IsNullOrEmpty(argument)?argument:M1AppearanceStore.SavedHair(M1AppearanceStore.EffectiveCharacter));}
  }
  public static string RequestedFor(byte sex,bool local){
   if(!local)return sex==1?"hair.default.female":"hair.default.male";
   if(argument==null)argument=DodgeDislodge.M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(),"-dd-hair","");
   return OverrideId??(!string.IsNullOrEmpty(argument)?argument:M1AppearanceStore.SavedHair(sex));
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void Reset(){OverrideId=DebugOverrideId=null;settings=null;argument=null;catalog=null;supports.Clear();}
  public string ActiveId {get;private set;}
  public Renderer ActiveRenderer {get;private set;}
  public Transform Head {get;private set;}
  public int ActiveChoiceCount=>known.Count(r=>r&&r.gameObject.activeSelf&&r.enabled);
  Renderer[] known=Array.Empty<Renderer>();MeshRenderer extra;MeshFilter extraFilter;byte sex;bool visible;bool bound;
  static readonly System.Collections.Generic.Dictionary<Mesh,Vector3[]> supports=new System.Collections.Generic.Dictionary<Mesh,Vector3[]>();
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
   var item=catalog.Items.FirstOrDefault(i=>i.HeadLocalMesh&&(sex==1?i.Female:i.Male));
   if(item!=null&&item.HeadLocalMesh){
    var go=new GameObject("Hair cosmetic / head attachment");go.transform.SetParent(Head,false);go.layer=body.gameObject.layer;
    extraFilter=go.AddComponent<MeshFilter>();extraFilter.sharedMesh=item.HeadLocalMesh;extra=go.AddComponent<MeshRenderer>();extra.sharedMaterial=item.Material;
    extra.shadowCastingMode=body.shadowCastingMode;extra.receiveShadows=body.receiveShadows;extra.renderingLayerMask=body.renderingLayerMask;
    known=known.Concat(new Renderer[]{extra}).ToArray();go.SetActive(false);
   }
   bound=true;Apply(sex==1?"hair.default.female":"hair.default.male",true);
  }
  static Vector3[] SupportFor(Mesh mesh){
    if(supports.TryGetValue(mesh,out var cached))return cached;
    var vertices=mesh.vertices;var points=new System.Collections.Generic.List<Vector3>(26);
    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(x!=0||y!=0||z!=0){
     var d=new Vector3(x,y,z);float score=float.NegativeInfinity;Vector3 best=default;
     foreach(var p in vertices){float a=Vector3.Dot(p,d);if(a>score){score=a;best=p;}}points.Add(best);
    }var result=points.ToArray();supports[mesh]=result;return result;
  }
  public void Apply(string requested,bool show){
   if(!bound)return;var item=catalog.Resolve(requested,sex);if(item==null)return;
   if(ActiveId==item.Id&&visible==show)return;
   ActiveId=item.Id;visible=show;ActiveRenderer=null;
   if(item.HeadLocalMesh&&extra){
    extraFilter.sharedMesh=item.HeadLocalMesh;var material=item.Material;var look=M1ToyLook.Settings;
    if(look&&M1ToyLook.MaterialsEnabled){int index=Array.IndexOf(look.Originals,material);if(index>=0&&index<look.Trial.Length)material=look.Trial[index];}
    extra.sharedMaterial=DodgeDislodge.M6b.M6bGraphics.Resolve(material);support=SupportFor(item.HeadLocalMesh);
   }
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
