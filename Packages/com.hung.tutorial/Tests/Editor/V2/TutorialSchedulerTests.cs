using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialSchedulerTests
    {
        sealed class FakeFacts : ITutorialFactSource
        {
            public HashSet<string> True = new HashSet<string>();
            public bool Evaluate(string key, IReadOnlyDictionary<string, string> context) => True.Contains(key);
        }

        sealed class FakeStore : ITutorialProgressStore
        {
            public TutorialProgress Progress = new TutorialProgress();
            public TutorialProgress Load() => Progress;
            public void Save(TutorialProgress progress) => Progress = progress;
        }

        static TutorialGraph MakeGraph(params (string id, TutorialFlowKind kind, string eligibility)[] flows)
        {
            List<TutorialFlowInput> inputs = new List<TutorialFlowInput>();
            foreach ((string id, TutorialFlowKind kind, string eligibility) in flows)
            {
                inputs.Add(new TutorialFlowInput
                {
                    Id = id,
                    Kind = kind,
                    StartNodeId = "n1",
                    EligibilityFact = eligibility,
                    Nodes = new List<TutorialNodeInput> { new TutorialNodeInput { Id = "n1", TypeId = "checkpoint" } }
                });
            }
            return TutorialGraph.Build("main", 1, inputs);
        }

        [Test]
        public void Dequeue_PrioritizesMandatoryRecoveryContextualReplay()
        {
            TutorialGraph graph = MakeGraph(
                ("replay", TutorialFlowKind.Replay, null),
                ("contextual", TutorialFlowKind.Contextual, null),
                ("recovery", TutorialFlowKind.Recovery, null),
                ("mandatory", TutorialFlowKind.Mandatory, null));

            TutorialScheduler scheduler = new TutorialScheduler(graph, new FakeFacts(), new FakeStore());
            scheduler.Enqueue(new TutorialFlowRequest("replay", TutorialFlowKind.Replay));
            scheduler.Enqueue(new TutorialFlowRequest("contextual", TutorialFlowKind.Contextual));
            scheduler.Enqueue(new TutorialFlowRequest("recovery", TutorialFlowKind.Recovery));
            scheduler.Enqueue(new TutorialFlowRequest("mandatory", TutorialFlowKind.Mandatory));

            scheduler.TryTakeNext(out TutorialFlowRequest first);
            Assert.That(first.FlowId, Is.EqualTo("mandatory"));
        }

        [Test]
        public void Dequeue_PreservesFIFOWithinSamePriority()
        {
            TutorialGraph graph = MakeGraph(("a", TutorialFlowKind.Contextual, null), ("b", TutorialFlowKind.Contextual, null));
            TutorialScheduler scheduler = new TutorialScheduler(graph, new FakeFacts(), new FakeStore());
            scheduler.Enqueue(new TutorialFlowRequest("a", TutorialFlowKind.Contextual));
            scheduler.Enqueue(new TutorialFlowRequest("b", TutorialFlowKind.Contextual));

            scheduler.TryTakeNext(out TutorialFlowRequest first);
            Assert.That(first.FlowId, Is.EqualTo("a"));
        }

        [Test]
        public void Dequeue_DropsAlreadyCompletedFlow()
        {
            TutorialGraph graph = MakeGraph(("a", TutorialFlowKind.Mandatory, null));
            FakeStore store = new FakeStore();
            store.Progress.MarkCompleted("a", TutorialFlowKind.Mandatory);

            TutorialScheduler scheduler = new TutorialScheduler(graph, new FakeFacts(), store);
            scheduler.Enqueue(new TutorialFlowRequest("a", TutorialFlowKind.Mandatory));

            bool found = scheduler.TryTakeNext(out _);
            Assert.That(found, Is.False);
            Assert.That(scheduler.QueuedCount, Is.EqualTo(0));
        }

        [Test]
        public void Dequeue_RechecksEligibilityAndDefersFalseRequest()
        {
            TutorialGraph graph = MakeGraph(("a", TutorialFlowKind.Contextual, "gate"));
            FakeFacts facts = new FakeFacts();
            TutorialScheduler scheduler = new TutorialScheduler(graph, facts, new FakeStore());
            scheduler.Enqueue(new TutorialFlowRequest("a", TutorialFlowKind.Contextual));

            bool found = scheduler.TryTakeNext(out _);
            Assert.That(found, Is.False);
            Assert.That(scheduler.QueuedCount, Is.EqualTo(0));
        }

        [Test]
        public void ActiveFlow_PreventsSecondFlowFromStarting()
        {
            TutorialGraph graph = MakeGraph(("a", TutorialFlowKind.Contextual, null));
            TutorialScheduler scheduler = new TutorialScheduler(graph, new FakeFacts(), new FakeStore());
            scheduler.MarkActive("running");
            scheduler.Enqueue(new TutorialFlowRequest("a", TutorialFlowKind.Contextual));

            bool found = scheduler.TryTakeNext(out _);
            Assert.That(found, Is.False);
        }

        [Test]
        public void Replay_NeverWritesProgress()
        {
            TutorialFlowRequest request = new TutorialFlowRequest("a", TutorialFlowKind.Replay);
            Assert.That(request.WriteProgress, Is.False);
        }
    }
}
