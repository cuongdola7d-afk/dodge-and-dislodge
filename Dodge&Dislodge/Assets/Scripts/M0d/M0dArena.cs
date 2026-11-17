using System.Collections.Generic;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DodgeDislodge.M0d
{
    // Local presentation survives NGO shutdown; it reads the held M0c snapshot while restoring.
    // The visual has NO NetworkObject/Rigidbody/collider and cannot decide damage.
    [DefaultExecutionOrder(150)]
    public sealed class M0dArena : MonoBehaviour
    {
        M0dFireballVisual fireVisual;

        public static M0dArena Instance { get; private set; }
        public M0dBallSettings Settings;
#if UNITY_EDITOR
        // Validation fixture selects a second real NGO snapshot source; rendering code is shared.
        [System.NonSerialized] public Unity.Netcode.NetworkManager EditorViewManager;
#endif
        private GameObject _ball, _shadow;
        private Renderer[] _ballRenderers,_shadowRenderers;
        public bool BallVisualVisible=>_ball&&_ball.activeInHierarchy&&_ballRenderers!=null&&_ballRenderers.Length>0&&_ballRenderers[0].enabled;
        public GameObject RenderedBall => _ball;
        public bool TryRenderedBall(out Vector3 position){position=_ball?_ball.transform.position:default;return BallVisualVisible;}
        private Material _material, _shadowMaterial;
        private LineRenderer _trail;
        // Lần sửa 015 (presentation only, derived from the replicated ball snapshot): soft height shadow, HIGH landing ring,
        // fading team-coloured trail. Drawn with the unlit vertex-colour transparent shader Resources/ItemPickupMarker.
        public const float TrailLength = 1.3f, TrailHeadWidth = .26f, TrailTailWidth = .03f, TrailHeadAlpha = 1f;
        public const float ShadowGroundScale = 1.35f, ShadowHighScale = .8f, ShadowGroundAlpha = .6f, ShadowHighAlpha = .18f, ShadowFadeHeight = 2f;
        public const float LandingDiameter = 1.1f;
        public static readonly Color LeftTeam = new Color32(30, 111, 224, 255), RightTeam = new Color32(242, 106, 27, 255);
        private GameObject _landing; private Mesh _discMesh, _ringMesh; private Material _fxMaterial; private MaterialPropertyBlock _fade;
        private readonly List<Vector3> _path = new List<Vector3>(); private int _ringTeam = -1;
        private ulong _predictedRevision = ulong.MaxValue; private bool _predicted; private Vector3 _landingPoint;
        public bool LandingVisible => _landing && _landing.activeInHierarchy;
        // Vertex colours reach the unlit shader unconverted. The project renders in Linear space, so authored (sRGB) colours
        // must be linearised first or they wash out (#F26A1B would show as a pale tan close to the floor).
        private static Color Vertex(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        // Lần sửa 016: navy outline (inverted hull, Resources/BallOutline), floor pickup ring with a countdown arc, dead-ball dim.
        public const float OutlineScale = 1.22f; public static readonly Color OutlineColor = new Color32(29, 51, 99, 255);
        public const float PickupRingDiameter = 1.25f, PickupDimAlpha = .22f, DeadBaseTint = .8f, DeadEmission = .35f;
        public static readonly Color NeutralRing = new Color32(255, 246, 226, 255);
        private GameObject _pickupRing, _outline; private Mesh _pickupMesh; private Color[] _pickupColors; private Material _outlineMaterial; private MaterialPropertyBlock _dim;
        private Renderer[] _bodyRenderers;
        public bool PickupRingVisible => _pickupRing && _pickupRing.activeInHierarchy;
        public float PickupRingFraction { get; private set; } public int PickupRingTeam { get; private set; } = -1;
        public bool BallDimmed { get; private set; }
        public Vector3 LandingPoint => _landingPoint;
        private bool _expanded = true, _fast, _controlsArmed;
        private string _room = "";
        private ulong _shot, _generation, _owner = ulong.MaxValue, _epoch = ulong.MaxValue, _revision;
        private readonly List<M0dBallSnapshot> _frames = new List<M0dBallSnapshot>();
        private readonly Dictionary<ulong, double> _pending = new Dictionary<ulong, double>();
        private double _echoMs = -1;
        private Vector2 _scroll;
        public Rect Panel => DodgeDislodge.M2.M2Prototype.Instance!=null?DodgeDislodge.M2.M2Prototype.Instance.Panel:new Rect(Screen.width - 300, 12, 288, _expanded ? 485 : 102);
        public bool MouseOverUi(Vector2 screenPosition)
        {
            if (M0aSessionController.Instance?.MatchUiOwnsOverlay == true)
                return DodgeDislodge.M6b.M6bMatchUi.Instance?.PointerOverUi(screenPosition) == true;
            Vector2 gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return (DodgeDislodge.M4c.M4cPrototype.Instance?.Panel.Contains(gui)??false) || (DodgeDislodge.M4b.M4bPrototype.Instance?.Panel.Contains(gui)??false) || (DodgeDislodge.M4a.M4aMatchLoop.Find(M0aSessionController.Instance?.Netcode)?.Panel.Contains(gui)??false) || (DodgeDislodge.M1.M1Prototype.Instance?.HudRect.Contains(gui)??false) || (DodgeDislodge.M3.M3Prototype.Instance?.Panel.Contains(gui)??false) || Panel.Contains(gui) || (M0aSessionController.Instance?.UiRect.Contains(gui) ?? false);
        }
        private void Awake() {
#if UNITY_EDITOR
            if(EditorViewManager==null)
#endif
                Instance = this;
            if(DodgeDislodge.M1.M1Prototype.Instance!=null)_expanded=false;
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_ball != null) Destroy(_ball);
            if (_shadow != null) Destroy(_shadow);
            if (_trail != null) Destroy(_trail.gameObject);
            if (_material != null) Destroy(_material);
            if (_shadowMaterial != null) Destroy(_shadowMaterial);
            if (_landing != null) Destroy(_landing);
            if (_fxMaterial != null) Destroy(_fxMaterial);
            if (_discMesh != null) Destroy(_discMesh);
            if (_ringMesh != null) Destroy(_ringMesh);
            if (_pickupRing != null) Destroy(_pickupRing);
            if (_pickupMesh != null) Destroy(_pickupMesh);
            if (_outlineMaterial != null) Destroy(_outlineMaterial);
        }
        public void RecordRequest(ulong sequence) { if (_pending.Count > 32) _pending.Clear(); _pending[sequence] = Time.realtimeSinceStartupAsDouble; }
        private bool Snapshot(out M0bMatchSnapshot s, out M0bMatchState match, out M0cRecoveryState recovery)
        {
#if UNITY_EDITOR
            if(EditorViewManager!=null){match=M0bMatchState.FindFor(EditorViewManager);recovery=match?.GetComponent<M0cRecoveryState>();s=match?.Snapshot??default;return match?.Ready==true;}
#endif
            var local = M0aSessionController.Instance;
            match = M0bMatchState.FindFor(local?.Netcode); recovery = match?.GetComponent<M0cRecoveryState>();
            s = local?.Recovery?.LocalStopped == true ? local.Recovery.CachedMatch : match?.Ready == true ? match.Snapshot : local?.Recovery?.CachedMatch ?? default;
            return s.Initialized && local != null && s.RoomId.ToString() == local.Recovery.RoomId;
        }
        private void Update(){if(DodgeDislodge.M2.M2Prototype.Instance==null)RenderAndLegacyInput();}
        // M2 owns input. Render after gameplay updates and before the character's grip pass.
        private void LateUpdate(){if(DodgeDislodge.M2.M2Prototype.Instance!=null)RenderAndLegacyInput();}
        private void RenderAndLegacyInput()
        {
            bool ready = Snapshot(out var s, out var match, out var recovery);
            string room = ready ? s.RoomId.ToString() : "";
            if (_room != room)
            {
                _room = room; _frames.Clear(); _pending.Clear(); _echoMs = -1; _revision = 0;
                _shot = _generation = 0; _epoch = _owner = ulong.MaxValue; _fast = false; _expanded = DodgeDislodge.M1.M1Prototype.Instance == null;
            }
            if (!ready || s.Ball.Mode == M0dBallMode.Absent) { Show(false); _frames.Clear(); }
            else
            {
                EnsureVisual();
                ulong owner = match?.OwnerClientId ?? _owner, epoch = recovery?.Ready == true ? recovery.Snapshot.Epoch : _epoch;
                bool paused = match?.Ready != true || recovery?.GameplayPaused != false || s.GameplayPaused || s.Phase==M0bPhase.MatchEnd || M0aSessionController.Instance.Recovery.IsRecovering || M0aSessionController.Instance.Recovery.LocalStopped;
                if (_shot != s.Ball.ShotId || _generation != s.Ball.ResetGeneration || _owner != owner || _epoch != epoch || paused)
                { _frames.Clear(); _trail.positionCount = 0; _path.Clear(); _predictedRevision = ulong.MaxValue;
                    if (_owner != owner || _epoch != epoch) { _pending.Clear(); _echoMs = -1; } }
                _shot = s.Ball.ShotId; _generation = s.Ball.ResetGeneration; _owner = owner; _epoch = epoch;
                if (_revision != s.Revision)
                {
                    _revision = s.Revision;
                    _frames.Add(s.Ball);
                    if (_frames.Count > 32) _frames.RemoveAt(0);
                    int slot = s.FindSlot(M0aSessionController.Instance.PlayerId);
                    ulong seq = slot == 0 ? s.Ball.LeftSequence : s.Ball.RightSequence;
                    if (_pending.TryGetValue(seq, out double sent))
                    {
                        _echoMs = (Time.realtimeSinceStartupAsDouble - sent) * 1000; _pending.Remove(seq);
                        Debug.Log($"[M0d] snapshot echo shot={s.Ball.ShotId} sequence={seq} latencyMs={_echoMs:F1}");
                    }
                }
                Vector3 display = s.Ball.Position;
                if(s.Ball.Mode==M0dBallMode.Held&&Settings.UseCharacterGrip&&match?.NetworkManager?.SpawnManager!=null){
                    foreach(var obj in match.NetworkManager.SpawnManager.SpawnedObjects.Values){
                        var movement=obj.GetComponent<DodgeDislodge.M1.M1Movement>();
                        if(!movement||!movement.Snapshot.AuthenticationId.Equals(s.Ball.Loop.HolderId))continue;
                        var pose=movement.PresentationSnapshot;pose.Feet=movement.PresentationFeet;
                        display=DodgeDislodge.M2.M2BallRules.HeldPosition(pose,s.Ball.Loop.HolderSlot,s.Ball.Loop,Settings.Radius,Settings);break;
                    }
                }
                if (!paused && s.Ball.Mode!=M0dBallMode.Held && match != null && _frames.Count > 1)
                {
                    double at = s.MatchElapsed(match.ClockNow) - Settings.InterpolationSeconds;
                    for (int i = 0; i < _frames.Count - 1; i++)
                    {
                        var a = _frames[i]; var b = _frames[i + 1];
                        if (at < a.SimulatedSeconds) { display = a.Position; break; }
                        if (at <= b.SimulatedSeconds)
                        {
                            float t = (float)((at - a.SimulatedSeconds) / System.Math.Max(0.00001, b.SimulatedSeconds - a.SimulatedSeconds));
                            display = Vector3.Lerp(a.Position, b.Position, t); break;
                        }
                    }
                }
                _ball.transform.position = display;
                DrawShadow(display);
                DrawTrail(s.Ball, display, paused);
                DrawLanding(s, paused);
                DrawPickupRing(s, display, paused, match ? s.MatchElapsed(System.Math.Min(match.ClockNow, match.GetComponent<M0cRecoveryState>()?.PredictedPauseAt ?? double.PositiveInfinity)) : s.MatchSeconds);
                DimDeadBall(s.Ball);
                Show(true);
                // Derived from this peer's current snapshot and matching body every
                // frame. Free/flying balls are never suppressed or restored from cache.
                if(!fireVisual)fireVisual=gameObject.AddComponent<M0dFireballVisual>();fireVisual.Draw(s.Ball,display,match?s.MatchElapsed(System.Math.Min(match.ClockNow,match.GetComponent<M0cRecoveryState>()?.PredictedPauseAt??double.PositiveInfinity)):s.MatchSeconds,match?.Ready==true&&s.Phase==M0bPhase.Playing);
                bool healHidden=false;
                if(s.Ball.Mode==M0dBallMode.Held&&match?.NetworkManager?.SpawnManager!=null){
                    int holder=s.Ball.Loop.HolderSlot;
                    foreach(var obj in match.NetworkManager.SpawnManager.SpawnedObjects.Values){
                        var movement=obj.GetComponent<DodgeDislodge.M1.M1Movement>();
                        if(!movement||!movement.Snapshot.AuthenticationId.Equals(s.Ball.Loop.HolderId)||holder<0||holder>1)continue;
                        var motion=movement.PresentationSnapshot;var utility=s.Utilities.Peer(holder);
                        bool sameBody=motion.Enabled&&s.Slot(holder).Present&&(!s.Bodies.Enabled||s.Bodies.Body(holder).Generation==motion.BodyGeneration&&s.Bodies.Body(holder).Phase==DodgeDislodge.M3.M3Phase.Playing);
                        var visual=obj.GetComponent<DodgeDislodge.M1.M1CharacterVisual>();
                        healHidden=sameBody&&s.Phase==M0bPhase.Playing&&((s.Utilities.Enabled&&utility.Healing&&utility.HealBody==motion.BodyGeneration&&utility.Item(utility.HealCell).Id==utility.HealItem)||(s.Utilities.Enabled&&utility.GlueAiming&&utility.GlueBody==motion.BodyGeneration&&utility.Item(utility.GlueCell).Id==utility.GlueItem)||(visual&&(visual.HidesHeldBallForHeal(s,motion.BodyGeneration)||visual.HidesHeldBallForGlue(s,motion.BodyGeneration))));
                        break;
                    }
                }
                foreach(var renderer in _ballRenderers)renderer.enabled=!healHidden;
                foreach(var renderer in _shadowRenderers)renderer.enabled=!healHidden;
                if(healHidden&&_landing.activeSelf)_landing.SetActive(false);
                if(healHidden&&_pickupRing.activeSelf)_pickupRing.SetActive(false);
                _pickupRing.layer=_shadow.layer;
                _landing.layer=_shadow.layer;
            }
            if(DodgeDislodge.M2.M2Prototype.Instance!=null)return;
#if UNITY_EDITOR
            if(EditorViewManager!=null)return;
#endif
            var local = M0aSessionController.Instance;
            var engine = match?.GetComponent<M0dBallState>();
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard?.vKey.wasPressedThisFrame == true && local != null && !local.InputBlocked) _fast = !_fast;
            if (engine?.Playable != true || local?.CanControl != true || local.InputBlocked || !Application.isFocused) { _controlsArmed=false; return; }
            bool wasArmed=_controlsArmed;_controlsArmed=true;
            if(DodgeDislodge.M1.M1Prototype.Instance!=null && !wasArmed)return;
            if (keyboard?.rKey.wasPressedThisFrame == true) engine.RequestReset();
            if (mouse == null || MouseOverUi(mouse.position.ReadValue())) return;
            bool low = mouse.leftButton.wasPressedThisFrame, high = mouse.rightButton.wasPressedThisFrame;
            if (!low && !high) return;
            var ray = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector3 origin = default;
            bool found = false;
            foreach (var obj in local.Netcode.SpawnManager.SpawnedObjects.Values)
                if (obj.IsPlayerObject && obj.OwnerClientId == local.Netcode.LocalClientId && obj.TryGetComponent<M0aCapsule>(out var capsule)
                    && capsule.AuthenticationId == local.PlayerId) { origin = obj.transform.position; found = true; break; }
            if (!found) return;
            Vector3 direction = ray.GetPoint(distance) - origin; direction.y = 0;
            if(DodgeDislodge.M1.M1Prototype.Instance!=null)
            {if(!DodgeDislodge.M1.M1Prototype.TryAim(origin,out direction))return;}
            if (direction.sqrMagnitude > 0.001f) engine.RequestFire(direction.normalized, high ? M0dShotKind.High : M0dShotKind.Low, _fast);
        }
        private void Show(bool show) { if(!show&&fireVisual)fireVisual.Draw(default,Vector3.zero,0,false); if (_ball != null) _ball.SetActive(show); if (_shadow != null) _shadow.SetActive(show); if(_trail!=null)_trail.gameObject.SetActive(show); if(!show&&_landing!=null)_landing.SetActive(false); if(!show&&_pickupRing!=null)_pickupRing.SetActive(false); }
        // Pickup ring under a ball resting/rolling on the floor (Free, Grounded). With a PICKUP window: the colour of the side
        // that may pick it up (Loop.ReceiverSlot, as the HUD pill) and an arc that empties with the window's remaining time.
        // Without a window (anyone may pick it up): a full ivory ring.
        private void DrawPickupRing(M0bMatchSnapshot s, Vector3 display, bool paused, double game)
        {
            var b = s.Ball; var l = b.Loop;
            bool show = !paused && s.Phase == M0bPhase.Playing && b.Mode == M0dBallMode.Free && b.Grounded;
            if (_pickupRing.activeSelf != show) _pickupRing.SetActive(show);
            if (!show) { PickupRingTeam = -1; return; }
            bool window = l.Enabled && l.PickupWindowStarted && (l.ReceiverSlot == 0 || l.ReceiverSlot == 1);
            float fraction = window ? Mathf.Clamp01((float)(l.PickupRemaining(game) / Mathf.Max(.01f, l.PickupSeconds))) : 1;
            int team = window ? l.ReceiverSlot : 2;
            if (team != PickupRingTeam || Mathf.Abs(fraction - PickupRingFraction) > .002f) { PickupRingTeam = team; PickupRingFraction = fraction; PickupColors(team == 0 ? LeftTeam : team == 1 ? RightTeam : NeutralRing, fraction); }
            _pickupRing.transform.position = new Vector3(display.x, 0.02f, display.z);
            _pickupRing.transform.localScale = Vector3.one * PickupRingDiameter;
        }
        // Outer band (radius .39-.5): countdown, clockwise from the far side of the court; inner band (.29-.35): always on.
        private const int PickupSegments = 72;
        private static readonly float[] PickupRadii = { .29f, .35f, .39f, .5f };
        private static Mesh PickupMesh()
        {
            var v = new Vector3[(PickupSegments + 1) * 4]; var tri = new List<int>();
            for (int i = 0; i <= PickupSegments; i++)
            {
                float a = i * Mathf.PI * 2 / PickupSegments;
                for (int r = 0; r < 4; r++) v[i * 4 + r] = new Vector3(Mathf.Sin(a) * PickupRadii[r], 0, Mathf.Cos(a) * PickupRadii[r]);
                if (i == PickupSegments) continue;
                foreach (int band in new[] { 0, 2 }) { int p = i * 4 + band, q = (i + 1) * 4 + band; tri.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 }); }
            }
            var mesh = new Mesh { name = "Ball pickup ring", vertices = v, colors = new Color[v.Length], triangles = tri.ToArray(), hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic(); mesh.RecalculateBounds(); return mesh;
        }
        private void PickupColors(Color c, float fraction)
        {
            _pickupColors ??= new Color[(PickupSegments + 1) * 4]; c = Vertex(c);
            for (int i = 0; i <= PickupSegments; i++)
            {
                bool lit = (i + .5f) / PickupSegments <= fraction || fraction >= .999f;
                var outer = new Color(c.r, c.g, c.b, lit ? 1 : PickupDimAlpha); var inner = new Color(c.r, c.g, c.b, .9f);
                _pickupColors[i * 4] = _pickupColors[i * 4 + 1] = inner; _pickupColors[i * 4 + 2] = _pickupColors[i * 4 + 3] = outer;
            }
            _pickupMesh.colors = _pickupColors;
        }
        // A ball that can no longer hurt anyone (Free, CanDamage false) is drawn a little duller: base x DeadBaseTint and less
        // emission. Per-renderer property block; the shared material is never written.
        private void DimDeadBall(M0dBallSnapshot b)
        {
            bool dim = b.Mode == M0dBallMode.Free && !b.CanDamage;
            if (dim == BallDimmed && _dimApplied) return;
            BallDimmed = dim; _dimApplied = true;
            foreach (var r in _bodyRenderers)
            {
                if (!r) continue;
                if (!dim) { r.SetPropertyBlock(null); continue; }
                var m = r.sharedMaterial; _dim.Clear();
                if (m && m.HasProperty("_BaseColor")) _dim.SetColor("_BaseColor", m.GetColor("_BaseColor") * DeadBaseTint);
                if (m && m.HasProperty("_EmissionColor")) _dim.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * DeadEmission);
                r.SetPropertyBlock(_dim);
            }
        }
        private bool _dimApplied;
        // Soft contact shadow: large and dark at the floor, smaller and fainter as the ball rises (ShadowFadeHeight m).
        private void DrawShadow(Vector3 display)
        {
            float k = Mathf.Clamp01((display.y - Settings.Radius) / ShadowFadeHeight);
            _shadow.transform.position = new Vector3(display.x, 0.012f, display.z);
            _shadow.transform.localScale = Vector3.one * (Settings.Diameter * Mathf.Lerp(ShadowGroundScale, ShadowHighScale, k));
            _fade.SetFloat("_Fade", Mathf.Lerp(ShadowGroundAlpha, ShadowHighAlpha, k)); _shadowRenderers[0].SetPropertyBlock(_fade);
        }
        // Trail along the displayed path, TrailLength metres, thick head to thin tail, fading out; colour of the thrower's team
        // (slot 0 blue, slot 1 orange, the same on both machines). None while held, before a throw, paused or on fire.
        private void DrawTrail(M0dBallSnapshot b, Vector3 display, bool paused)
        {
            // Lần sửa 016: only a ball that can still hurt (Attack, CanDamage) has a trail; a dead ball has none.
            bool show = !paused && !b.FireActive && b.Mode == M0dBallMode.Attack && b.CanDamage && b.Kind != M0dShotKind.None
                && (b.ThrowerSlot == 0 || b.ThrowerSlot == 1) && b.Velocity.sqrMagnitude > .09f;
            if (!show) { _path.Clear(); _trail.positionCount = 0; return; }
            if (_path.Count == 0 || (_path[_path.Count - 1] - display).sqrMagnitude > 1e-6f) _path.Add(display);
            float length = 0; int first = _path.Count - 1;
            for (int i = _path.Count - 1; i > 0 && length < TrailLength; i--) { length += Vector3.Distance(_path[i], _path[i - 1]); first = i - 1; }
            if (first > 0) _path.RemoveRange(0, first);
            if (_path.Count < 2) { _trail.positionCount = 0; return; }
            _trail.positionCount = _path.Count;
            for (int i = 0; i < _path.Count; i++) _trail.SetPosition(i, _path[_path.Count - 1 - i]);
            var team = b.ThrowerSlot == 0 ? LeftTeam : RightTeam;
            var gradient = _trail.colorGradient;
            var vertexTeam = Vertex(team);
            gradient.SetKeys(new[] { new GradientColorKey(vertexTeam, 0), new GradientColorKey(vertexTeam, 1) },
                new[] { new GradientAlphaKey(TrailHeadAlpha, 0), new GradientAlphaKey(TrailHeadAlpha * .7f, .4f), new GradientAlphaKey(0, 1) });
            _trail.colorGradient = gradient;
        }
        // HIGH landing ring: after the first wall contact, while falling and not yet on the floor. The point comes from
        // M0dBallRules.PredictFloorContact (the authority Step on a copy, no players), recomputed once per snapshot revision.
        private void DrawLanding(M0bMatchSnapshot s, bool paused)
        {
            var b = s.Ball;
            bool falling = !paused && b.Mode == M0dBallMode.Attack && b.Kind == M0dShotKind.High && b.WallBounces > 0 && !b.HasTouchedFloor && !b.Grounded;
            if (falling && _predictedRevision != s.Revision) { _predictedRevision = s.Revision; _predicted = M0dBallRules.PredictFloorContact(s, Settings, out _landingPoint); }
            bool show = falling && _predicted;
            if (_landing.activeSelf != show) _landing.SetActive(show);
            if (!show) return;
            int team = b.ThrowerSlot == 1 ? 1 : 0;
            if (_ringTeam != team) { _ringTeam = team; _ringMesh.colors = RingColors(team == 0 ? LeftTeam : RightTeam); }
            _landing.transform.position = new Vector3(_landingPoint.x, 0.016f, _landingPoint.z);
            _landing.transform.localScale = Vector3.one * LandingDiameter;
        }
        // Unit disc (diameter 1): dark centre fading to transparent at the rim.
        private static Mesh DiscMesh()
        {
            const int segments = 40; float[] radii = { 0, .2f, .36f, .5f }; float[] alpha = { 1, .85f, .45f, 0 };
            var v = new Vector3[1 + segments * (radii.Length - 1)]; var c = new Color[v.Length]; var tri = new List<int>();
            var shade = Vertex(new Color(.05f, .035f, .03f, 1)); v[0] = Vector3.zero; c[0] = shade;
            for (int r = 1; r < radii.Length; r++) for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments; int n = 1 + (r - 1) * segments + i;
                v[n] = new Vector3(Mathf.Cos(a) * radii[r], 0, Mathf.Sin(a) * radii[r]); c[n] = new Color(shade.r, shade.g, shade.b, alpha[r]);
                int next = 1 + (r - 1) * segments + (i + 1) % segments;
                if (r == 1) tri.AddRange(new[] { 0, next, n });
                else { int p = n - segments, pn = next - segments; tri.AddRange(new[] { p, pn, n, n, pn, next }); }
            }
            var mesh = new Mesh { name = "Ball soft shadow disc", vertices = v, colors = c, triangles = tri.ToArray(), hideFlags = HideFlags.DontSave };
            mesh.RecalculateBounds(); return mesh;
        }
        // Unit landing ring (diameter 1): soft outer edge, solid band, faint inner fill.
        private static readonly float[] RingRadii = { 0, .3f, .35f, .47f, .5f }, RingAlpha = { .28f, .28f, 1f, 1f, 0 };
        private static Color[] RingColors(Color team)
        {
            const int segments = 48; var c = new Color[1 + segments * (RingRadii.Length - 1)]; team = Vertex(team);
            c[0] = new Color(team.r, team.g, team.b, RingAlpha[0]);
            for (int r = 1; r < RingRadii.Length; r++) for (int i = 0; i < segments; i++) c[1 + (r - 1) * segments + i] = new Color(team.r, team.g, team.b, RingAlpha[r]);
            return c;
        }
        private static Mesh RingMesh()
        {
            const int segments = 48; var v = new Vector3[1 + segments * (RingRadii.Length - 1)]; var tri = new List<int>();
            for (int r = 1; r < RingRadii.Length; r++) for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments; int n = 1 + (r - 1) * segments + i;
                v[n] = new Vector3(Mathf.Cos(a) * RingRadii[r], 0, Mathf.Sin(a) * RingRadii[r]);
                int next = 1 + (r - 1) * segments + (i + 1) % segments;
                if (r == 1) tri.AddRange(new[] { 0, next, n });
                else { int p = n - segments, pn = next - segments; tri.AddRange(new[] { p, pn, n, n, pn, next }); }
            }
            var mesh = new Mesh { name = "HIGH landing ring", vertices = v, colors = RingColors(LeftTeam), triangles = tri.ToArray(), hideFlags = HideFlags.DontSave };
            mesh.RecalculateBounds(); return mesh;
        }
        private GameObject FxObject(string name, Mesh mesh, int order)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.layer = gameObject.layer;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = _fxMaterial; r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
        private void EnsureVisual()
        {
            if (_ball != null) return;
            _material = new Material(Settings.BallMaterial);
            if(Settings.BallVisualPrefab!=null)_ball=Instantiate(Settings.BallVisualPrefab);
            else{
                _ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var ballCollider=_ball.GetComponent<Collider>();ballCollider.enabled=false;Destroy(ballCollider);
                _ball.GetComponent<Renderer>().sharedMaterial=_material;
            }
            _ballRenderers=_ball.GetComponentsInChildren<Renderer>(true);
            if(Settings.BallVisualMaterialOverride!=null)foreach(var r in _ballRenderers){var list=r.sharedMaterials;for(int i=0;i<list.Length;i++)list[i]=Settings.BallVisualMaterialOverride;r.sharedMaterials=list;}
            _bodyRenderers=_ballRenderers;_dim=new MaterialPropertyBlock();
            // Navy outline: back faces of a copy of the ball mesh, OutlineScale larger, flat unlit colour.
            var outlineShader=Resources.Load<Shader>("BallOutline");var bodyFilter=_ball.GetComponentInChildren<MeshFilter>();
            if(outlineShader&&bodyFilter&&bodyFilter.sharedMesh){
                _outlineMaterial=new Material(outlineShader){name="Ball outline (BallOutline)",hideFlags=HideFlags.DontSave};_outlineMaterial.SetColor("_Color",OutlineColor);
                _outline=new GameObject("M0d ball outline",typeof(MeshFilter),typeof(MeshRenderer));_outline.layer=_ball.layer;
                _outline.transform.SetParent(bodyFilter.transform,false);_outline.transform.localScale=Vector3.one*OutlineScale;
                _outline.GetComponent<MeshFilter>().sharedMesh=bodyFilter.sharedMesh;var or=_outline.GetComponent<MeshRenderer>();or.sharedMaterial=_outlineMaterial;
                or.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;or.receiveShadows=false;or.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;or.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
                _ballRenderers=_ball.GetComponentsInChildren<Renderer>(true);
            }else Debug.LogError("[M0d] Resources/BallOutline shader or ball mesh missing; ball drawn without outline");
            _ball.name = "M0d ball - LOCAL SNAPSHOT VISUAL";
            _ball.layer=gameObject.layer;
            _ball.transform.localScale = Vector3.one * Settings.Diameter;
            // Lần sửa 015: unlit transparent vertex-colour effects (no lighting, no shadows, ZWrite off).
            var fxShader = Resources.Load<Shader>("ItemPickupMarker");
            _fxMaterial = fxShader ? new Material(fxShader) { name = "Ball effects (ItemPickupMarker)", hideFlags = HideFlags.DontSave } : new Material(Settings.ShadowMaterial);
            if(!fxShader)Debug.LogError("[M0d] Resources/ItemPickupMarker shader missing; ball effects fall back to the opaque shadow material");
            _fade = new MaterialPropertyBlock();
            _trail = new GameObject("M0d shot trail - presentation only").AddComponent<LineRenderer>(); _trail.sharedMaterial = _fxMaterial;
            _trail.gameObject.layer=gameObject.layer; _trail.useWorldSpace = true; _trail.positionCount = 0;
            _trail.widthCurve = AnimationCurve.Linear(0, TrailHeadWidth, 1, TrailTailWidth); _trail.numCapVertices = 4; _trail.numCornerVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _trail.receiveShadows = false; _trail.textureMode = LineTextureMode.Stretch;
            _discMesh = DiscMesh(); _ringMesh = RingMesh();
            _shadow = FxObject("M0d ball soft shadow", _discMesh, 0);
            _shadowRenderers=_shadow.GetComponentsInChildren<Renderer>(true);
            _landing = FxObject("M0d HIGH landing ring", _ringMesh, 1); _landing.SetActive(false);
            _pickupMesh = PickupMesh(); _pickupRing = FxObject("M0d ball pickup ring", _pickupMesh, 2); _pickupRing.SetActive(false);
        }
        private void OnGUI()
        {
            if (DodgeDislodge.M0a.M0aSessionController.Instance?.HidePrototypeUi == true) return;
            if(DodgeDislodge.M2.M2Prototype.Instance!=null)return;
            Snapshot(out var s, out var match, out var recovery);
            GUILayout.BeginArea(Panel, GUI.skin.box);
            if (GUILayout.Button(_expanded ? "M0d TEST PANEL [-]" : "M0d TEST PANEL [+]")) _expanded = !_expanded;
            GUILayout.Label($"HP {s.Left.Hp}/{s.Right.Hp} | {s.Phase} | {(match?.CanWrite == true ? "AUTHORITY" : "REPLICA")}");
            GUILayout.Label($"Shot {s.Ball.ShotId} | hits {s.Ball.HitCount} | {s.Ball.Mode}");
            if (_expanded)
            {
                _scroll = GUILayout.BeginScrollView(_scroll);
                GUILayout.Label("EXPERIMENT ONLY / no complete match rules");
                GUILayout.Label("WASD move; left click LOW, right click HIGH. Aim at floor under target.");
                GUILayout.Label($"V: local speed choice {(_fast ? Settings.FastSpeed : Settings.SlowSpeed)} m/s; R: request ball reset");
                if (GUILayout.Button("Toggle LOCAL speed 12 / 22")) _fast = !_fast;
                GUI.enabled = match?.GetComponent<M0dBallState>()?.Playable == true;
                if (GUILayout.Button("TEST: reset ball (keep HP)")) match.GetComponent<M0dBallState>().RequestReset();
                GUI.enabled = match?.CanWrite == true && recovery?.GameplayPaused == false && recovery.Finished == false;
                if (GUILayout.Button("TEST: set Playing (authority only)")) match.TryDebug(M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing);
                if (GUILayout.Button("TEST: restore BOTH HP to 3 (authority)"))
                { match.TryDebug(M0bDebugOperation.Hp, 0, 3); match.TryDebug(M0bDebugOperation.Hp, 1, 3); }
                GUI.enabled = true;
                GUILayout.Label($"Writer: {s.WriterAuthenticationId}\nRevision {s.Revision}, owner {match?.OwnerClientId}");
                GUILayout.Label($"Slots: 0={s.Left.AuthenticationId}\n1={s.Right.AuthenticationId}");
                if (s.Ball.Mode != M0dBallMode.Absent)
                    GUILayout.Label($"FIRED: {s.Ball.Kind} / {s.Ball.LaunchSpeed} m/s\nThrower slot {s.Ball.ThrowerSlot} / damage {s.Ball.CanDamage}\nSpeed {s.Ball.Velocity.magnitude:F3} m/s / cutoff {s.Ball.DamageCutoffSpeed:F3}\nFloor touched {s.Ball.HasTouchedFloor} / grounded {s.Ball.Grounded} / wall bounces {s.Ball.WallBounces}\npos {s.Ball.Position:F2} / vel {s.Ball.Velocity:F2}");
                double now = match?.Ready == true ? System.Math.Min(match.ClockNow, recovery?.PredictedPauseAt ?? double.PositiveInfinity) : 0;
                GUILayout.Label($"Game clock {s.MatchElapsed(now):F2}s / ball cursor {s.Ball.SimulatedSeconds:F2}s");
                GUILayout.Label(recovery?.GameplayPaused != false ? "GAMEPLAY FROZEN / open Room panel for recovery" : "Gameplay running");
                GUILayout.Label($"Last request -> snapshot: {(_echoMs < 0 ? "n/a" : _echoMs.ToString("F1") + " ms")}\nReplica interpolation: {Settings.InterpolationSeconds * 1000:F0} ms (no extrapolation)");
                GUILayout.Label("Hit/HP comes from authority. Visual delay is separate. No lag compensation.");
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }
    }
}
