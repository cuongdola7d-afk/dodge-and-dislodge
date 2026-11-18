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

    // Overlay v002: gold trophy with blue/orange rays (victory card tab). Cup drawn in a 100x80 design box centred in a
    // wider 180x80 box so the rays can reach out past the tab (lần sửa 011: rays ~2x longer and thicker, as the reference).
    public sealed class M6bTrophy : VisualElement
    {
        public M6bTrophy() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("trophy"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width / 180f, r.height / 80f); var o = new Vector2(r.center.x - 50 * s, r.center.y - 40 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            void Ray(float x0, float y0, float x1, float y1, Color c) { p.strokeColor = c; p.lineWidth = 8.5f * s; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(P(x0, y0)); p.LineTo(P(x1, y1)); p.Stroke(); }
            var blue = new Color32(30, 156, 244, 255); var orange = new Color32(250, 146, 28, 255);
            // Left: blue ray up-left of the cup rim, orange ray lower and flatter; mirrored on the right.
            Ray(4, 2, 15, 20, blue); Ray(-10, 34, 10, 40, orange); Ray(96, 2, 85, 20, blue); Ray(110, 34, 90, 40, orange);
            var gold = new Color32(250, 186, 40, 255); var dark = new Color32(214, 136, 20, 255);
            // handles
            p.strokeColor = dark; p.lineWidth = 6 * s; p.BeginPath(); p.Arc(P(32, 24), 9 * s, new Angle(90, AngleUnit.Degree), new Angle(270, AngleUnit.Degree)); p.Stroke();
            p.BeginPath(); p.Arc(P(68, 24), 9 * s, new Angle(-90, AngleUnit.Degree), new Angle(90, AngleUnit.Degree)); p.Stroke();
            // cup
            p.fillGradient = FillGradient.MakeLinearGradient(new Color32(255, 214, 80, 255), gold, P(30, 8), P(70, 52), AddressMode.Clamp);
            p.BeginPath(); p.MoveTo(P(28, 10)); p.LineTo(P(72, 10)); p.BezierCurveTo(P(72, 36), P(62, 48), P(50, 48)); p.BezierCurveTo(P(38, 48), P(28, 36), P(28, 10)); p.ClosePath(); p.Fill();
            p.fillColor = dark; p.BeginPath(); p.MoveTo(P(45, 47)); p.LineTo(P(55, 47)); p.LineTo(P(56, 60)); p.LineTo(P(44, 60)); p.ClosePath(); p.Fill();
            p.fillColor = gold; p.BeginPath(); p.MoveTo(P(36, 60)); p.LineTo(P(64, 60)); p.LineTo(P(66, 70)); p.LineTo(P(34, 70)); p.ClosePath(); p.Fill();
            p.fillColor = new Color32(120, 70, 30, 255); p.BeginPath(); p.MoveTo(P(32, 70)); p.LineTo(P(68, 70)); p.LineTo(P(68, 75)); p.LineTo(P(32, 75)); p.ClosePath(); p.Fill();
        }
    }

    // Lần sửa 018: power symbol for the Quit dialog, in the Leave Match warning style (orange, four burst lines). 160x80 box.
    public sealed class M6bPower : VisualElement
    {
        public M6bPower() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("power"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width / 160f, r.height / 80f); var o = new Vector2(r.center.x - 80 * s, r.center.y - 40 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            var orange = new Color32(242, 92, 30, 255);
            p.strokeColor = orange; p.lineWidth = 5 * s; p.lineCap = LineCap.Round;
            foreach (var l in new[] { (34f, 20f, 44f, 28f), (30f, 40f, 42f, 40f), (126f, 20f, 116f, 28f), (130f, 40f, 118f, 40f) }) { p.BeginPath(); p.MoveTo(P(l.Item1, l.Item2)); p.LineTo(P(l.Item3, l.Item4)); p.Stroke(); }
            p.lineWidth = 9 * s;
            p.BeginPath(); p.Arc(P(80, 44), 26 * s, new Angle(-55, AngleUnit.Degree), new Angle(235, AngleUnit.Degree)); p.Stroke();
            p.BeginPath(); p.MoveTo(P(80, 8)); p.LineTo(P(80, 42)); p.Stroke();
        }
    }

    // Lần sửa 018: white glyphs for the match menu icon tiles (58x58): play triangle, gear, exit door with arrow.
    public sealed class M6bMenuGlyph : VisualElement
    {
        public enum Kind { Play, Gear, Exit }
        readonly Kind kind;
        public Color Hole = new Color32(242, 161, 27, 255);
        public M6bMenuGlyph(Kind kind) { this.kind = kind; pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("menu-glyph"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width, r.height) / 40f; var o = new Vector2(r.center.x - 20 * s, r.center.y - 20 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            p.fillColor = Color.white; p.strokeColor = Color.white; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            if (kind == Kind.Play)
            {
                p.lineWidth = 3 * s; p.BeginPath(); p.MoveTo(P(13, 8)); p.LineTo(P(32, 20)); p.LineTo(P(13, 32)); p.ClosePath(); p.Fill(); p.Stroke();
            }
            else if (kind == Kind.Gear)
            {
                p.BeginPath();
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2 / 16 - Mathf.PI / 16, rad = (i % 2 == 0 ? 16.5f : 12.5f) * s;
                    var pt = new Vector2(r.center.x + Mathf.Cos(a) * rad, r.center.y + Mathf.Sin(a) * rad);
                    var pt2 = new Vector2(r.center.x + Mathf.Cos(a + Mathf.PI / 16) * rad, r.center.y + Mathf.Sin(a + Mathf.PI / 16) * rad);
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt); p.LineTo(pt2);
                }
                p.ClosePath(); p.Fill();
                // centre hole drawn in the tile colour
                p.fillColor = Hole; p.BeginPath(); p.Arc(r.center, 5.5f * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
            }
            else
            {
                p.lineWidth = 3.5f * s;
                // door frame (open on the right side, where the arrow leaves)
                p.BeginPath(); p.MoveTo(P(22, 8)); p.LineTo(P(9, 8)); p.LineTo(P(9, 32)); p.LineTo(P(22, 32)); p.Stroke();
                // arrow out to the right
                p.BeginPath(); p.MoveTo(P(16, 20)); p.LineTo(P(33, 20)); p.Stroke();
                p.BeginPath(); p.MoveTo(P(27, 13)); p.LineTo(P(34, 20)); p.LineTo(P(27, 27)); p.Stroke();
            }
        }
    }

    // Overlay v003 (lần sửa 012): wifi signal with a status badge and two burst lines, for the connection screens.
    // Warn = blue signal + orange "!" (reconnecting), Lost = orange signal + orange "x", Ok = green signal + green tick.
    // Drawn in a 160x110 design box.
    public sealed class M6bWifi : VisualElement
    {
        public enum Kind { Warn, Lost, Ok }
        Kind kind;
        public Kind Mode { get => kind; set { if (kind == value) return; kind = value; MarkDirtyRepaint(); } }
        public M6bWifi() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("wifi"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width / 160f, r.height / 110f); var o = new Vector2(r.center.x - 80 * s, r.center.y - 55 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            Color32 blue = new Color32(24, 128, 238, 255), orange = new Color32(244, 90, 32, 255), green = new Color32(46, 184, 92, 255);
            Color32 signal = kind == Kind.Warn ? blue : kind == Kind.Lost ? orange : green, badge = kind == Kind.Ok ? green : orange;
            var c = P(68, 92);
            p.strokeColor = signal; p.lineCap = LineCap.Round;
            foreach (var (radius, width) in new[] { (30f, 15f), (58f, 15f) })
            { p.lineWidth = width * s; p.BeginPath(); p.Arc(c, radius * s, new Angle(-138, AngleUnit.Degree), new Angle(-42, AngleUnit.Degree)); p.Stroke(); }
            p.fillColor = signal; p.BeginPath(); p.Arc(c, 12 * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
            // burst lines (upper right)
            p.strokeColor = badge; p.lineWidth = 6 * s;
            p.BeginPath(); p.MoveTo(P(126, 30)); p.LineTo(P(133, 14)); p.Stroke();
            p.BeginPath(); p.MoveTo(P(136, 42)); p.LineTo(P(152, 34)); p.Stroke();
            // badge: white ring, coloured disc, white symbol
            var b = P(110, 76);
            p.fillColor = Color.white; p.BeginPath(); p.Arc(b, 25 * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
            p.fillColor = badge; p.BeginPath(); p.Arc(b, 20 * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
            p.strokeColor = Color.white; p.fillColor = Color.white; p.lineWidth = 5.5f * s; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            if (kind == Kind.Warn)
            { p.BeginPath(); p.MoveTo(P(110, 64)); p.LineTo(P(110, 79)); p.Stroke(); p.BeginPath(); p.Arc(P(110, 87.5f), 3.4f * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill(); }
            else if (kind == Kind.Lost)
            { p.BeginPath(); p.MoveTo(P(102, 68)); p.LineTo(P(118, 84)); p.Stroke(); p.BeginPath(); p.MoveTo(P(118, 68)); p.LineTo(P(102, 84)); p.Stroke(); }
            else { p.BeginPath(); p.MoveTo(P(100, 76)); p.LineTo(P(107, 83)); p.LineTo(P(120, 69)); p.Stroke(); }
        }
    }

    // Overlay v002: orange warning triangle with a white "!" and four small burst lines (Leave match).
    public sealed class M6bWarning : VisualElement
    {
        public M6bWarning() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("warning"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width / 160f, r.height / 80f); var o = new Vector2(r.center.x - 80 * s, r.center.y - 40 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            var orange = new Color32(242, 92, 30, 255);
            p.strokeColor = orange; p.lineWidth = 5 * s; p.lineCap = LineCap.Round;
            foreach (var l in new[] { (34f, 20f, 44f, 28f), (30f, 40f, 42f, 40f), (126f, 20f, 116f, 28f), (130f, 40f, 118f, 40f) }) { p.BeginPath(); p.MoveTo(P(l.Item1, l.Item2)); p.LineTo(P(l.Item3, l.Item4)); p.Stroke(); }
            p.fillColor = orange; p.lineJoin = LineJoin.Round; p.strokeColor = orange; p.lineWidth = 8 * s;
            p.BeginPath(); p.MoveTo(P(80, 6)); p.LineTo(P(112, 72)); p.LineTo(P(48, 72)); p.ClosePath(); p.Fill(); p.Stroke();
            p.fillColor = Color.white; p.BeginPath(); p.MoveTo(P(76, 26)); p.LineTo(P(84, 26)); p.LineTo(P(82.5f, 52)); p.LineTo(P(77.5f, 52)); p.ClosePath(); p.Fill();
            p.BeginPath(); p.Arc(P(80, 62), 4.5f * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
        }
    }
}
