using System;

namespace Hung.Feel
{
    /// <summary>Damped spring around 1: scale factor after an impulse of <c>velocity</c>.</summary>
    public static class FeelSpring
    {
        public static float Evaluate(float t, float velocity, float damping = 0.4f, float frequencyHz = 6f)
        {
            if (t <= 0f) return 1f;

            float w = 2f * (float)Math.PI * frequencyHz;
            float wd = w * (float)Math.Sqrt(Math.Max(0.0001f, 1f - damping * damping));
            float decay = (float)Math.Exp(-damping * w * t);
            float osc = (float)Math.Sin(wd * t);

            return 1f + (velocity / wd) * decay * osc;
        }
    }
}
