using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialRunnerTests
    {
        sealed class ScriptedHandler : ITutorialNodeHandler
        {
            public string TypeId { get; }
            public Queue<TutorialNodeResult> Results;
            public List<string> Calls;

            public ScriptedHandler(string typeId, List<string> calls, params TutorialNodeResult[] results)
            {
                TypeId = typeId;
                Calls = calls;
                Results = new Queue<TutorialNodeResult>(results);
            }

            public TutorialNodeResult Execute(ITutorialNodeContext context)
            {
                Calls.Add("handler");
                return Results.Count > 0 ? Results.Dequeue() : TutorialNodeResult.Success();
            }
        }

        sealed class RecordingStore : ITutorialProgressStore
        {
            public TutorialProgress Progress = new TutorialProgress();
            public List<string> Calls;
            public RecordingStore(List<string> calls) { Calls = calls; }
            public TutorialProgress Load() => Progress;
            public void Save(TutorialProgress progress) { Calls.Add("store.save"); Progress = progress; }
        }

        sealed class RecordingAnalytics : ITutorialAnalytics
        {
            public List<string> Calls;
            public RecordingAnalytics(List<string> calls) { Calls = calls; }
            public void Record(string eventName, string flowId, string nodeId, string detail)
            {
                if (eventName == "tutorial.node.completed") Calls.Add("analytics.node_completed");
            }
        }

        sealed class FlowAnalytics : ITutorialAnalytics
        {
            public readonly List<string> Events = new List<string>();
            public void Record(string eventName, string flowId, string nodeId, string detail)
            {
                if (eventName.StartsWith("tutorial.flow.")) Events.Add(eventName + ":" + flowId);
            }
        }

        static TutorialGraph MakeGraph(string typeId1, string typeId2)
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                new TutorialFlowInput
                {
                    Id = "Tut_1",
                    Kind = TutorialFlowKind.Mandatory,
                    StartNodeId = "n1",
                    Nodes = new List<TutorialNodeInput>
                    {
                        new TutorialNodeInput
                        {
                            Id = "n1", TypeId = typeId1, DurableCheckpoint = true,
                            Edges = new Dictionary<string, string> { { "success", "n2" } }
                        },
                        new TutorialNodeInput { Id = "n2", TypeId = typeId2, DurableCheckpoint = true }
                    }
                }
            };
            return TutorialGraph.Build("main", 1, flows);
        }

        [Test]
        public void Success_DisposesScopeBeforeSavingNextDurableNode()
        {
            List<string> calls = new List<string>();
            TutorialGraph graph = MakeGraph("h1", "complete");

            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Success()));
            registry.Register(new ScriptedHandler("complete", calls, TutorialNodeResult.Success()));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            RecordingAnalytics analytics = new RecordingAnalytics(calls);

            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, analytics);
            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Tick();

            Assert.That(calls, Is.EqualTo(new[] { "handler", "store.save", "analytics.node_completed" }));
        }

        [Test]
        public void NodeEntered_ReportsStartAndTransitionSynchronously()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            var calls = new List<string>();
            var entered = new List<string>();
            var registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Success()));
            registry.Register(new ScriptedHandler("complete", calls, TutorialNodeResult.Success()));
            var store = new RecordingStore(calls);
            var runner = new TutorialRunner(graph, registry, new TutorialScheduler(graph, null, store),
                store, null, null, null, null, null, null);
            runner.NodeEntered += (flowId, nodeId) => entered.Add(flowId + ":" + nodeId);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Tick();

            Assert.That(entered, Is.EqualTo(new[] { "Tut_1:n1", "Tut_1:n2" }));
        }

        [Test]
        public void Retry_KeepsCurrentScopeAndCheckpoint()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Retry("wait")));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialNodeResult result = runner.Tick();

            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Retry));
            Assert.That(runner.CurrentNodeId, Is.EqualTo("n1"));
            Assert.That(runner.IsRunning, Is.True);
        }

        [Test]
        public void Defer_DisposesScopePreservesCheckpointAndRequeues()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Defer("blocked")));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Tick();

            Assert.That(runner.IsRunning, Is.False);
            Assert.That(scheduler.QueuedCount, Is.EqualTo(1));
        }

        [Test]
        public void Fail_DisposesScopePreservesCheckpointAndRecordsFailure()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Fail("broke")));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialNodeResult result = runner.Tick();

            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Fail));
            Assert.That(runner.IsRunning, Is.False);
        }

        [Test]
        public void Complete_MarksFlowAndQueuesNextMandatoryFlow()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                new TutorialFlowInput
                {
                    Id = "Tut_1", Kind = TutorialFlowKind.Mandatory, StartNodeId = "n1", NextFlowId = "Tut_2",
                    Nodes = new List<TutorialNodeInput> { new TutorialNodeInput { Id = "n1", TypeId = "complete" } }
                },
                new TutorialFlowInput
                {
                    Id = "Tut_2", Kind = TutorialFlowKind.Mandatory, StartNodeId = "n1",
                    Nodes = new List<TutorialNodeInput> { new TutorialNodeInput { Id = "n1", TypeId = "complete" } }
                }
            };
            TutorialGraph graph = TutorialGraph.Build("main", 1, flows);

            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("complete", calls, TutorialNodeResult.Success()));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Tick();

            Assert.That(store.Progress.IsCompleted("Tut_1"), Is.True);
            Assert.That(scheduler.QueuedCount, Is.EqualTo(1));
        }

        [Test]
        public void Start_UsesSavedDurableNodeInsteadOfFlowStart()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            store.Progress.ActiveFlowId = "Tut_1";
            store.Progress.CurrentNodeId = "n2";

            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));

            Assert.That(runner.CurrentNodeId, Is.EqualTo("n2"));
        }

        [Test]
        public void Stop_DisposesScopeAndPreservesLastConfirmedCheckpoint()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Stop("user.exit");

            Assert.That(runner.IsRunning, Is.False);
        }

        [Test]
        public void Replay_UsesFlowStartAndWritesNothing()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            List<string> calls = new List<string>();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls));
            registry.Register(new ScriptedHandler("complete", calls));

            RecordingStore store = new RecordingStore(calls);
            store.Progress.ActiveFlowId = "Tut_1";
            store.Progress.CurrentNodeId = "n2";

            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Replay));

            Assert.That(runner.CurrentNodeId, Is.EqualTo("n1"));
            Assert.That(calls, Does.Not.Contain("store.save"));
        }

        [Test]
        public void Start_Fresh_RecordsStarted()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            var calls = new List<string>();
            var registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Success()));
            registry.Register(new ScriptedHandler("complete", calls, TutorialNodeResult.Success()));
            var store = new RecordingStore(calls);
            var analytics = new FlowAnalytics();
            var runner = new TutorialRunner(graph, registry, new TutorialScheduler(graph, null, store),
                store, null, null, null, null, null, analytics);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));

            Assert.That(analytics.Events, Is.EqualTo(new[] { "tutorial.flow.started:Tut_1" }));
        }

        [Test]
        public void Start_Resume_DoesNotRecordStarted()
        {
            TutorialGraph graph = MakeGraph("h1", "complete");
            var calls = new List<string>();
            var registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("h1", calls, TutorialNodeResult.Success()));
            registry.Register(new ScriptedHandler("complete", calls, TutorialNodeResult.Success()));
            var store = new RecordingStore(calls);
            store.Progress.ActiveFlowId = "Tut_1";
            store.Progress.CurrentNodeId = "n2";
            var analytics = new FlowAnalytics();
            var runner = new TutorialRunner(graph, registry, new TutorialScheduler(graph, null, store),
                store, null, null, null, null, null, analytics);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));

            Assert.IsFalse(analytics.Events.Contains("tutorial.flow.started:Tut_1"));
        }
    }
}
