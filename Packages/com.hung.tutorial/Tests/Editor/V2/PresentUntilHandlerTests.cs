using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class PresentUntilHandlerTests
    {
        sealed class CountingToken : IDisposable
        {
            public int DisposeCount;
            public void Dispose() => DisposeCount++;
        }

        sealed class FakeFacts : ITutorialFactSource
        {
            public bool Value;
            public HashSet<string> TrueKeys = new HashSet<string>();
            public bool Evaluate(string key, IReadOnlyDictionary<string, string> context) => Value || TrueKeys.Contains(key);
        }

        sealed class FakeTargets : ITutorialTargetResolver
        {
            public HashSet<string> Resolvable = new HashSet<string>();
            public Dictionary<string, object> Values = new Dictionary<string, object>();
            public bool Value;
            public bool TryResolve(string key, out object target)
            {
                if (Values.TryGetValue(key, out target)) return true;
                if (Resolvable.Contains(key)) { target = key; return true; }
                target = null;
                return Value;
            }
        }

        sealed class FakePresenter : ITutorialPresenter
        {
            public int PresentCount;
            public object LastTarget;
            public CountingToken LastToken;
            public bool ReturnNull;
            public IDisposable Present(string presentationKey, object target, IReadOnlyDictionary<string, string> args)
            {
                PresentCount++;
                LastTarget = target;
                if (ReturnNull) return null;
                LastToken = new CountingToken();
                return LastToken;
            }
        }

        sealed class FakeInteraction : IInteractionController
        {
            public int AcquireCount;
            public CountingToken LastToken;
            public bool ReturnNull;
            public IReadOnlyList<object> LastTargets;
            public IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets)
            {
                AcquireCount++;
                LastTargets = targets;
                if (ReturnNull) return null;
                LastToken = new CountingToken();
                return LastToken;
            }
        }

        sealed class FakeContext : ITutorialNodeContext
        {
            readonly Dictionary<string, object> _state = new Dictionary<string, object>();
            readonly List<IDisposable> _owned = new List<IDisposable>();

            public string FlowId => "Tut_13";
            public string NodeId => "n1";
            public IReadOnlyDictionary<string, string> Arguments { get; set; } = new Dictionary<string, string>();
            public ITutorialFactSource Facts { get; set; }
            public ITutorialCommandBus Commands { get; set; }
            public ITutorialTargetResolver Targets { get; set; }
            public ITutorialPresenter Presenter { get; set; }
            public IInteractionController Interaction { get; set; }
            public string TargetKey { get; set; } = string.Empty;
            public TutorialInteractionPolicy InteractionPolicy { get; set; } = TutorialInteractionPolicy.Observe;
            public List<IDisposable> Owned => _owned;

            public void Own(IDisposable token) => _owned.Add(token);

            public bool TryGetState<T>(string key, out T value)
            {
                if (_state.TryGetValue(key, out object raw) && raw is T typed) { value = typed; return true; }
                value = default;
                return false;
            }

            public void SetState(string key, object value) => _state[key] = value;
        }

        static FakeContext MakeContext(Dictionary<string, string> args, FakeFacts facts, FakeTargets targets, FakePresenter presenter, FakeInteraction interaction) =>
            new FakeContext
            {
                Arguments = args,
                Facts = facts,
                Targets = targets,
                Presenter = presenter,
                Interaction = interaction,
            };

        [Test]
        public void FactCompletion_AcquiresPresentationOnceAcrossRetry()
        {
            var facts = new FakeFacts { Value = false };
            var targets = new FakeTargets();
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var args = new Dictionary<string, string>
            {
                { "presentation", "target.guide" },
                { "until.fact", "some.fact" },
                { "policy", "Guide" },
            };
            var context = MakeContext(args, facts, targets, presenter, interaction);
            var handler = new PresentUntilHandler();

            var first = handler.Execute(context);
            Assert.That(first.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(presenter.PresentCount, Is.EqualTo(1));
            Assert.That(interaction.AcquireCount, Is.EqualTo(1));

            var second = handler.Execute(context);
            Assert.That(second.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(presenter.PresentCount, Is.EqualTo(1), "must not re-acquire on retry");
            Assert.That(interaction.AcquireCount, Is.EqualTo(1), "must not re-acquire on retry");

            facts.Value = true;
            var third = handler.Execute(context);
            Assert.That(third.Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
            Assert.That(presenter.PresentCount, Is.EqualTo(1));
        }

        // Tut_22 (owner 2026-12-04): pressing Start instead of buying ends the lesson. The exit
        // fact leaves through its own edge so the graph can skip the buy-only steps.
        [Test]
        public void ExitFact_LeavesThroughExitEdge_BeforeUntilFact()
        {
            var facts = new FakeFacts();
            var args = new Dictionary<string, string>
            {
                { "presentation", "target.guide" },
                { "until.fact", "pet.drag" },
                { "until.exit_fact", "wave.start" },
                { "policy", "Guide" },
            };
            var context = MakeContext(args, facts, new FakeTargets(), new FakePresenter(), new FakeInteraction());
            var handler = new PresentUntilHandler();

            Assert.That(handler.Execute(context).Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));

            facts.TrueKeys.Add("wave.start");
            var exit = handler.Execute(context);
            Assert.That(exit.Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
            Assert.That(exit.Edge, Is.EqualTo("exit"));
        }

        [Test]
        public void TargetCompletion_AcquiresPresentationOnceAcrossRetry()
        {
            var facts = new FakeFacts();
            var targets = new FakeTargets { Value = false };
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var args = new Dictionary<string, string>
            {
                { "presentation", "target.guide" },
                { "until.target", "some.target" },
                { "policy", "Guide" },
            };
            var context = MakeContext(args, facts, targets, presenter, interaction);
            var handler = new PresentUntilHandler();

            handler.Execute(context);
            handler.Execute(context);
            Assert.That(presenter.PresentCount, Is.EqualTo(1));

            targets.Value = true;
            var result = handler.Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
        }

        [Test]
        public void MissingPrimaryTarget_RetriesWithZeroInteractionAcquisitions()
        {
            var facts = new FakeFacts();
            var targets = new FakeTargets(); // nothing resolvable, Value=false
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var args = new Dictionary<string, string>
            {
                { "presentation", "target.required" },
                { "target", "missing.target" },
                { "until.fact", "some.fact" },
                { "policy", "RestrictTargets" },
            };
            var context = MakeContext(args, facts, targets, presenter, interaction);
            var handler = new PresentUntilHandler();

            var result = handler.Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(result.Reason, Is.EqualTo("target.unavailable"));
            Assert.That(presenter.PresentCount, Is.EqualTo(0));
            Assert.That(interaction.AcquireCount, Is.EqualTo(0));
        }

        [Test]
        public void NoCompletionArgument_Fails()
        {
            var context = MakeContext(
                new Dictionary<string, string> { { "presentation", "target.guide" } },
                new FakeFacts(), new FakeTargets(), new FakePresenter(), new FakeInteraction());

            var result = new PresentUntilHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Fail));
        }

        [Test]
        public void TwoCompletionArguments_Fails()
        {
            var context = MakeContext(
                new Dictionary<string, string>
                {
                    { "presentation", "target.guide" },
                    { "until.fact", "a" },
                    { "until.target", "b" },
                },
                new FakeFacts(), new FakeTargets(), new FakePresenter(), new FakeInteraction());

            var result = new PresentUntilHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Fail));
        }

        [Test]
        public void UnknownPresentation_FailsAndReleasesAcquiredTokens()
        {
            var facts = new FakeFacts();
            var targets = new FakeTargets();
            var presenter = new FakePresenter { ReturnNull = true };
            var interaction = new FakeInteraction();
            var args = new Dictionary<string, string>
            {
                { "presentation", "unknown.presentation" },
                { "until.fact", "some.fact" },
            };
            var context = MakeContext(args, facts, targets, presenter, interaction);

            var result = new PresentUntilHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(result.Reason, Is.EqualTo("presentation.unavailable"));
            Assert.That(interaction.AcquireCount, Is.EqualTo(0), "presentation must be resolved before interaction is acquired");
        }

        [Test]
        public void PresentationTargetGroup_PreservesOrderAndPrimary()
        {
            object first = new object();
            object second = new object();
            var group = new TutorialPresentationTargetGroup(new[] { first, second });
            Assert.That(group.Primary, Is.SameAs(first));
            Assert.That(group.Targets, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void MultipleTargets_AllResolve_PresentsOrderedGroupAndAcquiresSameTargets()
        {
            object first = new object();
            object second = new object();
            var targets = new FakeTargets();
            targets.Values.Add("ui.first", first);
            targets.Values.Add("ui.second", second);
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var context = MakeContext(new Dictionary<string, string>
            {
                { "presentation", "target.required" },
                { "targets", "ui.first|ui.second" },
                { "until.fact", "some.fact" },
                { "policy", "RestrictTargets" },
            }, new FakeFacts(), targets, presenter, interaction);

            TutorialNodeResult result = new PresentUntilHandler().Execute(context);

            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            var group = presenter.LastTarget as TutorialPresentationTargetGroup;
            Assert.That(group, Is.Not.Null);
            Assert.That(group.Targets, Is.EqualTo(new[] { first, second }));
            Assert.That(interaction.LastTargets, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void MultipleTargets_OneMissing_RetriesWithoutPresentationOrInteraction()
        {
            var targets = new FakeTargets();
            targets.Values.Add("ui.first", new object());
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var context = MakeContext(new Dictionary<string, string>
            {
                { "presentation", "target.required" },
                { "targets", "ui.first|ui.missing" },
                { "until.fact", "some.fact" },
                { "policy", "RestrictTargets" },
            }, new FakeFacts(), targets, presenter, interaction);

            TutorialNodeResult result = new PresentUntilHandler().Execute(context);

            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(result.Reason, Is.EqualTo("target.unavailable"));
            Assert.That(presenter.PresentCount, Is.Zero);
            Assert.That(interaction.AcquireCount, Is.Zero);
        }

        [Test]
        public void PresentHandler_SingularTarget_RemainsBackwardCompatible()
        {
            object target = new object();
            var targets = new FakeTargets();
            targets.Values.Add("ui.old", target);
            var presenter = new FakePresenter();
            var context = MakeContext(new Dictionary<string, string>
            {
                { "presentation", "target.required" },
                { "target", "ui.old" },
            }, new FakeFacts(), targets, presenter, new FakeInteraction());

            TutorialNodeResult result = new PresentHandler().Execute(context);

            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
            Assert.That(presenter.LastTarget, Is.SameAs(target));
        }

        [Test]
        public void PrimaryTargetAndCalloutTargets_PreservePrimaryAndResolveAllAtomically()
        {
            object dragBundle = new object();
            object sourceFrame = new object();
            object destinationFrame = new object();
            var targets = new FakeTargets();
            targets.Values.Add("drag.bundle", dragBundle);
            targets.Values.Add("source.ui", sourceFrame);
            targets.Values.Add("destination.ui", destinationFrame);
            var presenter = new FakePresenter();
            var interaction = new FakeInteraction();
            var context = MakeContext(new Dictionary<string, string>
            {
                { "presentation", "hand.drag" },
                { "target", "drag.bundle" },
                { "targets", "source.ui|destination.ui" },
                { "until.fact", "drag.started" },
                { "policy", "RestrictTargets" },
            }, new FakeFacts(), targets, presenter, interaction);

            new PresentUntilHandler().Execute(context);

            var group = presenter.LastTarget as TutorialPresentationTargetGroup;
            Assert.That(group, Is.Not.Null);
            Assert.That(group.Primary, Is.SameAs(dragBundle));
            Assert.That(group.Targets, Is.EqualTo(new[] { sourceFrame, destinationFrame }));
            Assert.That(interaction.LastTargets, Is.EqualTo(new[] { dragBundle, sourceFrame, destinationFrame }));
        }
    }
}
