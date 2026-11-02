using System;
using DodgeDislodge.M1;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DodgeDislodge.M6b
{
    [CreateAssetMenu(menuName = "Dodge & Dislodge/Graphics/Low High profile")]
    public sealed class M6bGraphicsProfile : ScriptableObject
    {
        public UniversalRenderPipelineAsset HighPipeline;
        public M1ToyLookSettings HighLighting;
        public VolumeProfile LowGrading, HighGrading;
        public Color FillColor=new Color(.86f,.93f,1);
        public Vector3 FillEuler=new Vector3(22,-55,0);
        public float FillIntensity;
        [Serializable] public struct MaterialPair { public Material Low, High; }
        public MaterialPair[] Materials = Array.Empty<MaterialPair>();
    }
}
