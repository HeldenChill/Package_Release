using System;
using System.Collections.Generic;
using Hung.Feel.Juice;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hung.Feel.Tests
{
    public sealed class DamageNumberMergeTests
    {
        sealed class FakeView : IDamageNumberView
        {
            public int Key;
            public float Total;
            public bool Crit;
            public int MergePunches;
            public bool Alive = true;
            public bool IsAlive => Alive;
            public void Refresh(int key, bool isCrit, float total) { Key = key; Crit = isCrit; Total = total; }
            public void PunchOnMerge() => MergePunches++;
            public void ShowAtAnchor() { }
            public void PlayFloatAnim() { }
            public void PlayAppearPunch() { }
            public void CancelAnimations() { }
            public void TweenToPosition(Vector3 worldPos, float duration, Action onComplete) => onComplete?.Invoke();
            public void PlaySplitEmergence(float duration, Action onComplete) => onComplete?.Invoke();
        }

        readonly List<FakeView> spawned = new List<FakeView>();
        GameObject target;
        float now;
        DamageNumberMerge merge;

        [SetUp]
        public void SetUp()
        {
            spawned.Clear();
            now = 0f;
            target = new GameObject("MergeTarget");
            merge = new DamageNumberMerge((go, key, damage, pos, crit) =>
            {
                var v = new FakeView { Key = key, Total = damage, Crit = crit };
                spawned.Add(v);
                return v;
            });
            merge.Now = () => now;
        }

        [TearDown]
        public void TearDown()
        {
            if (target != null) Object.DestroyImmediate(target);
        }

        [Test]
        public void Merge_SameKeyWithinWindow_SumsIntoOne()
        {
            merge.ShowMerged(10f, target, 1, 0.5f);
            now = 0.2f;
            merge.ShowMerged(5f, target, 1, 0.5f, isCrit: true);
            Assert.AreEqual(1, spawned.Count);
            Assert.AreEqual(15f, spawned[0].Total);
            Assert.IsTrue(spawned[0].Crit, "crit is sticky for the window");
            Assert.AreEqual(1, spawned[0].MergePunches);
        }

        [Test]
        public void Merge_DifferentKeys_SeparateNumbers()
        {
            merge.ShowMerged(10f, target, 1, 0.5f);
            merge.ShowMerged(7f, target, 2, 0.5f);
            merge.ShowMerged(3f, target, 3, 0.5f);
            Assert.AreEqual(3, spawned.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, new[] { spawned[0].Key, spawned[1].Key, spawned[2].Key });
        }

        [Test]
        public void Merge_AfterWindow_NewNumber()
        {
            merge.ShowMerged(10f, target, 1, 0.5f);
            now = 0.6f;
            merge.ShowMerged(5f, target, 1, 0.5f);
            Assert.AreEqual(2, spawned.Count);
            Assert.AreEqual(5f, spawned[1].Total);
        }

        [Test]
        public void Merge_TargetDestroyed_DropsEntry()
        {
            merge.ShowMerged(10f, target, 1, 0.5f);
            Object.DestroyImmediate(target);
            Assert.DoesNotThrow(() => merge.ShowMerged(5f, target, 1, 0.5f));
            Assert.AreEqual(1, spawned.Count, "no spawn for a destroyed target");
        }

        [Test]
        public void Config_DefaultsMatchPvm()
        {
            var c = new DamageNumberMergeConfig();
            Assert.AreEqual(new Vector3(0f, 0.6f, -2f), c.AnchorOffset);
            Assert.AreEqual(0.15f, c.SplitDuration);
            Assert.AreEqual(0.35f, c.SplitHorizontalOffset);
            Assert.AreEqual(0.05f, c.SplitVerticalBump);
            Assert.AreEqual(0.12f, c.FanMoveDuration);
            Assert.AreEqual(0.12f, c.EmergenceDuration);
            Assert.AreEqual(new Vector3(0f, 0.25f, 0f), c.FanSlot3Offset);
            Assert.AreEqual(new Vector3(0.55f, 0.1f, 0f), c.FanSlot4Offset);
        }
    }
}
