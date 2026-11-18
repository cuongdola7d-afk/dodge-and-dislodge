using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    // Shared Settings screen (main menu and in-match). Built in code, styled by Resources/UI/SettingsView.uss, all text in
    // the HUD face (Baloo 2 ExtraBold). Changes apply at once and are saved (M6bUserSettings); window mode / resolution
    // ask "Keep these settings?" and revert by themselves after 10 s. Local presentation only, no network data.
    public sealed class M6bSettingsView
    {
        public const double KeepSeconds = 10;
        public VisualElement Root { get; }
        public event Action Back, SlideshowChanged;
        public bool Visible => Root.resolvedStyle.display != DisplayStyle.None && Root.style.display != DisplayStyle.None;
        public bool KeepPending => pending.HasValue;
        public double KeepRemaining => pending.HasValue ? Math.Max(0, keepDeadline - Time.unscaledTimeAsDouble) : 0;
        readonly bool inMatch; readonly string prefix;
        readonly M6bSettingSlider volume; readonly Label volumeValue; readonly M6bSettingToggle slideshow;
        readonly M6bSettingChoice window, resolution, quality, vsync, fps;
        readonly VisualElement keepShade, popupLayer; readonly Label keepMessage; readonly Button keepButton, revertButton;
        // Lần sửa 012: Settings content lives in a page; CONTROLS swaps it for the Controls screen (BACK / Esc returns).
        readonly VisualElement page; readonly M6bControlsView controls; readonly Button controlsButton;
        public bool ControlsOpen => controls.Visible;
        List<M6bUserSettings.Display> resolutions = new List<M6bUserSettings.Display>();
        M6bUserSettings.Display? pending; M6bUserSettings.Display previous; double keepDeadline; IVisualElementScheduledItem keepTick;

        public M6bSettingsView(bool inMatch, string idPrefix)
        {
            this.inMatch = inMatch; prefix = idPrefix;
            Root = new VisualElement { name = prefix + "settings-view" }; Root.AddToClassList("dd-settings");
            var sheet = Resources.Load<StyleSheet>("UI/SettingsView"); if (sheet) Root.styleSheets.Add(sheet); else Debug.LogError("[Settings] Missing Resources/UI/SettingsView.uss");
            Root.style.display = DisplayStyle.None;
            page = new VisualElement { name = prefix + "settings-page" }; page.AddToClassList("dd-settings-page"); Root.Add(page);
            var title = new VisualElement(); title.AddToClassList("dd-settings-title"); title.Add(Text("SETTINGS", "dd-settings-title-text")); page.Add(title);
            if (inMatch) page.Add(Text("The match is still live.", "dd-settings-live"));
            var cards = new VisualElement(); cards.AddToClassList("dd-settings-cards"); page.Add(cards);

            var audio = Card(cards); audio.Add(Text("AUDIO", "dd-section"));
            volume = new M6bSettingSlider { name = prefix + "volume" }; volumeValue = Text("", "dd-value");
            var volumeRow = Row(audio, "Master Volume"); volumeRow.Add(volume); volumeRow.Add(volumeValue);
            volume.Changed += v => { M6bUserSettings.SetVolume(v); volumeValue.text = Mathf.RoundToInt(v * 100) + "%"; };
            if (!inMatch)
            {
                var line = new VisualElement(); line.AddToClassList("dd-divider"); audio.Add(line);
                audio.Add(Text("MENU", "dd-section"));
                slideshow = new M6bSettingToggle { name = prefix + "slideshow" };
                var slideRow = Row(audio, "Background Slideshow"); slideRow.Q<Label>().style.width = StyleKeyword.Auto;
                var gap = new VisualElement(); gap.style.flexGrow = 1; slideRow.Add(gap); slideRow.Add(slideshow);
                slideshow.Changed += v => { M6bUserSettings.SetSlideshow(v); SlideshowChanged?.Invoke(); };
            }
            var display = Card(cards); display.Add(Text("DISPLAY", "dd-section"));
            window = Choice(display, "Window Mode", "window-mode");
            resolution = Choice(display, "Resolution", "resolution");
            quality = Choice(display, "Quality", "graphics-quality");
            vsync = Choice(display, "VSync", "vsync");
            fps = Choice(display, "FPS Limit", "fps-limit");
            controlsButton = new Button(OpenControls) { name = prefix + "controls", text = "CONTROLS" }; controlsButton.AddToClassList("dd-controls-button");
            controlsButton.Add(new M6bGamepad()); controlsButton.Add(new M6bChevron()); display.Add(controlsButton);
            window.Changed += i => RequestDisplay(new M6bUserSettings.Display { Width = Screen.width, Height = Screen.height, Windowed = i == 1 });
            resolution.Changed += i => { if (i >= 0 && i < resolutions.Count) { var d = resolutions[i]; d.Windowed = M6bUserSettings.Windowed; RequestDisplay(d); } };
            quality.Changed += i => M6bUserSettings.SetQuality(i == 1);
            vsync.Changed += i => M6bUserSettings.SetVSync(i == 0);
            fps.Changed += i => M6bUserSettings.SetFps(M6bUserSettings.FpsChoices[i]);

            // Lần sửa 011: full-width cream strip along the bottom (gently curved top edge, navy line), as the reference.
            var strip = new M6bSettingsStrip(); page.Add(strip);
            var bar = new VisualElement(); bar.AddToClassList("dd-settings-bar"); strip.Add(bar);
            var back = new Button(() => { RevertPending(); Back?.Invoke(); }) { name = prefix + "settings-back", text = "BACK" }; back.AddToClassList("dd-back");
            var arrow = new M6bTriangle(true); arrow.AddToClassList("dd-back-arrow"); back.Insert(0, arrow); bar.Add(back);
            var spacer = new VisualElement(); spacer.style.flexGrow = 1; bar.Add(spacer);
            var reset = new Button(Reset) { name = prefix + "settings-reset", text = "RESET" }; reset.AddToClassList("dd-outline"); bar.Add(reset);

            controls = new M6bControlsView(prefix); controls.Back += CloseControls; Root.Add(controls.Root);
            popupLayer = new VisualElement { name = prefix + "settings-popups", pickingMode = PickingMode.Ignore }; popupLayer.AddToClassList("dd-popup-layer"); Root.Add(popupLayer);
            foreach (var c in new[] { window, resolution, quality, vsync, fps }) c.PopupLayer = popupLayer;

            keepShade = new VisualElement { name = prefix + "keep-dialog" }; keepShade.AddToClassList("dd-keep-shade"); keepShade.style.display = DisplayStyle.None;
            var keepCard = new VisualElement(); keepCard.AddToClassList("dd-keep-card"); keepShade.Add(keepCard);
            keepCard.Add(Text("KEEP THESE SETTINGS?", "dd-keep-title"));
            keepMessage = Text("", "dd-keep-message"); keepCard.Add(keepMessage);
            var keepRow = new VisualElement(); keepRow.AddToClassList("dd-keep-actions"); keepCard.Add(keepRow);
            keepButton = new Button(KeepDisplay) { name = prefix + "keep-yes", text = "KEEP" }; keepButton.AddToClassList("dd-primary"); keepRow.Add(keepButton);
            revertButton = new Button(RevertPending) { name = prefix + "keep-revert", text = "REVERT" }; revertButton.AddToClassList("dd-outline"); keepRow.Add(revertButton);
            Root.Add(keepShade);
            Root.RegisterCallback<PointerDownEvent>(e => { if (!(e.target is VisualElement t) || !popupLayer.Contains(t)) M6bSettingChoice.CloseAll(popupLayer); }, TrickleDown.TrickleDown);
            ApplyFont();
        }

        static Label Text(string text, string cls) { var l = new Label(text); l.AddToClassList(cls); return l; }
        static VisualElement Card(VisualElement parent) { var c = new VisualElement(); c.AddToClassList("dd-card"); parent.Add(c); return c; }
        static VisualElement Row(VisualElement parent, string label)
        { var r = new VisualElement(); r.AddToClassList("dd-row"); r.Add(Text(label, "dd-row-label")); parent.Add(r); return r; }
        M6bSettingChoice Choice(VisualElement parent, string label, string id)
        { var c = new M6bSettingChoice { name = prefix + id }; Row(parent, label).Add(c); return c; }
        void ApplyFont()
        {
            var face = Resources.Load<M6bHudStyle>("HudStyle")?.HeadingFont; if (!face) return;
            Root.style.unityFont = face; Root.style.unityFontDefinition = FontDefinition.FromFont(face);
            Root.Query<Label>().ForEach(l => M6bHudTypography.Apply(l, face)); Root.Query<Button>().ForEach(b => M6bHudTypography.Apply(b, face));
        }

        // Reads every value from the live state (call before showing).
        public void Refresh()
        {
            volume.SetValueWithoutNotify(AudioListener.volume); volumeValue.text = Mathf.RoundToInt(AudioListener.volume * 100) + "%";
            slideshow?.SetValueWithoutNotify(M6bUserSettings.Slideshow);
            window.SetChoices(new[] { "Fullscreen", "Windowed" }, M6bUserSettings.Windowed ? 1 : 0);
            resolutions = M6bUserSettings.Resolutions(); var now = M6bUserSettings.Current;
            resolution.SetChoices(resolutions.Select(r => r.Label).ToArray(), Math.Max(0, resolutions.FindIndex(r => r.Width == now.Width && r.Height == now.Height)));
            quality.SetChoices(new[] { "Low", "High" }, M6bUserSettings.HighQuality ? 1 : 0);
            vsync.SetChoices(new[] { "On", "Off" }, M6bUserSettings.VSync ? 0 : 1);
            fps.SetChoices(M6bUserSettings.FpsChoices.Select(f => f == 0 ? "Unlimited" : f.ToString()).ToArray(), Array.IndexOf(M6bUserSettings.FpsChoices, M6bUserSettings.Fps));
            ApplyFont();
        }
        public void Show(bool show)
        {
            if (show) Refresh(); else { M6bSettingChoice.CloseAll(popupLayer); RevertPending(); }
            controls.Show(false); page.style.display = DisplayStyle.Flex; M6bButtonSkin.Reset(Root);
            Root.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show) Root.Q<Button>(prefix + "settings-back")?.Focus();
        }
        public void OpenControls()
        {
            M6bSettingChoice.CloseAll(popupLayer); page.style.display = DisplayStyle.None; controls.Show(true); M6bButtonSkin.Reset(Root);
        }
        public void CloseControls()
        {
            if (!controls.Visible) return;
            controls.Show(false); page.style.display = DisplayStyle.Flex; controlsButton.Focus(); M6bButtonSkin.Reset(Root);
        }
        void Reset()
        {
            M6bUserSettings.ResetNonDisplay(); SlideshowChanged?.Invoke(); Refresh();
            var native = M6bUserSettings.NativeFullscreen; var now = M6bUserSettings.Current;
            if (native.Width != now.Width || native.Height != now.Height || native.Windowed != now.Windowed) RequestDisplay(native);
        }
        // Window mode / resolution: apply now, keep only on confirmation; 10 s without an answer reverts.
        public void RequestDisplay(M6bUserSettings.Display next)
        {
            if (!pending.HasValue) previous = M6bUserSettings.Current;
            pending = next; M6bUserSettings.ApplyDisplay(next);
            keepDeadline = Time.unscaledTimeAsDouble + KeepSeconds;
            keepShade.style.display = DisplayStyle.Flex; UpdateKeep(); keepButton.Focus(); M6bButtonSkin.Reset(Root);
            keepTick?.Pause(); keepTick = Root.schedule.Execute(UpdateKeep).Every(100);
        }
        void UpdateKeep()
        {
            if (!pending.HasValue) return;
            double left = keepDeadline - Time.unscaledTimeAsDouble;
            keepMessage.text = "Reverting in " + Math.Max(0, (int)Math.Ceiling(left)) + "s";
            if (left <= 0) RevertPending();
        }
        void KeepDisplay()
        {
            if (!pending.HasValue) return;
            M6bUserSettings.SaveDisplay(pending.Value); pending = null; keepTick?.Pause(); keepShade.style.display = DisplayStyle.None; Refresh();
        }
        public void RevertPending()
        {
            if (!pending.HasValue) return;
            pending = null; keepTick?.Pause(); M6bUserSettings.ApplyDisplay(previous); keepShade.style.display = DisplayStyle.None;
            // Show the previous values at once (the window itself may change a frame later).
            window.SetValueWithoutNotify(previous.Windowed ? 1 : 0);
            int i = resolutions.FindIndex(r => r.Width == previous.Width && r.Height == previous.Height); if (i >= 0) resolution.SetValueWithoutNotify(i);
        }
        // Test hook (Editor checks): pretend the countdown already ran for the given seconds.
        public void AdvanceKeepClock(double seconds) { keepDeadline -= seconds; UpdateKeep(); }
    }

    // Slider: rounded track, blue fill, white knob with a blue rim. Mouse drag, Left/Right keys (5 %).
    public sealed class M6bSettingSlider : VisualElement
    {
        public float Value { get; private set; }
        public event Action<float> Changed;
        readonly VisualElement fill, knob; bool dragging;
        public M6bSettingSlider()
        {
            AddToClassList("dd-slider"); focusable = true;
            var track = new VisualElement { pickingMode = PickingMode.Ignore }; track.AddToClassList("dd-slider-track"); Add(track);
            fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.AddToClassList("dd-slider-fill"); track.Add(fill);
            knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.AddToClassList("dd-slider-knob"); Add(knob);
            RegisterCallback<PointerDownEvent>(e => { dragging = true; this.CapturePointer(e.pointerId); FromPointer(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (dragging) FromPointer(e.localPosition.x); });
            RegisterCallback<PointerUpEvent>(e => { dragging = false; this.ReleasePointer(e.pointerId); });
            RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow) { SetValue(Value + (e.keyCode == KeyCode.RightArrow ? .05f : -.05f)); e.StopPropagation(); } });
            RegisterCallback<GeometryChangedEvent>(_ => Layout());
        }
        void FromPointer(float x) { float w = Mathf.Max(1, contentRect.width - 40); SetValue((x - 20) / w); }
        public void SetValue(float v) { v = Mathf.Clamp01(v); if (Mathf.Abs(v - Value) < .0001f) return; Value = v; Layout(); Changed?.Invoke(v); }
        public void SetValueWithoutNotify(float v) { Value = Mathf.Clamp01(v); Layout(); }
        void Layout()
        {
            float w = Mathf.Max(0, contentRect.width - 40);
            knob.style.left = w * Value; fill.style.width = Length.Percent(Value * 100);
        }
    }

    // ON/OFF pill switch.
    public sealed class M6bSettingToggle : VisualElement
    {
        public bool Value { get; private set; }
        public event Action<bool> Changed;
        readonly Label text; readonly VisualElement knob;
        public M6bSettingToggle()
        {
            AddToClassList("dd-toggle"); focusable = true;
            text = new Label { pickingMode = PickingMode.Ignore }; text.AddToClassList("dd-toggle-text"); Add(text);
            knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.AddToClassList("dd-toggle-knob"); Add(knob);
            RegisterCallback<ClickEvent>(_ => SetValue(!Value));
            RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.KeypadEnter) { SetValue(!Value); e.StopPropagation(); } });
            SetValueWithoutNotify(false);
        }
        public void SetValue(bool v) { if (v == Value) return; SetValueWithoutNotify(v); Changed?.Invoke(v); }
        public void SetValueWithoutNotify(bool v) { Value = v; EnableInClassList("on", v); text.text = v ? "ON" : "OFF"; }
    }

    // Dropdown box (value + ▼) that opens a styled list in the settings popup layer. Left/Right keys step through values.
    public sealed class M6bSettingChoice : VisualElement
    {
        public string[] Choices { get; private set; } = Array.Empty<string>();
        public int Index { get; private set; } = -1;
        public string Value => Index >= 0 && Index < Choices.Length ? Choices[Index] : "";
        public event Action<int> Changed;
        public VisualElement PopupLayer;
        readonly Label text; VisualElement list;
        public M6bSettingChoice()
        {
            AddToClassList("dd-choice"); focusable = true;
            text = new Label { pickingMode = PickingMode.Ignore }; text.AddToClassList("dd-choice-text"); Add(text);
            var arrow = new M6bTriangle(false) { pickingMode = PickingMode.Ignore }; arrow.AddToClassList("dd-choice-arrow"); Add(arrow);
            RegisterCallback<ClickEvent>(_ => Toggle());
            RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.KeypadEnter) { Toggle(); e.StopPropagation(); }
                else if (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow) { Select(Mathf.Clamp(Index + (e.keyCode == KeyCode.RightArrow ? 1 : -1), 0, Choices.Length - 1)); e.StopPropagation(); }
            });
        }
        public void SetChoices(string[] choices, int index) { Choices = choices ?? Array.Empty<string>(); SetValueWithoutNotify(index); }
        public void SetValueWithoutNotify(int index) { Index = Mathf.Clamp(index, 0, Math.Max(0, Choices.Length - 1)); text.text = Value; }
        public void Select(int index) { if (index < 0 || index >= Choices.Length) return; CloseAll(PopupLayer); if (index == Index) return; SetValueWithoutNotify(index); Changed?.Invoke(index); }
        public static void CloseAll(VisualElement layer) { if (layer == null) return; layer.Clear(); layer.pickingMode = PickingMode.Ignore; }
        void Toggle()
        {
            if (PopupLayer == null) return;
            bool open = list != null && list.parent == PopupLayer; CloseAll(PopupLayer); if (open) { list = null; return; }
            list = new VisualElement(); list.AddToClassList("dd-choice-list");
            for (int i = 0; i < Choices.Length; i++)
            {
                int index = i; var item = new Button(() => Select(index)) { text = Choices[i] }; item.AddToClassList("dd-choice-item"); item.EnableInClassList("selected", i == Index);
                var face = Resources.Load<M6bHudStyle>("HudStyle")?.HeadingFont; if (face) M6bHudTypography.Apply(item, face);
                list.Add(item);
            }
            var b = worldBound; var topLeft = PopupLayer.WorldToLocal(new Vector2(b.xMin, b.yMax)); var bottomRight = PopupLayer.WorldToLocal(new Vector2(b.xMax, b.yMax));
            list.style.left = topLeft.x; list.style.top = topLeft.y + 6; list.style.width = bottomRight.x - topLeft.x;
            PopupLayer.pickingMode = PickingMode.Position; PopupLayer.Add(list);
        }
    }

    // Bottom strip of the Settings screen: cream fill under a gently curved top edge (higher on the right) with a navy line.
    public sealed class M6bSettingsStrip : VisualElement
    {
        public M6bSettingsStrip() { AddToClassList("dd-settings-strip"); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 4) return; var p = context.painter2D;
            // Edge: y = 30 at the left, ~12 mid-screen, 4 at the right (reference px at 1080p); 6 px navy line.
            Vector2 a = new Vector2(r.xMin - 8, r.yMin + 30), c1 = new Vector2(r.xMin + r.width * .45f, r.yMin + 6), c2 = new Vector2(r.xMin + r.width * .75f, r.yMin + 6), b = new Vector2(r.xMax + 8, r.yMin + 2);
            p.fillColor = new Color32(255, 248, 236, 255);
            p.BeginPath(); p.MoveTo(a); p.BezierCurveTo(c1, c2, b); p.LineTo(new Vector2(r.xMax + 8, r.yMax + 8)); p.LineTo(new Vector2(r.xMin - 8, r.yMax + 8)); p.ClosePath(); p.Fill();
            p.strokeColor = new Color32(16, 37, 82, 255); p.lineWidth = 6; p.lineCap = LineCap.Butt;
            p.BeginPath(); p.MoveTo(a); p.BezierCurveTo(c1, c2, b); p.Stroke();
        }
    }

    // Small solid triangle: pointing left (BACK, orange) or down (dropdown, navy). Also used as the ▶ selection marker.
    public sealed class M6bTriangle : VisualElement
    {
        public enum Direction { Left, Down, Right }
        readonly Direction direction;
        public Color Fill = new Color32(242, 106, 27, 255);
        public M6bTriangle(bool left) : this(left ? Direction.Left : Direction.Down) { if (!left) Fill = new Color32(16, 37, 82, 255); }
        public M6bTriangle(Direction direction) { this.direction = direction; pickingMode = PickingMode.Ignore; focusable = false; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext context)
        {
            var r = contentRect; if (r.width < 2) return; var p = context.painter2D; p.fillColor = Fill; p.lineJoin = LineJoin.Round; p.BeginPath();
            if (direction == Direction.Left) { p.MoveTo(new Vector2(r.xMax, r.yMin)); p.LineTo(new Vector2(r.xMin, r.center.y)); p.LineTo(new Vector2(r.xMax, r.yMax)); }
            else if (direction == Direction.Right) { p.MoveTo(new Vector2(r.xMin, r.yMin)); p.LineTo(new Vector2(r.xMax, r.center.y)); p.LineTo(new Vector2(r.xMin, r.yMax)); }
            else { p.MoveTo(new Vector2(r.xMin, r.yMin)); p.LineTo(new Vector2(r.xMax, r.yMin)); p.LineTo(new Vector2(r.center.x, r.yMax)); }
            p.ClosePath(); p.Fill();
        }
    }
}
