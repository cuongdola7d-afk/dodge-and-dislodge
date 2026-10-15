using System;
using System.Threading.Tasks;
using DodgeDislodge.M0a;
using DodgeDislodge.M0b;
using DodgeDislodge.M4a;
namespace DodgeDislodge.M6a
{
    // No network state lives in the view. All mutations use the existing controller/authority RPC.
    public sealed class M6aRoomPresenter
    {
        readonly M0aSessionController c;
        public M6aRoomPresenter(M0aSessionController controller) { c = controller; }
        public bool Busy => c == null || c.UiBusy;
        public bool HasRoom => c?.Session != null;
        public bool Recovering => c?.Recovery.IsRecovering == true || c?.Recovery.ActiveMatch == true;
        public string Status => c?.UiStatus ?? "Loading room services...";
        public M0bMatchState Match => M0bMatchState.FindFor(c?.Netcode);
        public bool Waiting => HasRoom && (Match?.Ready != true || Match.Snapshot.Phase == M0bPhase.Waiting);
        public string Code => c?.Session?.Code ?? "";
        public static string Validate(string name, string code, bool create)
        {
            if (string.IsNullOrWhiteSpace(M0aLocalSettings.CleanDisplayName(name))) return "Enter a player name.";
            if (create) return "";
            string normalized = (code ?? "").Trim();
            if (normalized.Length == 0) return "Enter a room code.";
            if (normalized.Length > 20) return "Room code is too long.";
            foreach (char ch in normalized)
                if (!char.IsLetterOrDigit(ch) || ch > 127) return "Use letters and numbers for the room code.";
            return "";
        }
        public Task Connect(string name, string code, bool create) => c.RequestUiConnectAsync(name, code, create);
        public Task Cancel() => c.CancelUiConnectAsync();
        public Task Leave() => c.RequestUiLeaveAsync();
        public bool CanReady => !M6aJoinDiagnostic.BlocksMatch && !Busy && Waiting && Match?.Ready == true
            && c.MemberReadiness(c.PlayerId) == M0aMemberReadiness.Ready && c.Recovery.AllowsGameplay;
        public bool LocalReady => CanReady && Match.Snapshot.Loop.Ready(Match.FindSlot(c.PlayerId));
        public void Ready() { if (CanReady) M4aMatchLoop.Find(c.Netcode)?.RequestReady(!LocalReady); }
        public struct Card { public string Name, State; public bool You, Ready, Empty; }
        public Card Player(int slot)
        {
            var empty = new Card { Name = "Waiting for player", State = "Share the room code", Empty = true };
            if (c?.Session == null || Match?.Ready != true) return empty;
            string id = (slot == 0 ? Match.Snapshot.Left.AuthenticationId : Match.Snapshot.Right.AuthenticationId).ToString();
            foreach (var player in c.Session.Players)
                if (player.Id == id)
                {
                    bool synchronized = c.MemberReadiness(id) == M0aMemberReadiness.Ready;
                    bool ready = synchronized && Match.Snapshot.Loop.Ready(slot);
                    return new Card {
                        Name = player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey, out var prop) ? prop.Value : "Player",
                        You = id == c.PlayerId, Ready = ready,
                        State = !synchronized ? "Connecting / synchronizing..." : ready ? "READY" : "NOT READY"
                    };
                }
            return empty;
        }
    }
}
