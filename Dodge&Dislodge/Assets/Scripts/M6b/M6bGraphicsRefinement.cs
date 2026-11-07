using System;
using UnityEngine;
using UnityEngine.Rendering;
using DodgeDislodge.M1;
namespace DodgeDislodge.M6b {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Graphics refinement")]
 public sealed class M6bGraphicsRefinement:ScriptableObject {
  public bool Enabled=true;
  [Serializable] public struct Surface {public Material Original,Low,High;}
  public Surface[] Surfaces=Array.Empty<Surface>();
  public M1ToyLookSettings LowLighting,HighLighting;
  public VolumeProfile LowGrading,HighGrading;
  public Cubemap RoomReflection;
  public Color FillColor=new Color(.84f,.92f,1);
  public float FillIntensity=.34f;
  public Color PreviewKey=new Color(1,.96f,.88f),PreviewFill=new Color(.83f,.91f,1);
  public float PreviewKeyIntensity=1.35f,PreviewFillIntensity=.58f,PreviewReflection=.50f;
  public Vector3 PreviewFillEuler=new Vector3(-18,-145,0);
  public bool PreviewOwnSun;
  public Vector3 PreviewKeyEuler=new Vector3(30,150,0);
  public float PreviewContactOpacity=1;
  public bool PreviewSoleContact;
  public Color PreviewSky=new Color(.72f,.78f,.85f),PreviewEquator=new Color(.57f,.60f,.64f),PreviewGround=new Color(.43f,.40f,.35f);
  public Material Resolve(Material original,bool high){foreach(var s in Surfaces)if(s.Original==original)return high?s.High:s.Low;return null;}
 }
}
