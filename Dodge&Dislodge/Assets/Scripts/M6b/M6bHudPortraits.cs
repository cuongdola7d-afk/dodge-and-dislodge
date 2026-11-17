using System;
using DodgeDislodge.M1;
using UnityEngine;

namespace DodgeDislodge.M6b
{
    // Pre-painted HUD portraits, one per hair style (both sexes share one table: hair ids are sex-specific).
    // Written by tools/art/import_portraits.py (Resources/HudPortraits.asset); images face the viewer's RIGHT.
    // Local presentation only: the id comes from the already replicated M0aCapsule.HairId / CharacterChoice.
    [CreateAssetMenu(menuName = "Dodge & Dislodge/HUD portraits")]
    public sealed class M6bHudPortraits : ScriptableObject
    {
        [Serializable] public struct Entry { public string HairId; public Texture2D Texture; public bool Painted; }
        public Entry[] Entries = Array.Empty<Entry>();

        public Texture2D Find(string hairId, byte sex)
        {
            var catalog = Resources.Load<M1HairCatalog>("HairCosmeticCatalog");
            string id = catalog ? catalog.Resolve(hairId, sex)?.Id : hairId; // "hair.default" / wrong-sex ids -> that sex's default
            return Lookup(id) ?? Lookup(M1HairCatalog.Default(sex));
        }
        Texture2D Lookup(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var e in Entries) if (e.HairId == id && e.Texture) return e.Texture;
            return null;
        }
    }
}
