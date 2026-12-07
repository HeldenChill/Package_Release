using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialRuntimeObservationTests
    {
        sealed class ScriptedHandler : ITutorialNodeHandler
        {
            public string TypeId { get; }
            public Queue<TutorialNodeResult> Results;
            public ScriptedHandler(string typeId, params TutorialNodeResult[] results)
            {
                TypeId = typeId;
                Results = new Queue<TutorialNodeResult>(results);
            }
            public TutorialNodeResult Execute(ITutorialNodeContext context)
                => Results.Count > 0 ? Results.Dequeue() : TutorialNodeResult.Success();
        }

        sealed class RecordingStore : ITutorialProgressStore
        {
            public TutorialProgress Progress = new TutorialProgress();
            public TutorialProgress Load() => Progress;
            public void Save(TutorialProgress progress) => Progress = progress;
        }

        static TutorialGraph MakeGraph()
        {
            var flows = new List<TutorialFlowInput>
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
                            Id = "n1",
                            TypeId = "present.until",
                            DurableCheckpoint = true,
                            InteractionPolicy = TutorialInteractionPolicy.Guide,
                            TargetKey = "gameplay.start_wave_button",
                            Arguments = new Dictionary<string, string>
                            {
                                { "presentation", "guide.start_wave" },
                                { "target", "gameplay.start_wave_button" },
                                { "targets", "gameplay.trader.slot.1|gameplay.trader.slot.4" }
                            },
                            Edges = new Dictionary<string, string> { { "success", "n2" } }
                        },
                        new TutorialNodeInput { Id = "n2", TypeId = "complete", DurableCheckpoint = true }
                    }
                }
            };
            return TutorialGraph.Build("main", 1, flows);
        }

        static TutorialRunner MakeRunner(TutorialGraph graph, RecordingStore store, out TutorialHandlerRegistry registry)
        {
            registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("present.until", TutorialNodeResult.Retry("waiting")));
            registry.Register(new ScriptedHandler("complete", TutorialNodeResult.Success()));
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            return new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);
        }

        [Test]
        public void CaptureObservation_WhileRunning_ReportsAuthoredNodeShape()
        {
            TutorialGraph graph = MakeGraph();
            RecordingStore store = new RecordingStore();
            TutorialRunner runner = MakeRunner(graph, store, out _);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.IsRunning, Is.True);
            Assert.That(observation.FlowId, Is.EqualTo("Tut_1"));
            Assert.That(observation.NodeId, Is.EqualTo("n1"));
            Assert.That(observation.NodeTypeId, Is.EqualTo("present.until"));
            Assert.That(observation.NodeIsDurableCheckpoint, Is.True);
            Assert.That(observation.AuthoredInteractionPolicy, Is.EqualTo(TutorialInteractionPolicy.Guide));
            Assert.That(observation.AuthoredPresentationKey, Is.EqualTo("guide.start_wave"));
            Assert.That(observation.AuthoredTargetKeys, Is.EquivalentTo(new[]
            {
                "gameplay.start_wave_button",
                "gameplay.trader.slot.1",
                "gameplay.trader.slot.4"
            }));
        }

        [Test]
        public void CaptureObservation_TargetKeysAreOrdinalDistinct()
        {
            var flows = new List<TutorialFlowInput>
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
                            Id = "n1",
                            TypeId = "present.until",
                            TargetKey = "dup.key",
                            Arguments = new Dictionary<string, string>
                            {
                                { "target", "dup.key" },
                                { "targets", "dup.key|other.key" }
                            },
                            Edges = new Dictionary<string, string> { { "success", "n2" } }
                        },
                        new TutorialNodeInput { Id = "n2", TypeId = "complete" }
                    }
                }
            };
            TutorialGraph graph = TutorialGraph.Build("main", 1, flows);
            RecordingStore store = new RecordingStore();
            TutorialRunner runner = MakeRunner(graph, store, out _);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.AuthoredTargetKeys, Is.EquivalentTo(new[] { "dup.key", "other.key" }));
        }

        [Test]
        public void CaptureObservation_ReturnedCollectionIsNotLiveGraphState()
        {
            TutorialGraph graph = MakeGraph();
            RecordingStore store = new RecordingStore();
            TutorialRunner runner = MakeRunner(graph, store, out _);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.AuthoredTargetKeys, Is.Not.SameAs(graph.GetFlow("Tut_1").GetNode("n1").Arguments));
            Assert.DoesNotThrow(() =>
            {
                var _ = observation.AuthoredTargetKeys.Count;
            });
        }

        [Test]
        public void CaptureObservation_DurableResumeNodeId_ComesFromProgressStore_NotLastCompletedGuess()
        {
            TutorialGraph graph = MakeGraph();
            RecordingStore store = new RecordingStore();
            store.Progress.ActiveFlowId = "Tut_1";
            store.Progress.CurrentNodeId = "n1";
            TutorialRunner runner = MakeRunner(graph, store, out _);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.DurableResumeNodeId, Is.EqualTo("n1"));
        }

        [Test]
        public void CaptureObservation_AfterStop_ReportsInactiveWithEmptyIdentities()
        {
            TutorialGraph graph = MakeGraph();
            RecordingStore store = new RecordingStore();
            TutorialRunner runner = MakeRunner(graph, store, out _);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Stop("test.stop");
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.IsRunning, Is.False);
            Assert.That(observation.FlowId, Is.Empty);
            Assert.That(observation.NodeId, Is.Empty);
            Assert.That(observation.AuthoredTargetKeys, Is.Empty);
        }

        [Test]
        public void CaptureObservation_AfterCompletion_ReportsInactiveWithEmptyIdentities()
        {
            var flows = new List<TutorialFlowInput>
            {
                new TutorialFlowInput
                {
                    Id = "Tut_1", Kind = TutorialFlowKind.Mandatory, StartNodeId = "n1",
                    Nodes = new List<TutorialNodeInput> { new TutorialNodeInput { Id = "n1", TypeId = "complete" } }
                }
            };
            TutorialGraph graph = TutorialGraph.Build("main", 1, flows);
            RecordingStore store = new RecordingStore();
            TutorialHandlerRegistry registry = new TutorialHandlerRegistry();
            registry.Register(new ScriptedHandler("complete", TutorialNodeResult.Success()));
            TutorialScheduler scheduler = new TutorialScheduler(graph, null, store);
            TutorialRunner runner = new TutorialRunner(graph, registry, scheduler, store, null, null, null, null, null, null);

            runner.Start(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));
            runner.Tick();
            TutorialRuntimeObservation observation = runner.CaptureObservation();

            Assert.That(observation.IsRunning, Is.False);
            Assert.That(observation.FlowId, Is.Empty);
            Assert.That(observation.AuthoredTargetKeys, Is.Empty);
        }

        [Test]
        public void Inactive_ReportsNotRunningWithEmptyIdentities()
        {
            TutorialRuntimeObservation observation = TutorialRuntimeObservation.Inactive;

            Assert.That(observation.IsRunning, Is.False);
            Assert.That(observation.FlowId, Is.Empty);
            Assert.That(observation.NodeId, Is.Empty);
            Assert.That(observation.AuthoredTargetKeys, Is.Empty);
        }
    }
}
