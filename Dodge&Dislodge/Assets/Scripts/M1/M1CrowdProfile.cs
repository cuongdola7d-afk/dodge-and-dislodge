using System;
using UnityEngine;

namespace DodgeDislodge.M1
{
    [CreateAssetMenu(menuName="Dodge & Dislodge/Crowd presentation")]
    public sealed class M1CrowdProfile : ScriptableObject
    {
        [Serializable] public struct Replacement { public Mesh Original, Architecture; }
        [Serializable] public struct Seat { public Vector3 Origin, Head; public float Size; public int Seed; }
        [Serializable] public struct Part
        {
            public int Start, Count, Person, Kind, Side;
            public Vector3 Pivot, Direction;
        }
        public Replacement[] Replacements;
        public Mesh Crowd;
        public Material[] Materials;
        public Seat[] Seats;
        public Part[] Parts;
        [Range(.1f,.5f)] public float BackgroundActiveFraction=.30f;
        [Min(1)] public float ActionSeconds=4.1f;
        [Range(.1f,1)] public float BlendSeconds=.45f;
        [Min(.1f)] public float HitCooldown=2.0f;
        [Range(0,1)] public float HitDensity=.60f, EliminationDensity=.75f, ResultDensity=.86f;
        [Min(.1f)] public float HitSeconds=3.2f, ResultSeconds=5.0f;
        [Range(0,1)] public float GroupDelay=.5f;
        [Range(15,60)] public int UpdatesPerSecond=30;
    }
}
