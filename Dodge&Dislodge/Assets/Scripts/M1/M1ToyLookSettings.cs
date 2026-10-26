using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Art/Male toy look trial")]
 public sealed class M1ToyLookSettings:ScriptableObject {
  public bool EnableMaterials,EnableLighting;
  public Material[] Originals,Trial;
  public Cubemap Reflection;
  public Color Sky=new Color(.68f,.75f,.83f),Equator=new Color(.50f,.56f,.64f),Ground=new Color(.42f,.46f,.52f);
  public Color KeyColor=new Color(1,.97f,.93f);
  public Vector3 KeyEuler=new Vector3(48,-32,0);
  public float KeyIntensity=1.5f,ShadowStrength=.45f,ReflectionIntensity=1f;
  public Texture2D WindowCookie;
  public Vector2 CookieSize=new Vector2(42,38),CookieOffset;
  public Vector3 CookieOrigin=new Vector3(0,12,0);
  public float ShadowBias=.025f,ShadowNormalBias=.12f;
  public bool CustomShadowBias;
 }
}
