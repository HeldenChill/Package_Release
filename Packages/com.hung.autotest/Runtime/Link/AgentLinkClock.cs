using System;

namespace Hung.AutoTest.Link
{
    /// <summary>Seconds that stand still while an ad or another app covers the game, so a command's timeout counts only game time.</summary>
    public sealed class AgentLinkClock
    {
        private readonly Func<float> source;
        private float skipped;
        private float pausedAt;
        private bool paused;

        public AgentLinkClock(Func<float> source) => this.source = source ?? throw new ArgumentNullException(nameof(source));

        public float Now => (paused ? pausedAt : source()) - skipped;

        public bool Paused
        {
            set
            {
                if (value == paused) return;
                if (value) pausedAt = source();
                else skipped += source() - pausedAt;
                paused = value;
            }
        }
    }
}
