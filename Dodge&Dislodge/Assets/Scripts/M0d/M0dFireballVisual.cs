using UnityEngine;

namespace DodgeDislodge.M0d
{
    // Presentation only. The authority snapshot owns ignition and extinction.
    public sealed class M0dFireballVisual : MonoBehaviour
    {
        public float LengthDiameters = 2.7f, WidthDiameters = 1.65f;
        public int ParticleCount => embers ? embers.particleCount : 0;
        public bool Visible => tail && tail.activeSelf;
        const int Steps = 41, MaxEmbers = 12;
        static readonly int FlameTime = Shader.PropertyToID("_FlameTime");
        readonly Vector3[] history = new Vector3[160];
        readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[MaxEmbers];
        int count, serial;
        ulong shot, reset;
        double previous;
        bool baseline;
        Vector3 lastSample;
        GameObject tail;
        Mesh mesh;
        MeshRenderer ribbon;
        MaterialPropertyBlock properties;
        Vector3[] vertices;
        ParticleSystem embers;
        float emitBudget;

        void Ensure()
        {
            if (tail) return;
            tail = new GameObject("Fire animated path ONLY", typeof(MeshFilter), typeof(MeshRenderer));
            tail.layer = 2;
            tail.transform.SetParent(transform, false);
            mesh = new Mesh { name = "Pooled animated flame path" };
            mesh.MarkDynamic();
            vertices = new Vector3[Steps * 2];
            var uv = new Vector2[Steps * 2];
            var indices = new int[(Steps - 1) * 6];
            for (int i = 0; i < Steps; i++)
            {
                uv[i * 2] = new Vector2(i / (float)(Steps - 1), 0);
                uv[i * 2 + 1] = new Vector2(i / (float)(Steps - 1), 1);
                if (i == Steps - 1) continue;
                int a = i * 2, j = i * 6;
                indices[j] = a; indices[j + 1] = a + 2; indices[j + 2] = a + 1;
                indices[j + 3] = a + 1; indices[j + 4] = a + 2; indices[j + 5] = a + 3;
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indices;
            tail.GetComponent<MeshFilter>().sharedMesh = mesh;
            ribbon = tail.GetComponent<MeshRenderer>();
            ribbon.sharedMaterial = Resources.Load<Material>("FireCometLayers");
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
            properties = new MaterialPropertyBlock();
            var o = new GameObject("Fire embers pooled ONLY");
            o.layer = 2;
            o.transform.SetParent(transform, false);
            embers = o.AddComponent<ParticleSystem>();
            var main = embers.main;
            main.playOnAwake = false; main.maxParticles = MaxEmbers;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = embers.emission; emission.enabled = false;
            var shape = embers.shape; shape.enabled = false;
            var col = embers.colorOverLifetime; col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1, .3f, .02f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = gradient;
            var size = embers.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .15f));
            var render = embers.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = Resources.Load<Material>("FireballSoft");
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        Vector3 At(float distance, out Vector3 tangent)
        {
            for (int i = 1; i < count; i++)
            {
                float length = Vector3.Distance(history[i - 1], history[i]);
                if (length > .00001f && distance <= length)
                {
                    tangent = (history[i - 1] - history[i]) / length;
                    return Vector3.Lerp(history[i - 1], history[i], distance / length);
                }
                distance -= length;
            }
            tangent = count > 1 ? (history[count - 2] - history[count - 1]).normalized : Vector3.forward;
            return history[Mathf.Max(0, count - 1)];
        }

        void History(Vector3 center)
        {
            if (count == 0) { history[0] = history[1] = lastSample = center; count = 2; return; }
            if (Vector3.Distance(center, lastSample) > .03f)
            {
                for (int i = Mathf.Min(count, history.Length - 1); i > 1; i--) history[i] = history[i - 1];
                history[1] = lastSample; lastSample = center;
                count = Mathf.Min(history.Length, count + 1);
            }
            history[0] = center;
        }

        void Clear()
        {
            count = 0; emitBudget = 0;
            if (tail) tail.SetActive(false);
            if (embers) { embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); embers.gameObject.SetActive(false); }
        }

        public void Draw(M0dBallSnapshot b, Vector3 center, double clock, bool playing)
        {
            bool active = playing && b.FireActive && (b.Mode == M0dBallMode.Attack || b.Mode == M0dBallMode.Free);
            bool changed = !baseline || shot != b.ShotId || reset != b.ResetGeneration || clock < previous;
            float dt = changed ? 0 : (float)System.Math.Max(0, clock - previous);
            baseline = true; shot = b.ShotId; reset = b.ResetGeneration; previous = clock;
            if (changed) Clear();
            if (!active) { Clear(); return; }
            Ensure(); History(center); tail.SetActive(true); embers.gameObject.SetActive(true);
            float diameter = b.Loop.BallRadius > 0 ? 2 * b.Loop.BallRadius : .42f;
            float available = 0;
            for (int i = 1; i < count; i++) available += Vector3.Distance(history[i - 1], history[i]);
            float limit = diameter * Mathf.Clamp(LengthDiameters, 2, 3);
            float length = Mathf.Min(limit, available), start = Mathf.Min(diameter * .28f, length);
            var camera = Camera.main;
            Vector3 view = camera ? camera.transform.forward : Vector3.forward;
            for (int i = 0; i < Steps; i++)
            {
                var p = At(Mathf.Lerp(start, length, i / (float)(Steps - 1)), out var direction);
                var side = Vector3.Cross(direction, view).normalized;
                if (side.sqrMagnitude < .01f) side = camera ? camera.transform.right : Vector3.right;
                float width = diameter * WidthDiameters * .5f;
                vertices[i * 2] = tail.transform.InverseTransformPoint(p - side * width);
                vertices[i * 2 + 1] = tail.transform.InverseTransformPoint(p + side * width);
            }
            mesh.vertices = vertices; mesh.RecalculateBounds();
            // One coherent field. Use the paused gameplay clock rather than shader _Time.
            properties.SetFloat(FlameTime, (float)clock);
            ribbon.SetPropertyBlock(properties);
            if (dt <= 0) return;
            embers.Simulate(Mathf.Min(.1f, dt), true, false, true);
            emitBudget += Mathf.Min(.1f, dt) * 12;
            while (emitBudget >= 1)
            {
                emitBudget--;
                float a = serial++ * 2.39996f;
                var p = At(length * (.42f + .26f * (.5f + .5f * Mathf.Sin(a))), out var direction);
                var side = Vector3.Cross(direction, view).normalized;
                p += side * diameter * .27f * Mathf.Sin(a);
                var emit = new ParticleSystem.EmitParams
                {
                    position = p, velocity = b.Velocity * .7f + side * Mathf.Cos(a) * .7f,
                    startLifetime = .065f + .035f * (.5f + .5f * Mathf.Sin(a)),
                    startSize = diameter * (.4f + .12f * (.5f + .5f * Mathf.Cos(a))),
                    startColor = new Color(1, .78f, .12f, 1)
                };
                embers.Emit(emit, 1);
            }
            // Bound visible embers, including their radius; no leftover long spark trail.
            int n = embers.GetParticles(particles), kept = 0;
            for (int i = 0; i < n; i++)
                if (Vector3.Distance(particles[i].position, center) + particles[i].GetCurrentSize(embers) * .5f <= limit)
                    particles[kept++] = particles[i];
            embers.SetParticles(particles, kept);
            embers.Pause(true);
        }

        void OnDisable() { baseline = false; Clear(); }
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
