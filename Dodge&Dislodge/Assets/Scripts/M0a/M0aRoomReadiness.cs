namespace DodgeDislodge.M0a
{
    public enum M0aMemberReadiness { LobbyOnly, Synchronizing, Ready, MatchStopped }

    // Lobby admission precedes NGO scene/player/snapshot synchronization.
    // Membership and M0b.Present must never be counted as a ready gameplay peer.
    public static class M0aRoomReadiness
    {
        public static M0aMemberReadiness Evaluate(bool networkConnected, bool currentSnapshot, bool stopped)
            => !networkConnected ? M0aMemberReadiness.LobbyOnly
             : stopped ? M0aMemberReadiness.MatchStopped
             : currentSnapshot ? M0aMemberReadiness.Ready : M0aMemberReadiness.Synchronizing;
        public static string Label(M0aMemberReadiness state)
            => state == M0aMemberReadiness.Ready ? "Ready"
             : state == M0aMemberReadiness.MatchStopped ? "Match stopped"
             : state == M0aMemberReadiness.Synchronizing ? "Receiving snapshot"
             : "Joining / not connected to game";
    }
}
