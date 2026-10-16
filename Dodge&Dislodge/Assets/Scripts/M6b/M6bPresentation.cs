using System;
using DodgeDislodge.M0b;
using DodgeDislodge.M0c;

namespace DodgeDislodge.M6b
{
    public enum M6bScreen { Hud, Preparing, RoundEnd, MatchEnd, Menu, Settings, Leave, Reconnecting, Resume, Lost, Cleaning }

    // Pure presentation arbitration, never a game transition or a second countdown.
    public static class M6bPresentation
    {
        public static M6bScreen Resolve(M0bMatchSnapshot match, M0cRecoveryStage recovery,
            bool localRetry, bool terminal, bool cleaning, bool confirmation, bool menu, bool settings)
        {
            if (cleaning) return M6bScreen.Cleaning;
            if (match.Phase == M0bPhase.MatchEnd && match.Loop.Sealed) return M6bScreen.MatchEnd;
            if (terminal || recovery == M0cRecoveryStage.Finished) return M6bScreen.Lost;
            if (confirmation) return M6bScreen.Leave;
            if (localRetry) return M6bScreen.Reconnecting;
            if (recovery == M0cRecoveryStage.ResumeCountdown) return M6bScreen.Resume;
            if (recovery == M0cRecoveryStage.Reconnecting || match.GameplayPaused) return M6bScreen.Reconnecting;
            if (settings) return M6bScreen.Settings;
            if (menu) return M6bScreen.Menu;
            if (match.Phase == M0bPhase.Preparing) return M6bScreen.Preparing;
            if (match.Phase == M0bPhase.RoundEnd) return M6bScreen.RoundEnd;
            return M6bScreen.Hud;
        }

        public static string Result(int winner, int localSlot, bool sealedResult, bool round = false)
        {
            if (!sealedResult || localSlot < 0) return "RESULT UNAVAILABLE";
            if (winner < 0) return round ? "ROUND DRAW" : "DRAW";
            return round ? winner == localSlot ? "ROUND WON" : "ROUND LOST"
                : winner == localSlot ? "VICTORY!" : "DEFEAT";
        }

        public static int Seconds(double remaining) => (int)Math.Ceiling(Math.Max(0, remaining));
        public static string Clock(double elapsed)
        {
            int seconds = (int)Math.Max(0, elapsed);
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        public static bool RematchChosen(M0bMatchSnapshot match, int slot)
            => slot >= 0 && slot < 2 && (match.Loop.RematchMask & (1 << slot)) != 0;
        public static int RematchCount(int mask) => (mask & 1) + ((mask >> 1) & 1);
    }
}
