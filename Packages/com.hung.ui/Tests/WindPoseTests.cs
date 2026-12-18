using System;
using NUnit.Framework;
using UnityEngine;

namespace Hung.UI.Tests
{
    public sealed class WindPoseTests
    {
        private const float Waiting = -1f;
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        [TestCase(.18f, Waiting, 0f, -1f)]
        [TestCase(.78f, Waiting, 0f, 0f)]
        [TestCase(.98f, Waiting, .2f, 0f)]
        [TestCase(5f, Waiting, .2f, 0f)]
        [TestCase(5f, 0f, 0f, 0f)]
        [TestCase(5f, 0f, .2f, 0f)]
        [TestCase(5f, .58f, 0f, 1f)]
        [TestCase(5f, .78f, .2f, 1f)]
        public void Position_at_the_key_moments(float time, float outTime, float lag, float expected)
        {
            Assert.AreEqual(expected, WindPose.Position(time, outTime, lag), 1e-4f);
        }

        // time, outTime, lag, pos(), gust() of wind-transitions.html
        [TestCase(0.3f, -0.98f, 0.0f, -0.4224f, 0.80274f)]
        [TestCase(0.42f, -0.86f, 0.0f, -0.1152f, 0.99131f)]
        [TestCase(0.6f, -0.68f, 0.0f, 0.0171f, 0.80397f)]
        [TestCase(0.9f, -0.38f, 0.0f, 0.0f, 0.19288f)]
        [TestCase(1.4f, 0.12f, 0.0f, -0.0217f, 0.94629f)]
        [TestCase(1.6f, 0.32f, 0.0f, 0.04514f, 0.88288f)]
        [TestCase(1.8f, 0.52f, 0.0f, 0.64582f, 0.41238f)]
        [TestCase(0.3f, -0.98f, 0.07f, -0.72124f, 0.80274f)]
        [TestCase(0.42f, -0.86f, 0.07f, -0.26622f, 0.99131f)]
        [TestCase(0.6f, -0.68f, 0.07f, -0.00145f, 0.80397f)]
        [TestCase(0.9f, -0.38f, 0.07f, 0.0f, 0.19288f)]
        [TestCase(1.4f, 0.12f, 0.07f, -0.00547f, 0.94629f)]
        [TestCase(1.6f, 0.32f, 0.07f, -0.01506f, 0.88288f)]
        [TestCase(1.8f, 0.52f, 0.07f, 0.34561f, 0.41238f)]
        [TestCase(0.3f, -0.98f, 0.2f, -1.0f, 0.80274f)]
        [TestCase(0.42f, -0.86f, 0.2f, -0.77239f, 0.99131f)]
        [TestCase(0.6f, -0.68f, 0.2f, -0.15109f, 0.80397f)]
        [TestCase(0.9f, -0.38f, 0.2f, 0.00841f, 0.19288f)]
        [TestCase(1.4f, 0.12f, 0.2f, 0.0f, 0.94629f)]
        [TestCase(1.6f, 0.32f, 0.2f, -0.0217f, 0.88288f)]
        [TestCase(1.8f, 0.52f, 0.2f, 0.04514f, 0.41238f)]
        public void Golden_samples_match_demo(float time, float outTime, float lag, float position, float gust)
        {
            Assert.AreEqual(position, WindPose.Position(time, outTime, lag), 1e-3f);
            Assert.AreEqual(gust, WindPose.Gust(time, outTime), 1e-3f);
        }

        private WindTransition NewTransition()
        {
            go = new GameObject("Wind", typeof(RectTransform));
            return go.AddComponent<WindTransition>();
        }

        private static int Run(WindTransition wind, float dt, Func<bool> done)
        {
            int steps = 0;
            while (!done() && steps < 1000) { wind.Advance(dt); steps++; }
            return steps;
        }

        [Test]
        public void Intro_then_outro_complete_at_their_times()
        {
            WindTransition wind = NewTransition();
            bool covered = false, gone = false;

            wind.PlayIntro(() => covered = true);
            Assert.AreEqual(WindPose.IntroTime, Run(wind, .01f, () => covered) * .01f, .02f);
            for (int i = 0; i < 50; i++) wind.Advance(.01f);   // a long hold
            wind.PlayOutro(() => gone = true);
            Assert.AreEqual(WindPose.OutroTime, Run(wind, .01f, () => gone) * .01f, .02f);
        }

        [Test]
        public void Interrupt_never_calls_back()
        {
            WindTransition wind = NewTransition();
            bool called = false;
            wind.PlayIntro(() => called = true);
            wind.Interrupt();
            for (int i = 0; i < 100; i++) wind.Advance(.03f);
            Assert.IsFalse(called);
        }

        private sealed class CountingPart : MonoBehaviour, IWindPart
        {
            public int Samples;
            public void Sample(in WindFrame frame) => Samples++;
        }

        /// <summary>It also runs while the screen is being destroyed, when parts must not switch objects.</summary>
        [Test]
        public void Interrupt_leaves_the_parts_alone()
        {
            WindTransition wind = NewTransition();
            var part = go.AddComponent<CountingPart>();
            wind.PlayIntro(null);
            int before = part.Samples;
            wind.Interrupt();
            Assert.AreEqual(before, part.Samples);
        }

        [Test]
        public void Large_step_is_limited()
        {
            WindTransition wind = NewTransition();
            bool covered = false;
            wind.PlayIntro(() => covered = true);
            wind.Advance(10f);
            Assert.IsFalse(covered, "a stalled frame must not skip the motion");
        }
    }
}
