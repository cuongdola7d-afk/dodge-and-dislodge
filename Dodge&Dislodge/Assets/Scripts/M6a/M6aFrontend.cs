using System;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    [DefaultExecutionOrder(-1100), RequireComponent(typeof(UIDocument))]
    public sealed partial class M6aFrontend : MonoBehaviour
    {
        public enum View { Main, Play, Lobby, Character, Gameplay }
        public M6aTheme Theme;
        public View Current { get; private set; } = View.Main;
        public bool Visible => Current != View.Gameplay;
        public VisualElement Root => root;
        M0aSessionController controller;
        M6aRoomPresenter rooms;
        DodgeDislodge.M6b.M6bMatchUi matchUi;
        VisualElement root, modal;
        TextField playerName, roomCode;
        Button selectedMain, focusedMain;
        Button createAction, joinAction, backAction, readyAction, leaveAction, copyAction;
        string localMessage = "", modalKind = "";
        M6b.M6bSettingsView settingsView; // Overlay v002: shared Settings screen (main-menu variant with the MENU section)
        string lastStatus = "";
        bool navigating, cancelling, returnToMainAfterCancel, hadRoom, slideshow = true, initialized;
        double slideAnchor, copiedUntil;
        int slideIndex;
        int navigationGeneration;
        double nextStatusRefresh;
        VisualElement backgroundA, backgroundB;
        int renderedSlide = -1;
        float renderedOpacity = -1;
        public static bool HasFrontend => M0aSessionController.Instance?.FrontendVisible == true;

        void Start()
        {
            controller = M0aSessionController.Instance;
            if (controller == null || Theme == null) { Debug.LogError("[M6a] Missing room controller or UI theme."); enabled = false; return; }
            rooms = new M6aRoomPresenter(controller);
            matchUi = GetComponent<DodgeDislodge.M6b.M6bMatchUi>();
            root = GetComponent<UIDocument>().rootVisualElement.Q("frontend");
            if (root == null) { Debug.LogError("[M6a] Missing frontend visual tree."); enabled = false; return; }
            GetComponent<UIDocument>().rootVisualElement.pickingMode = PickingMode.Ignore;
            root.style.color = Theme.Ink;
            if (Theme.Font != null) root.style.unityFont = Theme.Font;
            playerName = root.Q<TextField>("player-name"); roomCode = root.Q<TextField>("room-code");
            playerName.SetValueWithoutNotify(controller.UiPlayerName);
            root.Query<VisualElement>(className: "card").ForEach(x => x.style.backgroundColor = Theme.Paper);
            root.Query<Button>(className: "action").ForEach(x => x.style.backgroundColor = Theme.Blue);
            root.Query<VisualElement>(className: "room-option").ForEach(x => x.style.paddingTop = Theme.Spacing);
            root.Query<VisualElement>(className: "triangle").ForEach(x => x.style.backgroundImage = new StyleBackground(Theme.TriangleIcon));
            modal = root.Q("modal");
            createAction = B("create-action"); joinAction = B("join-action"); backAction = B("back");
            readyAction = B("ready-action"); leaveAction = B("leave"); copyAction = B("copy");
            backgroundA = root.Q("background-a"); backgroundB = root.Q("background-b");
            Image("hero", Theme.BluePortrait);
            Image("left-portrait", Theme.BluePortrait); Image("right-portrait", Theme.OrangePortrait);
            Image("settings-image", Theme.SettingsIcon); Image("help-image", Theme.HelpIcon);
            Image("logo-ball", Theme.BallIcon); Image("create-image", Theme.BallIcon);
            Image("join-image", Theme.CodeIcon); Image("copy-image", Theme.CopyIcon);
            Wire("play", () => Show(View.Play));
            Wire("character", () => Show(View.Character));
            Wire("quit", () => OpenModal("quit"));
            Wire("settings", () => OpenModal("settings"));
            Wire("help", () => OpenModal("help"));
            Wire("back", () => { if (rooms.Busy || navigating || controller.UiConnectCleanupFailed) _ = CancelAndBack(); else Show(View.Main); });
            Wire("character-back", RequestCharacterBack);
            Wire("create-action", () => _ = Connect(true));
            Wire("join-action", () => _ = Connect(false));
            Wire("leave", () => OpenModal("leave"));
            Wire("ready-action", () => rooms.Ready());
            Wire("copy", Copy);
            Wire("modal-close", CloseModal);
            Wire("modal-confirm", ConfirmModal);
            B("create-action").text = "CREATE ROOM"; B("join-action").text = "JOIN"; B("ready-action").text = "READY";
            foreach (string id in new[] { "play", "character", "quit" })
            {
                var button = B(id);
                button.RegisterCallback<MouseEnterEvent>(_ => SelectMain(button));
                button.RegisterCallback<MouseLeaveEvent>(_ => SelectMain(focusedMain));
                button.RegisterCallback<FocusInEvent>(_ => { focusedMain = button; SelectMain(button); });
                button.RegisterCallback<FocusOutEvent>(_ => { if (focusedMain == button) focusedMain = null; });
            }
            AudioListener.volume = M6b.M6bUserSettings.Volume;
            slideshow = M6b.M6bUserSettings.Slideshow;
            settingsView = new M6b.M6bSettingsView(false, "");
            settingsView.Back += CloseModal;
            settingsView.SlideshowChanged += () => slideshow = M6b.M6bUserSettings.Slideshow;
            root.Add(settingsView.Root);
            M6b.M6bButtonSkin.Attach(root); // lần sửa 017: one button look, lit only by the current input mode
            InitializeLobby();
            InitializePlay();
            InitializeMainMenu();
            InitializeCharacter();
            initialized = true; slideAnchor = Time.unscaledTimeAsDouble;
            Show(View.Main);
            Debug.Log("[M6a] Frontend ready; temporary separate court/character assets. No automatic sign-in or room operation.");
        }
        public Button B(string name) => root.Q<Button>(name) ?? root.Q(name)?.Q<Button>();
        void Wire(string name, Action action) { B(name).clicked += action; }
        void Image(string name, Texture2D texture) { root.Q(name).style.backgroundImage = new StyleBackground(texture); }
        void SelectMain(Button button)
        {
            selectedMain?.RemoveFromClassList("active");
            selectedMain = button;
            selectedMain?.AddToClassList("active");
        }
        public void Show(View view)
        {
            if (root == null) return;
            (root.panel?.focusController?.focusedElement as VisualElement)?.Blur();
            GUIUtility.keyboardControl = 0;
            modal.style.display = DisplayStyle.None; modalKind = ""; settingsView?.Show(false);
            foreach (string id in new[] { "main", "play-screen", "lobby", "character-screen" }) root.Q(id).SetEnabled(true);
            PreparePlayView(view);
            Current = view; nextStatusRefresh = 0;
            LobbyVisible(view == View.Lobby);
            MainMenuVisible(view == View.Main);
            CharacterVisible(view == View.Character);
            root.EnableInClassList("play-active", view == View.Play);
            M6aPerformance.Instance?.SetCoveredWorld(Visible);
            root.style.display = Visible ? DisplayStyle.Flex : DisplayStyle.None;
            root.pickingMode = Visible ? PickingMode.Position : PickingMode.Ignore;
            SetScreen("main", view == View.Main); SetScreen("play-screen", view == View.Play);
            SetScreen("lobby", view == View.Lobby); SetScreen("character-screen", view == View.Character);
            controller.FrontendVisible = controller.ExternalUiBlocksInput = Visible;
            Button focus = view == View.Main ? B("play") : view == View.Character ? B("character-back") : view == View.Lobby ? B("ready-action") : null;
            M6b.M6bButtonSkin.Reset(root);
            int generation = ++navigationGeneration;
            root.schedule.Execute(() => {
                if (generation != navigationGeneration || !Visible || !Application.isFocused) return;
                if (view == View.Play) playerName.Focus(); else focus?.Focus();
            });
        }
        void SetScreen(string name, bool shown) => root.Q(name).style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        public void ReturnToPlayAfterMatch()
        {
            if (controller.UiBusy || controller.UiConnectPending || controller.Session != null) return;
            hadRoom = false; localMessage = ""; roomCode.SetValueWithoutNotify(""); Show(View.Play);
        }
        async Task Connect(bool create)
        {
            if (Current != View.Play || navigating || rooms.Busy) return;
            playOperation = create ? "create" : "join";
            playAttempted = true;
            localMessage = M6aRoomPresenter.Validate(playerName.value, roomCode.value, create);
            if (localMessage.Length != 0) { RefreshPlay(); return; }
            navigating = true; localMessage = ""; RefreshPlay();
            int generation = navigationGeneration;
            try { await rooms.Connect(playerName.value, roomCode.value, create); }
            finally {
                navigating = false;
                if (this != null && generation == navigationGeneration && !rooms.HasRoom) RefreshPlay();
            }
        }
        async Task CancelAndBack()
        {
            if (cancelling || (!controller.UiConnectPending && !controller.UiConnectCleanupFailed)) return;
            cancelling = true; B("back").SetEnabled(false);
            returnToMainAfterCancel = true;
            await rooms.Cancel();
            if (this == null) return;
            // Cancel acknowledges immediately. The original SDK task remains tracked and owns cleanup;
            // Connect's finally releases navigating only when that lifecycle is actually safe.
            cancelling = false; localMessage = ""; RefreshPlay();
        }
        void Copy()
        {
            if (!rooms.HasRoom || rooms.Busy) return;
            GUIUtility.systemCopyBuffer = rooms.Code;
            copiedUntil = Time.unscaledTimeAsDouble + 2;
        }
        void OpenModal(string kind)
        {
            mainModalReturn = kind == "settings" ? "settings" : kind == "help" ? "help" : "quit";
            if (rooms.Busy || navigating) return;
            modalKind = kind;
            B("character-discard").style.display = kind == "character-dirty" ? DisplayStyle.Flex : DisplayStyle.None;
            if (Current == View.Main) mainPreview?.SetVisible(false);
            if (kind == "settings")
            {
                foreach (string id in new[] { "main", "play-screen", "lobby", "character-screen" }) root.Q(id).SetEnabled(false);
                settingsView.Show(true); return;
            }
            string title, message;
            if (kind == "help") { title = "HOW TO PLAY"; message = "Private online 1v1. Create a room and share its code. Both players Ready to begin.\n\nWASD camera-relative move / Shift sprint / Ctrl crouch / Space jump / C dash\nMove to face; mouse aim while charging.\nF pickup / hold/release left/right mouse to throw / R cancel\nQ/E use utility / hold G + Q/E to drop / Esc room controls\n\nPrototype visuals. Phone hotspot Join reliability remains under investigation."; }
            else if (kind == "leave") { title = "LEAVE ROOM?"; message = "Leaving closes this waiting room."; } // lần sửa 018: one line, guest logic unchanged
            else if (kind == "character-dirty") { title = "SAVE YOUR LOOK?"; message = "Apply your changes, discard them, or stay here to keep customizing."; }
            else { title = "Close Dodge & Dislodge?"; message = ""; }
            root.Q<Label>("modal-title").text = title; root.Q<Label>("modal-message").text = message;
            // Lần sửa 018: Quit / Leave Room use the Leave Match dialog pattern (icon, title, one line, CANCEL | confirm row, Baloo 2).
            bool confirmDialog = kind == "quit" || kind == "leave";
            var card = root.Q(className: "modal-card"); card.EnableInClassList("confirm", confirmDialog);
            var icon = root.Q("modal-icon"); icon.Clear();
            if (kind == "quit") icon.Add(new M6b.M6bPower()); else if (kind == "leave") icon.Add(new M6b.M6bWarning());
            root.Q<Label>("modal-message").style.display = message.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var face = Resources.Load<M6b.M6bHudStyle>("HudStyle")?.HeadingFont;
            foreach (var e in new VisualElement[] { root.Q<Label>("modal-title"), root.Q<Label>("modal-message"), B("modal-confirm"), B("modal-close") })
            {
                if (confirmDialog && face) M6b.M6bHudTypography.Apply(e, face);
                else { e.style.unityFont = StyleKeyword.Null; e.style.unityFontDefinition = StyleKeyword.Null; }
            }
            B("modal-confirm").style.display = kind == "leave" || kind == "quit" || kind == "character-dirty" ? DisplayStyle.Flex : DisplayStyle.None;
            B("modal-confirm").text = kind == "character-dirty" ? "APPLY" : kind == "leave" ? "LEAVE" : "QUIT";
            B("modal-close").text = kind == "character-dirty" ? "STAY" : kind == "leave" || kind == "quit" ? "CANCEL" : "BACK";
            foreach (string id in new[] { "main", "play-screen", "lobby", "character-screen" }) root.Q(id).SetEnabled(false);
            modal.style.display = DisplayStyle.Flex;
            B("modal-close").Focus(); M6b.M6bButtonSkin.Reset(root);
        }
        void CloseModal()
        {
            if (rooms.Busy || navigating) return;
            PlayerPrefs.SetFloat("dd.m6a.volume", AudioListener.volume);
            PlayerPrefs.SetInt("dd.m6a.slideshow", slideshow ? 1 : 0);
            PlayerPrefs.Save();
            settingsView?.Show(false);
            modal.style.display = DisplayStyle.None; modalKind = ""; M6b.M6bButtonSkin.Reset(root);
            foreach (string id in new[] { "main", "play-screen", "lobby", "character-screen" }) root.Q(id).SetEnabled(true);
            if (Current == View.Main) { mainPreview?.SetVisible(true); B(mainModalReturn).Focus(); } else if (Current == View.Lobby) B("ready-action").Focus(); else if (Current == View.Character) B("character-back").Focus();
        }
        void ConfirmModal()
        {
            if (modalKind == "character-dirty") { if (ApplyCharacter()) Show(View.Main); return; }
            if (modalKind == "quit") {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            else if (modalKind == "leave") _ = Leave();
        }
        async Task Leave()
        {
            if (navigating || rooms.Busy) return;
            navigating = true;
            B("modal-confirm").SetEnabled(false); B("modal-close").SetEnabled(false);
            root.Q<Label>("modal-message").text = "Leaving room; waiting for cleanup...";
            await rooms.Leave();
            if (this == null) return;
            navigating = false; B("modal-confirm").SetEnabled(true); B("modal-close").SetEnabled(true);
            if (!rooms.HasRoom && !rooms.Busy) { hadRoom = false; roomCode.SetValueWithoutNotify(""); localMessage = ""; Show(View.Play); }
            else { root.Q<Label>("modal-message").text = rooms.Status; }
        }
        void Update()
        {
            if (!initialized) return;
            if (returnToMainAfterCancel && !controller.UiConnectPending && !rooms.Busy && !controller.UiConnectCleanupFailed)
            {
                returnToMainAfterCancel = false; navigating = false; localMessage = ""; Show(View.Main);
            }
            if (rooms.HasRoom)
            {
                hadRoom = true;
                if (rooms.Waiting && !rooms.Recovering && matchUi?.RetainGameplay != true && Current != View.Lobby) Show(View.Lobby);
                else if ((!rooms.Waiting || matchUi?.RetainGameplay == true) && Current != View.Gameplay) Show(View.Gameplay);
            }
            else if (hadRoom && !rooms.Busy && !rooms.Recovering && matchUi?.RetainGameplay != true)
            {
                hadRoom = false; localMessage = ""; roomCode.SetValueWithoutNotify(""); Show(View.Play);
            }
            if (Visible)
            {
                controller.FrontendVisible = controller.ExternalUiBlocksInput = true;
                if (Current == View.Main) TickMainMenu();
                else if (Current == View.Lobby) lobbyPreview?.Tick(Time.unscaledDeltaTime);
                else if (Current == View.Character) characterPreview?.Tick(Time.unscaledDeltaTime);
                else if (Current != View.Play) AnimateBackground();
                if (Current == View.Play) RefreshPlayControls();
                if (Current == View.Lobby) RefreshLobbyControls();
                if (Time.unscaledTimeAsDouble >= nextStatusRefresh)
                {
                    nextStatusRefresh = Time.unscaledTimeAsDouble + Theme.StatusRefreshSeconds;
                    if (Current == View.Play) RefreshPlay();
                    if (Current == View.Lobby) RefreshLobby();
                }
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    if (modalKind == "settings" && settingsView.ControlsOpen) settingsView.CloseControls(); // Controls -> Settings
                    else if (modalKind.Length != 0) CloseModal();
                    else if (Current == View.Play) { if (controller.UiConnectPending || controller.UiConnectCleanupFailed) _ = CancelAndBack(); else if (!rooms.Busy) Show(View.Main); }
                    else if (Current == View.Character) RequestCharacterBack();
                    else if (Current == View.Lobby) OpenModal("leave");
                }
            }
        }
        void RefreshPlayControls()
        {
            bool busy = navigating || rooms.Busy;
            playerName.SetEnabled(!busy); roomCode.SetEnabled(!busy);
            createAction.SetEnabled(!busy); joinAction.SetEnabled(!busy);
            createAction.text = busy && playOperation == "create" ? "CREATING..." : "CREATE ROOM";
            joinAction.text = busy && playOperation == "join" ? "JOINING..." : "JOIN";
            if (controller.UiConnectCancellationPending) backAction.text = "CANCELLING / CLEANING...";
            else if (controller.UiConnectCleanupFailed) backAction.text = "RETRY CLEANUP";
            else backAction.text = busy ? "CANCEL CONNECTION" : "BACK";
            backAction.SetEnabled(!cancelling && (controller.UiConnectCleanupFailed || !busy ||
                controller.UiConnectPending && !controller.UiConnectCancellationPending));
        }
        void RefreshPlay()
        {
            RefreshPlayControls();
            bool busy = navigating || rooms.Busy;
            string status = PlayMessage(busy);
            var label = root.Q<Label>("play-status"); label.text = status;
            RefreshPlayFeedback(status, busy);
            // Event-only logging; no names, codes, Auth IDs or secrets.
            if (status != lastStatus) { lastStatus = status; Debug.Log("[M6a UI] connection status changed; busy=" + busy); }
        }
        void RefreshLobbyControls()
        {
            readyAction.text = M6aJoinDiagnostic.BlocksMatch ? "DIAGNOSTIC / READY LOCKED" : rooms.LocalReady ? "CANCEL READY" : "READY";
            readyAction.SetEnabled(rooms.CanReady && !navigating);
            leaveAction.SetEnabled(!rooms.Busy && !navigating);
            copyAction.SetEnabled(!rooms.Busy);
        }
        void RefreshLobby()
        {
            root.Q<Label>("lobby-code").text = rooms.Code;
            FitLobbyText(root.Q<Label>("lobby-code"),64,24);
            Card("left", rooms.Player(0)); Card("right", rooms.Player(1));
            RefreshLobbyControls();
            root.Q<Label>("lobby-status").text = M6aJoinDiagnostic.BlocksMatch ? M6aJoinDiagnostic.Label : navigating || rooms.Busy ? "Finishing room operation..." :
                rooms.Player(0).Empty || rooms.Player(1).Empty ? "Waiting for another player to join..." :
                controller.GameReadyCount < 2 ? "Connecting players / synchronizing room..." : "Both players must be ready.";
            root.Q<Label>("copy-status").text = Time.unscaledTimeAsDouble < copiedUntil ? "Code copied!" : "";
        }
        void Card(string prefix, M6aRoomPresenter.Card value)
        {
            if (lobbyStyle) RenderLobbyCard(prefix,value);
        }

        void AnimateBackground()
        {
            var images = Theme.Backgrounds;
            if (images == null || images.Length == 0) return;
            double elapsed = Time.unscaledTimeAsDouble - slideAnchor;
            float hold = Mathf.Max(2, Theme.SlideSeconds), fade = Mathf.Clamp(Theme.FadeSeconds, .1f, hold);
            if (slideshow && elapsed >= hold + fade) { slideIndex = (slideIndex + 1) % images.Length; slideAnchor = Time.unscaledTimeAsDouble; elapsed = 0; }
            if (renderedSlide != slideIndex)
            {
                renderedSlide = slideIndex;
                backgroundA.style.backgroundImage = new StyleBackground(images[slideIndex % images.Length]);
                backgroundB.style.backgroundImage = new StyleBackground(images[(slideIndex + 1) % images.Length]);
            }
            float opacity = slideshow && images.Length > 1 ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)(elapsed - hold) / fade)) : 0;
            if (opacity != renderedOpacity)
            {
                renderedOpacity = opacity; backgroundB.style.opacity = opacity;
                backgroundB.style.display = opacity > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
        void OnDisable()
        {
            navigationGeneration++;
            RoomLobbyOnScreen=false;
            lobbyPreview?.SetVisible(false);
            mainPreview?.SetVisible(false);
            CharacterVisible(false);
            M6aPerformance.Instance?.SetCoveredWorld(false);
            if (controller != null) controller.FrontendVisible = controller.ExternalUiBlocksInput = false;
            (root?.panel?.focusController?.focusedElement as VisualElement)?.Blur();
            GUIUtility.keyboardControl = 0;
        }
    }
}
