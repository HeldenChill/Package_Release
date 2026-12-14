namespace Hung.Feel
{
    /// <summary>One delayed beat: fires once when due unless cancelled. Caller supplies the clock.</summary>
    public struct FeelCue
    {
        private float at;
        private bool pending;

        public bool Pending => pending;

        public void Schedule(float now, float delay)
        {
            at = now + delay;
            pending = true;
        }

        public void Cancel() => pending = false;

        public bool TryFire(float now)
        {
            if (!pending || now < at) return false;
            pending = false;
            return true;
        }
    }
}
