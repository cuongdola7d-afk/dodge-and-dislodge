using System;
using UnityEngine;

namespace DodgeDislodge.M1
{
    public static class M1CrouchRules
    {
        static float Duration(float value) => float.IsFinite(value) && value > 0 ? value : M1MovementSettings.DefaultCrouchSeconds;
        public static void Cancel(ref M1CrouchState state, double seconds)
        {
            state.Phase = M1CrouchPhase.Standing; state.Progress = 0; state.Held = false;
            state.ReleasedAt = seconds;
        }
        public static void Step(ref M1CrouchState state, M1MovementSettings settings, bool held, bool allowed, float dt, double start)
        {
            if (dt <= 0) return;
            if (!allowed) { Cancel(ref state, start); state.SampleSeconds = start + dt; return; }
            if (held != state.Held)
            {
                state.Held = held;
                if (held)
                {
                    state.AcceptedAt = start; state.EnterSeconds = Duration(settings.EnterCrouchSeconds);
                    state.Phase = M1CrouchPhase.EnteringCrouch;
                }
                else
                {
                    state.ReleasedAt = start;
                    state.ExitSeconds = Duration(settings.ExitCrouchSeconds);
                    state.Phase = state.Progress > 0 ? M1CrouchPhase.ExitingCrouch : M1CrouchPhase.Standing;
                }
            }
            float previous = state.Progress;
            if (held)
            {
                state.EnterSeconds = Duration(state.EnterSeconds);
                state.Progress = Mathf.MoveTowards(previous, 1, dt / state.EnterSeconds);
                if (state.Progress >= 1 - 1e-6f)
                {
                    if (state.Phase != M1CrouchPhase.Crouched)
                    {
                        state.CompletedAt = start + Math.Min(dt, (1 - previous) * state.EnterSeconds);
                    }
                    state.Progress = 1; state.Phase = M1CrouchPhase.Crouched;
                }
                else state.Phase = M1CrouchPhase.EnteringCrouch;
            }
            else
            {
                state.Progress = Mathf.MoveTowards(previous, 0, dt / Duration(state.ExitSeconds));
                if (state.Progress <= 1e-6f) { state.Progress = 0; state.Phase = M1CrouchPhase.Standing; }
                else state.Phase = M1CrouchPhase.ExitingCrouch;
            }
            state.SampleSeconds = start + dt;
        }
        public static bool Valid(M1CrouchState state)
        {
            if (!float.IsFinite(state.Progress) || state.Progress < 0 || state.Progress > 1
                || !float.IsFinite(state.EnterSeconds) || state.EnterSeconds < 0
                || !float.IsFinite(state.ExitSeconds) || state.ExitSeconds < 0
                || !double.IsFinite(state.SampleSeconds) || !double.IsFinite(state.AcceptedAt)
                || !double.IsFinite(state.CompletedAt) || !double.IsFinite(state.ReleasedAt)) return false;
            bool phase = state.Phase == M1CrouchPhase.Standing ? state.Progress == 0 && !state.Held
                : state.Phase == M1CrouchPhase.EnteringCrouch ? state.Progress < 1 && state.Held && state.EnterSeconds > 0
                : state.Phase == M1CrouchPhase.Crouched ? state.Progress == 1 && state.Held
                : state.Phase == M1CrouchPhase.ExitingCrouch && state.Progress > 0 && !state.Held && state.ExitSeconds > 0;
            return phase;
        }
    }
}
