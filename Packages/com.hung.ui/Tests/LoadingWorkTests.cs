using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Hung.UI.Tests
{
    public sealed class LoadingWorkTests
    {
        private readonly List<string> log = new();

        [SetUp]
        public void SetUp() => log.Clear();

        private IEnumerator Say(string text)
        {
            log.Add(text);
            yield break;
        }

        private IEnumerator Outer()
        {
            log.Add("a");
            yield return Say("inner");
            log.Add("b");
        }

        private static IEnumerator Throwing(Exception error)
        {
            yield return null;
            throw error;
        }

        private static IEnumerator Endless()
        {
            while (true) yield return null;
        }

        private static IEnumerator Yielding(object value)
        {
            yield return value;
        }

        private static int Drain(LoadingWork work, float dt, int limit = 100)
        {
            int steps = 0;
            while (steps < limit && work.MoveNext(dt)) steps++;
            return steps;
        }

        [Test]
        public void Nested_enumerators_run_depth_first()
        {
            var work = new LoadingWork(Outer(), 1f);

            Drain(work, 0f);

            CollectionAssert.AreEqual(new[] { "a", "inner", "b" }, log);
            Assert.IsNull(work.Error);
            Assert.IsFalse(work.TimedOut);
        }

        [Test]
        public void Exception_ends_the_work_and_is_kept()
        {
            var error = new InvalidOperationException("broken level");
            var work = new LoadingWork(Yielding(Throwing(error)), 1f);

            Assert.Less(Drain(work, 0f), 100);

            Assert.AreSame(error, work.Error);
            Assert.IsFalse(work.MoveNext(0f), "stays ended");
        }

        [Test]
        public void Endless_work_times_out()
        {
            var work = new LoadingWork(Endless(), 1f);

            Assert.IsTrue(work.MoveNext(.4f));
            Assert.IsTrue(work.MoveNext(.4f));
            Assert.IsFalse(work.MoveNext(.4f));
            Assert.IsTrue(work.TimedOut);
        }

        [Test]
        public void Custom_yield_instruction_is_polled()
        {
            bool ready = false;
            var work = new LoadingWork(Yielding(new WaitUntil(() => ready)), 1f);

            Assert.IsTrue(work.MoveNext(.1f));
            Assert.IsTrue(work.MoveNext(.1f));
            ready = true;
            Assert.IsFalse(work.MoveNext(.1f));
            Assert.IsFalse(work.TimedOut);
        }

        [Test]
        public void Async_operation_is_polled()
        {
            AsyncOperation pending = Resources.LoadAsync<Texture2D>("hung-ui-no-such-asset");
            Assume.That(pending.isDone, Is.False);
            var work = new LoadingWork(Yielding(pending), 1f);

            Assert.IsTrue(work.MoveNext(.6f));

            Assert.IsNull(work.Current, "Unity must not own the wait, or the timeout cannot run");
        }

        [Test]
        public void Plain_yield_instruction_is_handed_to_unity()
        {
            var wait = new WaitForEndOfFrame();
            var work = new LoadingWork(Yielding(wait), 1f);

            Assert.IsTrue(work.MoveNext(0f));

            Assert.AreSame(wait, work.Current);
        }

        [Test]
        public void No_work_ends_at_once()
        {
            Assert.IsFalse(new LoadingWork(null, 1f).MoveNext(0f));
        }
    }
}
