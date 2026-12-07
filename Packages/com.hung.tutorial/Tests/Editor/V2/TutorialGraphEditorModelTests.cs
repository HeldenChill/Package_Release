using NUnit.Framework;
using UnityEngine;
using Hung.Tutorial.Editor.Authoring;
using Hung.Tutorial.Editor.Graph;

namespace Tutorial.Tests
{
    public class TutorialGraphEditorModelTests
    {
        private static TutorialCampaignSourceSO NewSource()
        {
            var s = ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();
            var flow = new TutorialFlowSource { flowId = "Tut_1", startNodeId = "Tut_1.start", completeNodeId = "Tut_1.complete" };
            var start = new TutorialNodeSource { nodeId = "Tut_1.start", typeId = "wait.fact" };
            start.edges.Add(new TutorialNodeSourceEdge { outcome = "success", nextNodeId = "Tut_1.complete" });
            var complete = new TutorialNodeSource { nodeId = "Tut_1.complete", typeId = "complete" };
            flow.nodes.Add(start);
            flow.nodes.Add(complete);
            s.flows.Add(flow);
            return s;
        }

        [Test]
        public void FindFlow_And_FindNode_ResolveByStableId()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);

                var flow = model.FindFlow("Tut_1");
                Assert.IsNotNull(flow);

                var node = model.FindNode("Tut_1", "Tut_1.start");
                Assert.IsNotNull(node);
                Assert.AreEqual("wait.fact", node.typeId);

                Assert.IsNull(model.FindFlow("Tut_missing"));
                Assert.IsNull(model.FindNode("Tut_1", "missing.node"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void TryResolveRuntimeNode_FindsMatchingSourceObjects()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);

                bool found = model.TryResolveRuntimeNode("Tut_1", "Tut_1.complete", out var flow, out var node);

                Assert.IsTrue(found);
                Assert.AreEqual("Tut_1", flow.flowId);
                Assert.AreEqual("Tut_1.complete", node.nodeId);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void TryResolveRuntimeNode_ReturnsFalseForUnknownIds()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);

                bool found = model.TryResolveRuntimeNode("Tut_missing", "node.x", out var flow, out var node);

                Assert.IsFalse(found);
                Assert.IsNull(flow);
                Assert.IsNull(node);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void AddEdge_RejectsDuplicateOutcomeOnSameNode()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var start = model.FindNode("Tut_1", "Tut_1.start");

                bool addedDuplicate = model.AddEdge(start, "success", "Tut_1.complete");

                Assert.IsFalse(addedDuplicate);
                Assert.AreEqual(1, start.edges.Count);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void AddEdge_And_RemoveEdge_RoundTrip()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var start = model.FindNode("Tut_1", "Tut_1.start");

                bool added = model.AddEdge(start, "fail", "Tut_1.complete");
                Assert.IsTrue(added);
                Assert.AreEqual(2, start.edges.Count);

                bool removed = model.RemoveEdge(start, "fail");
                Assert.IsTrue(removed);
                Assert.AreEqual(1, start.edges.Count);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void AllocateNodeId_NeverCollidesWithExisting()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");

                string id1 = model.AllocateNodeId(flow);
                flow.nodes.Add(new TutorialNodeSource { nodeId = id1 });
                string id2 = model.AllocateNodeId(flow);

                Assert.AreNotEqual(id1, id2);
                Assert.IsFalse(flow.nodes.Exists(n => n.nodeId == id2));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void AddNode_And_RemoveNode_CleansUpEdgesAndMarkers()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");

                var newNode = model.AddNode(flow, "present");
                model.AddEdge(model.FindNode("Tut_1", "Tut_1.start"), "extra", newNode.nodeId);

                bool removed = model.RemoveNode(flow, newNode.nodeId);

                Assert.IsTrue(removed);
                Assert.IsFalse(flow.nodes.Exists(n => n.nodeId == newNode.nodeId));
                var start = model.FindNode("Tut_1", "Tut_1.start");
                Assert.IsFalse(start.edges.Exists(e => e.nextNodeId == newNode.nodeId));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void RemoveNode_ClearsStartAndCompleteMarkersIfTargeted()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");

                model.RemoveNode(flow, "Tut_1.complete");

                Assert.IsNull(flow.completeNodeId);
                Assert.AreEqual("Tut_1.start", flow.startNodeId);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void CalculateRanks_LinearFlowIncreasesRankByOne()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");

                var ranks = model.CalculateRanks(flow);

                Assert.AreEqual(0, ranks["Tut_1.start"]);
                Assert.AreEqual(1, ranks["Tut_1.complete"]);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void CalculateRanks_IgnoresBackEdgesWithoutInfiniteLoop()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");
                // introduce a cycle: complete -> start (back edge)
                var complete = model.FindNode("Tut_1", "Tut_1.complete");
                complete.edges.Add(new TutorialNodeSourceEdge { outcome = "retry", nextNodeId = "Tut_1.start" });

                var ranks = model.CalculateRanks(flow);

                Assert.AreEqual(0, ranks["Tut_1.start"]);
                Assert.AreEqual(1, ranks["Tut_1.complete"]);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void CalculateRanks_UnreachableNodeStillGetsAFallbackRank()
        {
            var source = NewSource();
            try
            {
                var model = new TutorialGraphEditorModel();
                model.SetSource(source);
                var flow = model.FindFlow("Tut_1");
                flow.nodes.Add(new TutorialNodeSource { nodeId = "Tut_1.orphan", typeId = "present" });

                var ranks = model.CalculateRanks(flow);

                Assert.IsTrue(ranks.ContainsKey("Tut_1.orphan"));
                Assert.Greater(ranks["Tut_1.orphan"], ranks["Tut_1.complete"]);
            }
            finally { Object.DestroyImmediate(source); }
        }
    }
}
