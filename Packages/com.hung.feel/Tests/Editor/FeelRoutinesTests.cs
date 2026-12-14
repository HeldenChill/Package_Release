using System.Collections;
using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelRoutinesTests
    {
        FeelRoutines r;
        FeelClock clock;

        [SetUp]
        public void SetUp()
        {
            r = new FeelRoutines();
            clock = new FeelClock();
        }

        void Ticks(int n, float real = 0.01f, float sim = 0.01f)
        {
            clock.Speed = real > 0f ? sim / real : 0f;
            for (int i = 0; i < n; i++)
            {
                clock.Tick(real);
                r.Tick(clock);
            }
        }

        static IEnumerator Steps(int[] a)
        {
            a[0] = 1;
            yield return null;
            a[0] = 2;
        }

        static IEnumerator Inner(bool[] f) { f[0] = true; yield break; }
        static IEnumerator Outer(bool[] f) { yield return Inner(f); yield return null; }

        [Test]
        public void Start_RunsToFirstWait()
        {
            var a = new int[1];
            r.Start(Steps(a));
            Assert.AreEqual(1, a[0]);
            Ticks(1);
            Assert.AreEqual(2, a[0]);
            Assert.AreEqual(0, r.ActiveCount);
        }

        [Test]
        public void NestedEnumerator_RunsInline()
        {
            var f = new bool[1];
            r.Start(Outer(f));
            Assert.IsTrue(f[0]);
        }

        [Test]
        public void Tween_FollowsSimDt_EndsAtOne()
        {
            float x = -1f;
            r.Start(r.Tween(0.1f, v => x = v));
            Ticks(10, 0.01f, 0.005f);
            Assert.AreEqual(0.5f, x, 1e-4f);
            Ticks(10, 0.01f, 0.005f);
            Assert.AreEqual(1f, x, 1e-6f);
            Assert.AreEqual(0, r.ActiveCount);
        }

        [Test]
        public void Tween_Fast_CapsAt60Milliseconds()
        {
            r.Fast = true;
            float x = 0f;
            r.Start(r.Tween(1f, v => x = v));
            Ticks(6);
            Assert.AreEqual(1f, x, 1e-4f);
            Assert.AreEqual(0, r.ActiveCount);
        }

        [Test]
        public void Tween_Ease_Applied()
        {
            float x = 0f;
            r.Start(r.Tween(0.1f, v => x = v, Eases.OutQuad));
            Ticks(5);
            Assert.AreEqual(0.75f, x, 1e-4f);
        }

        [Test]
        public void Tween_ZeroSeconds_AppliesOneOnFirstTick()
        {
            float x = 0f;
            r.Start(r.Tween(0f, v => x = v));
            Ticks(1);
            Assert.AreEqual(1f, x);
            Assert.AreEqual(0, r.ActiveCount);
        }

        [Test]
        public void Tween_SimDtZero_Holds_SleepAdvances()
        {
            float x = -1f;
            bool slept = false;
            r.Start(r.Tween(0.1f, v => x = v));
            r.Start(SleepThen(0.05f, () => slept = true));
            Ticks(6, 0.01f, 0f);
            Assert.AreEqual(0f, x);
            Assert.IsTrue(slept);
            Assert.AreEqual(1, r.ActiveCount);
        }

        IEnumerator SleepThen(float seconds, System.Action done) { yield return r.Sleep(seconds); done(); }
        IEnumerator DelayThen(float seconds, System.Action done) { yield return r.Delay(seconds); done(); }
        IEnumerator WaitThen(float seconds, System.Action done) { yield return r.WaitSignal(seconds); done(); }

        [Test]
        public void Sleep_Fast_CapsAt30Milliseconds()
        {
            r.Fast = true;
            bool d = false;
            r.Start(SleepThen(1f, () => d = true));
            Ticks(3);
            Assert.IsTrue(d);
        }

        [Test]
        public void Sleep_WakeAll_EndsEarly()
        {
            bool d = false;
            r.Start(SleepThen(1f, () => d = true));
            Ticks(1);
            r.WakeAll();
            Ticks(1);
            Assert.IsTrue(d);
        }

        [Test]
        public void Delay_IgnoresFastAndWake()
        {
            bool d = false;
            r.Fast = true;
            r.Start(DelayThen(0.05f, () => d = true));
            r.WakeAll();
            Ticks(4);
            Assert.IsFalse(d);
            Ticks(1);
            Assert.IsTrue(d);
        }

        [Test]
        public void WaitSignal_EndsOnSignal()
        {
            bool d = false;
            r.Start(WaitThen(1f, () => d = true));
            Ticks(1);
            Assert.IsFalse(d);
            r.Signal();
            Ticks(1);
            Assert.IsTrue(d);
        }

        [Test]
        public void WaitSignal_EndsOnTimeout()
        {
            bool d = false;
            r.Start(WaitThen(0.03f, () => d = true));
            Ticks(2);
            Assert.IsFalse(d);
            Ticks(1);
            Assert.IsTrue(d);
        }

        [Test]
        public void WaitSignal_Fast_SkipsImmediately()
        {
            bool d = false;
            r.Fast = true;
            r.Start(WaitThen(1f, () => d = true));
            Assert.IsTrue(d);
        }

        [Test]
        public void Stop_EndsAll_ClearsFast()
        {
            r.Fast = true;
            r.Start(r.Sleep(1f));
            r.Stop();
            Assert.AreEqual(0, r.ActiveCount);
            Assert.IsFalse(r.Fast);
        }

        IEnumerator StopAfterOne() { yield return null; r.Stop(); }

        [Test]
        public void Stop_InsideTick_EndsAllWithoutThrow()
        {
            int steps = 0;
            r.Start(StopAfterOne());
            r.Start(Count(() => steps++));
            Assert.DoesNotThrow(() => Ticks(1));
            int after = steps;
            Ticks(3);
            Assert.AreEqual(0, r.ActiveCount);
            Assert.AreEqual(after, steps);
        }

        IEnumerator Count(System.Action a) { while (true) { a(); yield return null; } }

        IEnumerator Spawner(System.Action a) { yield return null; r.Start(Count(a)); }

        [Test]
        public void Start_InsideTick_NotSteppedTwice()
        {
            int steps = 0;
            r.Start(Spawner(() => steps++));
            Ticks(1);
            Assert.AreEqual(1, steps);
            Ticks(1);
            Assert.AreEqual(2, steps);
        }

        [Test]
        public void Tween_FrozenDuringHitStop_SleepNot()
        {
            float x = -1f;
            bool slept = false;
            r.Start(r.Tween(0.1f, v => x = v));
            r.Start(SleepThen(0.1f, () => slept = true));
            clock.HitStop(0.1f);
            for (int i = 0; i < 2; i++)
            {
                clock.Tick(0.05f);
                r.Tick(clock);
            }
            Assert.AreEqual(0f, x, 1e-6f);
            Assert.IsTrue(slept);
        }
    }
}
