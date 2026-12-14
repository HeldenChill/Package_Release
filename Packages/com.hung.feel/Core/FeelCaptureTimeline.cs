namespace Hung.Feel
{
    /// <summary>
    /// Joins two time bases whose origins differ (real time and fixed-step capture time), so that
    /// switching between them never moves running effects forward or back.
    /// </summary>
    public struct FeelCaptureTimeline
    {
        private bool capturing;
        private float offset;
        private float last;

        public float Read(bool capturing, float raw)
        {
            if (capturing != this.capturing)
            {
                this.capturing = capturing;
                offset = last - raw;
            }
            last = raw + offset;
            return last;
        }
    }
}
