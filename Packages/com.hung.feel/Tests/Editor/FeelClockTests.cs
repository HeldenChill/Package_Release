using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelClockTests
    {
        [Test]
        public void Tick_Scaled_UsesSpeedAndGameScale()
        {
            var clock = new FeelClock { Speed = 2f };
            clock.Tick(0.1f, 0.5f);
            Assert.AreEqual(0.1f, clock.SimDt, 1e-6f);
            Assert.AreEqual(0.1f, clock.UnscaledDt, 1e-6f);
        }

        [Test]
        public void Tick_GameScaleZero_FreezesScaledOnly()
        {
            var clock = new FeelClock();
            clock.Tick(0.1f, 0f);
            Assert.AreEqual(0f, clock.SimDt, 1e-6f);
            Assert.AreEqual(0.1f, clock.UnscaledDt, 1e-6f);
        }

        [Test]
        public void HitStop_FreezesWholeFrames()
        {
            var clock = new FeelClock();
            clock.HitStop(0.085f);
            clock.Tick(0.05f);
            Assert.AreEqual(0f, clock.SimDt, 1e-6f);
            Assert.IsTrue(clock.InHitStop);
            clock.Tick(0.05f);
            Assert.AreEqual(0f, clock.SimDt, 1e-6f);
            Assert.IsTrue(clock.InHitStop);
            clock.Tick(0.05f);
            Assert.AreEqual(0.05f, clock.SimDt, 1e-6f);
            Assert.IsFalse(clock.InHitStop);
        }

        [Test]
        public void HitStop_Overlapping_TakesMax()
        {
            var clock = new FeelClock();
            clock.HitStop(0.1f);
            clock.Tick(0.05f);
            clock.HitStop(0.02f);
            clock.Tick(0.03f);
            Assert.IsTrue(clock.InHitStop, "remaining 0.05 must win over 0.02");
            clock.Tick(0.03f);
            Assert.IsTrue(clock.InHitStop, "0.02 still left: whole frame frozen");
            clock.Tick(0.03f);
            Assert.IsFalse(clock.InHitStop);
            Assert.AreEqual(0.03f, clock.SimDt, 1e-6f);
        }

        [Test]
        public void Skip_ClearsHitStop()
        {
            var clock = new FeelClock();
            clock.HitStop(1f);
            clock.Skip();
            clock.Tick(0.01f);
            Assert.GreaterOrEqual(clock.SimDt, 1e5f);
            Assert.IsFalse(clock.InHitStop);
        }
    }
}
