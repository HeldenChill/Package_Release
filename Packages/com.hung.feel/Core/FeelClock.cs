namespace Hung.Feel
{
    /// <summary>
    /// Feel time, in seconds. Real time comes in through <see cref="Tick"/>. Two channels:
    /// <see cref="SimDt"/> (Scaled: <see cref="Speed"/>, game time scale and hit-stop apply) and
    /// <see cref="UnscaledDt"/> (real time). <see cref="Skip"/> makes the next tick deliver enough time
    /// on both channels to finish every running timeline.
    /// </summary>
    public sealed class FeelClock
    {
        const float SkipDt = 1e6f;

        bool skipPending;
        float hitStopLeft;

        public float Speed = 1f;
        public float RealDt { get; private set; }
        public float SimDt { get; private set; }
        public float UnscaledDt { get; private set; }
        public bool Skipping { get; private set; }

        /// <summary>True for a tick whose scaled time was frozen by <see cref="HitStop"/>.</summary>
        public bool InHitStop { get; private set; }

        /// <param name="realDt">Real seconds since the last tick.</param>
        /// <param name="gameScale">Game time scale (e.g. <c>Time.timeScale</c>); affects the Scaled channel only.</param>
        public void Tick(float realDt, float gameScale = 1f)
        {
            RealDt = realDt < 0f ? 0f : realDt;
            Skipping = skipPending;
            skipPending = false;
            if (Skipping)
            {
                hitStopLeft = 0f;
                InHitStop = false;
                SimDt = SkipDt;
                UnscaledDt = SkipDt;
                return;
            }

            UnscaledDt = RealDt;
            // Whole-frame hit-stop: a frame that starts with time left is frozen in full.
            if (hitStopLeft > 0f)
            {
                hitStopLeft -= RealDt;
                InHitStop = true;
                SimDt = 0f;
                return;
            }

            InHitStop = false;
            SimDt = RealDt * (Speed < 0f ? 0f : Speed) * (gameScale < 0f ? 0f : gameScale);
        }

        /// <summary>Freezes the Scaled channel for <paramref name="seconds"/>; an overlapping request keeps the longer remainder.</summary>
        public void HitStop(float seconds)
        {
            if (seconds > hitStopLeft) hitStopLeft = seconds;
        }

        public void Skip() => skipPending = true;
    }
}
