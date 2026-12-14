using System;

namespace Hung.Feel
{
    /// <summary>One bouncing piece of a pickup fountain, in the caller's local units.</summary>
    public struct FeelFountainPiece
    {
        public float X, Y, Vx, Vy, Angle, Spin;
        public int Bounces;
    }

    /// <summary>Pickup fountain: split an amount into pieces, count shown as they land, bounce physics.</summary>
    public static class FeelFountain
    {
        /// <summary>Splits <paramref name="amount"/> into at most <paramref name="maxPieces"/> parts; the remainder goes to the last.</summary>
        public static int[] Split(int amount, int maxPieces)
        {
            if (amount <= 0) return new int[0];
            int n = Math.Min(amount, maxPieces);
            int[] result = new int[n];
            int baseAmount = amount / n;
            for (int i = 0; i < n; i++) result[i] = baseAmount;
            result[n - 1] += amount % n;
            return result;
        }

        /// <summary>Counter value once <paramref name="landed"/> pieces have arrived.</summary>
        public static int Shown(int start, int[] split, int landed)
        {
            if (split == null || split.Length == 0) return start;
            int clamped = Math.Max(0, Math.Min(landed, split.Length));
            int sum = 0;
            for (int i = 0; i < clamped; i++) sum += split[i];
            return start + sum;
        }

        public static void Step(ref FeelFountainPiece p, float dt, float floorY, float gravity, float restitution,
            float frictionX, float spinDamp, int maxBounces, float maxDt)
        {
            dt = Math.Min(dt, maxDt);
            p.Vy -= gravity * dt;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Angle += p.Spin * dt;
            if (p.Y < floorY && p.Vy < 0f)
            {
                p.Y = floorY;
                p.Bounces++;
                p.Vx *= frictionX;
                p.Spin *= spinDamp;
                p.Vy = p.Bounces >= maxBounces ? 0f : -p.Vy * restitution;
            }
        }
    }
}
