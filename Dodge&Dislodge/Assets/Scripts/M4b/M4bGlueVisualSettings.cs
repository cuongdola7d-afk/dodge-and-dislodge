using UnityEngine;
namespace DodgeDislodge.M4b {
 [CreateAssetMenu(menuName="Dodge & Dislodge/Glue presentation")]
 public sealed class M4bGlueVisualSettings:ScriptableObject {
 public AnimationClip Aim,Throw;public GameObject Grenade;public Material Line,Puddle;public Mesh PuddleMesh,Droplet;
 public float PropScale=.42f,BlendSeconds=.12f,RecoverSeconds=.22f,FloorLift=.018f,SplashSeconds=.36f,FadeSeconds=.18f;
 }
}
