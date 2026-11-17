using System;
using DodgeDislodge.M0b;
using Unity.Collections;
using UnityEngine;

namespace DodgeDislodge.M0d
{
    public struct M0dTargetPose
    {
        public bool Present;
        public Vector3 Before, After;
        public bool HasGeometry;
        public float Radius, Height;
    }
    public static class M0dBallRules
    {
        public static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        public static bool CanAct(M0bMatchSnapshot m, bool authority, bool paused, string room, int slot)
            => authority && m.Initialized && m.RoomId.ToString() == room && !paused && !m.GameplayPaused
                && m.Phase == M0bPhase.Playing && slot >= 0 && slot < 2
                && m.Slot(slot).AuthenticationId.Length != 0 && m.Slot(slot).Hp > 0 && DodgeDislodge.M3.M3Rules.Allows(m,slot);
        public static bool RequestCurrent(M0dBallSnapshot b, ulong shot, ulong generation, int slot, ulong client, ulong sequence)
        {
            if (slot < 0 || slot > 1 || shot != b.ShotId || generation != b.ResetGeneration || sequence == 0) return false;
            ulong seen = slot == 0 ? b.LeftSequence : b.RightSequence;
            ulong owner = slot == 0 ? b.LeftClient : b.RightClient;
            return sequence > seen || owner != client;
        }
        public static void Remember(ref M0dBallSnapshot b, int slot, ulong client, ulong sequence)
        {
            if (slot == 0) { b.LeftClient = client; b.LeftSequence = sequence; }
            else { b.RightClient = client; b.RightSequence = sequence; }
        }
        // Shared with the local aim ribbon. Direction is the accepted horizontal aim.
        public static void UpdateFireRest(ref M0dBallSnapshot b,M0dBallSettings settings){
            if(!b.FireActive)return;
            if(b.Velocity.sqrMagnitude<=1e-12f){b.FireActive=false;return;}
            if(b.Grounded&&b.Velocity.magnitude<=settings.FireStopSpeed){if(b.FireStillSince<=0)b.FireStillSince=b.SimulatedSeconds;if(b.SimulatedSeconds-b.FireStillSince>=settings.FireStopSeconds)b.FireActive=false;}else b.FireStillSince=0;
        }
        public static Vector3 LaunchPosition(M0dBallSettings settings, Vector3 origin, Vector3 direction, M0dShotKind kind, float crouchProgress = 0)
        {
            float p = Mathf.Clamp01(crouchProgress);
            float high = Mathf.Max(settings.Radius + .01f, settings.HighHeight - settings.HighCrouchDrop * p * p * (3 - 2 * p));
            origin.y = kind == M0dShotKind.Low ? settings.LowHeight : high;
            var position = origin + direction * (settings.CapsuleRadius + settings.Radius + 0.02f);
            position.x = Mathf.Clamp(position.x, -settings.CourtHalfWidth + settings.Radius, settings.CourtHalfWidth - settings.Radius);
            position.z = Mathf.Clamp(position.z, -settings.CourtHalfDepth + settings.Radius, settings.CourtHalfDepth - settings.Radius);
            return position;
        }
        public static bool Fire(ref M0bMatchSnapshot m, M0dBallSettings settings, int slot, Vector3 origin, Vector3 direction,
            M0dShotKind kind, bool fast, ulong client, ulong sequence, ulong shot, ulong generation, double activeSeconds, float crouchProgress = 0)
        {
            var b = m.Ball;
            if (b.Mode != M0dBallMode.Absent || !RequestCurrent(b, shot, generation, slot, client, sequence)
                || !float.IsFinite(crouchProgress) || crouchProgress < 0 || crouchProgress > 1
                || !Finite(origin) || !Finite(direction) || Mathf.Abs(direction.y) > 0.001f
                || direction.sqrMagnitude < 0.99f || direction.sqrMagnitude > 1.01f
                || (kind != M0dShotKind.Low && kind != M0dShotKind.High)) return false;
            Remember(ref b, slot, client, sequence);
            b.ShotId++; b.Mode = M0dBallMode.Attack; b.Kind = kind;
            b.ThrowerSlot = slot; b.ThrowerId = m.Slot(slot).AuthenticationId;
            b.CanDamage = true; b.LastHitSlot = -1;
            b.HasTouchedFloor = b.Grounded = false; b.WallBounces = 0;
            b.DamageCutoffSpeed = settings.DamageCutoffSpeed; b.PostFloorDrag = settings.FloorDrag;
            b.Gravity = settings.Gravity; b.FloorRestitution = settings.Restitution; b.WallRestitution = settings.WallRestitution;
            // Accepted aim already has near-zero Y. Remove tolerance-sized vertical drift
            // for HIGH; its launch height is captured in Position, independent of the thrower.
            if (kind == M0dShotKind.High) direction = new Vector3(direction.x, 0, direction.z).normalized;
            b.Position = LaunchPosition(settings, origin, direction, kind, crouchProgress);
            b.GloveApplied=false;b.ShotSpeedMultiplier=1;b.AppliedChargeSeconds=0;
            b.LaunchSpeed = fast ? settings.FastSpeed : settings.SlowSpeed;
            b.Velocity = direction * b.LaunchSpeed;b.FireActive=b.Velocity.magnitude>=settings.FireLaunchSpeed;b.FireStillSince=0; b.SimulatedSeconds = activeSeconds;
            m.Ball = b; return true;
        }
        public static bool Reset(ref M0bMatchSnapshot m, int slot, ulong client, ulong sequence, ulong shot, ulong generation)
        {
            var b = m.Ball;
            if (!RequestCurrent(b, shot, generation, slot, client, sequence)) return false;
            Remember(ref b, slot, client, sequence);
            b.ResetGeneration++; b.Mode = M0dBallMode.Absent; b.FireActive=false;b.CanDamage = false; b.Position = b.Velocity = default;
            b.HasTouchedFloor = b.Grounded = false; b.WallBounces = 0;
            m.Ball = b; return true;
        }
        public static bool Hit(ref M0bMatchSnapshot m, int target)
        {
            var b = m.Ball;
            if (m.GameplayPaused || m.Phase != M0bPhase.Playing || b.Mode != M0dBallMode.Attack || !b.CanDamage || b.ShotId == 0
                || b.LastHitShotId == b.ShotId || target < 0 || target > 1 || target == b.ThrowerSlot || !DodgeDislodge.M3.M3Rules.Allows(m,target)) return false;
            // Spend the attack even if a debug action already brought the victim to zero HP.
            b.CanDamage = false;b.FireActive=false; b.Mode = M0dBallMode.Free; DodgeDislodge.M2.M2BallRules.BecameFree(ref b);
            if (m.Slot(target).Hp > 0)
            {
                if (target == 0) m.Left.Hp--; else m.Right.Hp--;
                b.HitCount++; b.LastHitShotId = b.ShotId; b.LastHitSlot = target;
            }
            m.Ball = b;
            if(m.Bodies.Enabled)DodgeDislodge.M3.M3Rules.BeginHit(ref m,target,b.ShotId,b.Position,b.Velocity,b.SimulatedSeconds);
            return true;
        }
        // Sweep sphere against an upright capsule expanded by ball radius. Moving target uses relative displacement.
        // Explicit starting-overlap handling; cylinder side + spherical ends, earliest time in [0,1].
        public static bool SweepCapsule(Vector3 start, Vector3 displacement, Vector3 center, float capsuleRadius,
            float capsuleHeight, float ballRadius, out float fraction, out Vector3 normal)
        {
            float r = capsuleRadius + ballRadius;
            float halfSegment = Mathf.Max(0, capsuleHeight * 0.5f - capsuleRadius);
            Vector3 p = start - center;
            Vector3 nearest = new Vector3(0, Mathf.Clamp(p.y, -halfSegment, halfSegment), 0);
            if ((p - nearest).sqrMagnitude <= r * r)
            {
                normal = (p - nearest).sqrMagnitude > 1e-8f ? (p - nearest).normalized : (displacement.sqrMagnitude > 1e-8f ? -displacement.normalized : Vector3.right);
                fraction = 0; return true;
            }
            fraction = float.PositiveInfinity; normal = default;
            float a = displacement.x * displacement.x + displacement.z * displacement.z;
            float dot = p.x * displacement.x + p.z * displacement.z;
            float c = p.x * p.x + p.z * p.z - r * r;
            if (a > 1e-10f)
            {
                float discriminant = dot * dot - a * c;
                if (discriminant >= 0)
                {
                    float t = (-dot - Mathf.Sqrt(discriminant)) / a;
                    float y = p.y + displacement.y * t;
                    if (t >= 0 && t <= 1 && y >= -halfSegment && y <= halfSegment)
                    { fraction = t; normal = new Vector3(p.x + displacement.x * t, 0, p.z + displacement.z * t).normalized; }
                }
            }
            foreach (float y in new[] { -halfSegment, halfSegment })
            {
                Vector3 q = p - Vector3.up * y;
                float aa = displacement.sqrMagnitude, bb = Vector3.Dot(q, displacement), cc = q.sqrMagnitude - r * r;
                float dd = bb * bb - aa * cc;
                if (aa > 1e-10f && dd >= 0)
                {
                    float t = (-bb - Mathf.Sqrt(dd)) / aa;
                    if (t >= 0 && t <= 1 && t < fraction)
                    { fraction = t; normal = (q + displacement * t).normalized; }
                }
            }
            return fraction <= 1;
        }
        private enum ContactKind { None, Floor, Wall, Player }
        private static void Plane(Vector3 p, Vector3 d, Vector3 inward, float boundary, ContactKind kind,
            ref float t, ref Vector3 n, ref ContactKind contact)
        {
            float dist = Vector3.Dot(p, inward) - boundary, travel = Vector3.Dot(d, inward);
            if (dist >= 0 && travel >= -1e-9f) return;
            float f = dist < 0 ? 0 : dist / -travel;
            if (f >= 0 && f <= 1 && f < t) { t = f; n = inward; contact = kind; }
        }
        // After the FIRST real floor contact, exponential drag acts on the whole velocity,
        // even during a subsequent hop. Integrate gravity/drag only up to contact time.
        private static void Advance(ref M0dBallSnapshot b, float seconds)
        {
            var start = b.Position; double at = b.SimulatedSeconds; bool wasDamaging = b.CanDamage;
            // No hidden falling velocity before the first real wall reflection. Step
            // increments WallBounces at contact and integrates its remaining time normally.
            Vector3 a = b.Grounded || b.HoldsHighHeight ? Vector3.zero : Vector3.down * b.Gravity;
            float k = b.HasTouchedFloor ? b.PostFloorDrag : 0;
            if (k > 1e-6f)
            {
                float e = Mathf.Exp(-k * seconds);
                Vector3 terminal = a / k;
                Vector3 relative = b.Velocity - terminal;
                // Speed can dip below the threshold and rise again within a step
                // around the apex of a hop. Consume at the interval minimum too.
                float u = relative.sqrMagnitude > 1e-12f
                    ? Mathf.Clamp(-Vector3.Dot(terminal, relative) / relative.sqrMagnitude, e, 1) : 1;
                SpendAtSpeed(ref b, (terminal + relative * u).magnitude);
                b.Position += terminal * seconds + (b.Velocity - terminal) * ((1 - e) / k);
                b.Velocity = terminal + (b.Velocity - terminal) * e;
            }
            else
            {
                float minimumAt = a.sqrMagnitude > 1e-12f
                    ? Mathf.Clamp(-Vector3.Dot(b.Velocity, a) / a.sqrMagnitude, 0, seconds) : 0;
                SpendAtSpeed(ref b, (b.Velocity + a * minimumAt).magnitude);
                b.Position += b.Velocity * seconds + a * (0.5f * seconds * seconds);
                b.Velocity += a * seconds;
            }
            b.SimulatedSeconds += seconds;
            // A path prefix that was still Attack cannot consume the new pickup budget.
            if (wasDamaging && !b.CanDamage && b.Loop.Enabled) b.Loop.FreeSince=b.SimulatedSeconds;
            DodgeDislodge.M2.M2BallRules.TrackPath(ref b,start,b.Position,at,b.SimulatedSeconds);
        }
        private static void SpendAtSpeed(ref M0dBallSnapshot b, float speed)
        {
            if (b.CanDamage && b.HasTouchedFloor && speed <= b.DamageCutoffSpeed)
            { b.CanDamage = false; b.Mode = M0dBallMode.Free; DodgeDislodge.M2.M2BallRules.BecameFree(ref b); }
        }
        private static void ExpireDamage(ref M0dBallSnapshot b)
            => SpendAtSpeed(ref b, b.Velocity.magnitude);
        // Presentation only (lần sửa 015): where a flying ball first touches the floor if nobody is in the way. Runs the SAME
        // Step (walls, M4c floor, gravity, per-shot parameters) on a copy of the snapshot without player poses, in sub-steps
        // of MaxStep/4, then solves the last sub-step's ballistic arc for the exact contact point. Never writes match state.
        // False when the ball is not an airborne Attack, is recalled, falls through a removed floor tile, or needs > maxSeconds.
        public static bool PredictFloorContact(M0bMatchSnapshot m, M0dBallSettings settings, out Vector3 point, float maxSeconds = 2.5f)
        {
            point = default;
            if (settings == null || m.Ball.Mode != M0dBallMode.Attack || m.Ball.HasTouchedFloor || m.Ball.Grounded) return false;
            var none = default(M0dTargetPose); float dt = settings.MaxStep * .25f; ulong shot = m.Ball.ShotId, reset = m.Ball.ResetGeneration;
            for (float t = 0; t < maxSeconds; t += dt)
            {
                var before = m.Ball;
                Step(ref m, settings, dt, none, none);
                var after = m.Ball;
                if (after.ShotId != shot || after.ResetGeneration != reset || after.Mode == M0dBallMode.Held || after.Mode == M0dBallMode.Absent) return false;
                if (!after.HasTouchedFloor) continue;
                // Contact inside this sub-step: y(s) = y0 + vy s - g s^2 / 2 reaches the resting height (radius).
                float g = before.HoldsHighHeight ? 0 : before.Gravity, h = before.Position.y - settings.Radius, vy = before.Velocity.y;
                float s = g > 1e-6f ? (vy + Mathf.Sqrt(Mathf.Max(0, vy * vy + 2 * g * h))) / g : vy < -1e-6f ? h / -vy : 0;
                s = Mathf.Clamp(s, 0, dt);
                point = before.Position + new Vector3(before.Velocity.x, 0, before.Velocity.z) * s; point.y = 0;
                // A wall reflection inside the same sub-step: fall back to the post-contact position.
                if (Mathf.Abs(point.x) > settings.CourtHalfWidth || Mathf.Abs(point.z) > settings.CourtHalfDepth) point = new Vector3(after.Position.x, 0, after.Position.z);
                return true;
            }
            return false;
        }
        public static void Step(ref M0bMatchSnapshot m, M0dBallSettings settings, float dt, M0dTargetPose left, M0dTargetPose right)
        {
            var b = m.Ball;
            if (m.GameplayPaused || m.Phase != M0bPhase.Playing || (b.Mode == M0dBallMode.Absent || b.Mode == M0dBallMode.Held) || dt <= 0) return;
            double cursor = b.SimulatedSeconds;
            float elapsed = 0;
            int contacts = 0;
            ExpireDamage(ref b);
            while (elapsed < dt - 1e-7f)
            {
                // Chord sweeps over <=1/120s bound gravity curvature. Consume the remainder
                // after each bounce, including simultaneous perpendicular wall contacts.
                m.Ball=b; DodgeDislodge.M2.M2BallRules.Tick(ref m,settings,b.SimulatedSeconds); b=m.Ball;
                float horizon = Mathf.Min(dt - elapsed, settings.MaxStep);
                horizon = (float)Math.Min(horizon,Math.Max(0.000001,DodgeDislodge.M2.M2BallRules.NextDeadline(b)-b.SimulatedSeconds));
                var end = b;
                Advance(ref end, horizon);
                Vector3 d = end.Position - b.Position, n = default;
                float fraction = float.PositiveInfinity;
                int victim = -1;
                ContactKind kind = ContactKind.None;
                if(b.Grounded&&!DodgeDislodge.M4c.M4cFloor.Physical(m.Arena,b.Position)){b.Grounded=false;end=b;Advance(ref end,horizon);d=end.Position-b.Position;}
                if (!b.Grounded) {
                    float floorAt=float.PositiveInfinity;Vector3 floorNormal=default;ContactKind floorKind=ContactKind.None;
                    if(!m.Arena.Enabled||b.Position.y>=settings.Radius-.0001f)Plane(b.Position,d,Vector3.up,settings.Radius,ContactKind.Floor,ref floorAt,ref floorNormal,ref floorKind);
                    if(floorKind==ContactKind.Floor&&DodgeDislodge.M4c.M4cFloor.Physical(m.Arena,b.Position+d*floorAt)){fraction=floorAt;n=floorNormal;kind=floorKind;}
                }
                Plane(b.Position, d, Vector3.right, -settings.CourtHalfWidth + settings.Radius, ContactKind.Wall, ref fraction, ref n, ref kind);
                Plane(b.Position, d, Vector3.left, -settings.CourtHalfWidth + settings.Radius, ContactKind.Wall, ref fraction, ref n, ref kind);
                Plane(b.Position, d, Vector3.forward, -settings.CourtHalfDepth + settings.Radius, ContactKind.Wall, ref fraction, ref n, ref kind);
                Plane(b.Position, d, Vector3.back, -settings.CourtHalfDepth + settings.Radius, ContactKind.Wall, ref fraction, ref n, ref kind);
                for (int slot = 0; slot < 2; slot++)
                {
                    var pose = slot == 0 ? left : right;
                    // Free has no capsule collision, including transform/controller motion or starting overlap.
                    if (b.Mode != M0dBallMode.Attack || !b.CanDamage) break;
                    if (!pose.Present || slot == b.ThrowerSlot || !DodgeDislodge.M3.M3Rules.Allows(m,slot)) continue;
                    Vector3 before = Vector3.Lerp(pose.Before, pose.After, elapsed / dt);
                    Vector3 after = Vector3.Lerp(pose.Before, pose.After, (elapsed + horizon) / dt);
                    float targetRadius=pose.HasGeometry?pose.Radius:settings.CapsuleRadius;
                    float targetHeight=pose.HasGeometry?pose.Height:settings.CapsuleHeight;
                    if (SweepCapsule(b.Position, d - (after - before), before, targetRadius,
                        targetHeight, settings.Radius, out float f, out var normal) && f < fraction)
                    { fraction = f; n = normal; victim = slot; kind = ContactKind.Player; }
                }
                if (kind == ContactKind.None)
                {
                    b = end; elapsed += horizon; ExpireDamage(ref b);
                    m.Ball=b; DodgeDislodge.M2.M2BallRules.Tick(ref m,settings,b.SimulatedSeconds); b=m.Ball;
                    continue;
                }
                // Do not discard untraversed time if an exceptional contact pile exhausts
                // the budget. The authoritative cursor leaves it for the next update.
                if (++contacts > 128) break;
                float travelSeconds = horizon * fraction;
                var target = victim == 0 ? left : right;
                if (b.Grounded && b.PostFloorDrag > 1e-6f && (victim < 0 || target.Before.Equals(target.After)))
                {
                    // On the floor, distance fraction is NOT time fraction under
                    // exponential drag. Invert it exactly for static contacts so
                    // an impact just before the cutoff still inflicts its one HP.
                    double decay = Math.Exp(-b.PostFloorDrag * horizon);
                    travelSeconds = (float)(-Math.Log(1 - fraction * (1 - decay)) / b.PostFloorDrag);
                }
                Advance(ref b, travelSeconds);
                elapsed += travelSeconds;
                ExpireDamage(ref b); // speed at impact, BEFORE any HP decision
                // The tentative sweep began while Attack. If damage expired during travel,
                // discard that capsule contact; a now-Free ball must not be deflected or depenetrated.
                if (kind == ContactKind.Player && (b.Mode != M0dBallMode.Attack || !b.CanDamage)) continue;
                // A damaging contact at the deadline wins over an old rest wait.
                if (kind == ContactKind.Player || kind == ContactKind.Wall)
                    { b.FireActive=false;DodgeDislodge.M2.M2BallRules.DisturbRetrieval(ref b); }
                m.Ball=b; bool recalled=DodgeDislodge.M2.M2BallRules.Tick(ref m,settings,b.SimulatedSeconds); b=m.Ball;
                if(recalled)continue;
                if (kind == ContactKind.Player)
                {
                    // Retain the ONE impact response even though Hit consumes damage and makes it Free.
                    m.Ball = b; if (!Hit(ref m, victim)) continue; b = m.Ball;
                    var pose = victim == 0 ? left : right;
                    float targetRadius=pose.HasGeometry?pose.Radius:settings.CapsuleRadius;
                    float targetHeight=pose.HasGeometry?pose.Height:settings.CapsuleHeight;
                    Vector3 center = Vector3.Lerp(pose.Before, pose.After, elapsed / dt);
                    Vector3 closest = center + Vector3.up * Mathf.Clamp(b.Position.y - center.y,
                        -targetHeight * 0.5f + targetRadius,
                         targetHeight * 0.5f - targetRadius);
                    // Full depenetration handles a moved capsule overlapping the ball;
                    // a tiny nudge alone could trap all remaining sweeps at fraction=0.
                    float expanded = targetRadius + settings.Radius + 0.0001f;
                    Vector3 candidate = closest + n * expanded;
                    float maxX = settings.CourtHalfWidth - settings.Radius - 0.0001f;
                    float maxZ = settings.CourtHalfDepth - settings.Radius - 0.0001f;
                    if (Mathf.Abs(candidate.x) > maxX || Mathf.Abs(candidate.z) > maxZ || candidate.y < settings.Radius)
                    {
                        // A capsule against a wall may have no room on its outward
                        // face. Choose a valid exit around it instead of alternating
                        // zero-time capsule/wall contacts and exhausting the budget.
                        float height = Mathf.Max(settings.Radius,b.Position.y) - closest.y;
                        float radial = Mathf.Sqrt(Mathf.Max(0, expanded * expanded - height * height));
                        float best = float.PositiveInfinity;
                        for (int i = 0; i < 16; i++)
                        {
                            float angle = i * (Mathf.PI * 2 / 16);
                            Vector3 exit = new Vector3(center.x + Mathf.Cos(angle) * radial,
                                Mathf.Max(settings.Radius,b.Position.y), center.z + Mathf.Sin(angle) * radial);
                            float distance = (exit - b.Position).sqrMagnitude;
                            if (Mathf.Abs(exit.x) <= maxX && Mathf.Abs(exit.z) <= maxZ && distance < best)
                            { best = distance; candidate = exit; }
                        }
                        if (float.IsFinite(best)) n = (candidate - closest).normalized;
                    }
                    DodgeDislodge.M2.M2BallRules.TrackPath(ref b,b.Position,candidate,b.SimulatedSeconds,b.SimulatedSeconds);
                    b.Position = candidate;
                }
                else if (kind == ContactKind.Floor)
                {
                    b.HasTouchedFloor = true; // ONLY a geometric floor contact sets this
                    b.Position.y = settings.Radius;
                }
                else
                {
                    if (n.x != 0) b.Position.x = -n.x * (settings.CourtHalfWidth - settings.Radius - 0.0001f);
                    if (n.z != 0) b.Position.z = -n.z * (settings.CourtHalfDepth - settings.Radius - 0.0001f);
                }
                float vn = Vector3.Dot(b.Velocity, n);
                if (vn < 0)
                {
                    float restitution = kind == ContactKind.Wall ? b.WallRestitution : b.FloorRestitution;
                    b.Velocity -= (1 + restitution) * vn * n;
                    if (kind == ContactKind.Wall) b.WallBounces++;
                }
                if (kind == ContactKind.Floor)
                {
                    b.Grounded = Mathf.Abs(b.Velocity.y) < 0.5f;
                    if (b.Grounded) b.Velocity.y = 0;
                }
                else if (Mathf.Abs(b.Velocity.y) >= 0.5f) b.Grounded = false;
                else if (b.Grounded)
                {
                    // A slow capsule deflection must not leave a resting ball with
                    // downward velocity while its floor sweep is suppressed.
                    b.Position.y = settings.Radius; b.Velocity.y = 0;
                }
                ExpireDamage(ref b); // floor restitution may cross the cutoff
            }
            b.SimulatedSeconds = cursor + elapsed;
            UpdateFireRest(ref b,settings);
            m.Ball = b;
            // Observe contact/rest state even when a contact lands at the final instant.
            DodgeDislodge.M2.M2BallRules.Tick(ref m,settings,b.SimulatedSeconds);
        }
    }
}
