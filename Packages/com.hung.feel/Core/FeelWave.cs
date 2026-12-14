using System;

namespace Hung.Feel
{
    /// <summary>
    /// Unit-strength offset curves over normalized time p (0..1). Both return 0 at p = 1 so the
    /// target lands back on its origin; the caller multiplies by its strength.
    /// </summary>
    public static class FeelWave
    {
        /// <summary>Noise shake that fades linearly to zero.</summary>
        public static float Shake(float p, float duration, float frequency, int seed)
        {
            if (p >= 1f) return 0f;
            return FeelNoise.Value1D(p * duration * frequency, seed) * (1f - p);
        }

        /// <summary>
        /// Damped oscillation: <paramref name="vibrato"/> half-waves, the first toward the punch. Negative
        /// lobes are scaled by <paramref name="elasticity"/> (0 = never swings past the origin).
        /// </summary>
        public static float Punch(float p, int vibrato, float elasticity)
        {
            if (p <= 0f || p >= 1f) return 0f;
            float s = (float)Math.Sin(p * Math.PI * Math.Max(1, vibrato));
            if (s < 0f) s *= elasticity < 0f ? 0f : elasticity > 1f ? 1f : elasticity;
            return s * (1f - p);
        }
    }
}
