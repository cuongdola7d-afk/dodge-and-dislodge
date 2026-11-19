using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    // Lần sửa 017: one button look for every screen (main menu, Play, Lobby, Character actions, modals, match overlays,
    // Settings, Controls). Attached to a UIDocument root; every text Button inside it (also ones created later) is drawn:
    //   rest     cream #FFF8EC, navy #16264A border (5 px) and text, no colour, no selection arrow;
    //   lit      blue #0A94E3 (danger: red #D6391A) background, white text, 0.1 s colour transition;
    //   disabled pale cream, grey border and text, never lit.
    // A button is lit only by the CURRENT input mode: the pointer lights the button under it (after the pointer moves); the
    // keyboard lights the focused button (after an arrow / Tab navigation). A freshly opened screen lights nothing.
    // Inline styles win over the screens' older USS; shapes (size, radius, font) stay as each screen defines them.
    // Excluded: icon buttons, dropdown list items, Character tab / choice / rotate buttons, the HUD gear.
    public sealed class M6bButtonSkin
    {
        public static readonly Color Cream = new Color32(255, 248, 236, 255), Navy = new Color32(22, 38, 74, 255);
        public static readonly Color Blue = new Color32(10, 148, 227, 255), Red = new Color32(214, 57, 26, 255);
        public static readonly Color DisabledFill = new Color32(246, 241, 232, 255), DisabledInk = new Color32(163, 169, 181, 255);
        public const float Border = 5, TransitionSeconds = .1f;
        public enum Mode { None, Pointer, Keyboard }
        // "Leave / forfeit / quit" actions light red.
        public static bool IsDanger(Button b)
        {
            string t = (b.text ?? "").ToUpperInvariant();
            return t.Contains("LEAVE") || t.Contains("FORFEIT") || t.Contains("QUIT");
        }
        static readonly HashSet<string> ExcludedClasses = new HashSet<string> { "icon-button", "room-copy", "dd-choice-item", "character-choice", "menu-button" };
        static readonly HashSet<string> ExcludedNames = new HashSet<string> { "character-left", "character-right", "character-hair", "character-outfit", "character-accessories", "character-male", "character-female", "match-menu" };
        public static bool Skinned(Button b)
        {
            if (string.IsNullOrEmpty(b.text) || ExcludedNames.Contains(b.name)) return false;
            foreach (string c in b.GetClasses()) if (ExcludedClasses.Contains(c)) return false;
            return true;
        }

        static readonly ConditionalWeakTable<VisualElement, M6bButtonSkin> skins = new ConditionalWeakTable<VisualElement, M6bButtonSkin>();
        public static M6bButtonSkin Attach(VisualElement root)
        {
            if (root == null) return null;
            if (skins.TryGetValue(root, out var existing)) return existing;
            var skin = new M6bButtonSkin(root); skins.Add(root, skin); return skin;
        }
        // The skin of the root that contains this element (null if none).
        public static M6bButtonSkin For(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent) if (skins.TryGetValue(e, out var s)) return s;
            return null;
        }
        // A new screen / modal / page: nothing lit until the player moves the pointer or navigates with the keyboard.
        public static void Reset(VisualElement anyChild) => For(anyChild)?.ResetNavigation();

        readonly VisualElement root;
        public Mode Current { get; private set; }
        Vector2 pointer; bool pointerKnown; Button forcedHover;
        readonly Dictionary<Button, int> applied = new Dictionary<Button, int>();

        M6bButtonSkin(VisualElement root)
        {
            this.root = root;
            root.RegisterCallback<PointerMoveEvent>(e => { pointer = e.position; pointerKnown = true; forcedHover = null; if (e.deltaPosition.sqrMagnitude > 0) Current = Mode.Pointer; }, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(_ => Current = Mode.Keyboard, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow) Current = Mode.Keyboard; }, TrickleDown.TrickleDown);
            root.schedule.Execute(Refresh).Every(33);
            Refresh();
        }
        public void ResetNavigation() { Current = Mode.None; forcedHover = null; Refresh(); }
        // Test / capture hooks: the same state a real pointer hover or keyboard navigation produces.
        public void SimulatePointer(Button b) { forcedHover = b; Current = Mode.Pointer; Refresh(); }
        public void SimulateNavigation(NavigationMoveEvent.Direction direction)
        {
            var focused = root.panel?.focusController?.focusedElement as VisualElement;
            Current = Mode.Keyboard;
            if (focused != null) using (var e = NavigationMoveEvent.GetPooled(direction)) { e.target = focused; focused.SendEvent(e); }
            Refresh();
        }
        public Button Hovered
        {
            get
            {
                if (forcedHover != null) return forcedHover;
                if (!pointerKnown || root.panel == null) return null;
                for (var e = root.panel.Pick(pointer); e != null; e = e.parent) if (e is Button b) return b;
                return null;
            }
        }
        public bool IsLit(Button b)
        {
            if (!b.enabledInHierarchy || !Skinned(b)) return false;
            if (b.name == "character-apply") return true;
            if (Current == Mode.Pointer) return b == Hovered;
            if (Current == Mode.Keyboard) return root.panel?.focusController?.focusedElement == b;
            return false;
        }
        void Refresh()
        {
            if (root.panel == null) return;
            root.Query<Button>().ForEach(Style);
            // Selection arrows are retired on every screen.
            root.Query(className: "sel-arrow").ForEach(Hide); root.Query(className: "triangle").ForEach(Hide);
        }
        static void Hide(VisualElement e) { if (e.style.display != DisplayStyle.None) e.style.display = DisplayStyle.None; }
        void Style(Button b)
        {
            if (!Skinned(b)) return;
            // Screens may re-assign a background image or opacity inline later (e.g. the main menu PLAY art): keep them off.
            if (b.style.backgroundImage.keyword != StyleKeyword.None) b.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            if (b.style.opacity.keyword != StyleKeyword.Undefined || b.style.opacity.value != 1) b.style.opacity = 1;
            // Lần sửa 018: main-menu items (PLAY / CHARACTER / QUIT) are plain text at rest and light blue (never red).
            bool mainItem = b.ClassListContains("main-item");
            bool enabled = b.enabledInHierarchy, lit = IsLit(b), danger = !mainItem && IsDanger(b);
            int state = !enabled ? 3 : lit ? (danger ? 2 : 1) : 0;
            if (applied.TryGetValue(b, out int previous) && previous == state) return;
            if (!applied.ContainsKey(b))
            {
                var s = b.style;
                s.transitionProperty = new List<StylePropertyName> { "background-color", "color", "border-top-color", "border-bottom-color", "border-left-color", "border-right-color" };
                s.transitionDuration = new List<TimeValue> { new TimeValue(TransitionSeconds, TimeUnit.Second) };
                s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = Border;
                s.backgroundImage = new StyleBackground(StyleKeyword.None); s.opacity = 1;
            }
            applied[b] = state; b.EnableInClassList("dd-lit", state == 1 || state == 2);
            var clear = new Color(Cream.r, Cream.g, Cream.b, 0);
            Color fill = state == 3 ? (mainItem ? clear : DisabledFill) : state == 2 ? Red : state == 1 ? Blue : mainItem ? clear : Cream;
            Color ink = state == 3 ? DisabledInk : state == 0 ? Navy : Color.white;
            Color edge = state == 3 ? (mainItem ? clear : DisabledInk) : mainItem && state == 0 ? new Color(Navy.r, Navy.g, Navy.b, 0) : Navy; // navy edge when lit
            var st = b.style; st.backgroundColor = fill; st.color = ink;
            st.borderTopColor = st.borderBottomColor = st.borderLeftColor = st.borderRightColor = edge;
        }
    }
}
