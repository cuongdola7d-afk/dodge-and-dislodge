using System;
using System.Collections.Generic;
using Unity.Collections;

namespace DodgeDislodge.M0b
{
    public enum M0bDebugOperation { Hp, Wins, Phase, NextRound }

    public static class M0bMatchRules
    {
        public const int MaximumHp = 3; // Shared by authority reset/healing and presentation.
        public static bool CanWrite(bool spawned, bool connected, bool objectOwner, bool sessionOwner,
            ulong localClient, ulong objectClient, ulong sessionClient) =>
            spawned && connected && objectOwner && sessionOwner
            && localClient == objectClient && localClient == sessionClient;

        public static M0bMatchSnapshot Create(string roomId, string creatorId, double now) =>
            new M0bMatchSnapshot
            {
                RoomId = new FixedString64Bytes(roomId),
                WriterAuthenticationId = new FixedString64Bytes(creatorId),
                Left = new M0bPlayerSlot { AuthenticationId = new FixedString64Bytes(creatorId), Present = true, Hp = MaximumHp },
                Right = new M0bPlayerSlot { Hp = MaximumHp },
                Phase = M0bPhase.Waiting, PhaseStartedAt = now, Revision = 1
            };

        public static bool TakeOver(ref M0bMatchSnapshot state, string actor, bool authorized)
        {
            if (!authorized || !state.Initialized || string.IsNullOrEmpty(actor)
                || state.WriterAuthenticationId.ToString() == actor) return false;
            state.WriterAuthenticationId = new FixedString64Bytes(actor);
            state.Revision = checked(state.Revision + 1);
            return true; // Keep every gameplay field and clock anchor exactly as received.
        }

        public static bool Reconcile(ref M0bMatchSnapshot state, IReadOnlyList<string> members, string actor, bool authorized)
        {
            if (!authorized || !state.Initialized) return false;
            var before = state;
            state.Left.Present = Contains(members, state.Left.AuthenticationId.ToString());
            state.Right.Present = Contains(members, state.Right.AuthenticationId.ToString());
            foreach (var id in members)
            {
                if (string.IsNullOrEmpty(id) || state.FindSlot(id) >= 0) continue;
                int slot = !state.Left.Present ? 0 : !state.Right.Present ? 1 : -1;
                if (slot < 0) continue;
                if(state.Loop.Enabled){if(slot==0)state.Loop.LeftReady=false;else state.Loop.RightReady=false;state.Loop.LobbyGeneration++;}
                var replacement = new M0bPlayerSlot { AuthenticationId = new FixedString64Bytes(id), Present = true, Hp = MaximumHp };
                if(state.Loop.Enabled)replacement.Wins=state.Slot(slot).Wins;
                if (slot == 0) state.Left = replacement; else state.Right = replacement;
            }
            if (state.Equals(before)) return false;
            Publish(ref state, actor);
            return true;
        }

        private static bool Contains(IReadOnlyList<string> members, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (var member in members) if (member == id) return true;
            return false;
        }

        public static bool Debug(ref M0bMatchSnapshot state, M0bDebugOperation operation, int target, int value,
            string actor, bool authorized, double now)
        {
            if (!authorized || !state.Initialized || string.IsNullOrEmpty(actor)) return false;
            var next = state;
            switch (operation)
            {
                case M0bDebugOperation.Hp:
                case M0bDebugOperation.Wins:
                    if (target < 0 || target > 1) return false;
                    var slot = next.Slot(target);
                    if (slot.AuthenticationId.Length == 0) return false;
                    if (operation == M0bDebugOperation.Hp) slot.Hp = Math.Clamp(value, 0, MaximumHp);
                    else slot.Wins = Math.Clamp(value, 0, MaximumHp);
                    if (target == 0) next.Left = slot; else next.Right = slot;
                    break;
                case M0bDebugOperation.Phase:
                    if (!Enum.IsDefined(typeof(M0bPhase), (byte)value) || value < 0 || value > 4) return false;
                    if (next.Phase == (M0bPhase)value) return false;
                    FreezeClock(ref next, now);
                    next.Phase = (M0bPhase)value;
                    next.PhaseStartedAt = now;
                    if (next.Round == 0 && next.Phase != M0bPhase.Waiting) next.Round = 1;
                    break;
                case M0bDebugOperation.NextRound:
                    if (next.Round >= 5) return false;
                    FreezeClock(ref next, now);
                    next.Round++;
                    next.Left.Hp = next.Right.Hp = MaximumHp;
                    next.RoundSeconds = 0;
                    next.Phase = M0bPhase.Preparing;
                    next.PhaseStartedAt = now;
                    break;
                default: return false;
            }
            if (next.Equals(state)) return false;
            Publish(ref next, actor);
            state = next;
            return true;
        }

        private static void FreezeClock(ref M0bMatchSnapshot state, double now)
        {
            state.RoundSeconds = state.RoundElapsed(now);
            state.MatchSeconds = state.MatchElapsed(now);
        }
        private static void Publish(ref M0bMatchSnapshot state, string actor)
        {
            state.WriterAuthenticationId = new FixedString64Bytes(actor);
            state.Revision = checked(state.Revision + 1);
        }
    }
}
