using Hung.Feel.Juice;
using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelCameraShakeTests
    {
        sealed class FakeSink : IFeelCameraShakeSink
        {
            public int Calls;
            public float Amplitude, Frequency, Duration;

            public void Shake(float amplitude, float frequency, float duration)
            {
                Calls++;
                Amplitude = amplitude;
                Frequency = frequency;
                Duration = duration;
            }
        }

        [SetUp]
        public void SetUp() => FeelCameraShake.ResetForTests();

        [TearDown]
        public void TearDown() => FeelCameraShake.ResetForTests();

        [Test]
        public void Shake_NoSink_NoThrow()
        {
            Assert.DoesNotThrow(() => FeelCameraShake.Play(0.3f, 0.2f));
        }

        [Test]
        public void Shake_RoutesToSink()
        {
            var sink = new FakeSink();
            FeelCameraShake.Register(sink);
            FeelCameraShake.Play(0.25f, 0.3f);
            Assert.AreEqual(1, sink.Calls);
            Assert.AreEqual(0.25f, sink.Amplitude);
            Assert.AreEqual(100f, sink.Frequency);
            Assert.AreEqual(0.3f, sink.Duration);
        }

        [Test]
        public void Shake_Unregister_StopsRouting()
        {
            var sink = new FakeSink();
            FeelCameraShake.Register(sink);
            FeelCameraShake.Unregister(sink);
            FeelCameraShake.Play(0.25f, 0.3f);
            Assert.AreEqual(0, sink.Calls);
        }

        [Test]
        public void Shake_LastRegisteredWins()
        {
            var a = new FakeSink();
            var b = new FakeSink();
            FeelCameraShake.Register(a);
            FeelCameraShake.Register(b);
            FeelCameraShake.Play(0.1f, 0.2f);
            Assert.AreEqual(0, a.Calls);
            Assert.AreEqual(1, b.Calls);
        }
    }
}
