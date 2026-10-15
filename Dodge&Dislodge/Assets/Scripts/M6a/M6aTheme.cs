using UnityEngine;
using UnityEngine.Rendering;
namespace DodgeDislodge.M6a
{
    [CreateAssetMenu(menuName = "Dodge & Dislodge/M6a UI theme")]
    public sealed class M6aTheme : ScriptableObject
    {
        public Color Ink = new Color32(9, 39, 70, 255);
        public Color Paper = new Color32(255, 247, 228, 255);
        public Color Blue = new Color32(0, 162, 228, 255);
        public Color Orange = new Color32(255, 137, 46, 255);
        public Font Font;
        [Range(1, 1.3f)] public float HoverScale = 1.1f;
        [Range(8, 40)] public float Spacing = 24;
        [Min(2)] public float SlideSeconds = 14;
        [Min(.1f)] public float FadeSeconds = 3;
        [Header("M6a presentation only (does not change gameplay clocks)")]
        [Range(30, 120)] public int TargetFramesPerSecond = 60;
        public bool VSyncWhenExactMultiple = false;
        public RenderPipelineAsset LowQualityPipeline;
        public bool SkipCoveredWorld = true;
        [Range(.05f, .25f)] public float StatusRefreshSeconds = .1f;
        public Texture2D[] Backgrounds;
        public Texture2D BluePortrait, OrangePortrait, SettingsIcon, HelpIcon, BallIcon, CodeIcon, CopyIcon, Connector, TriangleIcon;
    }
}
