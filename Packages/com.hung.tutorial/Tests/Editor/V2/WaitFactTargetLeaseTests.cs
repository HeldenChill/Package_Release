using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    /// <summary>
    /// A wait.fact node may author a targetKey + interactionPolicy (Tut_1.drag / Tut_2.drag:
    /// gameplay.trader.slot.1 with RestrictTargets; Tut_5.claim: home.milestone.claim_button).
    ///
    /// WaitFactHandler used to read only "fact" and ignore both, so the authored input
    /// restriction never applied and the target was never resolved — the node span on Retry
    /// until its assertion timed out, which is what stalled Tut_1 before the drag gesture.
    /// </summary>
    public sealed class WaitFactTargetLeaseTests
    {
        sealed class Token : IDisposable
        {
            public int DisposeCount;
            public void Dispose() => DisposeCount++;
        }

        sealed class FakeFacts : ITutorialFactSource
        {
            public bool Value;
            public bool Evaluate(string key, IReadOnlyDictionary<string, string> context) => Value;
        }

        sealed class FakeTargets : ITutorialTargetResolver
        {
            public readonly HashSet<string> Resolvable = new HashSet<string>();
            public bool TryResolve(string key, out object target)
            {
                target = Resolvable.Contains(key) ? new object() : null;
                return target != null;
            }
        }

        sealed class FakeInteraction : IInteractionController
        {
            public int AcquireCount;
            public TutorialInteractionPolicy LastPolicy;
            public int LastTargetCount = -1;
            public bool ReturnNull;

            public IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets)
            {
                AcquireCount++;
                LastPolicy = policy;
                LastTargetCount = targets?.Count ?? -1;
                return ReturnNull ? null : new Token();
            }
        }

        sealed class FakeContext : ITutorialNodeContext
        {
            readonly Dictionary<string, object> _state = new Dictionary<string, object>();
            public readonly List<IDisposable> Owned = new List<IDisposable>();

            public string FlowId => "Tut_1";
            public string NodeId => "Tut_1.drag";
            public IReadOnlyDictionary<string, string> Arguments { get; set; } = new Dictionary<string, string>();
            public ITutorialFactSource Facts { get; set; }
            public ITutorialCommandBus Commands { get; set; }
            public ITutorialTargetResolver Targets { get; set; }
            public ITutorialPresenter Presenter { get; set; }
            public IInteractionController Interaction { get; set; }
            public string TargetKey { get; set; } = string.Empty;
            public TutorialInteractionPolicy InteractionPolicy { get; set; } = TutorialInteractionPolicy.Observe;

            public void Own(IDisposable token) => Owned.Add(token);
            public bool TryGetState<T>(string key, out T value)
            {
                if (_state.TryGetValue(key, out object raw) && raw is T typed) { value = typed; return true; }
                value = default;
                return false;
            }
            public void SetState(string key, object value) => _state[key] = value;
        }

        static FakeContext MakeContext(string targetKey, bool resolvable)
        {
            var targets = new FakeTargets();
            if (resolvable) targets.Resolvable.Add(targetKey);
            return new FakeContext
            {
                Arguments = new Dictionary<string, string> { ["fact"] = "trader.pet_drag_started" },
                Facts = new FakeFacts(),
                Targets = targets,
                Interaction = new FakeInteraction(),
                TargetKey = targetKey,
                InteractionPolicy = TutorialInteractionPolicy.RestrictTargets,
            };
        }

        [Test]
        public void ResolvableTarget_AcquiresAuthoredPolicyAgainstThatTarget()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: true);

            TutorialNodeResult result = new WaitFactHandler().Execute(context);

            var interaction = (FakeInteraction)context.Interaction;
            Assert.AreEqual(1, interaction.AcquireCount, "the authored target must be leased");
            Assert.AreEqual(TutorialInteractionPolicy.RestrictTargets, interaction.LastPolicy,
                "the node's authored interactionPolicy must be honoured, not defaulted");
            Assert.AreEqual(1, interaction.LastTargetCount);
            Assert.AreEqual(TutorialNodeDisposition.Retry, result.Disposition,
                "fact is still false, so the node keeps waiting after leasing");
        }

        [Test]
        public void UnresolvableTarget_RetriesAndDoesNotKillTheFlow()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: false);

            TutorialNodeResult result = new WaitFactHandler().Execute(context);

            // Must be Retry, never Defer: TutorialRunner's Defer path calls RequeueCurrent,
            // which sets IsRunning=false and enqueues the flow — and nothing in production
            // drains that queue, so a Defer here ends the tutorial permanently.
            Assert.AreEqual(TutorialNodeDisposition.Retry, result.Disposition,
                "an unresolvable target must keep the node alive, not requeue the flow into a queue nothing pumps");
            Assert.AreEqual(0, ((FakeInteraction)context.Interaction).AcquireCount);
        }

        [Test]
        public void UnresolvableTarget_LeasesOnceTheTargetAppears()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: false);
            var handler = new WaitFactHandler();

            Assert.AreEqual(TutorialNodeDisposition.Retry, handler.Execute(context).Disposition);

            ((FakeTargets)context.Targets).Resolvable.Add("gameplay.trader.slot.1");
            handler.Execute(context);

            Assert.AreEqual(1, ((FakeInteraction)context.Interaction).AcquireCount,
                "a target that spawns late must still be leased on a later tick");
        }

        [Test]
        public void RepeatedTicks_AcquireOnlyOnce()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: true);
            var handler = new WaitFactHandler();

            handler.Execute(context);
            handler.Execute(context);
            handler.Execute(context);

            Assert.AreEqual(1, ((FakeInteraction)context.Interaction).AcquireCount,
                "wait.fact re-executes every tick; the lease must be latched, not re-acquired per frame");
            Assert.AreEqual(1, context.Owned.Count, "exactly one interaction token is owned by the scope");
        }

        [Test]
        public void ThrowingInteractionController_DoesNotKillTheFlow()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: true);
            context.Interaction = new ThrowingInteraction();

            TutorialNodeResult result = new WaitFactHandler().Execute(context);

            // PvmTutorialUiBridge.Acquire throws on any non-RectTransform target, and a
            // wait.fact target is often a world object (a trader offer GameObject). An escaping
            // exception reaches TutorialRunner.Tick, which calls Stop("exception") and ends the
            // tutorial outright — the node must survive a lease it cannot take.
            Assert.AreEqual(TutorialNodeDisposition.Retry, result.Disposition,
                "a controller that rejects the target must not terminate the flow");
        }

        sealed class ThrowingInteraction : IInteractionController
        {
            public IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets)
                => throw new InvalidOperationException("interaction target must be a RectTransform");
        }

        [Test]
        public void NoTargetKey_BehavesExactlyAsBefore()
        {
            var context = MakeContext(string.Empty, resolvable: false);

            TutorialNodeResult result = new WaitFactHandler().Execute(context);

            Assert.AreEqual(TutorialNodeDisposition.Retry, result.Disposition,
                "the 27 of 30 wait.fact nodes with no targetKey must be unaffected");
            Assert.AreEqual(0, ((FakeInteraction)context.Interaction).AcquireCount);
        }

        [Test]
        public void FactTrue_SucceedsAfterLeasing()
        {
            var context = MakeContext("gameplay.trader.slot.1", resolvable: true);
            ((FakeFacts)context.Facts).Value = true;

            TutorialNodeResult result = new WaitFactHandler().Execute(context);

            Assert.AreEqual(TutorialNodeDisposition.Success, result.Disposition);
            Assert.AreEqual(1, ((FakeInteraction)context.Interaction).AcquireCount);
        }
    }
}
