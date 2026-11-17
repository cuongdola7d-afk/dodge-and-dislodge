using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DodgeDislodge.M6b
{
    // Local player settings (this device only, never networked). Every change is applied at once and saved to PlayerPrefs.
    // Window mode / resolution are applied at once too, but saved only after "Keep these settings?" (M6bSettingsView).
    public static class M6bUserSettings
    {
        public const string VolumeKey = "dd.m6a.volume", SlideshowKey = "dd.m6a.slideshow"; // existing M6a keys
        public const string WindowKey = "dd.settings.windowed", WidthKey = "dd.settings.width", HeightKey = "dd.settings.height";
        public const string VSyncKey = "dd.settings.vsync", FpsKey = "dd.settings.fps";
        public static readonly int[] FpsChoices = { 30, 60, 120, 0 }; // 0 = unlimited
        // Defaults come from the frontend theme (M6aPerformance sets them before applying anything).
        public static int DefaultFps = 60;
        public static bool DefaultVSync = true;
        // When a -dd-fps / -dd-vsync argument forced the frame policy (tests), saved values are shown but not applied at startup.
        public static bool FrameOverriddenByArguments;

        public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1));
        public static bool Slideshow => PlayerPrefs.GetInt(SlideshowKey, 1) != 0;
        public static bool VSync => PlayerPrefs.GetInt(VSyncKey, DefaultVSync ? 1 : 0) != 0;
        public static int Fps { get { int v = PlayerPrefs.GetInt(FpsKey, DefaultFps); return Array.IndexOf(FpsChoices, v) >= 0 ? v : DefaultFps; } }
        public static bool HighQuality => M6bGraphics.Instance ? M6bGraphics.Instance.High : PlayerPrefs.GetInt(M6bGraphics.PreferenceKey, 0) != 0;
        public static bool Windowed => Screen.fullScreenMode == FullScreenMode.Windowed;

        public static void SetVolume(float value) { AudioListener.volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume); PlayerPrefs.Save(); }
        public static void SetSlideshow(bool on) { PlayerPrefs.SetInt(SlideshowKey, on ? 1 : 0); PlayerPrefs.Save(); }
        public static void SetQuality(bool high) => M6bGraphics.Instance?.SetQuality(high); // M6bGraphics saves its own key
        public static void SetVSync(bool on) { PlayerPrefs.SetInt(VSyncKey, on ? 1 : 0); PlayerPrefs.Save(); ApplyFrame(); }
        public static void SetFps(int fps) { PlayerPrefs.SetInt(FpsKey, fps); PlayerPrefs.Save(); ApplyFrame(); }

        // VSync On: sync to the display (an exact divisor when the limit divides the refresh rate, otherwise every frame).
        public static void ApplyFrame()
        {
            int target = Fps == 0 ? -1 : Fps;
            int divisor = DodgeDislodge.M6a.M6aPerformance.ChooseVSync(Screen.currentResolution.refreshRateRatio.value, target);
            QualitySettings.vSyncCount = VSync ? Math.Max(1, divisor) : 0;
            Application.targetFrameRate = target;
        }

        public struct Display { public int Width, Height; public bool Windowed; public string Label => Width + " × " + Height; }
        public static Display Current => new Display { Width = Screen.width, Height = Screen.height, Windowed = Windowed };
        public static List<Display> Resolutions()
        {
            var list = Screen.resolutions.Select(r => new Display { Width = r.width, Height = r.height }).GroupBy(d => d.Width * 100000 + d.Height)
                .Select(g => g.First()).OrderByDescending(d => d.Width).ThenByDescending(d => d.Height).ToList();
            var current = Current;
            if (!list.Any(d => d.Width == current.Width && d.Height == current.Height)) list.Insert(0, current);
            return list;
        }
        public static void ApplyDisplay(Display d) => Screen.SetResolution(d.Width, d.Height, d.Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        public static void SaveDisplay(Display d)
        {
            PlayerPrefs.SetInt(WindowKey, d.Windowed ? 1 : 0); PlayerPrefs.SetInt(WidthKey, d.Width); PlayerPrefs.SetInt(HeightKey, d.Height); PlayerPrefs.Save();
        }
        public static Display NativeFullscreen => new Display { Width = Screen.currentResolution.width, Height = Screen.currentResolution.height, Windowed = false };

        // Startup (Player only; the Editor's Game view is not a window): restore a kept display choice when it differs.
        public static void ApplyStartup()
        {
            // Until the player picks VSync / FPS, the theme's original policy (set by M6aPerformance) stays in force.
            if (!FrameOverriddenByArguments && (PlayerPrefs.HasKey(VSyncKey) || PlayerPrefs.HasKey(FpsKey))) ApplyFrame();
            if (Application.isEditor || !PlayerPrefs.HasKey(WidthKey)) return;
            var saved = new Display { Width = PlayerPrefs.GetInt(WidthKey), Height = PlayerPrefs.GetInt(HeightKey), Windowed = PlayerPrefs.GetInt(WindowKey, 0) != 0 };
            var now = Current;
            if (saved.Width > 0 && saved.Height > 0 && (saved.Width != now.Width || saved.Height != now.Height || saved.Windowed != now.Windowed)) ApplyDisplay(saved);
        }

        // RESET: defaults for everything this screen shows. Display returns to native fullscreen (confirmed by the view).
        public static void ResetNonDisplay()
        {
            SetVolume(1); SetSlideshow(true); SetQuality(false);
            PlayerPrefs.SetInt(VSyncKey, DefaultVSync ? 1 : 0); PlayerPrefs.SetInt(FpsKey, DefaultFps); PlayerPrefs.Save(); ApplyFrame();
        }
    }
}
