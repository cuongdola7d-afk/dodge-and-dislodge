using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M1;
using DodgeDislodge.M2;
using DodgeDislodge.M4a;
using DodgeDislodge.M4b;
using DodgeDislodge.M4c;
using DodgeDislodge.M6a;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    [DefaultExecutionOrder(-1000), RequireComponent(typeof(M6aFrontend), typeof(UIDocument))]
    public sealed partial class M6bMatchUi : MonoBehaviour
    {
        public VisualTreeAsset MatchTree;
        public static M6bMatchUi Instance { get; private set; }
        public M6bScreen ScreenState { get; private set; } = M6bScreen.Hud;
        public bool Ready => root != null;
        public bool RetainGameplay => Ready && hadGameplay && !dismissed &&
            (c?.Recovery?.IsRecovering == true || c?.Recovery?.LocalStopped == true || c?.Session == null);
        public VisualElement Root => root;
        // HUD v004 shows no player names in the match (portraits + hearts only). While this UI exists it also hides
        // M0aCapsule's IMGUI debug name label. Local presentation only; no network data.
        public bool HidesCapsuleNameTag => Ready;

        M0aSessionController c;
        M6aFrontend frontend;
        VisualElement documentRoot, tree, root, hud, overlay, card;
        Button primary, secondary, tertiary, menuButton;
        M6bSettingsView settingsView;
        readonly Dictionary<string, Label> labels = new Dictionary<string, Label>();
        readonly Dictionary<string, VisualElement> elements = new Dictionary<string, VisualElement>();
        readonly M6bInputFence inputFence = new M6bInputFence();
        readonly string[] names = { "Player", "Player" };
        readonly string[] ids = { "", "" };
        readonly M6bHeart[][] hearts = new M6bHeart[2][];
        readonly int[] shownHp = { -1, -1 };
        string heartScope = "";
        M0bMatchSnapshot snapshot;
        M0cRecoverySnapshot recovery;
        M0bMatchState live;
        M0cRecoveryState liveRecovery;
        M1MovementSnapshot motion;
        bool hadGameplay, dismissed, menu, settings, confirm, leaving, active, alive;
        bool subscribed, rematchPending;
        string room = "", scope = "", actionMessage = "";
        int localSlot = -1, lifetime;
        double now, game, roundClock, recoveryRemaining;
        float nextRefresh;

        void OnEnable() { alive = true; Instance = this; if (root != null) Subscribe(); }
        void Start()
        {
            c = M0aSessionController.Instance; frontend = GetComponent<M6aFrontend>();
            if (c == null || frontend.Theme == null || MatchTree == null)
            { Debug.LogError("[M6b] Missing controller/theme/tree. Run M6bProjectTools.Prepare."); enabled = false; return; }
            tree = MatchTree.CloneTree();
            tree.style.position = Position.Absolute; tree.style.left = tree.style.right = tree.style.top = tree.style.bottom = 0;
            tree.pickingMode = PickingMode.Ignore;
            documentRoot = GetComponent<UIDocument>().rootVisualElement;
            documentRoot.Add(tree);
            root = tree.Q("match-ui"); hud = E("hud"); overlay = E("overlay"); card = E("overlay-card"); M6bButtonSkin.Attach(root);
            if (frontend.Theme.Font != null) root.style.unityFont = frontend.Theme.Font;
            root.style.color = frontend.Theme.Ink;
            root.Query<VisualElement>(className: "paper").ForEach(x => x.style.backgroundColor = frontend.Theme.Paper);
            Image("ball-icon", frontend.Theme.BallIcon);
            InitializeHudStyle();
            // HUD is informational: only the menu button accepts UI events. Bounds still gate gameplay clicks.
            hud.Query<VisualElement>().ForEach(x => x.pickingMode = PickingMode.Ignore);
            menuButton = root.Q<Button>("match-menu"); menuButton.pickingMode = PickingMode.Position;
            // Gameplay uses WASD/Space. HUD buttons accept pointer clicks; Esc opens the menu.
            hud.Query<VisualElement>().ForEach(x => { x.focusable = false; x.tabIndex = -1; });
            primary = root.Q<Button>("primary"); secondary = root.Q<Button>("secondary"); tertiary = root.Q<Button>("tertiary");
            // Overlay v002: shared Settings screen (in-match variant: no MENU section, "The match is still live.").
            settingsView = new M6bSettingsView(true, "match-");
            settingsView.Back += () => { if (CanAct() && ScreenState == M6bScreen.Settings) { settings = false; menu = true; PlayerPrefs.Save(); FenceActions(); nextRefresh = 0; } };
            E("match-settings").Add(settingsView.Root);
            foreach (var b in new[] { primary, secondary, tertiary })
            {
                // Lần sửa 017: no selection arrow; the shared button skin lights the hovered / keyboard-focused button.
                // Lần sửa 018: icon tile used by the match menu only (hidden elsewhere by Match.uss).
                var tile = new VisualElement { name = b.name + "-icon", pickingMode = PickingMode.Ignore }; tile.AddToClassList("btn-icon");
                tile.AddToClassList(b == primary ? "blue" : b == secondary ? "amber" : "red");
                tile.Add(new M6bMenuGlyph(b == primary ? M6bMenuGlyph.Kind.Play : b == secondary ? M6bMenuGlyph.Kind.Gear : M6bMenuGlyph.Kind.Exit)); b.Add(tile);
                if (b == primary) { var back = new M6bTriangle(true) { name = "primary-back-arrow" }; back.AddToClassList("btn-back-arrow"); b.Add(back); } // BACK TO PLAY
                var button = b; button.RegisterCallback<PointerEnterEvent>(_ => { if (button.enabledInHierarchy && ScreenState != M6bScreen.Hud) button.Focus(); });
            }
            for (int side = 0; side < 2; side++)
            {
                hearts[side] = new M6bHeart[M0bMatchRules.MaximumHp];
                var row = E(side == 0 ? "left-hp" : "right-hp");
                for (int i = 0; i < hearts[side].Length; i++) { var heart = new M6bHeart(side == 1); row.Add(heart); hearts[side][i] = heart; }
            }
            root.style.display = DisplayStyle.None;
            Subscribe();
            Debug.Log("[M6b] Match presentation initialized; timers and results read from gameplay. No network policy changes.");
        }

        void Subscribe()
        {
            if (subscribed) return;
            primary.clicked += Primary; secondary.clicked += Secondary; tertiary.clicked += Tertiary; menuButton.clicked += OpenMenu;
            root.RegisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
            subscribed = true;
        }
        void Unsubscribe()
        {
            if (!subscribed) return;
            primary.clicked -= Primary; secondary.clicked -= Secondary; tertiary.clicked -= Tertiary; menuButton.clicked -= OpenMenu;
            root.UnregisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
            documentRoot.UnregisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
            documentRoot.UnregisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
            subscribed = false;
        }
        internal void PrepareSettings() => settingsView?.Refresh();
        public M6bSettingsView SettingsView => settingsView;
        void PointerDown(PointerDownEvent e) => FenceActions();
        void Submit(NavigationSubmitEvent e)
        {
            if(active && ScreenState == M6bScreen.Hud){
                documentRoot.panel?.focusController?.IgnoreEvent(e);e.StopImmediatePropagation();Blur();return;
            }
            FenceActions();
        }
        void Navigate(NavigationMoveEvent e)
        {
            if (!active || ScreenState != M6bScreen.Hud) return;
            if (e.direction != NavigationMoveEvent.Direction.Up && e.direction != NavigationMoveEvent.Direction.Down &&
                e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return;
            // WASD belongs to gameplay on the HUD. Listen at the document root as
            // navigation can target it when no child has focus. Tab/Enter and
            // navigation inside an actual modal retain their normal behavior.
            documentRoot.panel?.focusController?.IgnoreEvent(e);
            e.StopImmediatePropagation();Blur();
        }
        void Blur() { (root?.panel?.focusController?.focusedElement as VisualElement)?.Blur(); GUIUtility.keyboardControl = 0; }
        void FenceActions()
        {
            inputFence.Fence();
            // Let M2.Update cancel through its existing input gate, preserving ChargeStop notification.
            var mouse = Mouse.current;
            M2Prototype.Instance?.Charge.FenceHeldButtons(mouse?.leftButton.isPressed == true, mouse?.rightButton.isPressed == true);
            if (c != null) c.ExternalUiBlocksInput = true;
        }
        void OnApplicationFocus(bool focus) { if (!focus) { Blur(); FenceActions(); } }
        static bool ActionHeld()
        {
            var k = Keyboard.current; var m = Mouse.current;
            return m?.leftButton.isPressed == true || m?.rightButton.isPressed == true ||
                k != null && (k.qKey.isPressed || k.eKey.isPressed || k.fKey.isPressed || k.gKey.isPressed || k.rKey.isPressed ||
                k.spaceKey.isPressed || k.cKey.isPressed || k.enterKey.isPressed || k.escapeKey.isPressed);
        }

        void Read()
        {
            live = M0bMatchState.FindFor(c.Netcode); liveRecovery = live?.GetComponent<M0cRecoveryState>();
            var held = c.Recovery.CachedMatch;
            var current = c.Recovery.LocalStopped || c.Recovery.IsRecovering ? held : live?.Ready == true ? live.Snapshot : held;
            string currentRoom = c.Session?.Id ?? c.Recovery.RoomId;
            if (!string.IsNullOrEmpty(currentRoom) && currentRoom != room)
            {
                room = currentRoom; snapshot = default; hadGameplay = dismissed = menu = settings = confirm = rematchPending = false;
                ResetStamina();
                names[0] = names[1] = "Player"; ids[0] = ids[1] = ""; scope = ""; actionMessage = ""; FenceActions();
            }
            if (current.Initialized && current.RoomId.ToString() == room) snapshot = current;
            if (!snapshot.Initialized) return;
            localSlot = snapshot.FindSlot(c.PlayerId);
            recovery = !c.Recovery.LocalStopped && !c.Recovery.IsRecovering && liveRecovery?.Ready == true ? liveRecovery.Snapshot : c.Recovery.CachedRecovery;
            now = c.Recovery.Now;
            double gameNow = Math.Min(now, liveRecovery?.PredictedPauseAt ?? double.PositiveInfinity);
            bool frozen = c.Recovery.IsRecovering || c.Recovery.LocalStopped;
            game = frozen ? c.Recovery.FrozenMatchSeconds : snapshot.MatchElapsed(gameNow);
            roundClock = frozen ? c.Recovery.FrozenRoundSeconds : snapshot.RoundElapsed(gameNow);
            recoveryRemaining = Math.Max(0, (c.Recovery.IsRecovering ? c.Recovery.ReconnectDeadline : recovery.Deadline) - now);
            motion = live?.Ready == true && !frozen ? live.GetComponent<M0dBallState>()?.MotionFor(c.Netcode.LocalClientId) ?? default : default;
            if (!motion.Enabled && localSlot >= 0) motion = recovery.Peer(localSlot).Motion;
            if (!motion.Enabled && localSlot >= 0) motion = snapshot.Bodies.Body(localSlot).Motion;
            for (int side = 0; side < 2; side++)
            {
                string id = snapshot.Slot(side).AuthenticationId.ToString();
                if (id != ids[side]) { ids[side] = id; names[side] = "Player"; }
                if (c.Session != null) foreach (var player in c.Session.Players)
                    if (player.Id == id && player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey, out var value)) names[side] = value.Value;
            }
            string nextScope = snapshot.RoomId + "/" + snapshot.Loop.MatchGeneration + "/" + snapshot.Round + "/" + snapshot.Phase + "/" + recovery.Epoch;
            if (scope != nextScope)
            { scope = nextScope; menu = settings = confirm = rematchPending = false; actionMessage = ""; FenceActions(); nextRefresh = 0; }
            if (M6bPresentation.RematchChosen(snapshot, localSlot)) rematchPending = false;
        }

        M0cRecoveryStage DisplayRecoveryStage => recovery.Stage == M0cRecoveryStage.Running && M4aRules.Active(snapshot)
            && liveRecovery?.GameplayPaused == true ? M0cRecoveryStage.Reconnecting : recovery.Stage;
        M6bScreen Resolve() => M6bPresentation.Resolve(snapshot, DisplayRecoveryStage, c.Recovery.IsRecovering,
            c.Recovery.LocalStopped || hadGameplay && c.Session == null && !c.Recovery.IsRecovering,
            leaving || c.UiConnectCleanupFailed, confirm, menu, settings);

        void Update()
        {
            if (!Ready || !alive) return;
            Read();
            bool visible = frontend.Current == M6aFrontend.View.Gameplay && snapshot.Initialized && !dismissed;
            if (visible != active)
            {
                active = visible; root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                Blur(); FenceActions(); nextRefresh = 0;
                if (!visible) { menu = settings = confirm = false; hadGameplay = false; }
            }
            c.MatchUiOwnsOverlay = active;
            if (!active) { if (frontend.Visible) c.ExternalUiBlocksInput = true; return; }
            hadGameplay = true;
            M6aPerformance.Instance?.SetCoveredWorld(false);
            if (c.UiQuitConfirmationPending) confirm = true;
            var next = Resolve();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && !leaving && !c.UiBusy)
            {
                if (next == M6bScreen.Leave) { confirm = menu = settings = false; c.CancelUiQuitConfirmation(); }
                else if (next == M6bScreen.Settings && settingsView.ControlsOpen) settingsView.CloseControls(); // Controls -> Settings
                else if (next == M6bScreen.Settings) { settings = false; menu = true; PlayerPrefs.Save(); }
                else if (next == M6bScreen.Menu) menu = false;
                else if (next == M6bScreen.Hud || next == M6bScreen.Preparing || next == M6bScreen.RoundEnd)
                { M4bPrototype.Instance?.CancelPreview("Match menu"); menu = true; }
                FenceActions(); next = Resolve();
            }
            if (next != ScreenState || nextRefresh == 0)
            {
                if (next != ScreenState) M6bButtonSkin.Reset(root);
                ScreenState = next; Blur(); FenceActions(); RenderOverlay(true); nextRefresh = 0;
            }
            bool blocks = ScreenState != M6bScreen.Hud || c.UiBusy || !c.CanControl;
            bool uiFocused = root.panel?.focusController?.focusedElement is VisualElement focused && root.Contains(focused);
            // A stray HUD focus is not a modal transition. Do not fence a held Space/charge.
            if(uiFocused && ScreenState == M6bScreen.Hud){Blur();uiFocused=false;}
            // Pointer-over-HUD gates mouse actions in M2; it must not block WASD/Space.
            c.ExternalUiBlocksInput = inputFence.Block(blocks || uiFocused, Application.isFocused, ActionHeld());
            if (Time.unscaledTime >= nextRefresh)
            { RenderHud(); RenderOverlay(false); nextRefresh = Time.unscaledTime + .05f; }
        }

        public bool PointerOverUi(Vector2 screenPosition)
        {
            if (!active || root?.panel == null) return false;
            if (ScreenState != M6bScreen.Hud) return true;
            var point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            foreach (string id in HitRegions)
            { var element = E(id); if (element.resolvedStyle.display != DisplayStyle.None && element.worldBound.Contains(point)) return true; }
            return false;
        }
        static readonly string[] HitRegions = { "match-menu" };
        VisualElement E(string id)
        { if (!elements.TryGetValue(id, out var value)) elements[id] = value = root.Q(id); return value; }
        Label L(string id)
        { if (!labels.TryGetValue(id, out var value)) labels[id] = value = root.Q<Label>(id); return value; }
        void Text(string id, string value) { var label = L(id); if (label.text != value) label.text = value; }
        void Show(string id, bool value) { var el = E(id); var display = value ? DisplayStyle.Flex : DisplayStyle.None; if (el.style.display.value != display) el.style.display = display; }
        void Fill(string id, double fraction) => E(id).style.width = Length.Percent((float)Math.Max(0, Math.Min(1, fraction)) * 100);
        void Image(string id, Texture2D texture) => E(id).style.backgroundImage = new StyleBackground(texture);

        void RenderHud()
        {
            for (int side = 0; side < 2; side++)
            {
                string prefix = side == 0 ? "left" : "right";
                Text(prefix + "-score", snapshot.Slot(side).Wins.ToString());
                RenderHearts(side);
                E(prefix + "-hp").tooltip = "HP " + snapshot.Slot(side).Hp + "/" + M0bMatchRules.MaximumHp;
                RenderPortrait(side, prefix);
            }
            Text("round", "ROUND " + snapshot.Round + "/" + M4aRules.MaximumRounds); Text("round-clock", M6bPresentation.Clock(roundClock));
            bool danger = motion.Enabled && M4cFloor.Danger(snapshot.Arena, motion.Feet);
            Show("shrink", snapshot.Arena.Enabled && snapshot.Phase == M0bPhase.Playing);
            Text("shrink", danger ? "DANGER ZONE — MOVE IN!" : snapshot.Arena.NextAt > 0 ? "NEXT SHRINK " + M6bPresentation.Clock(Math.Max(0, snapshot.Arena.NextAt - roundClock)) : "FINAL SHRINK");
            E("shrink").EnableInClassList("danger", danger || snapshot.Arena.Warning);
            Show("local-kit", localSlot >= 0); Show("ball-context", localSlot >= 0);
            if (localSlot < 0) return;
            var peer = snapshot.Utilities.Peer(localSlot);
            Item("q", peer.Q); Item("e", peer.E);
            string utility = peer.Healing ? "HEALING " + Math.Max(0, peer.HealDeadline - game).ToString("F1") + "s" : "";
            if (peer.Glove) utility += (utility.Length > 0 ? "  •  " : "") + "GLOVE READY";
            if (motion.Enabled && M4bRules.InGlue(snapshot.Utilities, motion.Feet, game)) utility += (utility.Length > 0 ? "  •  " : "") + "IN GLUE";
            Text("utility-text", utility); Show("utility-status", utility.Length > 0);
            RenderBall();
        }
        void Item(string prefix, M4bItem item)
        {
            var kind = item.Exists ? item.Kind : M4bKind.None;
            Text(prefix + "-item", kind == M4bKind.None ? "—" : kind == M4bKind.Heal ? "HEALPACK" : kind == M4bKind.Glove ? "POWER GLOVE" : "GLUE");
            RenderItemIcon(prefix, kind);
        }
        // HUD v004 ball pill: short text, inner ring colour by whose turn it is, optional key cap, seconds in that colour.
        public enum BallTone { Neutral, Mine, Theirs }
        public struct BallView { public string Text, Key; public BallTone Tone; public double Seconds; }
        BallView View(string text, BallTone tone, double seconds = -1, string key = null) => new BallView { Text = text, Tone = tone, Seconds = seconds, Key = key };
        internal BallView BallStatus()
        {
            var ball = snapshot.Ball; var loop = ball.Loop;
            if (snapshot.Phase != M0bPhase.Playing) return View("GET READY", BallTone.Neutral);
            if (M4bPrototype.Instance?.PickupInputBlocked == true) return View("LMB PLACE • RMB CANCEL", BallTone.Neutral);
            bool yours = loop.ReceiverSlot == localSlot;
            if (ball.Mode == M0dBallMode.Held)
                return loop.HolderSlot == localSlot ? View("THROW IN", BallTone.Mine, loop.PreparationRemaining(game)) : View("OPPONENT'S BALL", BallTone.Theirs);
            if (motion.Enabled && M2BallRules.CanPickup(snapshot, localSlot, motion.Feet))
                return View("PICK UP", BallTone.Mine, loop.PickupWindowStarted ? loop.PickupRemaining(game) : -1, "F");
            if (loop.ControlActive)
                return loop.ControlSlot == localSlot ? View("THROW IN", BallTone.Mine, loop.PreparationRemaining(game)) : View("OPPONENT'S BALL", BallTone.Theirs);
            if (loop.PickupWindowStarted) return View("PICKUP", yours ? BallTone.Mine : BallTone.Theirs, loop.PickupRemaining(game));
            if (motion.Enabled && M4bRules.PickupReason(snapshot, localSlot, motion.Feet, game, out _) == null) return View("PICK UP ITEM", BallTone.Mine, -1, "F");
            return yours ? View("YOUR BALL", BallTone.Mine) : View("OPPONENT'S BALL", BallTone.Theirs);
        }
        void RenderOverlay(bool focus)
        {
            var state = ScreenState; bool result = state == M6bScreen.RoundEnd || state == M6bScreen.MatchEnd;
            overlay.style.display = state == M6bScreen.Hud ? DisplayStyle.None : DisplayStyle.Flex;
            hud.style.display = state == M6bScreen.MatchEnd || state == M6bScreen.Lost ? DisplayStyle.None : DisplayStyle.Flex;
            hud.SetEnabled(state == M6bScreen.Hud); // Tab/Enter cannot reach a button behind a modal.
            overlay.EnableInClassList("match-end", state == M6bScreen.MatchEnd);
            foreach (string cls in new[] { "menu", "result", "resume", "lost", "leave", "preparing" }) overlay.EnableInClassList(cls,
                cls == "menu" ? state == M6bScreen.Menu : cls == "result" ? result : cls == "resume" ? state == M6bScreen.Resume : cls == "lost" ? state == M6bScreen.Lost : cls == "leave" ? state == M6bScreen.Leave : state == M6bScreen.Preparing);
            // Overlay v002 result looks: navy title pill (won / victory) or slate (lost, defeat, draw); trophy only on victory.
            int winner = state == M6bScreen.MatchEnd ? snapshot.Loop.ResultWinner : snapshot.Loop.RoundWinner;
            bool won = result && localSlot >= 0 && winner == localSlot && (state != M6bScreen.MatchEnd || snapshot.Loop.Sealed);
            overlay.EnableInClassList("settings", state == M6bScreen.Settings);
            overlay.EnableInClassList("win", result && won); overlay.EnableInClassList("loss", result && !won);
            overlay.EnableInClassList("victory", state == M6bScreen.MatchEnd && won);
            overlay.EnableInClassList("round-end", state == M6bScreen.RoundEnd);
            overlay.EnableInClassList("reconnecting", state == M6bScreen.Reconnecting);
            var wifi = root.Q<M6bWifi>(); if (wifi != null) wifi.Mode = state == M6bScreen.Lost ? M6bWifi.Kind.Lost : state == M6bScreen.Resume ? M6bWifi.Kind.Ok : M6bWifi.Kind.Warn;
            Show("result-score", result); Show("match-settings", state == M6bScreen.Settings);
            if (state == M6bScreen.Settings && !settingsView.Visible) settingsView.Show(true);
            else if (state != M6bScreen.Settings && settingsView.Root.style.display != DisplayStyle.None) settingsView.Show(false);
            Show("recovery-meter", state == M6bScreen.Reconnecting); Show("resume-dots", state == M6bScreen.Resume);
            string title = "", subtitle = "", message = "", icon = "", timer = "", caption = "", footer = "", a = "", b = "", d = "";
            switch (state)
            {
                case M6bScreen.Menu:
                    // Lần sửa 018: the title is the MENU pill (Match.uxml); no subtitle line.
                    a = "KEEP PLAYING"; b = "SETTINGS"; d = "LEAVE MATCH"; footer = "ESC|Resume"; break;
                case M6bScreen.Settings:
                    break; // the shared Settings screen (M6bSettingsView) replaces the card
                case M6bScreen.Leave:
                    title = "LEAVE MATCH?"; subtitle = "You will forfeit this match.";
                    message = "Your opponent wins."; a = "KEEP PLAYING"; b = "FORFEIT & LEAVE"; footer = "ESC|Keep playing"; break;
                case M6bScreen.Preparing:
                    bool countdownSynchronized=live?.Ready==true&&liveRecovery?.Ready==true&&!snapshot.GameplayPaused&&!liveRecovery.GameplayPaused&&now>=snapshot.PhaseStartedAt-.1;
                    title=countdownSynchronized?"GET READY":"SYNCHRONIZING COURT";subtitle="Round "+snapshot.Round;
                    timer=countdownSynchronized?M6bPresentation.Seconds(snapshot.PhaseRemaining(now)).ToString():"";
                    message=countdownSynchronized?"":"Waiting for the court and both player snapshots...";footer=countdownSynchronized?"":"Please wait";
                    // Overlay v003: navy countdown circle, ROUND STARTS IN, three progress dots (as Connection restored).
                    caption=countdownSynchronized?"ROUND STARTS IN":"";Show("resume-dots",countdownSynchronized);
                    if(countdownSynchronized)LightDots(snapshot.PhaseRemaining(now),snapshot.PhaseDuration);break;
                case M6bScreen.RoundEnd:
                    title = M6bPresentation.Result(snapshot.Loop.RoundWinner, localSlot, true, true);
                    subtitle = "Round " + snapshot.Round + " complete"; timer = "NEXT ROUND IN " + M6bPresentation.Seconds(snapshot.PhaseRemaining(now)); break;
                case M6bScreen.MatchEnd:
                    title = M6bPresentation.Result(snapshot.Loop.ResultWinner, localSlot, snapshot.Loop.Sealed);
                    subtitle = snapshot.Loop.Reason == M4aEndReason.BothDisconnectedCancelled ? "MATCH CANCELLED" : "MATCH COMPLETE";
                    // Lần sửa 017: the end reason is never drawn over the score. Forfeit / both-disconnected show above the
                    // score box (message line); a reconnect timeout shows no reason line at all.
                    message = snapshot.Loop.Reason == M4aEndReason.VoluntaryLeave ? "Match ended by forfeit."
                        : snapshot.Loop.Reason == M4aEndReason.BothDisconnectedCancelled ? "Both players disconnected." : title == "DEFEAT" ? "Good game!" : "";
                    a = rematchPending ? "REQUEST SENT" : M6bPresentation.RematchChosen(snapshot, localSlot) ? "WAITING FOR OPPONENT" : "PLAY AGAIN";
                    b = "LEAVE ROOM"; footer = "REMATCH " + M6bPresentation.RematchCount(snapshot.Loop.RematchMask) + "/" + ((snapshot.Left.Present ? 1 : 0) + (snapshot.Right.Present ? 1 : 0)); break;
                case M6bScreen.Reconnecting:
                    bool localLoss = c.Recovery.IsRecovering || !c.Netcode.IsConnectedClient || localSlot >= 0 && (recovery.MissingMask & (1 << localSlot)) != 0;
                    bool hasDeadline = c.Recovery.IsRecovering || recovery.Stage == M0cRecoveryStage.Reconnecting;
                    title = localLoss ? "RECONNECTING" : "WAITING FOR OPPONENT";
                    subtitle = "The match is paused."; message = localLoss ? "Trying to restore your connection…" : "Waiting for the other player to reconnect…";
                    timer = M6bPresentation.Seconds(recoveryRemaining) + "s"; caption = "TIME REMAINING"; a = "CANCEL & LEAVE"; footer = "Leaving forfeits the match.";
                    if (!hasDeadline) { timer = caption = ""; message = "Synchronizing match state…"; }
                    Show("recovery-meter", hasDeadline);
                    Fill("recovery-fill", recoveryRemaining / M0cRecoveryRules.ReconnectSeconds); break;
                case M6bScreen.Resume:
                    title = "CONNECTION RESTORED"; subtitle = "Get ready to continue.";
                    double remaining = Math.Max(0, recovery.ResumeAt - now); timer = M6bPresentation.Seconds(remaining).ToString(); caption = "MATCH RESUMES IN";
                    LightDots(remaining, M0cRecoveryRules.ResumeSeconds); break;
                case M6bScreen.Lost:
                    title = "CONNECTION LOST"; subtitle = "Reconnect time expired.";
                    message = "Return to Play to create or join a room."; a = "BACK TO PLAY"; break;
                case M6bScreen.Cleaning:
                    title = "LEAVING ROOM"; subtitle = "Finishing cleanup…";
                    message = c.UiConnectCleanupFailed ? "Cleanup is incomplete. Retry cleanup before another room operation." : "Please wait while the current room is released.";
                    if (c.UiConnectCleanupFailed && !leaving) a = "RETRY CLEANUP"; break;
            }
            if (actionMessage.Length > 0) message = actionMessage;
            Text("overlay-icon", icon); Show("overlay-icon", icon.Length > 0);
            Text("overlay-title", title); Text("overlay-subtitle", subtitle); Text("overlay-message", message);
            Show("overlay-message", message.Length > 0);
            // "KEY|text" footers show the key as a key cap (ESC). The match-end footer is the REMATCH n/m pill.
            int bar = footer.IndexOf('|'); Show("footer-key", bar > 0); if (bar > 0) Text("footer-key", footer.Substring(0, bar));
            Text("overlay-footer", bar > 0 ? footer.Substring(bar + 1) : footer); Show("footer-row", footer.Length > 0);
            Text("result-caption", state == M6bScreen.MatchEnd ? "FINAL SCORE" : ""); Show("result-caption", state == M6bScreen.MatchEnd);
            Text("overlay-timer", timer); Show("overlay-timer", timer.Length > 0);
            Text("timer-caption", caption); Show("timer-caption", caption.Length > 0); Show("timer-box", timer.Length > 0 || caption.Length > 0);
            overlay.EnableInClassList("long-title", title.Length > 16);
            for (int side = 0; side < 2; side++)
            {
                string prefix = side == 0 ? "result-left" : "result-right";
                Text(prefix + "-name", names[side]);
                int score = state == M6bScreen.MatchEnd ? side == 0 ? snapshot.Loop.FinalLeftWins : snapshot.Loop.FinalRightWins : snapshot.Slot(side).Wins;
                Text(prefix + "-score", score.ToString());
            }
            Button(primary, a); Button(secondary, b); Button(tertiary, d);
            secondary.EnableInClassList("destructive", state == M6bScreen.Leave);
            bool idle = !leaving && !c.UiBusy;
            primary.SetEnabled(state == M6bScreen.Cleaning ? c.UiConnectCleanupFailed && !leaving && !c.UiConnectPending : idle && (state != M6bScreen.MatchEnd || CanRematch()));
            secondary.SetEnabled(idle); tertiary.SetEnabled(idle); menuButton.SetEnabled(idle);
            if (focus && primary.enabledSelf && a.Length > 0 && Application.isFocused) primary.Focus();
        }
        // Progress dots of a 3-step countdown: the first lights at once, one more each elapsed third.
        void LightDots(double remaining, double total)
        {
            int lit = total <= 0 ? 3 : Math.Max(1, Math.Min(3, (int)Math.Floor(3 * (1 - remaining / total)) + 1));
            for (int i = 0; i < 3; i++) E("dot-" + i).EnableInClassList("lit", i < lit);
        }
        static string ResultReason(M4aEndReason reason) => reason == M4aEndReason.VoluntaryLeave ? "Match ended by forfeit."
            : reason == M4aEndReason.ReconnectTimeout ? "The reconnect window expired."
            : reason == M4aEndReason.BothDisconnectedCancelled ? "Both players disconnected." : "FINAL SCORE";
        static void Button(Button button, string text) { if (button.text != text) button.text = text; button.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None; }
        bool CanRematch() => !rematchPending && localSlot >= 0 && !M6aJoinDiagnostic.BlocksMatch && !c.Recovery.LocalStopped &&
            live?.Ready == true && c.Netcode.IsConnectedClient && snapshot.Phase == M0bPhase.MatchEnd && snapshot.Loop.Sealed && !M6bPresentation.RematchChosen(snapshot, localSlot);
        bool CanAct()
        {
            if (!active || leaving) return false;
            Read(); // Reject a queued click from a UI whose authoritative phase has already changed.
            return Resolve() == ScreenState && (!c.UiBusy || ScreenState == M6bScreen.Cleaning);
        }
        void OpenMenu()
        { if (!CanAct() || ScreenState != M6bScreen.Hud) return; M4bPrototype.Instance?.CancelPreview("Match menu"); menu = true; FenceActions(); nextRefresh = 0; }
        void Primary()
        {
            if (!CanAct()) return; FenceActions();
            switch (ScreenState)
            {
                case M6bScreen.Menu: menu = false; break;
                case M6bScreen.Settings: settings = false; menu = true; PlayerPrefs.Save(); break;
                case M6bScreen.Leave: confirm = menu = settings = false; c.CancelUiQuitConfirmation(); break;
                case M6bScreen.Reconnecting: confirm = true; break;
                case M6bScreen.MatchEnd:
                    if (CanRematch()) { M4aMatchLoop.Find(c.Netcode)?.RequestRematch(); rematchPending = true; } break;
                case M6bScreen.Lost: _ = Leave(); break;
                case M6bScreen.Cleaning: _ = Leave(true); break;
            }
            nextRefresh = 0;
        }
        void Secondary()
        {
            if (!CanAct()) return; FenceActions();
            if (ScreenState == M6bScreen.Menu) { settings = true; settingsView.Refresh(); }
            else if (ScreenState == M6bScreen.Leave || ScreenState == M6bScreen.MatchEnd) _ = Leave();
            nextRefresh = 0;
        }
        void Tertiary() { if (CanAct() && ScreenState == M6bScreen.Menu) { confirm = true; FenceActions(); nextRefresh = 0; } }
        async Task Leave(bool retryCleanup = false)
        {
            if (leaving || c == null || c.UiBusy && !retryCleanup) return;
            bool quitAfterLeave = c.UiQuitConfirmationPending;
            leaving = true; FenceActions(); int generation = lifetime; nextRefresh = 0; actionMessage = "";
            try
            {
                if (retryCleanup) await c.CancelUiConnectAsync();
                else await c.RequestUiLeaveAsync();
                if (!alive || generation != lifetime) return;
                if (c.Session == null && !c.UiBusy && !c.UiConnectPending && !c.UiConnectCleanupFailed)
                {
                    dismissed = true; hadGameplay = false; snapshot = default; room = scope = "";
                    frontend.ReturnToPlayAfterMatch();
                    if (quitAfterLeave)
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    }
                }
                else actionMessage = c.UiConnectCleanupFailed ? "Cleanup is incomplete. Use Retry cleanup." : "Room operation is still pending.";
            }
            catch (Exception e) { if (alive && generation == lifetime) actionMessage = "Could not finish leaving. Please retry."; Debug.LogWarning("[M6b] Leave intent: " + e.GetType().Name); }
            finally { if (alive && generation == lifetime) { leaving = false; nextRefresh = 0; } }
        }
        void OnDisable()
        {
            alive = false; lifetime++; Unsubscribe(); Blur(); inputFence.Fence();
            ResetStamina();
            if (root != null) root.style.display = DisplayStyle.None;
            if (c != null) { c.MatchUiOwnsOverlay = false; c.ExternalUiBlocksInput = frontend?.Visible == true; }
            active = leaving = false; PlayerPrefs.Save();
            if (Instance == this) Instance = null;
        }
        void OnDestroy() { tree?.RemoveFromHierarchy(); }
    }
}
