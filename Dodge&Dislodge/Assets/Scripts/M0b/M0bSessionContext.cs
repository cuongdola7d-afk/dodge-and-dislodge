using System.Collections.Generic;
using DodgeDislodge.M0a;
using Unity.Services.Multiplayer;

namespace DodgeDislodge.M0b
{
    // Replaceable backend metadata only; NGO ownership remains mandatory even with a test context.
    public interface IM0bSessionContext
    {
        string RoomId { get; }
        string AuthenticationId { get; }
        bool Connected { get; }
        IReadOnlyList<string> MemberIds { get; }
    }

    public sealed class M0bSessionContext : IM0bSessionContext
    {
        private M0aSessionController Controller => M0aSessionController.Instance;
        public string RoomId => Controller?.Session?.Id ?? "";
        public string AuthenticationId => Controller?.PlayerId ?? "";
        public bool Connected => Controller?.Session?.State == SessionState.Connected
            && Controller.Session.IsMember && !string.IsNullOrEmpty(AuthenticationId);
        public IReadOnlyList<string> MemberIds
        {
            get
            {
                var ids = new List<string>(2);
                if (Controller?.Session != null) foreach (var player in Controller.Session.Players) ids.Add(player.Id);
                return ids;
            }
        }
    }
}
