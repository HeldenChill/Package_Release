using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hung.Tutorial.Kit.Tests
{
    public sealed class KitRegistryTests
    {
        [Test]
        public void FactSource_EventIsTrueUntilAcknowledged()
        {
            var facts = new TutorialFactSource();
            facts.RaiseEvent("ui.closed");
            Assert.IsTrue(facts.Evaluate("ui.closed", null));
            facts.Acknowledge("ui.closed");
            Assert.IsFalse(facts.Evaluate("ui.closed", null));
        }

        [Test]
        public void FactSource_ExpectIdentityMustMatch()
        {
            var facts = new TutorialFactSource();
            facts.RaiseEvent("pet.placed", new Dictionary<string, string> { ["slot"] = "1" });
            Assert.IsTrue(facts.Evaluate("pet.placed", new Dictionary<string, string> { ["expect.slot"] = "1" }));
            Assert.IsFalse(facts.Evaluate("pet.placed", new Dictionary<string, string> { ["expect.slot"] = "2" }));
        }

        [Test]
        public void FactSource_DurableWinsOverEvents()
        {
            var facts = new TutorialFactSource();
            facts.SetDurable("unlocked", true);
            Assert.IsTrue(facts.Evaluate("unlocked", null));
        }

        [Test]
        public void TargetResolver_DuplicateThrows_DestroyedObjectResolvesFalse()
        {
            var resolver = new TutorialTargetResolver();
            var go = new GameObject("t");
            resolver.Register("a", () => go);
            Assert.Throws<InvalidOperationException>(() => resolver.Register("a", () => go));
            Assert.IsTrue(resolver.TryResolve("a", out _));
            UnityEngine.Object.DestroyImmediate(go);
            Assert.IsFalse(resolver.TryResolve("a", out _));
            Assert.IsFalse(resolver.TryResolve("missing", out _));
        }

        [Test]
        public void CommandBus_UnknownCommandFailsWithPrefix()
        {
            var bus = new TutorialCommandBus();
            TutorialNodeResult result = bus.Execute("nope", null);
            Assert.That(result.Reason, Is.EqualTo(TutorialCommandBus.DefaultUnsupportedCommandPrefix + ":nope"));
            bus.Register("ok", _ => TutorialNodeResult.Success());
            Assert.Throws<InvalidOperationException>(() => bus.Register("ok", _ => TutorialNodeResult.Success()));
        }

        [Test]
        public void EventBridge_DisposeUnbindsInReverseOrder()
        {
            var order = new List<int>();
            var bridge = new TutorialEventBridge(new TutorialFactSource());
            bridge.Bind(() => { }, () => order.Add(1));
            bridge.Bind(() => { }, () => order.Add(2));
            bridge.Dispose();
            CollectionAssert.AreEqual(new[] { 2, 1 }, order);
            Assert.Throws<ObjectDisposedException>(() => bridge.Bind(() => { }, () => { }));
        }

        [Test]
        public void ProgressMetadataAccess_SetGetRemove()
        {
            var store = new InMemoryTutorialProgressStore();
            var meta = new TutorialProgressMetadataAccess(store);
            meta.SetBool("k", true);
            Assert.IsTrue(meta.GetBool("k"));
            meta.Remove("k");
            Assert.IsNull(meta.Get("k"));
        }

        [Test]
        public void DragTarget_HighlightDefaultsToStart_WorldHighlightClampsSize()
        {
            var start = new GameObject("s", typeof(RectTransform)).GetComponent<RectTransform>();
            var drag = new TutorialDragPresentationTarget(start, null);
            Assert.AreSame(start, drag.HighlightFrame);
            Assert.AreEqual(1, drag.AllowedTargets.Count);
            var world = new TutorialWorldHighlightTarget(Vector3.zero, 0, 2, new Vector2(2, 1));
            Assert.AreEqual(1, world.Width);
            Assert.AreEqual(new Vector2(2, 2), world.WorldSize);
            UnityEngine.Object.DestroyImmediate(start.gameObject);
        }
    }
}
