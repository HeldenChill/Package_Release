using System;
using System.Collections;
using System.Collections.Generic;
using Hung.Base;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hung.UI.PlayModeTests
{
    public sealed class ProbeLoading : LoadingScreen { }
    public sealed class OtherLoading : LoadingScreen { }

    /// <summary>Finishes only when the test says so.</summary>
    public sealed class ManualTransition : UITransition
    {
        public List<string> Log;
        public Action Intro, Outro;
        public override void PlayIntro(Action onComplete) { Log.Add("intro"); Intro = onComplete; }
        public override void PlayOutro(Action onComplete) { Log.Add("outro"); Outro = onComplete; }
        public override void Interrupt() { Intro = Outro = null; }
    }

    public sealed class LoadingScreenPlayModeTests
    {
        private readonly List<GameObject> created = new();
        private readonly List<string> log = new();
        private ProbeLoading screen;
        private ManualTransition transition;
        private UIManager manager;
        private RectTransform root;

        [SetUp]
        public void SetUp()
        {
            log.Clear();
            var canvas = Track(new GameObject("Root", typeof(Canvas), typeof(GraphicRaycaster)));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root = (RectTransform)canvas.transform;
            manager = Track(new GameObject("UI Manager Loading", typeof(UIManager))).GetComponent<UIManager>();
            (screen, transition) = Make<ProbeLoading>();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceSlots.Unregister<IUIService>(ServiceSlots.Get<IUIService>());
            foreach (GameObject go in created) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Track(GameObject go) { created.Add(go); return go; }

        private (T, ManualTransition) Make<T>() where T : LoadingScreen
        {
            var go = Track(new GameObject(typeof(T).Name, typeof(RectTransform)));
            go.SetActive(false);
            go.transform.SetParent(root, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            var move = go.AddComponent<ManualTransition>();
            move.Log = log;
            return (go.AddComponent<T>(), move);
        }

        private IEnumerator Work()
        {
            log.Add("work");
            yield return null;
        }

        private static IEnumerator Until(Func<bool> done, float limit = 3f)
        {
            float end = Time.realtimeSinceStartup + limit;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(done(), "timed out waiting");
        }

        private IEnumerator Finish()
        {
            yield return Until(() => transition.Intro != null);
            transition.Intro();
            yield return Until(() => transition.Outro != null);
            transition.Outro();
            yield return Until(() => !screen.IsBusy);
        }

        [UnityTest]
        public IEnumerator Order_is_cover_work_reveal_finish()
        {
            screen.Covered += () => log.Add("Covered");
            screen.Revealing += () => log.Add("Revealing");
            screen.Finished += () => log.Add("Finished");

            Assert.IsTrue(screen.Run(Work(), () => log.Add("onReveal")));
            Assert.IsTrue(LoadingScreen.AnyBusy);
            yield return Finish();
            yield return null;

            CollectionAssert.AreEqual(
                new[] { "intro", "Covered", "work", "Revealing", "onReveal", "outro", "Finished" }, log);
            Assert.IsFalse(LoadingScreen.AnyBusy);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Work_starts_only_after_a_covered_frame()
        {
            int covered = -1, worked = -1;
            screen.Covered += () => covered = Time.frameCount;
            IEnumerator Stamp() { worked = Time.frameCount; yield break; }

            screen.Run(Stamp());
            yield return Finish();

            Assert.Greater(worked, covered);
        }

        [UnityTest]
        public IEnumerator Holds_at_least_minHold()
        {
            float covered = 0f, revealed = 0f;
            screen.Covered += () => covered = Time.realtimeSinceStartup;
            screen.Revealing += () => revealed = Time.realtimeSinceStartup;

            screen.Run(null);
            yield return Finish();

            Assert.GreaterOrEqual(revealed - covered, .45f);
        }

        [UnityTest]
        public IEnumerator Second_run_while_busy_returns_false()
        {
            (OtherLoading other, _) = Make<OtherLoading>();
            screen.Run(null);

            Assert.IsFalse(screen.Run(Work()));
            Assert.IsFalse(other.Run(Work()));
            yield return Finish();

            CollectionAssert.DoesNotContain(log, "work");
            Assert.IsFalse(other.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Throwing_work_still_reveals()
        {
            IEnumerator Broken() { yield return null; throw new InvalidOperationException("broken level"); }
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken level");

            screen.Run(Broken());
            yield return Finish();

            Assert.IsFalse(LoadingScreen.AnyBusy);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Throwing_listener_still_reveals()
        {
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: listener");
            screen.Covered += () => throw new InvalidOperationException("listener");

            screen.Run(Work());
            yield return Finish();

            CollectionAssert.Contains(log, "work");
        }

        [UnityTest]
        public IEnumerator Blocks_raycasts_until_finished()
        {
            var events = Track(new GameObject("Events", typeof(EventSystem))).GetComponent<EventSystem>();
            var button = Track(new GameObject("Below", typeof(RectTransform), typeof(Image)));
            button.transform.SetParent(root, false);
            yield return null;
            var hits = new List<RaycastResult>();
            var at = new PointerEventData(events) { position = button.transform.position };

            screen.Run(null);
            yield return null;
            events.RaycastAll(at, hits);
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(screen.transform), "top hit is the cover");

            yield return Finish();
            yield return null;
            events.RaycastAll(at, hits);
            Assert.AreSame(button, hits[0].gameObject);
        }

        [UnityTest]
        public IEnumerator Back_key_does_nothing_while_busy()
        {
            screen.Run(null);
            yield return null;

            Assert.AreSame(screen, manager.BackStack.Top);
            manager.BackStack.InvokeBack();
            Assert.IsTrue(screen.IsBusy);

            yield return Finish();
            Assert.IsFalse(manager.IsInBackStack(screen));
        }

        [UnityTest]
        public IEnumerator Close_and_Hide_while_busy_are_ignored()
        {
            screen.Run(Work());

            screen.Close();
            screen.Hide();

            Assert.IsTrue(screen.IsBusy);
            Assert.IsTrue(screen.gameObject.activeSelf);
            yield return Finish();
            CollectionAssert.Contains(log, "work");
        }

        [UnityTest]
        public IEnumerator Destroy_while_busy_clears_AnyBusy()
        {
            screen.Run(Work());
            UnityEngine.Object.Destroy(screen.gameObject);
            yield return null;

            Assert.IsFalse(LoadingScreen.AnyBusy);
        }

        [UnityTest]
        public IEnumerator Progress_never_goes_down_and_restarts_each_run()
        {
            screen.Run(null);
            screen.SetProgress(.6f);
            screen.SetProgress(.2f);
            Assert.AreEqual(.6f, screen.Progress);
            screen.SetProgress(7f);
            Assert.AreEqual(1f, screen.Progress);
            yield return Finish();

            screen.Run(null);
            Assert.AreEqual(0f, screen.Progress);
            transition.Outro = null;
            yield return Finish();
        }
    }
}
