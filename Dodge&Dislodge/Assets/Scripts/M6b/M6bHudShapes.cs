using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    // HUD v004 vector pieces. Geometry only; no textures, materials or objects are created per frame.
    public static class M6bHudShapes
    {
        // "3D" plastic frame without a dark outline. Any element with class "d3" gets three decoration layers inserted
        // behind its content: soft 9-slice drop shadow, solid base lip, cream face with an inner top highlight and an
        // inner bottom shade (Match.uss .d3-shadow/.d3-base/.d3-face; radius from a d3-r<N> class on the frame).
        public static void Decorate(VisualElement frame)
        {
            if (frame.Q(className: "d3-face") != null) return;
            int at = 0;
            foreach (string layer in new[] { "d3-shadow", "d3-base", "d3-face" })
            {
                var e = new VisualElement { pickingMode = PickingMode.Ignore, focusable = false };
                e.AddToClassList(layer);
                frame.Insert(at++, e);
            }
        }
        internal static readonly Color Lost = new Color32(230, 220, 200, 255);
        internal static readonly Color BlueTop = new Color32(62, 139, 242, 255), BlueBottom = new Color32(31, 99, 208, 255);
        internal static readonly Color RedTop = new Color32(255, 90, 76, 255), RedBottom = new Color32(224, 58, 48, 255);
    }

    // Solid heart, no outline and no highlight: a soft top-to-bottom gradient; lost = flat warm grey.
    public sealed class M6bHeart : VisualElement
    {
        bool lost; readonly bool right;
        public bool Lost { get => lost; set { if (lost == value) return; lost = value; MarkDirtyRepaint(); } }
        public M6bHeart(bool rightSide)
        {
            right = rightSide; pickingMode = PickingMode.Ignore; focusable = false;
            AddToClassList("heart");
            generateVisualContent += Draw;
        }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 2 || r.height < 2) return;
            var p = context.painter2D;
            float s = Mathf.Min(r.width, r.height) / 100f;
            Vector2 o = new Vector2(r.x + (r.width - 100 * s) * .5f, r.y + (r.height - 100 * s) * .5f);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            if (lost) p.fillColor = M6bHudShapes.Lost;
            else p.fillGradient = FillGradient.MakeLinearGradient(right ? M6bHudShapes.RedTop : M6bHudShapes.BlueTop,
                right ? M6bHudShapes.RedBottom : M6bHudShapes.BlueBottom, P(50, 8), P(50, 92), AddressMode.Clamp);
            p.BeginPath();
            p.MoveTo(P(50, 92));
            p.BezierCurveTo(P(22, 72), P(4, 55), P(4, 34));
            p.BezierCurveTo(P(4, 17), P(17, 8), P(30, 8));
            p.BezierCurveTo(P(40, 8), P(46, 13), P(50, 21));
            p.BezierCurveTo(P(54, 13), P(60, 8), P(70, 8));
            p.BezierCurveTo(P(83, 8), P(96, 17), P(96, 34));
            p.BezierCurveTo(P(96, 55), P(78, 72), P(50, 92));
            p.ClosePath();
            p.Fill();
        }
    }

    // White gear for the match-menu button (outer teeth + hole, even-odd fill).
    public sealed class M6bGear : VisualElement
    {
        public M6bGear() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("gear"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 2) return;
            var p = context.painter2D; var c = r.center; float R = Mathf.Min(r.width, r.height) * .5f;
            float outer = R, inner = R * .74f, hole = R * .34f; const int teeth = 8;
            p.fillColor = Color.white; p.BeginPath();
            for (int i = 0; i < teeth; i++)
            {
                float a0 = (i / (float)teeth) * Mathf.PI * 2, step = Mathf.PI * 2 / teeth;
                // tooth: flat top spanning ~40% of the step, flanks slightly tapered
                float[] angles = { a0 - step * .5f, a0 - step * .24f, a0 - step * .17f, a0 + step * .17f, a0 + step * .24f };
                float[] radii = { inner, inner, outer, outer, inner };
                for (int k = 0; k < angles.Length; k++)
                {
                    var q = c + new Vector2(Mathf.Cos(angles[k]), Mathf.Sin(angles[k])) * radii[k];
                    if (i == 0 && k == 0) p.MoveTo(q); else p.LineTo(q);
                }
            }
            p.ClosePath();
            p.MoveTo(c + new Vector2(hole, 0));
            p.Arc(c, hole, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree));
            p.ClosePath();
            p.Fill(FillRule.OddEven);
        }
    }

    // Empty item slot: faint dashed ring (stroke 4 at the 1920x1080 reference).
    public sealed class M6bDashedRing : VisualElement
    {
        static readonly Color Ink = new Color(22 / 255f, 38 / 255f, 74 / 255f, .22f);
        public M6bDashedRing() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("empty-ring"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return;
            var p = context.painter2D; float width = 4, radius = Mathf.Min(r.width, r.height) * .5f - width * .5f;
            p.strokeColor = Ink; p.lineWidth = width; p.lineCap = LineCap.Round;
            const int dashes = 12;
            for (int i = 0; i < dashes; i++)
            {
                float start = i * 360f / dashes, end = start + 360f / dashes * .55f;
                p.BeginPath(); p.Arc(r.center, radius, new Angle(start, AngleUnit.Degree), new Angle(end, AngleUnit.Degree)); p.Stroke();
            }
        }
    }
}
