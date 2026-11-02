using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace DodgeDislodge.M1 {
 public sealed class M1WornGlove:System.IDisposable {
 readonly M1GloveVisualSettings settings;GameObject prop;readonly SkinnedMeshRenderer[] skins;readonly Transform hand;readonly HashSet<Mesh> unchanged=new HashSet<Mesh>();readonly Dictionary<Mesh,Mesh> variants=new Dictionary<Mesh,Mesh>();readonly Dictionary<Mesh,Mesh> originals=new Dictionary<Mesh,Mesh>();
 public M1WornGlove(Transform root,SkinnedMeshRenderer[] skins){settings=Resources.Load<M1GloveVisualSettings>("GloveVisualSettings");this.skins=skins;hand=root.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Hand.R");}
 public bool Visible=>prop&&prop.activeInHierarchy;
 public Renderer[] Renderers{get;private set;}
 public void Restore(){foreach(var s in skins)if(s&&originals.TryGetValue(s.sharedMesh,out var source))s.sharedMesh=source;}
 public void Draw(bool active,int layer){Restore();if(!settings)return;if(active&&!prop){prop=Object.Instantiate(settings.Prefab,hand,false);prop.name="Worn power glove cosmetic ONLY";prop.transform.localPosition=settings.LocalPosition;prop.transform.localRotation=Quaternion.Euler(settings.LocalEuler);prop.transform.localScale=Vector3.one*settings.Scale;foreach(var t in prop.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;Renderers=prop.GetComponentsInChildren<Renderer>(true);}
 if(prop)prop.SetActive(active);if(!active)return;
 foreach(var skin in skins){int index=System.Array.IndexOf(skin.bones,hand);if(index<0)continue;var mesh=skin.sharedMesh;if(unchanged.Contains(mesh))continue;if(!variants.TryGetValue(mesh,out var variant)){var weights=mesh.boneWeights;
 bool Palm(int v){var w=weights[v];return w.boneIndex0==index&&w.weight0>.7f||w.boneIndex1==index&&w.weight1>.7f||w.boneIndex2==index&&w.weight2>.7f||w.boneIndex3==index&&w.weight3>.7f;}
 if(!Enumerable.Range(0,weights.Length).Any(Palm)){unchanged.Add(mesh);continue;}variant=Object.Instantiate(mesh);variant.name=mesh.name+"_HiddenRightPalm";
 for(int sub=0;sub<mesh.subMeshCount;sub++){var tri=mesh.GetTriangles(sub);var keep=new List<int>();for(int i=0;i<tri.Length;i+=3)if(!(Palm(tri[i])&&Palm(tri[i+1])&&Palm(tri[i+2]))){keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);}variant.SetTriangles(keep,sub,false);}variants[mesh]=variant;originals[variant]=mesh;}
 skin.sharedMesh=variant;}
 }
 public void Dispose(){Restore();if(prop)Object.Destroy(prop);foreach(var m in variants.Values)Object.Destroy(m);variants.Clear();originals.Clear();}
 }
}
