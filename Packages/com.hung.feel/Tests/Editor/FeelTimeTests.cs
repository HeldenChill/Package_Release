using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelTimeTests
    {
        [Test]
        public void CaptureTimeline_SameBase_PassesRaw()
        {
            var tl = new FeelCaptureTimeline();
            Assert.AreEqual(1f, tl.Read(false, 1f), 1e-6f);
            Assert.AreEqual(2.5f, tl.Read(false, 2.5f), 1e-6f);
        }

        [Test]
        public void Capture_ToggleMidEffect_NoJump()
        {
            var tl = new FeelCaptureTimeline();
            Assert.AreEqual(10f, tl.Read(false, 10f), 1e-5f);
            Assert.AreEqual(10f, tl.Read(true, 0.1f), 1e-5f);
            Assert.AreEqual(10.1f, tl.Read(true, 0.2f), 1e-5f);
            Assert.AreEqual(10.1f, tl.Read(false, 50f), 1e-5f);
            Assert.AreEqual(10.6f, tl.Read(false, 50.5f), 1e-5f);
        }

        [Test]
        public void Cue_FiresOnceWhenDue()
        {
            var cue = new FeelCue();
            cue.Schedule(1f, 0.5f);
            Assert.IsTrue(cue.Pending);
            Assert.IsFalse(cue.TryFire(1.4f));
            Assert.IsTrue(cue.TryFire(1.5f));
            Assert.IsFalse(cue.TryFire(2f));
            Assert.IsFalse(cue.Pending);
        }

        [Test]
        public void Cue_Cancel_NeverFires()
        {
            var cue = new FeelCue();
            cue.Schedule(0f, 1f);
            cue.Cancel();
            Assert.IsFalse(cue.TryFire(99f));
        }
    }
}
