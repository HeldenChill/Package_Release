using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class EasesTests
    {
        [Test]
        public void Linear_IsIdentity()
        {
            Assert.AreEqual(0.3f, Eases.Linear(0.3f), 1e-6f);
        }

        [Test]
        public void OutQuad_Values()
        {
            Assert.AreEqual(0f, Eases.OutQuad(0f), 1e-4f);
            Assert.AreEqual(1f, Eases.OutQuad(1f), 1e-4f);
            Assert.AreEqual(0.75f, Eases.OutQuad(0.5f), 1e-4f);
        }

        [Test]
        public void CubicBezier_KnownValues()
        {
            // Popup open ease, cubic-bezier(.2, 1.56, .35, 1); frozen from the retired DOTween-path solver.
            Ease ease = Eases.CubicBezier(0.2f, 1.56f, 0.35f, 1f);
            Assert.AreEqual(0f, ease(0f), 1e-4f);
            Assert.AreEqual(1.02449346f, ease(0.25f), 1e-4f);
            Assert.AreEqual(1.08665812f, ease(0.5f), 1e-4f);
            Assert.AreEqual(1.02656114f, ease(0.75f), 1e-4f);
            Assert.AreEqual(1f, ease(1f), 1e-4f);
        }

        [Test]
        public void CubicBezier_Endpoints()
        {
            Ease ease = Eases.CubicBezier(0.5f, 0f, 0.9f, 0.4f);
            Assert.AreEqual(0f, ease(0f), 1e-6f);
            Assert.AreEqual(1f, ease(1f), 1e-6f);
        }

        [Test]
        public void Back_Values()
        {
            Assert.AreEqual(1.0876975f, Eases.OutBack(0.5f), 1e-4f);
            Assert.AreEqual(-0.0876975f, Eases.InBack(0.5f), 1e-4f);
            Assert.AreEqual(0f, Eases.OutBack(0f), 1e-4f);
            Assert.AreEqual(1f, Eases.OutBack(1f), 1e-4f);
        }

        [Test]
        public void Cubic_Values()
        {
            Assert.AreEqual(0.125f, Eases.InCubic(0.5f), 1e-4f);
            Assert.AreEqual(0.875f, Eases.OutCubic(0.5f), 1e-4f);
            Assert.AreEqual(0.0625f, Eases.InOutCubic(0.25f), 1e-4f);
            Assert.AreEqual(0.9375f, Eases.InOutCubic(0.75f), 1e-4f);
        }

        [Test]
        public void Elastic_Bounce_Values()
        {
            Assert.AreEqual(0f, Eases.OutElastic(0f), 1e-4f);
            Assert.AreEqual(1f, Eases.OutElastic(1f), 1e-4f);
            Assert.AreEqual(1.015625f, Eases.OutElastic(0.5f), 1e-4f);
            Assert.AreEqual(0.765625f, Eases.OutBounce(0.5f), 1e-4f);
            Assert.AreEqual(1f, Eases.OutBounce(1f), 1e-4f);
        }
    }
}
