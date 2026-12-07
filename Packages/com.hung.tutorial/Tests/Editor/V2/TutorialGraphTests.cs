using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialGraphTests
    {
        static TutorialNodeInput Node(string id, Dictionary<string, string> edges = null) => new TutorialNodeInput
        {
            Id = id,
            TypeId = "checkpoint",
            Edges = edges ?? new Dictionary<string, string>()
        };

        static TutorialFlowInput Flow(string id, string startNodeId, List<TutorialNodeInput> nodes) => new TutorialFlowInput
        {
            Id = id,
            Kind = TutorialFlowKind.Mandatory,
            StartNodeId = startNodeId,
            Nodes = nodes
        };

        [Test]
        public void Build_RejectsDuplicateFlowIds()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                Flow("Tut_1", "n1", new List<TutorialNodeInput> { Node("n1") }),
                Flow("Tut_1", "n1", new List<TutorialNodeInput> { Node("n1") })
            };

            TutorialGraphBuildException ex = Assert.Throws<TutorialGraphBuildException>(() =>
                TutorialGraph.Build("main", 1, flows));
            Assert.That(ex.Message, Does.Contain("Tut_1"));
        }

        [Test]
        public void Build_RejectsDuplicateNodeIdsWithinFlow()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                Flow("Tut_1", "n1", new List<TutorialNodeInput> { Node("n1"), Node("n1") })
            };

            TutorialGraphBuildException ex = Assert.Throws<TutorialGraphBuildException>(() =>
                TutorialGraph.Build("main", 1, flows));
            Assert.That(ex.Message, Does.Contain("n1"));
        }

        [Test]
        public void Build_RejectsMissingStartNode()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                Flow("Tut_1", "missing", new List<TutorialNodeInput> { Node("n1") })
            };

            TutorialGraphBuildException ex = Assert.Throws<TutorialGraphBuildException>(() =>
                TutorialGraph.Build("main", 1, flows));
            Assert.That(ex.Message, Does.Contain("missing"));
        }

        [Test]
        public void Build_RejectsEdgeToMissingNode()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                Flow("Tut_1", "n1", new List<TutorialNodeInput>
                {
                    Node("n1", new Dictionary<string, string> { { "success", "ghost" } })
                })
            };

            TutorialGraphBuildException ex = Assert.Throws<TutorialGraphBuildException>(() =>
                TutorialGraph.Build("main", 1, flows));
            Assert.That(ex.Message, Does.Contain("ghost"));
        }

        [Test]
        public void Build_ReturnsFlowAndNodeByStableId()
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>
            {
                Flow("Tut_1", "n1", new List<TutorialNodeInput> { Node("n1") })
            };

            TutorialGraph graph = TutorialGraph.Build("main", 1, flows);

            Assert.That(graph.GetFlow("Tut_1").GetNode("n1").Id, Is.EqualTo("n1"));
        }
    }
}
