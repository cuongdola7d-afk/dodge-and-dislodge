using UnityEngine;
namespace DodgeDislodge.M2 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Charge aim indicator")]
 public sealed class M2ChargeAimSettings:ScriptableObject {
  public Material Material;
  public Gradient Low=new Gradient{colorKeys=new[]{new GradientColorKey(new Color(1,.93f,.52f),0),new GradientColorKey(new Color(1,.75f,.06f),1)},alphaKeys=new[]{new GradientAlphaKey(.22f,0),new GradientAlphaKey(.8f,1)}};
  public Gradient High=new Gradient{colorKeys=new[]{new GradientColorKey(new Color(1,.5f,.44f),0),new GradientColorKey(new Color(1,.08f,.12f),1)},alphaKeys=new[]{new GradientAlphaKey(.22f,0),new GradientAlphaKey(.8f,1)}};
  [Range(0,1)]public float Opacity=.8f;
  [Min(.001f)]public float Width=.42f;
  [Min(.01f)]public float MinimumLength=3f,MaximumLength=18f;
  [Tooltip("Gap from the held ball's forward surface; LOW projects this point onto the floor.")]
  [Min(0)]public float StartOffset=.01f;
  public float GroundY;
  [Min(.001f)]public float LowLift=.025f;
  [Range(0,.1f)]public float LengthSmoothSeconds=.02f;
 }
}
