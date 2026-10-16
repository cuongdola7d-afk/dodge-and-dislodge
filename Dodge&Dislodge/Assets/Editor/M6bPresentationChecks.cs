using System;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;
using DodgeDislodge.M0d;
using DodgeDislodge.M2;
using DodgeDislodge.M4a;
using DodgeDislodge.M6b;

namespace DodgeDislodge.Editor
{
    public static class M6bPresentationChecks
    {
        static void Check(bool value, string message) { if (!value) throw new InvalidOperationException("[M6b] " + message); }
        public static void Run()
        {
            var s = M0bMatchRules.Create("presentation-check", "local", 0);
            s.Round = 1; s.Phase = M0bPhase.Playing;
            // Concurrent events: a stale open menu must never conceal recovery/terminal or cleanup.
            Check(M6bPresentation.Resolve(s, M0cRecoveryStage.Reconnecting, false, false, false, false, true, true) == M6bScreen.Reconnecting, "recovery overrides local settings");
            Check(M6bPresentation.Resolve(s, M0cRecoveryStage.Reconnecting, true, false, false, true, true, false) == M6bScreen.Leave, "explicit recovery-leave confirmation");
            Check(M6bPresentation.Resolve(s, M0cRecoveryStage.Finished, false, true, false, true, true, false) == M6bScreen.Lost, "terminal invalidates stale confirmation");
            s.Phase = M0bPhase.MatchEnd; s.Loop.MatchGeneration = s.Loop.ResultMatch = 7; s.Loop.Reason = M4aEndReason.ReconnectTimeout;
            Check(M6bPresentation.Resolve(s, M0cRecoveryStage.Finished, false, true, false, true, true, false) == M6bScreen.MatchEnd, "sealed result wins over local connection-loss view");
            Check(M6bPresentation.Resolve(s, M0cRecoveryStage.Finished, false, true, true, true, true, false) == M6bScreen.Cleaning, "in-flight Leave cannot be replaced by result buttons");
            Check(M6bPresentation.Result(0, 0, false) == "RESULT UNAVAILABLE", "no winner inferred from local stop");
            Check(M6bPresentation.Result(-1, 1, true) == "DRAW" && M6bPresentation.Result(0, 1, true) == "DEFEAT", "local perspective");
            s.Loop.RematchMask = 2;
            Check(!M6bPresentation.RematchChosen(s, 0) && M6bPresentation.RematchChosen(s, 1) && M6bPresentation.RematchCount(2) == 1, "peer ACK is not local rematch ACK");
            s.GameplayPaused = true; s.Phase = M0bPhase.RoundEnd; s.FrozenPhaseSeconds = 1.2;
            Check(s.PhaseRemaining(100) == s.PhaseRemaining(200), "UI reads frozen phase duration");
            Check(M6bPresentation.Seconds(-1) == 0 && M6bPresentation.Seconds(.1) == 1, "display cannot count negative or finish early");

            // Exercise the REAL charge state with the new release fence (not a second throw implementation).
            var fence = new M6bInputFence(); var charge = new M2ChargeState();
            Check(fence.Block(false, true, false), "initial neutral frame consumed");
            Check(!fence.Block(false, true, false), "next neutral frame enables play");
            charge.Update(true, false, true, false, false, true, true, false, true, 1, .1f, 1, out _, out _);
            Check(charge.Active, "charge fixture started");
            bool blocked = fence.Block(true, true, true);
            bool fired = charge.Update(true, false, false, false, false, !blocked, true, false, true, 1, .1f, 1, out _, out _);
            Check(!fired && !charge.Active, "menu gate cancels active charge");
            Check(fence.Block(false, true, true), "close cannot reuse held action");
            blocked = fence.Block(false, true, false);
            fired = charge.Update(false, false, false, false, false, !blocked, true, false, true, 1, .1f, 1, out _, out _);
            Check(!fired && blocked, "release after close does not throw");
            Check(!fence.Block(false, true, false), "control returns after release");
            Check(fence.Block(false, false, false) && fence.Block(false, true, true), "focus loss fences action held on return");
            UnityEngine.Debug.Log("[M6b] Presentation policy + real charge/focus fence checks PASS; not rendered GUI.");
        }
    }
}
