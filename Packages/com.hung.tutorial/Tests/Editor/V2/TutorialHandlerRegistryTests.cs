using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialHandlerRegistryTests
    {
        sealed class FakeHandler : ITutorialNodeHandler
        {
            public string TypeId { get; }
            public FakeHandler(string typeId) { TypeId = typeId; }
            public TutorialNodeResult Execute(ITutorialNodeContext context) => TutorialNodeResult.Success();
        }

        sealed class FakeFacts : ITutorialFactSource
        {
            public bool Value;
            public bool Evaluate(string key, IReadOnlyDictionary<string, string> context) => Value;
        }

        sealed class FakeContext : ITutorialNodeContext
        {
            public string FlowId => "Tut_1";
            public string NodeId => "n1";
            public IReadOnlyDictionary<string, string> Arguments { get; set; } = new Dictionary<string, string>();
            public ITutorialFactSource Facts { get; set; }
            public ITutorialCommandBus Commands { get; set; }
            public ITutorialTargetResolver Targets { get; set; }
            public ITutorialPresenter Presenter { get; set; }
            public IInteractionController Interaction { get; set; }
            public string TargetKey { get; set; } = string.Empty;
            public TutorialInteractionPolicy InteractionPolicy { get; set; } = TutorialInteractionPolicy.Observe;
            public void Own(IDisposable token) { }
            public bool TryGetState<T>(string key, out T value) { value = default; return false; }
            public void SetState(string key, object value) { }
        }

        [Test]
        public void Register_DuplicateTypeId_Throws()
        {
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new FakeHandler("x"));

            Assert.Throws<InvalidOperationException>(() => registry.Register(new FakeHandler("x")));
        }

        [Test]
        public void GetRequired_MissingHandler_ThrowsWithTypeId()
        {
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => registry.GetRequired("missing"));
            Assert.That(ex.Message, Does.Contain("missing"));
        }

        [Test]
        public void BuiltIns_RegisterAllStableTypeIds()
        {
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            TutorialBuiltInHandlers.RegisterAll(registry);

            foreach (string typeId in new[] { "wait.fact", "command", "present", "control", "branch", "checkpoint", "complete" })
            {
                Assert.That(registry.TryGet(typeId, out _), Is.True, $"missing {typeId}");
            }
        }

        [Test]
        public void WaitFact_TrueSucceeds_FalseRetries()
        {
            FakeFacts facts = new FakeFacts { Value = true };
            FakeContext context = new FakeContext { Facts = facts, Arguments = new Dictionary<string, string> { { "fact", "k" } } };

            TutorialNodeResult result = new WaitFactHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Success));

            facts.Value = false;
            result = new WaitFactHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
        }

        [Test]
        public void Branch_EvaluatesWhenKeysInOrdinalOrder()
        {
            FakeFacts facts = new FakeFacts { Value = true };
            FakeContext context = new FakeContext
            {
                Facts = facts,
                Arguments = new Dictionary<string, string> { { "when.a", "factA" }, { "when.b", "factB" } }
            };

            TutorialNodeResult result = new BranchHandler().Execute(context);
            Assert.That(result.Edge, Is.EqualTo("a"));
        }

        [Test]
        public void Branch_NoMatch_ReturnsRetry()
        {
            FakeFacts facts = new FakeFacts { Value = false };
            FakeContext context = new FakeContext
            {
                Facts = facts,
                Arguments = new Dictionary<string, string> { { "when.a", "factA" } }
            };

            TutorialNodeResult result = new BranchHandler().Execute(context);
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
        }

        [Test]
        public void Checkpoint_And_Complete_AlwaysSucceed()
        {
            FakeContext context = new FakeContext();
            Assert.That(new CheckpointHandler().Execute(context).Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
            Assert.That(new CompleteHandler().Execute(context).Disposition, Is.EqualTo(TutorialNodeDisposition.Success));
        }
    }
}
