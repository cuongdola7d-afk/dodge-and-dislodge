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
                { _frames.Clear(); _trail.positionCount = 0;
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
                _shadow.transform.position = new Vector3(display.x, 0.045f, display.z);
                Color color = s.Ball.Mode==M0dBallMode.Held || s.Ball.Kind==M0dShotKind.None ? Color.white : s.Ball.Kind == M0dShotKind.Low ? Color.yellow : Color.magenta;
                _material.color = color; _trail.startColor = color; _trail.endColor = new Color(color.r, color.g, color.b, 0);
                _trail.positionCount = paused || s.Ball.FireActive || s.Ball.Mode==M0dBallMode.Held ? 0 : 2;
                if (!paused && !s.Ball.FireActive && s.Ball.Mode!=M0dBallMode.Held) { _trail.SetPosition(0, display); _trail.SetPosition(1, display - s.Ball.Velocity.normalized * (s.Ball.Kind == M0dShotKind.High ? 0.6f : 0.25f)); }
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
        private void Show(bool show) { if(!show&&fireVisual)fireVisual.Draw(default,Vector3.zero,0,false); if (_ball != null) _ball.SetActive(show); if (_shadow != null) _shadow.SetActive(show); if(_trail!=null)_trail.gameObject.SetActive(show); }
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
            _ball.name = "M0d ball - LOCAL SNAPSHOT VISUAL";
            _ball.layer=gameObject.layer;
            _ball.transform.localScale = Vector3.one * Settings.Diameter;
            // Keep the existing trail and its LOW/HIGH tint separate from the rubber asset.
            // The prefab's shared material is never written by snapshot colour updates.
            _trail = new GameObject("M0d existing shot trail - presentation only").AddComponent<LineRenderer>(); _trail.sharedMaterial = _material;
            _trail.gameObject.layer=gameObject.layer;
            _trail.transform.localScale=_ball.transform.localScale; // retain the old attached trail's transform scale
            _trail.startWidth = 0.07f; _trail.endWidth = 0.015f; _trail.useWorldSpace = true;
            _shadowMaterial = new Material(Settings.ShadowMaterial); _shadowMaterial.color = new Color(0.03f, 0.03f, 0.03f);
            _shadow = GameObject.CreatePrimitive(PrimitiveType.Sphere); _shadow.name = "M0d height reference";
            _shadow.layer=gameObject.layer;
            var shadowCollider=_shadow.GetComponent<Collider>();shadowCollider.enabled=false;Destroy(shadowCollider); _shadow.transform.localScale = new Vector3(0.38f, 0.01f, 0.38f);
            _shadow.GetComponent<Renderer>().sharedMaterial = _shadowMaterial;
            _shadowRenderers=_shadow.GetComponentsInChildren<Renderer>(true);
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
