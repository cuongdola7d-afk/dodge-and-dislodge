using UnityEngine;
namespace DodgeDislodge.M1 {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Worn glove")]
 public sealed class M1GloveVisualSettings:ScriptableObject {
 public GameObject Prefab;public float Scale=.30f;public Vector3 LocalPosition=new Vector3(0,-.055f,0),LocalEuler;public Vector3 BallContact=new Vector3(-.065f,.14f,-.02f);public Vector3 GlueSupport=new Vector3(0,.16f,.035f);public Vector3 GlueLaunchOffset=new Vector3(0,.05f,.025f);
 }
}
