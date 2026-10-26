using UnityEngine;
namespace DodgeDislodge.M1
{
    [CreateAssetMenu(menuName="Dodge & Dislodge/Heal presentation")]
    public sealed class M1HealVisualSettings:ScriptableObject
    {
        public AnimationClip Enter,Loop,Exit;
        public GameObject UseProp;
        public Mesh Bandage,SuccessPlus,SuccessRing;
        public Material SuccessMaterial;
        [Range(.8f,1.2f)] public float SuccessSeconds=1f;
        [Range(6,10)] public int SuccessPlusCount=8;
        public Color SuccessColor=new Color(.16f,.9f,.3f,.72f);
        public float SuccessRingRadius=.68f,SuccessFloorLift=.018f,SuccessRise=.70f;
        public Material Cream;
        public float EnterSeconds=.6f,ExitSeconds=.4f,CancelBlendSeconds=.10f;
        public float PropScale=.70f;
        public Vector3 PropOffset=new Vector3(-.63f,.012f,.52f);
    }
}
