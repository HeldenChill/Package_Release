using System;

namespace Hung.Feel
{
    /// <summary>Squash-and-stretch and horizontal wobble curves (engine-free).</summary>
    public static class FeelSquash
    {
        /// <summary>Scale factors at progress <paramref name="k"/>: x stretches by w, y squashes by 0.8 w.</summary>
        public static void Squash(float k, float amp, out float sx, out float sy)
        {
            if (k < 0f || k >= 1f) { sx = 1f; sy = 1f; return; }
            float w = (float)Math.Sin(k * Math.PI * 3f) * (1f - k) * amp;
            sx = 1f + w;
            sy = 1f - w * 0.8f;
        }

        /// <summary>Horizontal offset at <paramref name="age"/> seconds; 0 outside [0, duration).</summary>
        public static float WobbleX(float age, float duration = 0.35f, float cycles = 3f, float px = 18f)
        {
            float k = age / duration;
            if (k < 0f || k >= 1f) return 0f;
            return (float)Math.Sin(k * Math.PI * 2f * cycles) * (1f - k) * px;
        }
    }
}
