using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hung.Feel.Tests
{
    public sealed class FeelTimelineTests
    {
        FeelRunner runner;

        [SetUp]
        public void SetUp() => runner = new FeelRunner();

        void TickTotal(float total, float step = 0.01f)
        {
            float t = 0f;
            while (t < total - 1e-6f) { float d = Math.Min(step, total - t); runner.Tick(d); t += d; }
        }

        [Test]
        public void Insert_AppliesEasedProgress_AtAbsoluteTimes()
        {
            float v = -1f;
            var tl = runner.Create().Insert(0.1f, 0.2f, Eases.Linear, p => v = p);
            runner.Play(tl);
            TickTotal(0.05f);
            Assert.AreEqual(-1f, v, 1e-6f, "not started before its time");
            TickTotal(0.15f);
            Assert.AreEqual(0.5f, v, 1e-3f);
        }

        [Test]
        public void ZeroDuration_AppliesEndAtItsTime()
        {
            float v = -1f;
            var tl = runner.Create().Insert(0.1f, 0f, Eases.Linear, p => v = p);
            runner.Play(tl);
            TickTotal(0.05f);
            Assert.AreEqual(-1f, v, 1e-6f);
            TickTotal(0.1f);
            Assert.AreEqual(1f, v, 1e-6f);
        }

        [Test]
        public void OverlappingInserts_ApplyInInsertOrder()
        {
            var log = new List<int>();
            var tl = runner.Create()
                .Insert(0f, 0.1f, Eases.Linear, p => log.Add(1))
                .Insert(0f, 0.1f, Eases.Linear, p => log.Add(2));
            runner.Play(tl);
            runner.Tick(0.05f);
            CollectionAssert.AreEqual(new[] { 1, 2 }, log);
        }

        [Test]
        public void OnComplete_FiresOnce_OnFinish()
        {
            int done = 0;
            var tl = runner.Create().Insert(0f, 0.1f, Eases.Linear, p => { });
            tl.OnComplete += () => done++;
            runner.Play(tl);
            TickTotal(0.5f);
            Assert.AreEqual(1, done);
            Assert.IsFalse(tl.IsPlaying);
            Assert.AreEqual(0, runner.ActiveCount);
        }

        [Test]
        public void Kill_WithoutComplete_DoesNotFire()
        {
            int done = 0; float v = 0f;
            var tl = runner.Create().Insert(0f, 1f, Eases.Linear, p => v = p);
            tl.OnComplete += () => done++;
            runner.Play(tl);
            runner.Tick(0.2f);
            tl.Kill();
            runner.Tick(1f);
            Assert.AreEqual(0, done);
            Assert.AreEqual(0.2f, v, 1e-3f);
        }

        [Test]
        public void Kill_WithComplete_FiresOnce_AndLandsEndValues()
        {
            int done = 0; float v = 0f;
            var tl = runner.Create().Insert(0f, 1f, Eases.Linear, p => v = p);
            tl.OnComplete += () => done++;
            runner.Play(tl);
            runner.Tick(0.2f);
            tl.Kill(true);
            tl.Kill(true);
            runner.Tick(1f);
            Assert.AreEqual(1, done);
            Assert.AreEqual(1f, v, 1e-6f);
        }

        [Test]
        public void Skip_LandsAllEndValues_CallbacksInTimeOrder()
        {
            var log = new List<string>(); float a = 0f, b = 0f;
            var tl = runner.Create()
                .InsertCallback(0.9f, () => log.Add("late"))
                .Insert(0f, 1f, Eases.Linear, p => a = p)
                .Insert(0.5f, 2f, Eases.Linear, p => b = p)
                .InsertCallback(0.1f, () => log.Add("early"));
            runner.Play(tl);
            runner.Tick(0.01f);
            runner.Clock.Skip();
            runner.Tick(0.01f);
            Assert.AreEqual(1f, a, 1e-6f);
            Assert.AreEqual(1f, b, 1e-6f);
            CollectionAssert.AreEqual(new[] { "early", "late" }, log);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void BigDt_1_2s_RunsEverythingInOrder()
        {
            var log = new List<string>(); float a = 0f;
            int done = 0;
            var tl = runner.Create()
                .Insert(0f, 0.32f, Eases.Linear, p => a = p)
                .InsertCallback(0.2f, () => log.Add("c1"))
                .InsertCallback(0.6f, () => log.Add("c2"));
            tl.OnComplete += () => { log.Add("done"); done++; };
            runner.Play(tl);
            runner.Tick(1.2f);
            Assert.AreEqual(1f, a, 1e-6f);
            CollectionAssert.AreEqual(new[] { "c1", "c2", "done" }, log);
            Assert.AreEqual(1, done);
        }

        [Test]
        public void KillInsideOwnCallback_NoThrow_NoDoubleComplete()
        {
            int done = 0;
            FeelTimeline tl = null;
            tl = runner.Create()
                .InsertCallback(0.1f, () => tl.Kill(true))
                .Insert(0f, 1f, Eases.Linear, p => { });
            tl.OnComplete += () => done++;
            runner.Play(tl);
            Assert.DoesNotThrow(() => TickTotal(2f));
            Assert.AreEqual(1, done);
        }

        [Test]
        public void KillInsideOnComplete_NoThrow()
        {
            int done = 0;
            FeelTimeline tl = runner.Create().Insert(0f, 0.1f, Eases.Linear, p => { });
            tl.OnComplete += () => { done++; tl.Kill(true); runner.KillById(null); };
            runner.Play(tl);
            Assert.DoesNotThrow(() => TickTotal(0.5f));
            Assert.AreEqual(1, done);
        }

        [Test]
        public void Create_SameId_KillsPreviousWithoutComplete()
        {
            var id = new object();
            int done = 0;
            var first = runner.Create(id).Insert(0f, 1f, Eases.Linear, p => { });
            first.OnComplete += () => done++;
            runner.Play(first);
            runner.Tick(0.1f);
            var second = runner.Create(id).Insert(0f, 1f, Eases.Linear, p => { });
            runner.Play(second);
            Assert.IsFalse(first.IsPlaying);
            Assert.IsTrue(second.IsPlaying);
            Assert.AreEqual(0, done);
            Assert.AreEqual(1, runner.ActiveCount);
        }

        [Test]
        public void Speed_Half_DoublesWallTime()
        {
            runner.Clock.Speed = 0.5f;
            var tl = runner.Create().Insert(0f, 1f, Eases.Linear, p => { });
            runner.Play(tl);
            TickTotal(1.9f);
            Assert.IsTrue(tl.IsPlaying);
            TickTotal(0.2f);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void RunnerTick_SteadyState_NoGcAlloc()
        {
            for (int i = 0; i < 3; i++)
                runner.Play(runner.Create().Insert(0f, 100f, Eases.Linear, p => { }));
            for (int i = 0; i < 10; i++) runner.Tick(0.016f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) runner.Tick(0.016f);
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before);
        }

        [Test]
        public void Unscaled_IgnoresGameScale()
        {
            float scaled = -1f, unscaled = -1f;
            var a = runner.Create().Insert(0f, 0.1f, Eases.Linear, p => scaled = p);
            var b = runner.Create().SetUnscaled().Insert(0f, 0.1f, Eases.Linear, p => unscaled = p);
            runner.Play(a);
            runner.Play(b);
            runner.Tick(0.1f, 0f);
            Assert.AreEqual(1f, unscaled, 1e-6f);
            Assert.IsFalse(b.IsPlaying);
            Assert.Less(scaled, 1f);
            Assert.IsTrue(a.IsPlaying);
        }

        [Test]
        public void Scaled_FrozenByHitStop()
        {
            var tl = runner.Create().Insert(0f, 1f, Eases.Linear, p => { });
            runner.Play(tl);
            runner.Clock.HitStop(0.2f);
            runner.Tick(0.1f);
            Assert.AreEqual(0f, tl.Elapsed, 1e-6f);
        }

        [Test]
        public void SetDelay_ShiftsStart()
        {
            int applies = 0;
            var tl = runner.Create().SetDelay(0.2f).Insert(0f, 0.1f, Eases.Linear, p => applies++);
            runner.Play(tl);
            runner.Tick(0.15f);
            Assert.AreEqual(0, applies);
            Assert.AreEqual(0f, tl.Elapsed, 1e-6f);
            runner.Tick(0.1f);
            Assert.Greater(applies, 0);
            Assert.IsTrue(tl.IsPlaying);
            runner.Tick(0.06f);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void SetDelay_KillTrue_Completes()
        {
            var values = new List<float>();
            int completes = 0;
            var tl = runner.Create().SetDelay(1f).Insert(0f, 0.1f, Eases.Linear, values.Add);
            tl.OnComplete += () => completes++;
            runner.Play(tl);
            runner.Tick(0.1f);
            tl.Kill(true);
            CollectionAssert.AreEqual(new[] { 1f }, values);
            Assert.AreEqual(1, completes);
        }

        [Test]
        public void Guard_False_KillsWithoutComplete()
        {
            bool alive = true;
            int applies = 0, completes = 0;
            var tl = runner.Create().SetGuard(() => alive).Insert(0f, 1f, Eases.Linear, p => applies++);
            tl.OnComplete += () => completes++;
            runner.Play(tl);
            runner.Tick(0.1f);
            alive = false;
            int before = applies;
            runner.Tick(0.1f);
            Assert.IsFalse(tl.IsPlaying);
            Assert.AreEqual(0, completes);
            Assert.AreEqual(before, applies);
        }

        [Test]
        public void Setters_AfterPlay_Throw()
        {
            var tl = runner.Create().Insert(0f, 1f, Eases.Linear, p => { });
            runner.Play(tl);
            Assert.Throws<InvalidOperationException>(() => tl.SetUnscaled());
            Assert.Throws<InvalidOperationException>(() => tl.SetDelay(1f));
            Assert.Throws<InvalidOperationException>(() => tl.SetGuard(() => true));
        }

        [Test]
        public void Loops_Restart_ThreePasses()
        {
            var values = new List<float>();
            int completes = 0;
            var tl = runner.Create().SetLoops(3).Insert(0f, 0.1f, Eases.Linear, values.Add);
            tl.OnComplete += () => completes++;
            runner.Play(tl);
            for (int i = 0; i < 31; i++) runner.Tick(0.01f);
            int ones = 0;
            foreach (float v in values) if (v == 1f) ones++;
            Assert.AreEqual(3, ones);
            Assert.AreEqual(1, completes);
            Assert.AreEqual(3, tl.CompletedLoops);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void Loops_Yoyo_ReversesSecondPass()
        {
            var values = new List<float>();
            var tl = runner.Create().SetLoops(2, LoopMode.Yoyo).Insert(0f, 0.1f, Eases.Linear, values.Add);
            runner.Play(tl);
            runner.Tick(0.1f);
            runner.Tick(0.05f);
            Assert.AreEqual(0.5f, values[values.Count - 1], 1e-3f);
            runner.Tick(0.06f);
            Assert.AreEqual(0f, values[values.Count - 1], 1e-6f);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test]
        public void Loops_Callback_FiresEachPass()
        {
            int calls = 0;
            var tl = runner.Create().SetLoops(3).InsertCallback(0.05f, () => calls++).Insert(0f, 0.1f, Eases.Linear, p => { });
            runner.Play(tl);
            for (int i = 0; i < 31; i++) runner.Tick(0.01f);
            Assert.AreEqual(3, calls);
        }

        [Test]
        public void Loops_Infinite_KeepsPlaying()
        {
            int completes = 0;
            var tl = runner.Create().SetLoops(-1).Insert(0f, 0.1f, Eases.Linear, p => { });
            tl.OnComplete += () => completes++;
            runner.Play(tl);
            for (int i = 0; i < 1000; i++) runner.Tick(0.01f);
            Assert.IsTrue(tl.IsPlaying);
            Assert.AreEqual(0, completes);
        }

        [Test]
        public void Loops_KillTrue_FinishesOnce()
        {
            var values = new List<float>();
            int completes = 0;
            var tl = runner.Create().SetLoops(-1).Insert(0f, 0.1f, Eases.Linear, values.Add);
            tl.OnComplete += () => completes++;
            runner.Play(tl);
            runner.Tick(0.15f);
            tl.Kill(true);
            Assert.AreEqual(1f, values[values.Count - 1], 1e-6f);
            Assert.AreEqual(1, completes);
            int count = values.Count;
            runner.Tick(0.1f);
            Assert.AreEqual(count, values.Count);
            Assert.AreEqual(1, completes);
        }

        [Test]
        public void Loops_ZeroDuration_PlaysOnce()
        {
            int calls = 0;
            var tl = runner.Create().SetLoops(-1).InsertCallback(0f, () => calls++);
            runner.Play(tl);
            runner.Tick(0.01f);
            Assert.AreEqual(1, calls);
            Assert.IsFalse(tl.IsPlaying);
        }

        [Test, Timeout(2000)]
        public void Loops_Infinite_SkipDoesNotSpin()
        {
            int applies = 0;
            var tl = runner.Create().SetLoops(-1, LoopMode.Yoyo).Insert(0f, 0.1f, Eases.Linear, p => applies++);
            runner.Play(tl);
            runner.Clock.Skip();
            runner.Tick(0.01f);
            Assert.IsTrue(tl.IsPlaying);
            Assert.Less(applies, 10);
        }
    }
}
