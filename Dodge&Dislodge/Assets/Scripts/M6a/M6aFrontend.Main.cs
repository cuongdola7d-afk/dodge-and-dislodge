using System;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    public sealed partial class M6aFrontend
    {
        M6aLobbyPreview mainPreview;
        Texture2D mainBackdrop;
        string mainModalReturn = "play";
        M1CharacterTestSettings mainCharacterSettings;
        string mainCharacterArgument;
        void InitializeMainMenu()
        {
            if (!lobbyStyle) return;
            var main = root.Q("main");
            main.style.backgroundImage = new StyleBackground(lobbyStyle.Background);
            main.style.unityFontDefinition = FontDefinition.FromFont(lobbyStyle.HeadingFont);
            mainBackdrop = new Texture2D(128, 1, TextureFormat.RGBA32, false) { name = "Main left readability fade", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[128];
            for (int x = 0; x < pixels.Length; x++) pixels[x] = new Color(1, .969f, .894f, .68f * (1 - Mathf.SmoothStep(0, 1, x / 127f)));
            mainBackdrop.SetPixels(pixels); mainBackdrop.Apply(false, true);
            root.Q(className: "main-soft-backdrop").style.backgroundImage = new StyleBackground(mainBackdrop);
            main.Query<Label>().ForEach(label => label.pickingMode = PickingMode.Ignore);
            B("play").style.backgroundImage = new StyleBackground(lobbyStyle.ReadyButton);
            mainCharacterSettings = Resources.Load<M1CharacterTestSettings>("CharacterTestSettings");
            mainCharacterArgument = M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-character", "");
            mainPreview = new M6aLobbyPreview(lobbyStyle, root, true);
            int order = 0;
            foreach (string id in new[] { "play", "character", "quit", "settings", "help" }) B(id).tabIndex = ++order;
        }
        byte MainChoice()
        {
            return M1AppearanceStore.EffectiveCharacter;
        }
        void MainMenuVisible(bool shown)
        {
            root.EnableInClassList("main-menu-active", shown);
            if (shown) mainPreview?.SetPlayer(0, "main-local", MainChoice(), false,M1HairPresentation.RequestedFor(MainChoice(),true),M1OutfitPresentation.RequestedFor(MainChoice(),true),M1AccessoryPresentation.RequestedFor(MainChoice(),true));
            mainPreview?.SetVisible(shown);
        }
        void TickMainMenu()
        {
            if (modalKind.Length != 0) return;
            mainPreview?.SetPlayer(0, "main-local", MainChoice(), false,M1HairPresentation.RequestedFor(MainChoice(),true),M1OutfitPresentation.RequestedFor(MainChoice(),true),M1AccessoryPresentation.RequestedFor(MainChoice(),true));
            mainPreview?.Tick(Time.unscaledDeltaTime);
        }
    }
}
