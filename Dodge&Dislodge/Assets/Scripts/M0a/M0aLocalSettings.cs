using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DodgeDislodge.M0a
{
    public static class M0aLocalSettings
    {
        public const string DisplayNameKey = "displayName";
        public const string SessionType = "dodge-dislodge-m0a";

        public static string Argument(string[] args, string key, string fallback)
        {
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == key && i + 1 < args.Length) return args[i + 1];
                if (args[i].StartsWith(key + "=", StringComparison.Ordinal))
                    return args[i].Substring(key.Length + 1);
            }
            return fallback;
        }

        public static bool ValidProfile(string value) =>
            !string.IsNullOrEmpty(value) && Regex.IsMatch(value, @"\A[A-Za-z0-9_-]{1,30}\z");

        public static string CleanDisplayName(string value)
        {
            var clean = Regex.Replace(value ?? "", @"[\p{C}]", "").Trim();
            return clean.Length <= 24 ? clean : clean.Substring(0, 24);
        }

        // Capsule radius is 0.5 m. Keep the entire capsule in its 10 x 12 m half.
        public static Vector3 ClampToHalf(Vector3 position, int side)
        {
            position.x = side == 0 ? Mathf.Clamp(position.x, -9.5f, -0.5f) : Mathf.Clamp(position.x, 0.5f, 9.5f);
            position.y = 1f;
            position.z = Mathf.Clamp(position.z, -5.5f, 5.5f);
            return position;
        }
    }
}
