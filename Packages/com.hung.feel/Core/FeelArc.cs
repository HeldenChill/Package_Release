using System;

namespace Hung.Feel
{
    /// <summary>Flight paths for flying pickups and icons (engine-free, 2D).</summary>
    public static class FeelArc
    {
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float OutCubic(float k) { float i = 1f - Clamp01(k); return 1f - i * i * i; }
        static float InCubic(float k) { float c = Clamp01(k); return c * c * c; }

        /// <summary>
        /// Bursts out to <c>burst</c> (out-cubic, first <paramref name="burstShare"/> of the flight),
        /// then homes in on <c>to</c> (in-cubic). Used for "meat flies to the counter".
        /// </summary>
        public static void BurstThenHome(float fromX, float fromY, float burstX, float burstY, float toX, float toY,
            float k, out float x, out float y, float burstShare = 0.35f)
        {
            float a = Clamp01(k / burstShare);
            float b = Clamp01((k - burstShare) / (1f - burstShare));
            float oa = OutCubic(a), ib = InCubic(b);
            float midX = fromX + (burstX - fromX) * oa;
            float midY = fromY + (burstY - fromY) * oa;
            x = midX + (toX - midX) * ib;
            y = midY + (toY - midY) * ib;
        }

        /// <summary>Quadratic Bezier from a through control c to b.</summary>
        public static void QuadBezier(float ax, float ay, float cx, float cy, float bx, float by, float k, out float x, out float y)
        {
            float u = 1f - k;
            x = u * u * ax + 2f * u * k * cx + k * k * bx;
            y = u * u * ay + 2f * u * k * cy + k * k * by;
        }

        /// <summary>Smoothstep travel from <c>from</c> to <c>to</c> with a sine hop of <paramref name="height"/> on y.</summary>
        public static void Hop(float fromX, float fromY, float toX, float toY, float height, float k, out float x, out float y)
        {
            k = Clamp01(k);
            float eased = k * k * (3f - 2f * k);
            x = fromX + (toX - fromX) * eased;
            y = fromY + (toY - fromY) * eased + (float)Math.Sin(k * Math.PI) * height;
        }
    }
}
