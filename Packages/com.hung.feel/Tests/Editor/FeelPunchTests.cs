using System;
using Hung.Feel.Juice;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hung.Feel.Tests
{
    public sealed class FeelPunchTests
    {
        [Test]
        public void Squash_MatchesStallFormula()
        {
            const float amp = 0.286f;
            foreach (float k in new[] { 0.1f, 0.25f, 0.5f, 0.9f })
            {
                FeelSquash.Squash(k, amp, out float sx, out float sy);
                float w = (float)Math.Sin(k * Math.PI * 3f) * (1f - k) * amp;
                Assert.AreEqual(1f + w, sx, 1e-6f, "sx at " + k);
                Assert.AreEqual(1f - w * 0.8f, sy, 1e-6f, "sy at " + k);
            }
            FeelSquash.Squash(1f, amp, out float ex, out float ey);
            Assert.AreEqual(1f, ex);
            Assert.AreEqual(1f, ey);
        }

        [Test]
        public void Wobble_DefaultMatchesStall()
        {
            float k = 0.1f / 0.35f;
            float expected = (float)Math.Sin(k * Math.PI * 6f) * (1f - k) * 18f;
            Assert.AreEqual(expected, FeelSquash.WobbleX(0.1f), 1e-5f);
            Assert.AreEqual(0f, FeelSquash.WobbleX(0.35f));
        }

        [Test]
        public void Spring_MatchesOld()
        {
            Assert.AreEqual(1f, FeelSpring.Evaluate(0f, 2f));
            const float t = 0.1f, v = 2f, damping = 0.4f, hz = 6f;
            float w = 2f * Mathf.PI * hz;
            float wd = w * Mathf.Sqrt(Mathf.Max(0.0001f, 1f - damping * damping));
            float expected = 1f + (v / wd) * Mathf.Exp(-damping * w * t) * Mathf.Sin(wd * t);
            Assert.AreEqual(expected, FeelSpring.Evaluate(t, v), 1e-5f);
        }

        GameObject go;
        float now;

        [SetUp]
        public void SetUp() => now = 0f;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        FeelPunch MakePunch(Vector3 scale)
        {
            go = new GameObject("PunchTest", typeof(RectTransform));
            go.transform.localScale = scale;
            var punch = go.AddComponent<FeelPunch>();
            punch.Now = () => now;
            punch.PopScale = 1.3f;
            return punch;
        }

        [Test]
        public void FeelPunch_EndsAtRestScale()
        {
            var punch = MakePunch(new Vector3(2f, 2f, 1f));
            punch.Punch();
            now = 0.1f;
            punch.Tick();
            Assert.AreNotEqual(new Vector3(2f, 2f, 1f), go.transform.localScale);
            now = 0.5f;
            punch.Tick();
            Assert.AreEqual(new Vector3(2f, 2f, 1f), go.transform.localScale);
        }

        [Test]
        public void FeelPunch_UnscaledChannel_RunsAtGameScaleZero()
        {
            float saved = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                var punch = MakePunch(Vector3.one);
                punch.Punch();
                now = 0.05f;
                punch.Tick();
                Assert.AreNotEqual(Vector3.one, go.transform.localScale);
            }
            finally { Time.timeScale = saved; }
        }

        [Test]
        public void FeelPunch_TargetDestroyed_NoThrow()
        {
            var punch = MakePunch(Vector3.one);
            punch.Punch();
            punch.Wobble();
            Object.DestroyImmediate(go);
            go = null;
            Assert.DoesNotThrow(() => FeelPivot.IsActiveOn(null));
        }

        [Test]
        public void Pivot_TwoBegins_OneEnd_KeepsOffset()
        {
            go = new GameObject("PivotTest");
            go.transform.localPosition = new Vector3(1f, 2f, 0f);
            FeelPivot.Begin(go.transform);
            FeelPivot.Begin(go.transform);
            FeelPivot.End(go.transform);
            Assert.IsTrue(FeelPivot.IsActiveOn(go.transform));
            go.transform.localPosition = new Vector3(9f, 9f, 0f);
            FeelPivot.End(go.transform);
            Assert.IsFalse(FeelPivot.IsActiveOn(go.transform));
            Assert.AreEqual(new Vector3(1f, 2f, 0f), go.transform.localPosition);
        }
    }
}
