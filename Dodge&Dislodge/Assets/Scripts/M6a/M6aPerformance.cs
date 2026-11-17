using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
namespace DodgeDislodge.M6a
{
    // Opt-in observation only. No timeScale/fixedDeltaTime/network settings are changed.
    public sealed class M6aPerformance : MonoBehaviour
    {
        public static M6aPerformance Instance { get; private set; }
        public bool Measuring { get; private set; }
        M6aFrontend frontend;
        StreamWriter csv;
        Process process;
        ProfilerRecorder allocated, draws;
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly int[] histogram = new int[2001];
        long previousTick; double windowAt, cpuAt, cpuMs, gpuMs; ulong timingStamp;
        int frames, fixedFrames, timingCount, gpuCount, windows; long bytes, drawSum;
        string screen = "", summary = "Measuring...", output;
        int errors, warnings;
        double measurementUntil;
        int previousTarget, previousVSync; RenderPipelineAsset previousPipeline;
        Camera presentationCamera; UniversalAdditionalCameraData cameraData;
        int originalMask; bool originalHDR, originalPost, covered;
        CameraClearFlags originalClear;
        CameraOverrideOption originalDepth, originalColor;
        M6aTheme theme; Label performanceLabel; GUIStyle performanceStyle;
        bool sceneGraphicsManaged;
        public static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != "M6aFrontend" && scene != "M6bFrontend") return;
            new GameObject("M6a opt-in performance observer").AddComponent<M6aPerformance>();
        }
        void Awake()
        {
            Instance = this;
            previousTarget = Application.targetFrameRate; previousVSync = QualitySettings.vSyncCount; previousPipeline = QualitySettings.renderPipeline;
            frontend = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>(); theme = frontend?.Theme;
            var args = Environment.GetCommandLineArgs();
            sceneGraphicsManaged = M6b.M6bGraphics.Install(gameObject) != null && M6b.M6bGraphics.Instance != null;
            if (!sceneGraphicsManaged && M0a.M0aLocalSettings.Argument(args, "-dd-quality", "") == "low") QualitySettings.renderPipeline = theme?.LowQualityPipeline ?? previousPipeline;
            int target = theme != null ? theme.TargetFramesPerSecond : 60;
            if (int.TryParse(M0a.M0aLocalSettings.Argument(args, "-dd-fps", ""), out int requested)) target = requested == 0 ? -1 : Mathf.Clamp(requested, 30, 120);
            bool sync = theme != null && theme.VSyncWhenExactMultiple;
            string syncOption = M0a.M0aLocalSettings.Argument(args, "-dd-vsync", "");
            if (syncOption == "0" || syncOption == "1") sync = syncOption == "1";
            QualitySettings.vSyncCount = sync ? ChooseVSync(Screen.currentResolution.refreshRateRatio.value, target) : 0;
            Application.targetFrameRate = target;
            // Settings screen (M6bUserSettings): theme values are the defaults; a saved choice wins unless a test argument forced the frame policy.
            M6b.M6bUserSettings.DefaultFps = theme != null ? theme.TargetFramesPerSecond : 60;
            M6b.M6bUserSettings.DefaultVSync = theme != null && theme.VSyncWhenExactMultiple;
            M6b.M6bUserSettings.FrameOverriddenByArguments = M0a.M0aLocalSettings.Argument(args, "-dd-fps", "").Length > 0 || syncOption.Length > 0;
            M6b.M6bUserSettings.ApplyStartup();
            if (M0a.M0aLocalSettings.Argument(args, "-dd-perf", "0") == "1") SetMeasurement(true);
        }
        public void SetMeasurement(bool enable)
        {
            if (Measuring == enable) return;
            Measuring = enable;
            if (!enable) { if (performanceLabel != null) performanceLabel.style.display = DisplayStyle.None; Flush(); csv?.Dispose(); csv = null; allocated.Dispose(); draws.Dispose(); process?.Dispose(); process = null; Application.logMessageReceived -= CountLog; return; }
            output = M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-perf-output", Path.Combine(Application.persistentDataPath, "Performance", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".csv"));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            bool header = !File.Exists(output) || new FileInfo(output).Length == 0;
            csv = new StreamWriter(output, true) { AutoFlush = true };
            if (header) csv.WriteLine("utc,screen,seconds,frames,fps,frameMeanMs,p95Ms,cpuFrameMs,gpuFrameMs,processCpuPercent,gcBytesPerFrame,drawsPerFrame,fixedPerSecond,width,height,targetFps,vsync,focused,errors,warnings,gameplayClock,roundClock");
            process = Process.GetCurrentProcess();
            allocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            Application.logMessageReceived += CountLog;
            windows = errors = warnings = 0; measurementUntil = Now + 600; screen = View(); ResetWindow();
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null,
                "[M6a PERF CONFIG] utc={0:O} build={1} development={2} GPU={3} CPU={4} cores={5} API={6} resolution={7}x{8} refreshHz={9:F2} quality={10} pipeline={11} target={12} vsync={13} timingAvailable={14} fixedDelta={15} output={16}",
                DateTime.UtcNow, Application.buildGUID, Debug.isDebugBuild, SystemInfo.graphicsDeviceName, SystemInfo.processorType, SystemInfo.processorCount, SystemInfo.graphicsDeviceType,
                Screen.width, Screen.height, Screen.currentResolution.refreshRateRatio.value, QualitySettings.names[QualitySettings.GetQualityLevel()], GraphicsSettings.currentRenderPipeline?.name,
                Application.targetFrameRate, QualitySettings.vSyncCount, FrameTimingManager.IsFeatureEnabled(), Time.fixedDeltaTime, output);
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[M6a PERF SIM] NGO tickRate={0}; fixedDelta={1}; rendering policy does not mutate these.", M0a.M0aSessionController.Instance?.Netcode?.NetworkConfig?.TickRate, Time.fixedDeltaTime);
            var camera = Camera.main;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[M6a PERF CAMERA] enabled={0} mask={1} HDR={2}; timing GPU ms is NOT GPU utilization or temperature.", camera?.enabled, camera?.cullingMask, camera?.allowHDR);
        }
        string View()
        {
            if (frontend == null) frontend = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();
            if (frontend == null) return "Startup";
            switch (frontend.Current)
            {
                case M6aFrontend.View.Main: return "Main";
                case M6aFrontend.View.Play: return "Play";
                case M6aFrontend.View.Lobby: return "Lobby";
                case M6aFrontend.View.Character: return "Character";
                default:
                    var controller = M0a.M0aSessionController.Instance;
                    var match = M0b.M0bMatchState.FindFor(controller?.Netcode);
                    if (controller?.Recovery?.IsRecovering == true) return "Recovery";
                    if (match?.Ready != true) return "Gameplay-pending";
                    switch (match.Snapshot.Phase)
                    {
                        case M0b.M0bPhase.Playing: return "Playing";
                        case M0b.M0bPhase.Preparing: return "Preparing";
                        case M0b.M0bPhase.MatchEnd: return "MatchEnd";
                        default: return "Gameplay-other";
                    }
            }
        }
        void CountLog(string message, string stack, LogType type) { if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors++; else if (type == LogType.Warning) warnings++; }
        void FixedUpdate() { if (Measuring) fixedFrames++; }
        void Update()
        {
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true) SetMeasurement(!Measuring);
            if (!Measuring) return;
            if (performanceLabel == null && frontend?.Root != null)
            {
                performanceLabel = new Label(summary) { name = "performance-observer", pickingMode = PickingMode.Ignore };
                performanceLabel.style.position = Position.Absolute; performanceLabel.style.left = 12; performanceLabel.style.bottom = 12;
                performanceLabel.style.width = Mathf.Min(740, Screen.width - 24); performanceLabel.style.height = 60;
                performanceLabel.style.backgroundColor = new Color(.04f, .07f, .1f, .95f); performanceLabel.style.color = Color.white;
                performanceLabel.style.fontSize = 13; performanceLabel.style.paddingLeft = 8; performanceLabel.style.paddingTop = 6;
                frontend.Root.Add(performanceLabel);
            }
            if (performanceLabel != null) performanceLabel.style.display = DisplayStyle.Flex;
            if (Now >= measurementUntil || windows >= 120) { SetMeasurement(false); return; }
            string current = View();
            if (current != screen) { Flush(); screen = current; ResetWindow(); }
            long tick = Stopwatch.GetTimestamp(); double ms = (tick - previousTick) * 1000.0 / Stopwatch.Frequency; previousTick = tick;
            frames++; histogram[Math.Min(histogram.Length - 1, Math.Max(0, (int)(ms * 4)))]++;
            if (allocated.Valid) bytes += allocated.LastValue;
            if (draws.Valid) drawSum += draws.LastValue;
            if (FrameTimingManager.IsFeatureEnabled())
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].frameStartTimestamp != timingStamp)
                {
                    timingStamp = timing[0].frameStartTimestamp;
                    if (timing[0].cpuFrameTime > 0) { cpuMs += timing[0].cpuFrameTime; timingCount++; }
                    if (timing[0].gpuFrameTime > 0) { gpuMs += timing[0].gpuFrameTime; gpuCount++; }
                }
            }
            if (Now - windowAt >= 5) { Flush(); ResetWindow();  }
        }
        void ResetWindow()
        {
            windowAt = Now; previousTick = Stopwatch.GetTimestamp(); cpuAt = process?.TotalProcessorTime.TotalSeconds ?? 0;
            Array.Clear(histogram, 0, histogram.Length); frames = fixedFrames = timingCount = gpuCount = 0; bytes = drawSum = 0; cpuMs = gpuMs = 0;
        }
        string Number(double n) => n.ToString("F3", CultureInfo.InvariantCulture);
        void Flush()
        {
            if (csv == null || frames == 0 || windows >= 120) return;
            double seconds = Now - windowAt; if (seconds < .25 || frames < 2) { frames = 0; return; }
            int cumulative = 0, p95 = 0; for (; p95 < histogram.Length - 1; p95++) { cumulative += histogram[p95]; if (cumulative >= frames * .95) break; }
            double cpu = ((process?.TotalProcessorTime.TotalSeconds ?? cpuAt) - cpuAt) / seconds / Math.Max(1, SystemInfo.processorCount) * 100;
            var match = M0b.M0bMatchState.FindFor(M0a.M0aSessionController.Instance?.Netcode);
            string gameClock = match?.Ready == true ? Number(match.Snapshot.MatchElapsed(match.ClockNow)) : "";
            string roundClock = match?.Ready == true ? Number(match.Snapshot.RoundElapsed(match.ClockNow)) : "";
            var row = string.Join(",", DateTime.UtcNow.ToString("O"), screen, Number(seconds), frames, Number(frames / seconds), Number(seconds * 1000 / frames), Number(p95 / 4.0),
                timingCount > 0 ? Number(cpuMs / timingCount) : "", gpuCount > 0 ? Number(gpuMs / gpuCount) : "", Number(cpu), allocated.Valid ? Number((double)bytes / frames) : "", draws.Valid ? Number((double)drawSum / frames) : "",
                Number(fixedFrames / seconds), Screen.width, Screen.height, Application.targetFrameRate, QualitySettings.vSyncCount, Application.isFocused, errors, warnings, gameClock, roundClock);
            csv.WriteLine(row); windows++;
            summary = $"{screen}: {frames / seconds:F1} FPS / frame {seconds * 1000 / frames:F2}ms / p95 {p95 / 4.0:F2}ms\nCPU frame {(timingCount > 0 ? Number(cpuMs / timingCount) : "N/A")}ms | GPU {(gpuCount > 0 ? Number(gpuMs / gpuCount) : "N/A")}ms | F8 stop";
            if (performanceLabel != null) performanceLabel.text = summary;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[M6a PERF] {0}", row);
            frames = 0;
        }
        void OnGUI()
        {
            if (!Measuring || frontend?.Visible == true || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            if (performanceStyle == null) { performanceStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13 }; performanceStyle.normal.textColor = Color.white; }
            var before = GUI.color; GUI.color = Color.white;
            GUI.Label(new Rect(12, Screen.height - 68, Mathf.Min(740, Screen.width - 24), 64), summary, performanceStyle); GUI.color = before;
        }
        // VSync is selected only when it gives approximately the requested FPS (e.g.120/2).
        public static int ChooseVSync(double refresh, int target)
        {
            if (refresh <= 0 || target <= 0) return 0;
            int divisor = (int)Math.Round(refresh / target);
            return divisor >= 1 && divisor <= 4 && Math.Abs(refresh / divisor - target) <= target * .01 ? divisor : 0;
        }
        public void SetCoveredWorld(bool hide)
        {
            if (hide && theme?.SkipCoveredWorld != true) return;
            if (presentationCamera == null)
            {
                presentationCamera = Camera.main; if (presentationCamera == null) return;
                cameraData = presentationCamera.GetUniversalAdditionalCameraData();
                originalMask = presentationCamera.cullingMask; originalHDR = presentationCamera.allowHDR; originalClear = presentationCamera.clearFlags;
                originalDepth = cameraData.requiresDepthOption; originalColor = cameraData.requiresColorOption; originalPost = cameraData.renderPostProcessing;
            }
            if (covered == hide) return; covered = hide;
            // Keep a camera for overlay UI, but do not draw the world/depth/color copies behind an opaque frontend.
            presentationCamera.cullingMask = hide ? 0 : originalMask;
            presentationCamera.allowHDR = hide ? false : originalHDR;
            presentationCamera.clearFlags = hide ? CameraClearFlags.SolidColor : originalClear;
            cameraData.requiresDepthOption = hide ? CameraOverrideOption.Off : originalDepth;
            cameraData.requiresColorOption = hide ? CameraOverrideOption.Off : originalColor;
            cameraData.renderPostProcessing = hide ? false : originalPost;
            if (Measuring) Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[M6a PERF CAMERA] covered={0} mask={1} HDR={2}", covered, presentationCamera.cullingMask, presentationCamera.allowHDR);
        }
        void OnDestroy()
        {
            SetCoveredWorld(false); SetMeasurement(false); performanceLabel?.RemoveFromHierarchy();
            Application.targetFrameRate = previousTarget; QualitySettings.vSyncCount = previousVSync;
            if (!sceneGraphicsManaged) QualitySettings.renderPipeline = previousPipeline;
            if (Instance == this) Instance = null;
        }
    }
}
