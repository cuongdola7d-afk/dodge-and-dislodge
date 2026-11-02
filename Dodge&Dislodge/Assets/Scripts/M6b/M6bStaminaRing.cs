using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    // Screen-space vector geometry; no textures/materials/objects created per frame.
    public sealed class M6bStaminaRing : VisualElement
    {
        public float Fraction { get; private set; }
        public M6bHudStyle Style;
        public M6bStaminaRing()
        {
            name = "local-stamina-ring"; pickingMode = PickingMode.Ignore; focusable = false; tabIndex = -1;
            style.position = Position.Absolute; style.display = DisplayStyle.None;
            generateVisualContent += Draw;
        }
        public void SetFraction(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - Fraction) < .0001f) return;
            Fraction = value; MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext context)
        {
            if (!Style) return;
            var p = context.painter2D;
            var center = contentRect.center;
            float width = Mathf.Max(2, Style.RingThickness), radius = contentRect.width * .5f - width * .5f - 1.5f;
            p.lineCap = LineCap.Butt;
            Arc(Style.StaminaTrack, width, 360);
            if (Fraction > .0001f) Arc(Style.Stamina, width, Fraction * 360);
            void Arc(Color color, float thickness, float angle)
            {
                p.strokeColor = color; p.lineWidth = thickness; p.BeginPath();
                p.Arc(center, radius, new Angle(-90, AngleUnit.Degree), new Angle(-90 + angle, AngleUnit.Degree));
                p.Stroke();
            }
        }
    }

}
