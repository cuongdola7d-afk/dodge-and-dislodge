using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    // Controls screen (lần sửa 012), opened from CONTROLS in the shared Settings screen (main menu and in-match).
    // View only: lists the game's real keys (sources in docs/ui.md). Built in code, styled by Resources/UI/SettingsView.uss.
    // Reference: Preferences/Keyboard and mouse controls guide.png (orange tassels dropped, as on Settings).
    public sealed class M6bControlsView
    {
        public VisualElement Root { get; }
        public event Action Back;
        public bool Visible => Root.style.display == DisplayStyle.Flex;
        readonly string prefix;

        // One row: keys (keycaps, mouse icons, "/" and "+" joiners) and the action name.
        // Key tokens: plain text = keycap; "/" "+" = joiner; "mouse:move", "mouse:left", "mouse:right", "mouse:left-hold", "mouse:right-hold".
        public static readonly (string[] keys, string action)[] Movement =
        {
            (new[] { "W", "A", "S", "D" }, "Move"),           // M1Movement.cs:22
            (new[] { "mouse:move" }, "Aim"),                   // M2Prototype.cs:71 (M1Prototype.TryAim), M4bPrototype.cs:53,68 (glue aim)
            (new[] { "SHIFT" }, "Sprint"),                     // M1Movement.cs:22
            (new[] { "CTRL" }, "Crouch"),                      // M1Movement.cs:153
            (new[] { "SPACE" }, "Jump"),                       // M1Movement.cs:154
            (new[] { "C" }, "Dash"),                           // M1CameraControls.cs:5
        };
        public static readonly (string[] keys, string action)[] Actions =
        {
            (new[] { "F" }, "Pick up"),                                        // M2Prototype.cs:78
            (new[] { "mouse:left-hold" }, "Ground throw"),                     // M2Prototype.cs:40-41, M2ChargeState.cs:21-35
            (new[] { "mouse:right-hold" }, "Lob throw"),                       // same
            (new[] { "R" }, "Cancel charge"),                                  // M2Prototype.cs:62
            (new[] { "Q", "/", "E" }, "Use item"),                             // M4bPrototype.cs:65
            (new[] { "G", "+", "Q", "/", "E" }, "Drop item"),                  // M4bPrototype.cs:51
            (new[] { "mouse:left", "/", "mouse:right" }, "Place / cancel glue"), // M4bPrototype.cs:70-71
            (new[] { "ESC" }, "Match menu"),                                   // M6bMatchUi.cs:220
        };

        public M6bControlsView(string idPrefix)
        {
            prefix = idPrefix;
            Root = new VisualElement { name = prefix + "controls-view" }; Root.AddToClassList("dd-controls"); Root.style.display = DisplayStyle.None;
            var title = new VisualElement(); title.AddToClassList("dd-settings-title"); title.Add(Text("CONTROLS", "dd-settings-title-text")); Root.Add(title);
            var sub = new VisualElement(); sub.AddToClassList("dd-subpill"); sub.Add(Text("KEYBOARD & MOUSE", "dd-subpill-text")); Root.Add(sub);
            var cards = new VisualElement(); cards.AddToClassList("dd-settings-cards"); cards.AddToClassList("dd-controls-cards"); Root.Add(cards);
            Card(cards, "MOVEMENT", Movement); Card(cards, "ACTIONS", Actions);
            var strip = new M6bSettingsStrip(); Root.Add(strip);
            var bar = new VisualElement(); bar.AddToClassList("dd-settings-bar"); strip.Add(bar);
            var back = new Button(() => Back?.Invoke()) { name = prefix + "controls-back", text = "BACK" }; back.AddToClassList("dd-back");
            var arrow = new M6bTriangle(true); arrow.AddToClassList("dd-back-arrow"); back.Insert(0, arrow); bar.Add(back);
        }

        static Label Text(string text, string cls) { var l = new Label(text); l.AddToClassList(cls); return l; }
        static void Card(VisualElement parent, string heading, (string[] keys, string action)[] rows)
        {
            var card = new VisualElement(); card.AddToClassList("dd-card"); card.AddToClassList("dd-controls-card"); parent.Add(card);
            card.Add(Text(heading, "dd-section"));
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new VisualElement(); row.AddToClassList("dd-control-row"); if (i == rows.Length - 1) row.AddToClassList("last"); card.Add(row);
                var keys = new VisualElement(); keys.AddToClassList("dd-control-keys"); row.Add(keys);
                foreach (string k in rows[i].keys)
                {
                    if (k == "/" || k == "+") keys.Add(Text(k, "dd-joiner"));
                    else if (k.StartsWith("mouse:")) keys.Add(new M6bMouseIcon(k.Substring(6)));
                    else { var cap = Text(k, "dd-key"); if (k.Length > 1) cap.AddToClassList("wide"); if (k == "SPACE") cap.AddToClassList("space"); keys.Add(cap); }
                }
                row.Add(Text(rows[i].action, "dd-control-action"));
            }
        }

        public void Show(bool show)
        {
            Root.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show)
            {
                var face = Resources.Load<M6bHudStyle>("HudStyle")?.HeadingFont;
                if (face) { Root.Query<Label>().ForEach(l => M6bHudTypography.Apply(l, face)); Root.Query<Button>().ForEach(b => M6bHudTypography.Apply(b, face)); }
                Root.Q<Button>(prefix + "controls-back")?.Focus();
            }
        }
    }

    // Mouse drawn as a navy key cap: "left"/"right" light the pressed button (cyan), "move" adds left/right arrows (aim),
    // "-hold" adds a small HOLD tag (charge while held, release to throw).
    public sealed class M6bMouseIcon : VisualElement
    {
        readonly string mode;
        public M6bMouseIcon(string mode)
        {
            this.mode = mode; pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("dd-mouse"); if (mode == "move") AddToClassList("move");
            generateVisualContent += Draw;
            if (mode.EndsWith("-hold")) { var tag = new Label("HOLD"); tag.AddToClassList("dd-hold"); Add(tag); AddToClassList("hold"); }
        }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            Color32 navy = new Color32(16, 37, 82, 255), lit = new Color32(0, 222, 248, 255), line = new Color32(255, 248, 236, 255);
            float h = r.height, w = Mathf.Min(h * .72f, r.width); var body = new Rect(r.center.x - w / 2, r.yMin, w, h);
            if (mode == "move")
            {
                // Aim: equal arrows either side, centred on the body height, clear of the body.
                p.fillColor = navy; float a = h * .2f, gap = h * .1f;
                void Tri(Vector2 tip, Vector2 dir) { var n = new Vector2(-dir.y, dir.x); p.BeginPath(); p.MoveTo(tip); p.LineTo(tip - dir * a + n * a * .85f); p.LineTo(tip - dir * a - n * a * .85f); p.ClosePath(); p.Fill(); }
                Tri(new Vector2(body.xMin - gap - a, body.center.y), Vector2.left); Tri(new Vector2(body.xMax + gap + a, body.center.y), Vector2.right);
            }
            float radius = w / 2;
            p.fillColor = navy; p.BeginPath();
            p.MoveTo(new Vector2(body.xMin, body.yMin + radius)); p.ArcTo(new Vector2(body.xMin, body.yMin), new Vector2(body.center.x, body.yMin), radius);
            p.ArcTo(new Vector2(body.xMax, body.yMin), new Vector2(body.xMax, body.yMin + radius), radius);
            p.LineTo(new Vector2(body.xMax, body.yMax - radius)); p.ArcTo(new Vector2(body.xMax, body.yMax), new Vector2(body.center.x, body.yMax), radius);
            p.ArcTo(new Vector2(body.xMin, body.yMax), new Vector2(body.xMin, body.yMax - radius), radius); p.ClosePath(); p.Fill();
            // lit button: the whole used half of the top (cyan); the other button stays navy
            bool left = mode.StartsWith("left"), right = mode.StartsWith("right");
            if (left || right)
            {
                float inset = 3.5f, top = body.yMin + inset, mid = body.yMin + h * .5f, cx = body.center.x;
                p.fillColor = lit; p.BeginPath();
                if (left) { p.MoveTo(new Vector2(cx - 1.5f, top)); p.LineTo(new Vector2(cx - 1.5f, mid)); p.LineTo(new Vector2(body.xMin + inset, mid)); p.LineTo(new Vector2(body.xMin + inset, top + radius - inset)); p.ArcTo(new Vector2(body.xMin + inset, top), new Vector2(cx - 1.5f, top), radius - inset); }
                else { p.MoveTo(new Vector2(cx + 1.5f, top)); p.LineTo(new Vector2(cx + 1.5f, mid)); p.LineTo(new Vector2(body.xMax - inset, mid)); p.LineTo(new Vector2(body.xMax - inset, top + radius - inset)); p.ArcTo(new Vector2(body.xMax - inset, top), new Vector2(cx + 1.5f, top), radius - inset); }
                p.ClosePath(); p.Fill();
            }
            // split line and wheel
            p.strokeColor = line; p.lineWidth = 2.6f; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(new Vector2(body.center.x, body.yMin + 3)); p.LineTo(new Vector2(body.center.x, body.yMin + h * .5f)); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(body.xMin + 3, body.yMin + h * .5f)); p.LineTo(new Vector2(body.xMax - 3, body.yMin + h * .5f)); p.Stroke();
            p.fillColor = line; p.BeginPath(); p.Arc(new Vector2(body.center.x, body.yMin + h * .24f), 3.2f, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill();
        }
    }

    // Small navy gamepad for the CONTROLS button (reference: Warm Gym Settings Interface.png).
    public sealed class M6bGamepad : VisualElement
    {
        public M6bGamepad() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("dd-gamepad"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            float s = Mathf.Min(r.width / 64f, r.height / 40f); var o = new Vector2(r.center.x - 32 * s, r.center.y - 20 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            p.fillColor = new Color32(16, 37, 82, 255); p.BeginPath();
            p.MoveTo(P(14, 4)); p.LineTo(P(50, 4)); p.BezierCurveTo(P(60, 4), P(64, 26), P(62, 34)); p.BezierCurveTo(P(60, 42), P(50, 40), P(44, 30));
            p.LineTo(P(20, 30)); p.BezierCurveTo(P(14, 40), P(4, 42), P(2, 34)); p.BezierCurveTo(P(0, 26), P(4, 4), P(14, 4)); p.ClosePath(); p.Fill();
            p.fillColor = new Color32(255, 248, 236, 255);
            p.BeginPath(); p.MoveTo(P(13, 13)); p.LineTo(P(17, 13)); p.LineTo(P(17, 17)); p.LineTo(P(21, 17)); p.LineTo(P(21, 21)); p.LineTo(P(17, 21)); p.LineTo(P(17, 25)); p.LineTo(P(13, 25)); p.LineTo(P(13, 21)); p.LineTo(P(9, 21)); p.LineTo(P(9, 17)); p.LineTo(P(13, 17)); p.ClosePath(); p.Fill();
            foreach (var (x, y) in new[] { (46f, 14f), (52f, 20f), (40f, 20f), (46f, 26f) }) { p.BeginPath(); p.Arc(P(x, y), 2.8f * s, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree)); p.Fill(); }
        }
    }

    // Right-pointing chevron stroke (CONTROLS button).
    public sealed class M6bChevron : VisualElement
    {
        public M6bChevron() { pickingMode = PickingMode.Ignore; focusable = false; AddToClassList("dd-chevron"); generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 2) return; var p = context.painter2D;
            p.strokeColor = new Color32(16, 37, 82, 255); p.lineWidth = Mathf.Max(3, r.width * .32f); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            float i = p.lineWidth / 2; p.BeginPath(); p.MoveTo(new Vector2(r.xMin + i, r.yMin + i)); p.LineTo(new Vector2(r.xMax - i, r.center.y)); p.LineTo(new Vector2(r.xMin + i, r.yMax - i)); p.Stroke();
        }
    }
}
