using UnityEngine;

namespace DodgeDislodge.M4b
{
    // Presentation assets only. Identity, floor position and lifetime remain in M4bSnapshot.
    public static class M4bPickupVisual
    {
        static readonly GameObject[] prefabs = new GameObject[4];
        static readonly bool[] loaded = new bool[4];
        public const float FloorClearance = .012f;

        public static GameObject Prefab(M4bKind kind)
        {
            int index = (int)kind;
            if (index < 1 || index > 3) return null;
            if (!loaded[index])
            {
                string name = kind == M4bKind.Heal ? "DD_Healpack" :
                    kind == M4bKind.Glove ? "DD_PowerGlove" : "DD_GlueGrenade";
                prefabs[index] = Resources.Load<GameObject>("SupportItems/" + name);
                loaded[index] = true;
                if (!prefabs[index]) Debug.LogWarning("[M4b visual] Missing pickup model: " + name);
            }
            return prefabs[index];
        }

        public static bool Attach(M4bKind kind, Transform gameplayRoot)
        {
            var prefab = Prefab(kind);
            if (!prefab) return false;
            var visual = Object.Instantiate(prefab, gameplayRoot, false);
            visual.name = prefab.name;
            visual.transform.localPosition = Vector3.up * FloorClearance;
            return true;
        }
    }
}
