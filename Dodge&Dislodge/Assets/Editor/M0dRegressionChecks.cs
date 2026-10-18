using System;
using DodgeDislodge.M0b;
using DodgeDislodge.M0d;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DodgeDislodge.Editor
{
    public static class M0dRegressionChecks
    {
        private static void Check(bool ok, string what) { if (!ok) throw new InvalidOperationException("[M0d regression] " + what); }
        private static M0bMatchSnapshot Match()
        {
            var m = M0bMatchRules.Create("m0d-test", "auth-A", 100);
            M0bMatchRules.Reconcile(ref m, new[] { "auth-A", "auth-B" }, "auth-A", true);
            M0bMatchRules.Debug(ref m, M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing, "auth-A", true, 100);
            return m;
        }
        private static M0dTargetPose Pose(Vector3 p) => new M0dTargetPose { Present = true, Before = p, After = p };
        public static async System.Threading.Tasks.Task RunNetworkAsync(M0bMatchState host, M0bMatchState peer,
            DodgeDislodge.M0c.M0cRecoveryState hr, DodgeDislodge.M0c.M0cRecoveryState pr)
        {
            var marker = new GameObject("M0d offline fixture presentation").AddComponent<M0dArena>();
            marker.Settings = ScriptableObject.CreateInstance<M0dBallSettings>();
            // Long (14m) loopback fixture uses gentler drag; defaults are covered by NewContactRules.
            marker.Settings.FloorDrag = 0.2f;
            var h = host.GetComponent<M0dBallState>(); var p = peer.GetComponent<M0dBallState>();
            async System.Threading.Tasks.Task Wait(Func<bool> test, string why, double seconds = 8)
            {
                double until = Time.realtimeSinceStartupAsDouble + seconds;
                while (!test()) { if (Time.realtimeSinceStartupAsDouble > until) throw new TimeoutException("[M0d NGO fixture] " + why); await System.Threading.Tasks.Task.Yield(); }
            }
            async System.Threading.Tasks.Task Delay(double seconds)
            {
                double until = Time.realtimeSinceStartupAsDouble + seconds;
                while (Time.realtimeSinceStartupAsDouble < until) await System.Threading.Tasks.Task.Yield();
            }
            try
            {
                Check(h != null && p != null, "Ball component missing on peer.");
                host.TryDebug(M0bDebugOperation.Phase, 0, (int)M0bPhase.Playing);
                await Wait(() => h.Playable && p.Playable, "Playable handshake missing.");
                var m = peer.Snapshot;
                // Actual guest sends another player's claimed ID/slot: owner must reject by RPC sender.
                p.FireRpc(m.RoomId, m.Left.AuthenticationId, 0, pr.Snapshot.Epoch, 0, 0, 900,
                    Vector3.right, M0dShotKind.High, true);
                await Delay(0.25); Check(host.Snapshot.Ball.Mode == M0dBallMode.Absent, "Guest spoofed host slot.");
                foreach (int slot in new[] { 1, 0 })
                foreach (bool fast in new[] { false, true })
                {
                    var shooter = slot == 0 ? h : p;
                    var current = host.Snapshot;
                    ulong hits = current.Ball.HitCount;
                    int hp = current.Slot(1 - slot).Hp;
                    var direction = new Vector3(slot == 0 ? 13 : -13, 0, slot == 0 ? -5 : 5).normalized;
                    shooter.RequestFire(direction, fast ? M0dShotKind.High : M0dShotKind.Low, fast);
                    await Wait(() => host.Snapshot.Ball.HitCount == hits + 1 && peer.Snapshot.Ball.HitCount == hits + 1, "Hit not replicated.");
                    Check(host.Snapshot.Slot(1 - slot).Hp == hp - 1 && peer.Snapshot.Slot(1 - slot).Hp == hp - 1, "HP not atomic/one.");
                    await Delay(0.1);
                    Check(host.Snapshot.Ball.HitCount == hits + 1, "Repeated callback damaged again.");
                    host.TryDebug(M0bDebugOperation.Hp, 0, 3); host.TryDebug(M0bDebugOperation.Hp, 1, 3);
                    if (!(slot == 0 && fast))
                    {
                        shooter.RequestReset();
                        await Wait(() => host.Snapshot.Ball.Mode == M0dBallMode.Absent && peer.Snapshot.Ball.Mode == M0dBallMode.Absent, "Reset not replicated.");
                    }
                }
                pr.TestMuteHeartbeat = true;
                await Wait(() => hr.GameplayPaused && pr.GameplayPaused && host.Snapshot.GameplayPaused && peer.Snapshot.GameplayPaused, "Ball pause missing.");
                var held = host.Snapshot; var oldEpoch = hr.Snapshot.Epoch - 1; var deadline = hr.Snapshot.Deadline;
                p.RequestReset(); h.RequestFire(Vector3.right, M0dShotKind.Low, true);
                Check(!host.TryCommitBall(held, held.Revision), "Commit allowed during pause.");
                await Delay(0.4);
                Check(host.Snapshot.Ball.Equals(held.Ball) && host.Snapshot.Left.Hp == held.Left.Hp, "Paused ball or HP moved.");
                typeof(NetworkManager).GetMethod("PromoteSessionOwner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                    .Invoke(host.NetworkManager, new object[] { peer.NetworkManager.LocalClientId });
                pr.TestMuteHeartbeat = false;
                await Wait(() => peer.CanWrite && pr.Snapshot.Stage == DodgeDislodge.M0c.M0cRecoveryStage.ResumeCountdown, "Ball takeover/countdown missing.");
                Check(peer.Snapshot.Ball.Equals(held.Ball) && pr.Snapshot.Deadline == deadline, "Takeover changed held ball/deadline.");
                var c = peer.Snapshot;
                p.ResetRpc(c.RoomId, c.Right.AuthenticationId, 1, pr.Snapshot.Epoch, c.Ball.ShotId, c.Ball.ResetGeneration, p.NextSequence());
                await Delay(0.4);
                Check(peer.Snapshot.Ball.Equals(held.Ball), "Countdown reset/hit/movement allowed.");
                await Wait(() => h.Playable && p.Playable, "Ball never resumed.", 6);
                c = peer.Snapshot;
                p.ResetRpc(c.RoomId, c.Right.AuthenticationId, 1, oldEpoch, c.Ball.ShotId, c.Ball.ResetGeneration, p.NextSequence());
                await Delay(0.2); Check(peer.Snapshot.Ball.Mode == M0dBallMode.Free && peer.Snapshot.Ball.HitCount == held.Ball.HitCount, "Old epoch reset ball or re-hit.");
                p.RequestReset();
                await Wait(() => peer.Snapshot.Ball.Mode == M0dBallMode.Absent && host.Snapshot.Ball.Mode == M0dBallMode.Absent, "New writer reset failed.");
                Check(!host.TryCommitBall(host.Snapshot, host.Snapshot.Revision), "Old writer still committed.");
                // Return original writer for the existing M0c regression sequence.
                typeof(NetworkManager).GetMethod("PromoteSessionOwner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                    .Invoke(host.NetworkManager, new object[] { host.NetworkManager.LocalClientId });
                await Wait(() => host.CanWrite, "Fixture writer restore failed.");
                host.TryDebug(M0bDebugOperation.Phase, 0, (int)M0bPhase.Waiting);
                await Wait(() => peer.Snapshot.Phase == M0bPhase.Waiting, "Fixture phase restore failed.");
                host.TryDebug(M0bDebugOperation.Hp, 0, 3); host.TryDebug(M0bDebugOperation.Hp, 1, 3);
                Debug.Log("[M0d] Two-peer NGO/UTP loopback PASS: authenticated sender/slot rejection, both fire directions 12/22, replicated one HP per shot, single ball/reset, paused motion/HP, countdown request gate, takeover ball/deadline, stale epoch and old writer rejected. Auth/body poses are fixtures; NOT Cloud evidence.");
            }
            finally { UnityEngine.Object.DestroyImmediate(marker.Settings); UnityEngine.Object.DestroyImmediate(marker.gameObject); }
        }

        private static void NewContactRules(M0dBallSettings settings)
        {
            M0bMatchSnapshot Seed(Vector3 position, Vector3 velocity, bool touched = false, bool grounded = false)
            {
                var m = Match();
                // These synthetic velocity/position fixtures exercise ordinary physics.
                // Real HIGH launch/first-wall phase is covered by HighFlightChecks.
                M0dBallRules.Fire(ref m, settings, 0, Vector3.left * 3, Vector3.right, M0dShotKind.Low, true, 0, 1, 0, 0, 0);
                m.Ball.Position = position; m.Ball.Velocity = velocity;
                m.Ball.HasTouchedFloor = touched; m.Ball.Grounded = grounded;
                return m;
            }
            void RoundTrip(M0bMatchSnapshot m)
            {
                using (var w = new FastBufferWriter(4096, Allocator.Temp))
                {
                    w.WriteValueSafe(m);
                    using (var r = new FastBufferReader(w, Allocator.Temp))
                    { r.ReadValueSafe(out M0bMatchSnapshot copy); Check(copy.Equals(m), "Contact/velocity/damage snapshot serialization."); }
                }
            }
            void Held(M0bMatchSnapshot m)
            {
                var before = m; m.GameplayPaused = true;
                M0bMatchRules.TakeOver(ref m, "auth-B", true);
                M0dBallRules.Step(ref m, settings, 15, default, default);
                Check(m.Ball.Equals(before.Ball) && m.Left.Hp == before.Left.Hp && m.Right.Hp == before.Right.Hp,
                    "Pause/takeover changed floor flag, velocity, damage, hit ledger or HP.");
                RoundTrip(m);
                m.GameplayPaused = false;
                M0dBallRules.Step(ref m, settings, 0.01f, default, default);
                Check(m.Ball.HasTouchedFloor == before.Ball.HasTouchedFloor
                    && (!before.Ball.CanDamage ? !m.Ball.CanDamage : true), "Resume restored consumed damage/floor flag.");
            }
            // Wall -> opponent, actual gravity and default drag: both directions and launch heights.
            foreach (int slot in new[] { 0, 1 })
            foreach (M0dShotKind kind in new[] { M0dShotKind.Low, M0dShotKind.High })
            {
                var m = Match(); float sign = slot == 0 ? 1 : -1;
                M0dBallRules.Fire(ref m, settings, slot, new Vector3(-3 * sign, 1, 0), Vector3.left * sign,
                    kind, true, (ulong)slot, 1, 0, 0, 0);
                for (int i = 0; i < 480; i++)
                    M0dBallRules.Step(ref m, settings, 1f / 120, Pose(new Vector3(-3, 1, 0)), Pose(new Vector3(3, 1, 0)));
                Check(m.Ball.WallBounces > 0 && m.Ball.HitCount == 1 && m.Slot(1 - slot).Hp == 2
                    && m.Slot(slot).Hp == 3 && !m.Ball.CanDamage, "Wall ricochet failed one HP/ignored thrower.");
                Held(m);
            }
            // Isolate walls from floor/gravity. Many exact-corner contacts in ONE large step.
            float width = settings.CourtHalfWidth, depth = settings.CourtHalfDepth, gravity = settings.Gravity;
            settings.CourtHalfWidth = settings.CourtHalfDepth = 1; settings.Gravity = 0;
            foreach (M0dShotKind kind in new[] { M0dShotKind.Low, M0dShotKind.High })
            foreach (float sign in new[] { -1f, 1f })
            {
                var m = Seed(new Vector3(0, kind == M0dShotKind.Low ? settings.LowHeight : settings.HighHeight, 0),
                    new Vector3(sign, 0, sign).normalized * 22);
                M0dBallRules.Step(ref m, settings, 1, default, default);
                Check(m.Ball.WallBounces >= 16 && Mathf.Abs(m.Ball.Position.x) <= 0.851f
                    && Mathf.Abs(m.Ball.Position.z) <= 0.851f && m.Ball.CanDamage && !m.Ball.HasTouchedFloor
                    && Mathf.Abs(m.Ball.Velocity.magnitude - 22) < 0.01f && Math.Abs(m.Ball.SimulatedSeconds - 1) < 0.00001,
                    "Repeated 22m/s corner bounces tunnelled/stuck/spent damage/discarded remaining time.");
                Held(m);
            }
            var crowded = Seed(new Vector3(0.84f, 1.6f, 0.84f), new Vector3(1, 0, 1).normalized * 22);
            crowded.Ball.CanDamage = false; crowded.Ball.Mode = M0dBallMode.Free;
            M0dBallRules.Step(ref crowded, settings, 0.25f, default, Pose(new Vector3(0.5f, 1, 0.5f)));
            Check(Math.Abs(crowded.Ball.SimulatedSeconds - 0.25) < 0.00001
                && Mathf.Abs(crowded.Ball.Position.x) <= 0.851f && Mathf.Abs(crowded.Ball.Position.z) <= 0.851f
                && crowded.Right.Hp == 3 && !crowded.Ball.CanDamage, "Capsule at corner trapped free ball or discarded time.");
            settings.CourtHalfWidth = width; settings.CourtHalfDepth = depth; settings.Gravity = gravity;
            // LOW and post-wall HIGH fall to a genuine floor contact. Fresh HIGH now holds level.
            foreach (M0dShotKind kind in new[] { M0dShotKind.Low, M0dShotKind.High })
            {
                var m = Seed(new Vector3(0, kind == M0dShotKind.Low ? settings.LowHeight : settings.HighHeight, 0), Vector3.right * 1);
                m.Ball.Kind = kind; m.Ball.WallBounces = kind == M0dShotKind.High ? 1u : 0u;
                for (int i = 0; i < 120 && !m.Ball.HasTouchedFloor; i++)
                    M0dBallRules.Step(ref m, settings, 1f / 120, default, default);
                Check(m.Ball.HasTouchedFloor && !m.Ball.CanDamage && m.Ball.WallBounces == (kind == M0dShotKind.High ? 1u : 0u)
                    && m.Ball.Position.y >= settings.Radius - 0.0001f, "Launch did not fall/contact floor naturally.");
            }
            // A real floor impact at high speed remains damaging and retains rolling velocity.
            var fast = Seed(new Vector3(0, settings.Radius + 0.001f, 0), new Vector3(12, -1, 0));
            M0dBallRules.Step(ref fast, settings, 0.01f, default, default);
            Check(fast.Ball.HasTouchedFloor && fast.Ball.CanDamage && fast.Ball.Velocity.magnitude > 8,
                "Fast floor contact consumed damage immediately.");
            Held(fast);
            M0dBallRules.Step(ref fast, settings, 0.1f, default, Pose(new Vector3(1, 1, 0)));
            Check(fast.Right.Hp == 2 && fast.Ball.HitCount == 1 && !fast.Ball.CanDamage, "Ground-contacted fast ball did not hit once.");
            // Exact cutoff and below: free ball STILL moves; touching capsules repeatedly is harmless.
            foreach (float speed in new[] { 8f, 7.9f })
            {
                var m = Seed(new Vector3(0, settings.Radius, 0), Vector3.right * speed, true, true);
                M0dBallRules.Step(ref m, settings, 0.2f, default, Pose(new Vector3(1, 1, 0)));
                Check(!m.Ball.CanDamage && m.Ball.Mode == M0dBallMode.Free && m.Right.Hp == 3
                    && m.Ball.HitCount == 0 && m.Ball.Velocity.magnitude > 0 && m.Ball.Position != Vector3.zero,
                    "Cutoff ball damaged a player or was forced to stop.");
                Held(m);
            }
            var rolling = Seed(new Vector3(0, settings.Radius, 0), Vector3.right * 0.4f, true, true);
            M0dBallRules.Step(ref rolling, settings, 1, default, Pose(new Vector3(0.6f, 1, 0)));
            Check(rolling.Ball.Position.y >= settings.Radius - 0.0001f && !rolling.Ball.CanDamage
                && rolling.Right.Hp == 3 && rolling.Ball.Velocity.sqrMagnitude > 0,
                "Slow free ball deflection fell through the floor or was forced to stop.");
            // Magnitude, NOT horizontal speed, and airborne without a floor contact.
            settings.Gravity = 0;
            var airborne = Seed(new Vector3(0, 1.6f, 0), Vector3.right * 7);
            M0dBallRules.Step(ref airborne, settings, 0.01f, default, default);
            Check(airborne.Ball.CanDamage && !airborne.Ball.HasTouchedFloor, "Slow airborne ball lost damage.");
            M0dBallRules.Step(ref airborne, settings, 0.2f, default, Pose(new Vector3(1, 1, 0)));
            Check(airborne.Right.Hp == 2 && airborne.Ball.HitCount == 1, "Slow ungrounded ball failed valid hit.");
            var magnitude = Seed(new Vector3(0, 4, 0), new Vector3(6, 6, 0), true);
            M0dBallRules.Step(ref magnitude, settings, 0.001f, default, default);
            Check(magnitude.Ball.CanDamage && magnitude.Ball.Velocity.magnitude > 8, "Cutoff incorrectly used horizontal velocity.");
            // Threshold is assessed at TIME OF CONTACT, rather than damping an entire step before a near hit.
            float capsuleReach = Mathf.Sqrt(0.65f * 0.65f - 0.35f * 0.35f);
            foreach (bool early in new[] { true, false })
            {
                var m = Seed(new Vector3(0, settings.Radius, 0), Vector3.right * 8.1f, true, true);
                M0dBallRules.Step(ref m, settings, 0.05f, default,
                    Pose(new Vector3(capsuleReach + (early ? 0.04f : 0.18f), 1, 0)));
                Check(m.Right.Hp == (early ? 2 : 3) && m.Ball.HitCount == (early ? 1UL : 0UL) && !m.Ball.CanDamage,
                    "Threshold/contact ordering decided wrong HP.");
            }
            float oldStep = settings.MaxStep; settings.MaxStep = 0.02f;
            foreach (bool early in new[] { true, false })
            {
                var precise = Seed(new Vector3(0, settings.Radius, 0), Vector3.right * 8.1f, true, true);
                // Exact grounded distance to speed 8 is (8.1-8)/0.8 = 0.125m.
                M0dBallRules.Step(ref precise, settings, 0.02f, default,
                    Pose(new Vector3(capsuleReach + 0.125f + (early ? -0.00003f : 0.00003f), 1, 0)));
                Check(precise.Right.Hp == (early ? 2 : 3), "Distance fraction confused with contact time near cutoff.");
            }
            settings.MaxStep = oldStep;
            // Consumed damage never returns, including a wall rebound at >8 and a later capsule contact.
            var spent = Seed(new Vector3(9.8f, 1.6f, 0), Vector3.right * 22, true);
            spent.Ball.CanDamage = false; spent.Ball.Mode = M0dBallMode.Free;
            M0dBallRules.Step(ref spent, settings, 0.25f, default, Pose(new Vector3(7, 1, 0)));
            Check(spent.Ball.WallBounces > 0 && !spent.Ball.CanDamage && spent.Right.Hp == 3 && spent.Ball.HitCount == 0,
                "Spent damage revived after wall/speed/contact.");
            Held(spent);
            // Still-damaging post-wall snapshot with no floor contact.
            var wall = Seed(new Vector3(9.8f, 1.6f, 0), Vector3.right * 22);
            M0dBallRules.Step(ref wall, settings, 0.01f, default, default);
            Check(wall.Ball.WallBounces == 1 && wall.Ball.CanDamage && !wall.Ball.HasTouchedFloor, "Wall inferred floor contact.");
            Held(wall);
            settings.Gravity = gravity;
            // A hop briefly crosses <=8 and rises above again before the next sample.
            // With zero drag this tests continuous threshold consumption, not just end speed.
            settings.FloorDrag = 0;
            var apex = Seed(new Vector3(0, 0.4f, 0), new Vector3(7.99999f, 0.04f, 0), true);
            Check(apex.Ball.Velocity.magnitude > 8, "Apex fixture must start above threshold.");
            M0dBallRules.Step(ref apex, settings, 0.01f, default, Pose(new Vector3(0.71f, 1, 0)));
            Check(!apex.Ball.CanDamage && apex.Right.Hp == 3 && apex.Ball.HitCount == 0,
                "Brief threshold crossing revived damage before later impact.");
            settings.FloorDrag = 0.8f;
            // Simulate a new owner with different local Inspector values: the active
            // shot keeps the original cutoff/drag/gravity captured in its snapshot.
            var captured = Seed(new Vector3(0, settings.Radius, 0), Vector3.right * 12, true, true);
            settings.DamageCutoffSpeed = 50; settings.FloorDrag = 100; settings.Gravity = 100;
            M0dBallRules.Step(ref captured, settings, 0.1f, default, default);
            Check(captured.Ball.CanDamage && captured.Ball.Velocity.magnitude > 11
                && captured.Ball.DamageCutoffSpeed == 8 && captured.Ball.PostFloorDrag == 0.8f,
                "Takeover used changed local tuning instead of per-shot parameters.");
            RoundTrip(captured);
            settings.DamageCutoffSpeed = 8; settings.FloorDrag = 0.8f; settings.Gravity = gravity;
            Debug.Log("[M0d] New ball rules PASS: wall->one HP both directions/heights; 22m/s repeated corners/remainder; actual floor contact; fast grounded hit; <=8 harmless rolling; slow airborne hit; magnitude and impact-time threshold; spent damage irreversible; serialized pause/takeover/resume after wall/floor.");
        }

        public static void Run()
        {
            var settings = ScriptableObject.CreateInstance<M0dBallSettings>();
            try
            {
                var m = Match();
                Check(M0dBallRules.CanAct(m, true, false, "m0d-test", 0), "Valid authority/slot denied.");
                Check(!M0dBallRules.CanAct(m, false, false, "m0d-test", 0)
                    && !M0dBallRules.CanAct(m, true, true, "m0d-test", 0)
                    && !M0dBallRules.CanAct(m, true, false, "old-room", 0)
                    && !M0dBallRules.CanAct(m, true, false, "m0d-test", -1), "Reader/pause/old room/bad slot accepted.");
                m.Phase = M0bPhase.MatchEnd; Check(!M0dBallRules.CanAct(m, true, false, "m0d-test", 0), "MatchEnd accepted.");
                foreach (int slot in new[] { 0, 1 })
                foreach (bool fast in new[] { false, true })
                foreach (M0dShotKind kind in new[] { M0dShotKind.Low, M0dShotKind.High })
                {
                    m = Match();
                    Vector3 direction = slot == 0 ? Vector3.right : Vector3.left;
                    Vector3 origin = new Vector3(slot == 0 ? -3 : 3, 1, 0);
                    Check(M0dBallRules.Fire(ref m, settings, slot, origin, direction, kind, fast, (ulong)slot, 1, 0, 0, 0), "Valid fire denied.");
                    Check(!M0dBallRules.Fire(ref m, settings, slot, origin, direction, kind, fast, (ulong)slot, 1, 0, 0, 0), "Repeated request replaced ball.");
                    var l = Pose(new Vector3(-3, 1, 0)); var r = Pose(new Vector3(3, 1, 0));
                    for (int i = 0; i < 250; i++) M0dBallRules.Step(ref m, settings, 1f / 120, l, r);
                    Check(m.Slot(1 - slot).Hp == 2 && m.Slot(slot).Hp == 3 && m.Ball.HitCount == 1
                        && !m.Ball.CanDamage && m.Ball.LastHitShotId == m.Ball.ShotId, "Fast stationary hit duplicated/missed or hit thrower.");
                    var before = m;
                    var paused = m; paused.GameplayPaused = true; var heldBall = paused.Ball;
                    M0dBallRules.Step(ref paused, settings, 10, l, r);
                    Check(paused.Ball.Equals(heldBall) && !M0dBallRules.Hit(ref paused, 1 - slot), "Paused integrator/hit mutated snapshot.");
                    Check(!M0dBallRules.Hit(ref m, 1 - slot) && m.Equals(before), "Repeated collision/takeover spent damage twice.");
                    M0bMatchRules.TakeOver(ref m, "auth-B", true);
                    Check(m.Ball.Equals(before.Ball) && m.Left.Equals(before.Left) && m.Right.Equals(before.Right), "Takeover reset ball/damage/HP.");
                    using (var w = new FastBufferWriter(4096, Allocator.Temp))
                    {
                        w.WriteValueSafe(m);
                        using (var reader = new FastBufferReader(w, Allocator.Temp))
                        { reader.ReadValueSafe(out M0bMatchSnapshot copy); Check(copy.Equals(m), "Full late join/recovery snapshot serialization mismatch."); }
                    }
                }
                // Preserve an unspent ATTACK across pause/takeover, then hit only after resume.
                m = Match(); M0dBallRules.Fire(ref m, settings, 0, new Vector3(-5, 1, 0), Vector3.right, M0dShotKind.High, true, 0, 1, 0, 0, 0);
                M0dBallRules.Step(ref m, settings, 0.1f, Pose(new Vector3(-5, 1, 0)), Pose(new Vector3(5, 1, 0)));
                m.GameplayPaused = true; var heldAttack = m.Ball;
                M0bMatchRules.TakeOver(ref m, "auth-B", true);
                M0dBallRules.Step(ref m, settings, 15, Pose(new Vector3(-5, 1, 0)), Pose(new Vector3(5, 1, 0)));
                Check(m.Ball.Equals(heldAttack) && m.Ball.CanDamage && m.Right.Hp == 3, "Paused attacking ball moved/spent damage during takeover.");
                m.GameplayPaused = false;
                for (int i = 0; i < 120; i++) M0dBallRules.Step(ref m, settings, 1f / 120, Pose(new Vector3(-5, 1, 0)), Pose(new Vector3(5, 1, 0)));
                Check(m.Right.Hp == 2 && m.Ball.HitCount == 1, "Resumed unspent attack did not hit exactly once.");
                // A single large step crosses the entire capsule. Sweep still decides ONE hit.
                m = Match(); M0dBallRules.Fire(ref m, settings, 0, new Vector3(-2, 1, 0), Vector3.right, M0dShotKind.High, true, 0, 1, 0, 0, 0);
                M0dBallRules.Step(ref m, settings, 0.25f, Pose(new Vector3(-2, 1, 0)), Pose(new Vector3(1, 1, 0)));
                Check(m.Right.Hp == 2 && m.Ball.HitCount == 1, "22m/s tunnelled in a 250ms segment.");
                foreach (int slot in new[] { 0, 1 })
                {
                    m = Match(); float sign = slot == 0 ? 1 : -1;
                    M0dBallRules.Fire(ref m, settings, slot, new Vector3(-2 * sign, 1, 0), Vector3.right * sign, M0dShotKind.Low, true, (ulong)slot, 1, 0, 0, 0);
                    var moving = new M0dTargetPose { Present = true, Before = new Vector3(sign, 1, -2), After = new Vector3(sign, 1, 2) };
                    M0dBallRules.Step(ref m, settings, 0.25f, slot == 0 ? Pose(new Vector3(-2, 1, 0)) : moving,
                        slot == 0 ? moving : Pose(new Vector3(2, 1, 0)));
                    Check(m.Ball.HitCount == 1 && m.Slot(1 - slot).Hp == 2, "Relative moving target sweep failed.");
                }
                Check(M0dBallRules.SweepCapsule(new Vector3(0, 1, 0), Vector3.right, new Vector3(0, 1, 0), 0.5f, 2, 0.15f, out float t, out _) && t == 0,
                    "Starting overlap missed.");
                NewContactRules(settings);
                m = Match(); M0dBallRules.Fire(ref m, settings, 0, Vector3.left, Vector3.right, M0dShotKind.High, true, 0, 1, 0, 0, 0);
                Check(M0dBallRules.Reset(ref m, 0, 0, 2, 1, 0), "Reset denied.");
                Check(!M0dBallRules.Fire(ref m, settings, 0, Vector3.left, Vector3.right, M0dShotKind.Low, false, 0, 3, 1, 0, 1), "Old generation revived reset ball.");
                Check(!M0dBallRules.Fire(ref m, settings, 0, Vector3.left, new Vector3(float.NaN, 0, 0), M0dShotKind.Low, false, 0, 3, 1, 1, 1), "Nonfinite aim accepted.");
                Check(!M0dBallRules.RequestCurrent(m.Ball, 1, 1, 0, 0, 2), "Replayed sequence accepted.");
                Check(Match().Ball.Equals(default), "Fresh room inherited ball state.");
                Debug.Log("[M0d] Core regression PASS: 8 direction/kind/speed combinations, stationary and moving swept hit, 250ms fast segment, overlap, new wall/floor rules, exactly one HP, takeover, complete serialization, authority/pause/phase/room gate, reset generation and request replay.");
            }
            finally { UnityEngine.Object.DestroyImmediate(settings); }
        }
    }
}
