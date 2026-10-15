using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
namespace DodgeDislodge.M6a
{
    public sealed class M6aRenderProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        string path;
        RenderTexture target;
        M6aFrontend ui;
        int step; double captureAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string path = M0a.M0aLocalSettings.Argument(Environment.GetCommandLineArgs(), "-dd-m6a-render", "");
            if (path.Length == 0) return;
            var p = new GameObject("Opt-in M6a actual UI renderer evidence").AddComponent<M6aRenderProbe>();
            p.path = path;
        }
        void Update()
        {
            ui = UnityEngine.Object.FindFirstObjectByType<M6aFrontend>();
            if (ui?.Root == null) return;
            if (target == null)
            {
                target = new RenderTexture(1920, 1080, 24); target.Create();
                ui.GetComponent<UIDocument>().panelSettings.targetTexture = target;
                Directory.CreateDirectory(path);
                captureAt = Time.realtimeSinceStartupAsDouble + .8;
            }
            if (Time.realtimeSinceStartupAsDouble < captureAt) return;
            string name = step == 0 ? "main" : step == 1 ? "main-focus" : step == 2 ? "play" : "character";
            var old = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(path, name + ".png"), texture.EncodeToPNG());
            Destroy(texture); RenderTexture.active = old;
            Debug.Log("[M6a renderer] captured actual UI Toolkit panel " + name + "; no physical GUI input.");
            if (step == 0) ui.B("character").Focus();
            if (step == 1) ui.Show(M6aFrontend.View.Play);
            if (step == 2) ui.Show(M6aFrontend.View.Character);
            step++; captureAt = Time.realtimeSinceStartupAsDouble + .8;
            if (step == 4) Application.Quit(0);
        }
        void OnDestroy() { if (target != null) { target.Release(); Destroy(target); } }
#endif
    }
}
