using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    [CreateAssetMenu(menuName = "Dodge & Dislodge/HUD style")]
    public sealed class M6bHudStyle : ScriptableObject
    {
        public Color Paper = new Color32(255,243,223,255), Ink = new Color32(21,50,79,255);
        public Color Blue = new Color32(25,118,232,255), Orange = new Color32(255,139,44,255), Coral = new Color32(255,93,77,255);
        public Color Stamina = new Color32(101,232,79,255), StaminaTrack = new Color32(18,51,37,255);
        public Texture2D MalePortrait, FemalePortrait, HealIcon, GloveIcon, GlueIcon;
        public Texture2D BlueHeart, CoralHeart, EmptyHeart;
        public Font HeadingFont, BodyFont;
        [Tooltip("UI units at the existing 1920x1080 panel reference resolution.")]
        public float RingDiameter = 36, RingThickness = 5, RingGap = 7;
        [Tooltip("World-space body envelope, independent of the head animation and hitbox.")]
        public float BodyHalfWidth = .56f, BodyAnchorHeight = 1.04f, CrouchAnchorDrop = .57f;
        public float FullHoldSeconds = .8f, FadeSeconds = .18f;
    }
    public static class M6bHudTypography
    {
        public static void Apply(VisualElement element, Font face)
        {
            if (element == null || !face) return;
            element.style.unityFont = face;
            element.style.unityFontDefinition = FontDefinition.FromFont(face);
            // The asset is already ExtraBold 800: avoid synthetic bold and inherited tracking.
            element.style.unityFontStyleAndWeight = FontStyle.Normal;
            element.style.letterSpacing = 0;
            element.style.wordSpacing = 0;
        }
    }
}
