using System;
using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelWaveTests
    {
        [Test]
        public void Noise_Deterministic_SameSeed()
        {
            for (int i = 0; i < 50; i++)
            {
                float x = i * 0.37f;
                Assert.AreEqual(FeelNoise.Value1D(x, 7), FeelNoise.Value1D(x, 7));
            }
        }

        [Test]
        public void Noise_DiffersBySeed()
        {
            int differ = 0;
            for (int i = 0; i < 50; i++)
            {
                float x = i * 0.37f + 0.1f;
                if (Math.Abs(FeelNoise.Value1D(x, 1) - FeelNoise.Value1D(x, 2)) > 1e-4f) differ++;
            }
            Assert.Greater(differ, 40);
        }

        [Test]
        public void Noise_InRange()
        {
            for (int i = 0; i < 1000; i++)
            {
                float v = FeelNoise.Value1D(i * 0.123f - 40f, i % 13);
                Assert.That(v, Is.InRange(-1f, 1f));
            }
        }

        [Test]
        public void Shake_EndsAtZero()
        {
            Assert.AreEqual(0f, FeelWave.Shake(1f, 0.3f, 20f, 3), 1e-6f);
        }

        [Test]
        public void Shake_DecaysOverTime()
        {
            float early = 0f, late = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float p = i / 100f;
                float v = Math.Abs(FeelWave.Shake(p, 0.5f, 20f, 5));
                if (p <= 0.2f) early = Math.Max(early, v);
                if (p >= 0.8f) late = Math.Max(late, v);
            }
            Assert.Less(late, early);
        }

        [Test]
        public void Punch_StartsAndEndsAtZero()
        {
            Assert.AreEqual(0f, FeelWave.Punch(0f, 10, 1f), 1e-6f);
            Assert.AreEqual(0f, FeelWave.Punch(1f, 10, 1f), 1e-6f);
        }

        [Test]
        public void Punch_ElasticityZero_NoNegative()
        {
            for (int i = 0; i <= 200; i++)
                Assert.GreaterOrEqual(FeelWave.Punch(i / 200f, 10, 0f), 0f);
        }

        [Test]
        public void Punch_FirstLobePositive()
        {
            Assert.Greater(FeelWave.Punch(0.5f / 10f, 10, 1f), 0.5f);
        }
    }
}
