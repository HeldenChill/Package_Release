using System;

namespace Hung.Feel
{
    /// <summary>Maps normalized time 0..1 to eased progress. Values above 1 mean overshoot.</summary>
    public delegate float Ease(float t);

    /// <summary>Stock eases. <see cref="CubicBezier"/> reproduces CSS cubic-bezier timing.</summary>
    public static class Eases
    {
        public static readonly Ease Linear = t => t;

        public static readonly Ease OutQuad = t => 1f - (1f - t) * (1f - t);

        const float BackC1 = 1.70158f;
        const float BackC3 = BackC1 + 1f;
        const float ElasticC4 = (float)(2.0 * Math.PI / 3.0);

        public static readonly Ease InBack = t => BackC3 * t * t * t - BackC1 * t * t;

        public static readonly Ease OutBack = t =>
        {
            float u = t - 1f;
            return 1f + BackC3 * u * u * u + BackC1 * u * u;
        };

        public static readonly Ease InCubic = t => t * t * t;

        public static readonly Ease OutCubic = t =>
        {
            float u = 1f - t;
            return 1f - u * u * u;
        };

        public static readonly Ease InOutCubic = t =>
        {
            if (t < 0.5f) return 4f * t * t * t;
            float u = -2f * t + 2f;
            return 1f - u * u * u / 2f;
        };

        public static readonly Ease OutElastic = t =>
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return (float)(Math.Pow(2.0, -10.0 * t) * Math.Sin((t * 10.0 - 0.75) * ElasticC4) + 1.0);
        };

        public static readonly Ease OutBounce = t =>
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        };

        /// <summary>CSS cubic-bezier(x1, y1, x2, y2): solve x(s) = t by Newton, then bisection; return y(s).</summary>
        public static Ease CubicBezier(float x1, float y1, float x2, float y2) =>
            t => Solve(x1, y1, x2, y2, t);

        static float Solve(float x1, float y1, float x2, float y2, float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float s = t;
            for (int i = 0; i < 8; i++)
            {
                float x = Bez(x1, x2, s) - t;
                float dx = BezD(x1, x2, s);
                if (Math.Abs(x) < 1e-5f) break;
                if (Math.Abs(dx) < 1e-6f) break;
                s -= x / dx;
            }
            if (s < 0f || s > 1f || Math.Abs(Bez(x1, x2, s) - t) > 1e-4f)
            {
                float lo = 0f, hi = 1f;
                s = t;
                for (int i = 0; i < 30; i++)
                {
                    float x = Bez(x1, x2, s);
                    if (x < t) lo = s; else hi = s;
                    s = (lo + hi) * 0.5f;
                }
            }
            return Bez(y1, y2, s);
        }

        static float Bez(float a, float b, float s)
        {
            float u = 1f - s;
            return 3f * u * u * s * a + 3f * u * s * s * b + s * s * s;
        }

        static float BezD(float a, float b, float s)
        {
            float u = 1f - s;
            return 3f * u * u * a + 6f * u * s * (b - a) + 3f * s * s * (1f - b);
        }
    }
}
