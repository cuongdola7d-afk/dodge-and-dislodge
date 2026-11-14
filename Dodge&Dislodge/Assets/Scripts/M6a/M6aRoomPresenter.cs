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
        public struct Card { public string Name, State, PlayerId, Outfit, Hair, Accessory; public byte Character; public bool You, Ready, Empty, Synchronized, HasAppearance; }
        public Card Player(int slot)
        {
            var empty = new Card { Name = "OPEN SLOT", State = "Share the room code", Empty = true };
            if (c?.Session == null) return empty;
            string left=Match?.Ready==true?Match.Snapshot.Left.AuthenticationId.ToString():"";
            string right=Match?.Ready==true?Match.Snapshot.Right.AuthenticationId.ToString():"";
            // Membership can precede authority slot assignment. Show CONNECTING for that
            // real member, rather than claiming an occupied room still has an OPEN SLOT.
            if(string.IsNullOrEmpty(left))foreach(var member in c.Session.Players)if(member.Id!=right){left=member.Id;break;}
            if(string.IsNullOrEmpty(right))foreach(var member in c.Session.Players)if(member.Id!=left){right=member.Id;break;}
            string id=slot==0?left:right;
            foreach (var player in c.Session.Players)
                if (player.Id == id)
                {
                    bool synchronized = c.MemberReadiness(id) == M0aMemberReadiness.Ready;
                    bool ready = synchronized && Match?.Ready == true && Match.Snapshot.Loop.Ready(slot);
                    byte character=0;bool appearance=false;string outfit=DodgeDislodge.M1.M1OutfitCatalog.Default(0),hair=DodgeDislodge.M1.M1HairCatalog.Default(0),accessory=DodgeDislodge.M1.M1AccessoryCatalog.None;
                    if(c.Netcode?.SpawnManager!=null)foreach(var obj in c.Netcode.SpawnManager.SpawnedObjects.Values)
                    { var capsule=obj.GetComponent<M0aCapsule>();if(capsule&&capsule.AuthenticationId==id){character=capsule.CharacterChoice;outfit=capsule.OutfitId;hair=capsule.HairId;accessory=capsule.AccessoryId;appearance=true;break;} }
                    return new Card {
                        Name = player.Properties.TryGetValue(M0aLocalSettings.DisplayNameKey, out var prop) ? prop.Value : "Player",
                        PlayerId=id, Character=character, Outfit=outfit, Hair=hair, Accessory=accessory, HasAppearance=appearance, Synchronized=synchronized,
                        You = id == c.PlayerId, Ready = ready,
                        State = !synchronized ? "Connecting / synchronizing..." : ready ? "READY" : "NOT READY"
                    };
                }
            return empty;
        }
    }
}
