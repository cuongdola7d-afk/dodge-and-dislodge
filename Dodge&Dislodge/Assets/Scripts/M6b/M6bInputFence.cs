namespace DodgeDislodge.M6b
{
    // UI close/resume cannot reuse a held action. The neutral frame is consumed too.
    public sealed class M6bInputFence
    {
        bool pending = true;
        public void Fence() => pending = true;
        public bool Block(bool overlay, bool focused, bool actionHeld)
        {
            if (overlay || !focused) { pending = true; return true; }
            if (!pending) return false;
            if (!actionHeld) pending = false;
            return true;
        }
    }
}
