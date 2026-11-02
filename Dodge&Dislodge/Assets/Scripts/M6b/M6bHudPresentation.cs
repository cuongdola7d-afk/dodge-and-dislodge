using System;
using DodgeDislodge.M0a;
using DodgeDislodge.M1;
using DodgeDislodge.M3;
using DodgeDislodge.M4b;
using UnityEngine;
using UnityEngine.UIElements;

namespace DodgeDislodge.M6b
{
    public sealed partial class M6bMatchUi
    {
        M6bHudStyle hudStyle;
        M6bStaminaRing staminaRing;
        M1Movement staminaBody;
        string staminaIdentity = "";
        ulong staminaGeneration, staminaMatchGeneration;
        int staminaRound = -1;
        double staminaFullAt = double.NaN;
        bool staminaWasUsed;
        readonly Texture2D[] portraitTextures = new Texture2D[2];
        readonly UnityEngine.UIElements.Image[] portraitImages = new UnityEngine.UIElements.Image[2];
        readonly M4bKind[] iconKinds = { (M4bKind)255, (M4bKind)255 };

        void InitializeHudStyle()
        {
            hudStyle = Resources.Load<M6bHudStyle>("HudStyle");
            if (!hudStyle) { Debug.LogError("[HUD] Missing Resources/HudStyle"); return; }
            ApplyHudFonts();
            root.style.color = hudStyle.Ink;
            root.Query<VisualElement>(className: "paper").ForEach(x => x.style.backgroundColor = hudStyle.Paper);
            root.Query<VisualElement>(className: "blue").ForEach(x => x.style.color = hudStyle.Blue);
            root.Query<VisualElement>(className: "orange").ForEach(x => x.style.color = hudStyle.Orange);
            E("right-hp").style.color = hudStyle.Coral;
            Image("left-avatar", null); Image("right-avatar", null);
            for (int side = 0; side < 2; side++)
            {
                var picture = new UnityEngine.UIElements.Image { name = side == 0 ? "left-portrait" : "right-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                picture.style.width = Length.Percent(100); picture.style.height = Length.Percent(100);
                E(side == 0 ? "left-avatar" : "right-avatar").Add(picture); portraitImages[side] = picture;
            }
            staminaRing = new M6bStaminaRing { Style = hudStyle };
            hud.Add(staminaRing);
            var follower = GetComponent<M6bHudFollower>() ?? gameObject.AddComponent<M6bHudFollower>();
            follower.Ui = this;
        }

        void ApplyHudFonts()
        {
            // Static real 700/800 faces; no synthetic emboldening or outline substitute.
            if (hudStyle.BodyFont) { hud.style.unityFont = hudStyle.BodyFont; hud.style.unityFontDefinition = FontDefinition.FromFont(hudStyle.BodyFont); }
            hud.Query<Label>().ForEach(label => label.style.unityFontStyleAndWeight = FontStyle.Normal);
            // Use the same default theme face as pre-HUD charge; do not inherit the new HUD font.
            var chargeElement=E("charge");
            chargeElement.style.unityFontDefinition=root.resolvedStyle.unityFontDefinition;
            chargeElement.style.unityFont=root.resolvedStyle.unityFont;
            chargeElement.Query<Label>().ForEach(label=>label.style.unityFontStyleAndWeight=FontStyle.Bold);
            foreach (string cls in new[] { "game-title", "score", "score-divider", "round", "round-clock", "key", "dash-time" })
                hud.Query<Label>(className: cls).ForEach(label => {
                    if (hudStyle.HeadingFont) { label.style.unityFont = hudStyle.HeadingFont; label.style.unityFontDefinition = FontDefinition.FromFont(hudStyle.HeadingFont); }
                    label.style.unityFontStyleAndWeight = FontStyle.Normal;
                });
        }

        internal void RenderCharge()
        {
            if (root == null) return;
            Show("charge", false);
            var charge = M2.M2Prototype.Instance?.Charge;
            var body = staminaBody;
            if (!active || !alive || !hudStyle || ScreenState != M6bScreen.Hud || localSlot < 0 || c?.CanControl != true ||
                charge?.Active != true || !body || !body.IsSpawned || !body.IsOwner || body.NetworkManager != c.Netcode ||
                body.OwnerClientId != c.Netcode.LocalClientId || staminaIdentity != c.PlayerId || !M3Rules.Allows(snapshot, localSlot)) return;
            var state = body.PresentationSnapshot;
            var visual = body.GetComponent<M1CharacterVisual>();
            if (!state.Enabled || !state.CanThrow || !visual || !visual.ModelVisible ||
                snapshot.Ball.Mode != M0d.M0dBallMode.Held || snapshot.Ball.Loop.HolderSlot != localSlot ||
                charge.Generation != snapshot.Ball.ResetGeneration ||
                snapshot.Bodies.Enabled && state.BodyGeneration != snapshot.Bodies.Body(localSlot).Generation) return;
            var camera = M1Prototype.Instance ? M1Prototype.Instance.CourtCamera : null;
            if (!camera) camera = Camera.main;
            if (!camera || root.panel == null) return;
            var anchor = body.PresentationFeet + Vector3.up * .15f; // Original feet-adjacent anchor, now in presentation space.
            if (!TryHudPoint(camera, anchor, root.resolvedStyle.width, root.resolvedStyle.height, out var point)) return;
            var badge = E("charge");
            badge.style.width = 122; badge.style.height = StyleKeyword.Auto;
            badge.style.left = Mathf.Clamp(point.x - 61, 0, Mathf.Max(0, root.resolvedStyle.width - 122));
            badge.style.top = Mathf.Clamp(point.y + 20, 0, Mathf.Max(0, root.resolvedStyle.height - 50));
            Fill("charge-fill", charge.Seconds / Math.Max(.01f, M4bRules.ChargeSeconds(snapshot, localSlot)));
            Show("charge", true);
        }
        public static bool TryHudPoint(Camera camera, Vector3 world, float width, float height, out Vector2 point)
        {
            var v = camera.WorldToViewportPoint(world); var rect = camera.rect;
            point = new Vector2((rect.x + v.x * rect.width) * width, (1 - rect.y - v.y * rect.height) * height);
            return width > 0 && height > 0 && v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1;
        }

        M0aCapsule FindIdentity(string authenticationId)
        {
            if (c?.Netcode?.SpawnManager == null || string.IsNullOrEmpty(authenticationId)) return null;
            foreach (var obj in c.Netcode.SpawnManager.SpawnedObjects.Values)
                if (obj.IsPlayerObject && obj.TryGetComponent<M0aCapsule>(out var cap) && cap.AuthenticationId == authenticationId) return cap;
            return null;
        }
        void RenderPortrait(int side, string prefix)
        {
            if (!hudStyle) return;
            var identity = FindIdentity(snapshot.Slot(side).AuthenticationId.ToString());
            var texture = identity ? (identity.CharacterChoice == 1 ? hudStyle.FemalePortrait : hudStyle.MalePortrait) : null;
            if (portraitTextures[side] == texture) return;
            portraitTextures[side] = texture; portraitImages[side].image = texture;
        }
        void RenderItemIcon(string prefix, M4bKind kind)
        {
            int index = prefix == "q" ? 0 : 1;
            if (iconKinds[index] == kind) return;
            iconKinds[index] = kind;
            Texture2D texture = !hudStyle ? null : kind == M4bKind.Heal ? hudStyle.HealIcon : kind == M4bKind.Glove ? hudStyle.GloveIcon : kind == M4bKind.Glue ? hudStyle.GlueIcon : null;
            Image(prefix + "-icon", texture); Text(prefix + "-icon", texture ? "" : "·");
            E(prefix + "-icon").EnableInClassList("empty", kind == M4bKind.None);
        }
        void ResetStamina()
        {
            staminaBody = null; staminaIdentity = ""; staminaRound = -1;
            staminaWasUsed = false; staminaFullAt = double.NaN;
        }
        // Local-only presentation. Does not publish or integrate stamina, nor consume input.
        internal void RenderStamina()
        {
            if (staminaRing == null) return;
            staminaRing.style.display = DisplayStyle.None;
            if (!active || !alive || localSlot < 0 || !snapshot.Initialized || c?.Netcode == null)
            { ResetStamina(); return; }
            string identity = c.PlayerId; // Read() already resolved the slot; avoid a FixedString allocation per frame.
            if (!staminaBody || !staminaBody.IsSpawned || staminaIdentity != identity || staminaBody.NetworkManager != c.Netcode)
            {
                ResetStamina(); var cap = FindIdentity(identity);
                if (!cap || !cap.IsOwner || cap.OwnerClientId != c.Netcode.LocalClientId || identity != c.PlayerId) return;
                staminaBody = cap.GetComponent<M1Movement>(); staminaIdentity = identity;
            }
            if (!staminaBody || !staminaBody.IsOwner || !staminaBody.Settings) { ResetStamina(); return; }
            var state = staminaBody.PresentationSnapshot;
            if (staminaRound != snapshot.Round || staminaGeneration != state.BodyGeneration || staminaMatchGeneration != snapshot.Loop.MatchGeneration)
            {
                staminaWasUsed = false; staminaFullAt = double.NaN;
                staminaRound = snapshot.Round; staminaGeneration = state.BodyGeneration;
                staminaMatchGeneration = snapshot.Loop.MatchGeneration;
            }
            var visual = staminaBody.GetComponent<M1CharacterVisual>();
            if (!state.Enabled || !M3Rules.Allows(snapshot, localSlot) || snapshot.Slot(localSlot).Hp <= 0 || !visual || !visual.ModelVisible)
            { staminaWasUsed = false; staminaFullAt = double.NaN; return; }
            // Menu/recovery hides the ring; the existing match clock freezes its fade on pause.
            if (ScreenState != M6bScreen.Hud || !c.CanControl || root.panel == null || !Camera.main) return;
            float fraction = Mathf.Clamp01(state.Stamina / Mathf.Max(.001f, staminaBody.Settings.StaminaCapacity));
            if (fraction < .9999f) { staminaWasUsed = true; staminaFullAt = double.NaN; }
            if (!staminaWasUsed) return;
            float alpha = 1;
            if (fraction >= .9999f)
            {
                if (double.IsNaN(staminaFullAt)) staminaFullAt = game;
                alpha = 1 - Mathf.Clamp01((float)(game - staminaFullAt - hudStyle.FullHoldSeconds) / Mathf.Max(.01f, hudStyle.FadeSeconds));
                if (alpha <= 0) return;
            }
            var camera = Camera.main;
            var center = staminaBody.PresentationFeet + Vector3.up * (hudStyle.BodyAnchorHeight - visual.PresentedCrouch * hudStyle.CrouchAnchorDrop);
            var screen = camera.WorldToViewportPoint(center - camera.transform.right * hudStyle.BodyHalfWidth);
            if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return;
            // Normalized viewport works both on the display and a panel targetTexture.
            var rect = camera.rect;
            var point = new Vector2((rect.x + screen.x * rect.width) * root.resolvedStyle.width,
                (1 - rect.y - screen.y * rect.height) * root.resolvedStyle.height);
            float size = hudStyle.RingDiameter;
            staminaRing.style.width = staminaRing.style.height = size;
            staminaRing.style.left = Mathf.Clamp(point.x - size - hudStyle.RingGap, 0, Mathf.Max(0, root.resolvedStyle.width - size));
            staminaRing.style.top = Mathf.Clamp(point.y - size * .5f, 0, Mathf.Max(0, root.resolvedStyle.height - size));
            staminaRing.SetFraction(fraction); staminaRing.style.opacity = alpha; staminaRing.style.display = DisplayStyle.Flex;
        }
    }
}
