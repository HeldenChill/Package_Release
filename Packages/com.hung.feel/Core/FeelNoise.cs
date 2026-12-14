using System;

namespace Hung.Feel
{
    /// <summary>Deterministic 1D value noise in [-1, 1]: hashed lattice values, smoothstep between them.</summary>
    public static class FeelNoise
    {
        public static float Value1D(float x, int seed)
        {
            int i = (int)Math.Floor(x);
            float f = x - i;
            float a = Lattice(i, seed);
            float b = Lattice(i + 1, seed);
            float s = f * f * (3f - 2f * f);
            return a + (b - a) * s;
        }

        static float Lattice(int i, int seed)
        {
            unchecked
            {
                uint h = (uint)i * 0x9E3779B1u ^ (uint)seed * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 8388607.5f - 1f;
            }
        }
    }
}
