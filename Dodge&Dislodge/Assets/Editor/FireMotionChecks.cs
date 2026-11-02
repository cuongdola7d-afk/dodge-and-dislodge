using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DodgeDislodge.M0d;

namespace DodgeDislodge.Editor
{
    // Isolated visual fixture, before network setup. Never changes an authority fire flag.
    public static class FireMotionChecks
    {
        public static void Run(string folder)
        {
            var original = Camera.main;
            var obj = new GameObject("TEST stationary flame only");
            var effect = obj.AddComponent<M0dFireballVisual>();
            var camera = new GameObject("TEST fixed flame camera").AddComponent<Camera>();
            camera.enabled = true; camera.orthographic = true; camera.orthographicSize = .70f;
            camera.cullingMask = 1 << 31; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .045f, .06f);
            camera.transform.position = new Vector3(-.55f, 1, -5);
            camera.transform.LookAt(new Vector3(-.55f, 1, 0));
            var target = RenderTexture.GetTemporary(512, 256, 24);
            var image = new Texture2D(512, 256, TextureFormat.RGB24, false);
            try
            {
                if (original) original.tag = "Untagged";
                camera.tag = "MainCamera";
                var b = new M0dBallSnapshot { Mode = M0dBallMode.Attack, FireActive = true, ShotId = 1, Velocity = Vector3.right * 27 };
                b.Loop.BallRadius = .21f;
                for (int i = 0; i <= 30; i++) effect.Draw(b, new Vector3(-1.5f + i * .05f, 1, 0), i / 60.0, true);
                var sparks = obj.GetComponentInChildren<ParticleSystem>();
                var mesh = obj.GetComponentInChildren<MeshFilter>().sharedMesh;
                Vector3[] heldVertices = null;
                int minChanged = int.MaxValue, totalChanged = 0;
                Color32[] previous = null, frozen = null;
                for (int frame = 0; frame < 37; frame++)
                {
                    effect.Draw(b, new Vector3(0, 1, 0), .5 + frame / 12.0, true);
                    sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    foreach (var t in obj.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
                    Render(camera, target, image);
                    if (frame == 0) heldVertices = mesh.vertices;
                    var pixels = image.GetPixels32();
                    if (previous != null)
                    {
                        int changed = Difference(previous, pixels);
                        minChanged = Math.Min(minChanged, changed); totalChanged += changed;
                    }
                    previous = pixels;
                    if (frame == 0 || frame == 18 || frame == 36)
                        File.WriteAllBytes(Path.Combine(folder, "TEMP_flame_fixed_" + frame + ".png"), image.EncodeToPNG());
                    if (frame == 36) frozen = pixels;
                }
                float vertexDelta = heldVertices.Zip(mesh.vertices, (a, c) => Vector3.Distance(a, c)).Max();
                if (vertexDelta > .00001f) throw new Exception("Fixed-head history geometry changed during shader test: " + vertexDelta);
                if (minChanged < 150) throw new Exception("Stationary flame body did not visibly animate: " + minChanged);
                effect.Draw(b, new Vector3(0, 1, 0), 3.5, true);
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Render(camera, target, image);
                if (Difference(frozen, image.GetPixels32()) != 0) throw new Exception("Paused shader clock changed flame pixels");
                int peak = 0;
                var particles = new ParticleSystem.Particle[12];
                b.ShotId++;
                for (int i = 0; i < 180; i++)
                {
                    var center = new Vector3(i * .45f, 1, 0);
                    effect.Draw(b, center, 4 + i / 60.0, true);
                    int n = sparks.GetParticles(particles); peak = Math.Max(peak, n);
                    for (int j = 0; j < n; j++)
                        if (Vector3.Distance(particles[j].position, center) + particles[j].GetCurrentSize(sparks) * .5f > .42f * 2.7f + .001f)
                            throw new Exception("Bright ember exceeded total tail cap");
                }
                if (peak == 0) throw new Exception("No visible embers in flight");
                b.FireActive = false; effect.Draw(b, Vector3.zero, 8, true);
                if (effect.Visible || effect.ParticleCount != 0) throw new Exception("Off retained VFX");
                b.FireActive = true; b.ShotId++; effect.Draw(b, new Vector3(100, 1, 0), 9, true);
                if (mesh.bounds.size.x > .7f) throw new Exception("New shot retained old trail path");
                string result = "Fixed head and direction, unchanged path geometry, sparks hidden: 36 intervals over3s; minimum changed RGB pixels=" + minChanged + "; mean=" + totalChanged / 36 + ". Paused clock identical pixels. Ember radius-inclusive cap<=1.134m; peak particles=" + peak + ". Off clears and new shot drops history. Visual fixture only, NOT gameplay ignition test.";
                File.WriteAllText(Path.Combine(folder, "fire_motion_results.txt"), result);
                Debug.Log("FIRE_MOTION_PASS " + result);
            }
            finally
            {
                camera.tag = "Untagged"; if (original) original.tag = "MainCamera";
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(camera.gameObject); UnityEngine.Object.DestroyImmediate(obj);
            }
        }

        static int Difference(Color32[] a, Color32[] b)
        {
            int count = 0;
            for (int i = 0; i < a.Length; i++)
                if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 30) count++;
            return count;
        }

        static void Render(Camera camera, RenderTexture target, Texture2D image)
        {
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            var old = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 512, 256), 0, 0); image.Apply();
            RenderTexture.active = old;
        }
    }
}
