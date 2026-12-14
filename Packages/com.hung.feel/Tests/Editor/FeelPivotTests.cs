using NUnit.Framework;
using Hung.Feel.Juice;
using UnityEngine;

namespace Hung.Feel.Tests
{
    public class FeelPivotTests
    {
        GameObject root;
        Transform display;
        Renderer body;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("PivotRoot");
            display = new GameObject("Display").transform;
            display.SetParent(root.transform, false);
            display.localPosition = new Vector3(1.25f, 0.75f, 0f);

            // The visible body sits above and to the right of the pivot, like the pet avatar on its pedestal.
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(display, false);
            cube.transform.localPosition = new Vector3(0.25f, 0.5f, 0f);
            body = cube.GetComponent<Renderer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Apply_KeepsRendererCenterFixed_WhileScaleChanges()
        {
            Vector3 before = body.bounds.center;
            FeelPivot.Begin(display);

            display.localScale = new Vector3(1.4f, 0.8f, 1f);
            FeelPivot.Apply(display);

            Assert.That((body.bounds.center - before).magnitude, Is.LessThan(0.001f),
                "the visible centre must not move while the scale punches");
            FeelPivot.End(display);
        }

        [Test]
        public void Apply_WithoutPivot_WouldMoveTheCenter()
        {
            Vector3 before = body.bounds.center;
            display.localScale = new Vector3(1.4f, 0.8f, 1f);

            Assert.That((body.bounds.center - before).magnitude, Is.GreaterThan(0.05f),
                "control: scaling about the pivot alone moves the visible centre");
        }

        [Test]
        public void End_RestoresRestPosition_OnlyAfterTheLastOverlappingPunch()
        {
            Vector3 rest = display.localPosition;
            FeelPivot.Begin(display);
            FeelPivot.Begin(display);

            display.localScale = Vector3.one * 1.3f;
            FeelPivot.Apply(display);
            FeelPivot.End(display);
            Assert.That(display.localPosition, Is.Not.EqualTo(rest), "one punch is still running");

            display.localScale = Vector3.one;
            FeelPivot.End(display);
            Assert.That((display.localPosition - rest).magnitude, Is.LessThan(0.0001f), "restored by the last End");
        }

        [Test]
        public void Apply_IsNoOp_WithoutBegin()
        {
            Vector3 rest = display.localPosition;
            display.localScale = Vector3.one * 1.5f;
            FeelPivot.Apply(display);

            Assert.That(display.localPosition, Is.EqualTo(rest));
        }
    }
}
