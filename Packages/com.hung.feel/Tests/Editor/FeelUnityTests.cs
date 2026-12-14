using System.Reflection;
using Hung.Feel.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.Feel.Tests
{
    public sealed class FeelUnityTests
    {
        FeelRunner previous;
        GameObject go;

        [SetUp]
        public void SetUp()
        {
            previous = Feel.Unity.Feel.Runner;
            Feel.Unity.Feel.Runner = new FeelRunner();
            go = new GameObject("FeelTest", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
            Feel.Unity.Feel.Runner = previous;
        }

        [Test]
        public void Scale_CapturesStartAtFirstApply_NotAtBuild()
        {
            var rt = (RectTransform)go.transform;
            rt.localScale = Vector3.one;
            var tl = Feel.Unity.Feel.Timeline().Insert(0f, 1f, Eases.Linear, FeelTargets.Scale(rt, Vector3.one * 3f));
            rt.localScale = Vector3.one * 2f;
            tl.Play();
            Feel.Unity.Feel.Runner.Tick(0.5f);
            Assert.AreEqual(2.5f, rt.localScale.x, 1e-3f);
        }

        [Test]
        public void Overshoot_AllowsBeyondEnd()
        {
            var rt = (RectTransform)go.transform;
            rt.localScale = Vector3.zero;
            Feel.Unity.Feel.Timeline().Insert(0f, 1f, t => 1.2f, FeelTargets.Scale(rt, Vector3.one)).Play();
            Feel.Unity.Feel.Runner.Tick(0.5f);
            Assert.AreEqual(1.2f, rt.localScale.x, 1e-3f);
        }

        [Test]
        public void DestroyedTarget_SkipsAndStillCompletes()
        {
            var rt = (RectTransform)go.transform;
            int done = 0;
            var tl = Feel.Unity.Feel.Timeline()
                .Insert(0f, 1f, Eases.Linear, FeelTargets.Scale(rt, Vector3.one * 2f))
                .Insert(0f, 1f, Eases.Linear, FeelTargets.Alpha(go.GetComponent<CanvasGroup>(), 0f));
            tl.OnComplete += () => done++;
            tl.Play();
            Feel.Unity.Feel.Runner.Tick(0.3f);
            Object.DestroyImmediate(go);
            go = null;
            Assert.DoesNotThrow(() => Feel.Unity.Feel.Runner.Tick(1f));
            Assert.AreEqual(1, done);
        }

        [Test]
        public void Alpha_CanvasGroup_And_Graphic()
        {
            var cg = go.GetComponent<CanvasGroup>();
            var img = go.GetComponent<Image>();
            cg.alpha = 1f;
            img.color = new Color(1f, 0f, 0f, 1f);
            Feel.Unity.Feel.Timeline()
                .Insert(0f, 1f, Eases.Linear, FeelTargets.Alpha(cg, 0f))
                .Insert(0f, 1f, Eases.Linear, FeelTargets.Alpha(img, 0f))
                .Play();
            Feel.Unity.Feel.Runner.Tick(0.25f);
            Assert.AreEqual(0.75f, cg.alpha, 1e-3f);
            Assert.AreEqual(0.75f, img.color.a, 1e-3f);
            Assert.AreEqual(1f, img.color.r, 1e-6f, "alpha tween keeps rgb");
        }

        [Test]
        public void ResetOnPlayStart_ClearsRunner()
        {
            var rt = (RectTransform)go.transform;
            Feel.Unity.Feel.Timeline().Insert(0f, 10f, Eases.Linear, FeelTargets.Scale(rt, Vector3.one)).Play();
            var reset = typeof(Feel.Unity.Feel).GetMethod("ResetForPlay", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(reset);
            reset.Invoke(null, null);
            Assert.AreEqual(0, Feel.Unity.Feel.Runner.ActiveCount);
        }

        static FeelRunner R => Feel.Unity.Feel.Runner;

        static void Run(FeelTimeline tl, float seconds)
        {
            tl.Play();
            for (float t = 0f; t < seconds - 1e-5f; t += 0.01f) R.Tick(0.01f);
        }

        [Test]
        public void LocalEuler_LerpsPastFullTurn()
        {
            go.transform.localEulerAngles = Vector3.zero;
            var tl = Feel.Unity.Feel.Timeline().Insert(0f, 1f, Eases.Linear, FeelTargets.LocalEuler(go.transform, new Vector3(0f, 0f, 360f)));
            tl.Play();
            R.Tick(0.5f);
            Assert.AreEqual(180f, go.transform.localEulerAngles.z, 1e-2f);
        }

        [Test]
        public void RotateZ_ReachesTarget()
        {
            var rt = (RectTransform)go.transform;
            Run(Feel.Unity.Feel.Timeline().Insert(0f, 0.2f, Eases.Linear, FeelTargets.RotateZ(rt, 90f)), 0.3f);
            Assert.AreEqual(90f, rt.localEulerAngles.z, 1e-2f);
        }

        [Test]
        public void Shake_RestoresOrigin()
        {
            var origin = new Vector3(1f, 2f, 0f);
            go.transform.localPosition = origin;
            var tl = Feel.Unity.Feel.Timeline().Insert(0f, 0.2f, Eases.Linear, FeelTargets.ShakeLocalPosition(go.transform, Vector3.one * 5f, 0.2f));
            tl.Play();
            bool moved = false;
            for (int i = 0; i < 10; i++)
            {
                R.Tick(0.01f);
                if (go.transform.localPosition != origin) moved = true;
            }
            Assert.IsTrue(moved);
            for (int i = 0; i < 15; i++) R.Tick(0.01f);
            Assert.AreEqual(origin, go.transform.localPosition);
        }

        [Test]
        public void ShakeAnchorPos_RestoresOrigin()
        {
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(10f, 20f);
            Run(Feel.Unity.Feel.Timeline().Insert(0f, 0.2f, Eases.Linear, FeelTargets.ShakeAnchorPos(rt, Vector2.one * 8f, 0.2f)), 0.3f);
            Assert.AreEqual(new Vector2(10f, 20f), rt.anchoredPosition);
        }

        [Test]
        public void Punch_RestoresScale()
        {
            go.transform.localScale = Vector3.one;
            var tl = Feel.Unity.Feel.Timeline().Insert(0f, 0.3f, Eases.Linear, FeelTargets.PunchLocalScale(go.transform, new Vector3(0.2f, 0.2f, 0f)));
            tl.Play();
            R.Tick(0.01f);
            Assert.Greater(go.transform.localScale.x, 1f);
            for (int i = 0; i < 35; i++) R.Tick(0.01f);
            Assert.AreEqual(Vector3.one, go.transform.localScale);
        }

        [Test]
        public void Position_LateCapture()
        {
            go.transform.position = Vector3.zero;
            var tl = Feel.Unity.Feel.Timeline().Insert(0f, 1f, Eases.Linear, FeelTargets.Position(go.transform, new Vector3(10f, 0f, 0f)));
            go.transform.position = new Vector3(4f, 0f, 0f);
            tl.Play();
            R.Tick(0.5f);
            Assert.AreEqual(7f, go.transform.position.x, 1e-3f);
        }

        [Test]
        public void Link_DestroyedTarget_KillsWithoutComplete()
        {
            var target = new GameObject("LinkTarget");
            int completes = 0;
            var tl = Feel.Unity.Feel.Timeline().Link(target)
                .Insert(0f, 1f, Eases.Linear, FeelTargets.LocalScale(target.transform, Vector3.one * 2f));
            tl.OnComplete += () => completes++;
            tl.Play();
            R.Tick(0.1f);
            Object.DestroyImmediate(target);
            Assert.DoesNotThrow(() => R.Tick(0.1f));
            Assert.IsFalse(tl.IsPlaying);
            Assert.AreEqual(0, completes);
        }

        [Test]
        public void Link_KillOnDisable()
        {
            var tl = Feel.Unity.Feel.Timeline().Link(go, killOnDisable: true).Insert(0f, 1f, Eases.Linear, p => { });
            tl.Play();
            R.Tick(0.1f);
            go.SetActive(false);
            R.Tick(0.1f);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void SpriteRenderer_Alpha_LateCapture_LerpsToTarget()
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(1f, 1f, 1f, 1f);
            var apply = FeelTargets.Alpha(sr, 0f);
            apply(0.5f);
            Assert.AreEqual(0.5f, sr.color.a, 1e-5f);
            apply(1f);
            Assert.AreEqual(0f, sr.color.a, 1e-5f);
        }

        [Test]
        public void SpriteRenderer_Color_Lerps()
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = Color.black;
            var apply = FeelTargets.Color(sr, Color.white);
            apply(0.5f);
            Assert.AreEqual(0.5f, sr.color.r, 1e-5f);
            apply(1f);
            Assert.AreEqual(Color.white, sr.color);
        }

        [Test]
        public void MaterialFloat_And_MaterialAlpha_Lerp()
        {
            var mat = new Material(Shader.Find("Sprites/Default"));
            try
            {
                int id = Shader.PropertyToID("_FeelTestValue");
                mat.SetFloat(id, 2f);
                var f = FeelTargets.MaterialFloat(mat, id, 4f);
                f(0.5f);
                Assert.AreEqual(3f, mat.GetFloat(id), 1e-5f);
                mat.color = new Color(1f, 1f, 1f, 1f);
                var a = FeelTargets.MaterialAlpha(mat, 0f);
                a(0.25f);
                Assert.AreEqual(0.75f, mat.color.a, 1e-5f);
            }
            finally { Object.DestroyImmediate(mat); }
        }

        [Test]
        public void ShakeLocalEuler_RestoresOrigin()
        {
            go.transform.localEulerAngles = new Vector3(0f, 0f, 10f);
            var apply = FeelTargets.ShakeLocalEuler(go.transform, new Vector3(0f, 0f, 20f), 0.5f);
            apply(0.3f);
            Assert.AreNotEqual(10f, go.transform.localEulerAngles.z, "shake moved the angle");
            apply(1f);
            Assert.AreEqual(10f, go.transform.localEulerAngles.z, 1e-4f);
        }

        [Test]
        public void PunchAnchorPos_RestoresOrigin()
        {
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(5f, 7f);
            var apply = FeelTargets.PunchAnchorPos(rt, new Vector2(30f, 0f));
            apply(0.05f);
            Assert.AreNotEqual(5f, rt.anchoredPosition.x);
            apply(1f);
            Assert.AreEqual(new Vector2(5f, 7f), rt.anchoredPosition);
        }
    }
}
