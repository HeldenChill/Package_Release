using System;
using Hung.Feel.Juice;
using Hung.Feel.Unity;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hung.Feel.Tests
{
    public sealed class FeelArcTests
    {
        static float OutCubic(float k) { float i = 1f - Mathf.Clamp01(k); return 1f - i * i * i; }
        static float InCubic(float k) { float c = Mathf.Clamp01(k); return c * c * c; }

        [Test]
        public void Arc_MatchesMeatFlyPos()
        {
            Vector2 from = new Vector2(10f, 20f), burst = new Vector2(-50f, 300f), to = new Vector2(400f, 900f);
            foreach (float k in new[] { 0f, 0.2f, 0.35f, 0.7f, 1f })
            {
                float a = Mathf.Clamp01(k / 0.35f), b = Mathf.Clamp01((k - 0.35f) / 0.65f);
                Vector2 mid = Vector2.LerpUnclamped(from, burst, OutCubic(a));
                Vector2 expected = Vector2.LerpUnclamped(mid, to, InCubic(b));
                FeelArc.BurstThenHome(from.x, from.y, burst.x, burst.y, to.x, to.y, k, out float x, out float y);
                Assert.AreEqual(expected.x, x, 1e-3f, "x at " + k);
                Assert.AreEqual(expected.y, y, 1e-3f, "y at " + k);
            }
        }

        [Test]
        public void Arc_QuadBezier_Endpoints()
        {
            FeelArc.QuadBezier(0f, 0f, 5f, 10f, 10f, 0f, 0f, out float x0, out float y0);
            FeelArc.QuadBezier(0f, 0f, 5f, 10f, 10f, 0f, 1f, out float x1, out float y1);
            FeelArc.QuadBezier(0f, 0f, 5f, 10f, 10f, 0f, 0.5f, out float xm, out float ym);
            Assert.AreEqual(0f, x0); Assert.AreEqual(0f, y0);
            Assert.AreEqual(10f, x1); Assert.AreEqual(0f, y1);
            Assert.AreEqual(5f, xm, 1e-5f); Assert.AreEqual(5f, ym, 1e-5f);
        }

        [Test]
        public void Arc_Hop_MatchesAutoPlaceOffset()
        {
            const float fx = -300f, fy = 120f, h = 80f;
            foreach (float k in new[] { 0f, 0.25f, 0.5f, 1f })
            {
                float eased = k * k * (3f - 2f * k);
                float ex = Mathf.LerpUnclamped(fx, 0f, eased);
                float ey = Mathf.LerpUnclamped(fy, 0f, eased) + Mathf.Sin(k * Mathf.PI) * h;
                FeelArc.Hop(fx, fy, 0f, 0f, h, k, out float x, out float y);
                Assert.AreEqual(ex, x, 1e-3f);
                Assert.AreEqual(ey, y, 1e-3f);
            }
        }

        [Test]
        public void Fountain_Split_SumsToAmount_CapsPieces()
        {
            int[] s = FeelFountain.Split(40, 16);
            Assert.AreEqual(16, s.Length);
            int sum = 0; foreach (int v in s) sum += v;
            Assert.AreEqual(40, sum);
            Assert.AreEqual(0, FeelFountain.Split(0, 16).Length);
            Assert.AreEqual(154, FeelFountain.Shown(138, FeelFountain.Split(16, 16), 99));
        }

        [Test]
        public void Fountain_Step_BouncesThenRests()
        {
            var p = new FeelFountainPiece { Y = -995f, Vx = 100f, Vy = -500f, Spin = 600f };
            FeelFountain.Step(ref p, 0.01f, -1000f, 3900f, 0.42f, 0.6f, 0.5f, 3, 0.05f);
            Assert.AreEqual(-1000f, p.Y, 1e-3f);
            Assert.AreEqual(1, p.Bounces);
            Assert.AreEqual(226.38f, p.Vy, 1e-2f);
            Assert.AreEqual(60f, p.Vx, 1e-3f);
            Assert.AreEqual(300f, p.Spin, 1e-3f);
            p.Y = -995f; p.Vy = -500f; p.Bounces = 2;
            FeelFountain.Step(ref p, 0.01f, -1000f, 3900f, 0.42f, 0.6f, 0.5f, 3, 0.05f);
            Assert.AreEqual(0f, p.Vy, 1e-3f);
        }

        [Test]
        public void Flight_LandsAtTarget_AndCallsOnLand()
        {
            var previous = Feel.Unity.Feel.Runner;
            Feel.Unity.Feel.Runner = new FeelRunner();
            var go = new GameObject("FlightTest", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                int landed = 0;
                FeelTimeline tl = FeelFlight.Fly(rt, new Vector2(0f, 0f), new Vector2(0f, 100f), new Vector2(200f, 300f), 0.4f, () => landed++);
                tl.Play();
                Feel.Unity.Feel.Runner.Tick(1f, 1f);
                Assert.AreEqual(new Vector2(200f, 300f), rt.anchoredPosition);
                Assert.AreEqual(1, landed);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Feel.Unity.Feel.Runner = previous;
            }
        }
    }
}
