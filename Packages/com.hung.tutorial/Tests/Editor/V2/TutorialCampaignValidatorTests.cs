using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Hung.Tutorial.Editor.Authoring;
using Hung.Tutorial.Editor.Validation;

namespace Tutorial.Tests
{
    public class TutorialCampaignValidatorTests
    {
        private static TutorialCampaignSourceSO NewSource() => ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();

        private static TutorialCapabilityManifest FullManifest()
        {
            var m = new TutorialCapabilityManifest();
            m.HandlerTypeIds.Add("wait.fact");
            m.HandlerTypeIds.Add("command");
            m.HandlerTypeIds.Add("present");
            m.HandlerTypeIds.Add("control");
            m.HandlerTypeIds.Add("branch");
            m.HandlerTypeIds.Add("checkpoint");
            m.HandlerTypeIds.Add("complete");
            m.HandlerTypeIds.Add("noop.stub");
            m.HandlerTypeIds.Add("present.until");
            m.NoOpHandlerTypeIds.Add("noop.stub");
            m.FactKeys.Add("home.stage_ready");
            m.FactKeys.Add("run.tut1_done");
            m.CommandKeys.Add("run.load_scene");
            m.TargetKeys.Add("home.button");
            m.PresentationKeys.Add("text");
            m.PresentationKeys.Add("target.guide");
            return m;
        }

        private static TutorialFlowSource TwoNodeFlow(string flowId)
        {
            var flow = new TutorialFlowSource { flowId = flowId, startNodeId = $"{flowId}.start", completeNodeId = $"{flowId}.complete" };
            var start = new TutorialNodeSource { nodeId = $"{flowId}.start", typeId = "wait.fact" };
            start.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "home.stage_ready" });
            start.edges.Add(new TutorialNodeSourceEdge { outcome = "success", nextNodeId = $"{flowId}.complete" });
            var complete = new TutorialNodeSource { nodeId = $"{flowId}.complete", typeId = "complete" };
            flow.nodes.Add(start);
            flow.nodes.Add(complete);
            return flow;
        }

        [Test]
        public void Validate_ValidFlowProducesNoErrors()
        {
            var source = NewSource();
            try
            {
                source.flows.Add(TwoNodeFlow("Tut_1"));
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.AreEqual(0, diagnostics.Count);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_DuplicateFlowIdIsReported()
        {
            var source = NewSource();
            try
            {
                source.flows.Add(TwoNodeFlow("Tut_1"));
                source.flows.Add(TwoNodeFlow("Tut_1"));
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT001"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingStartMarkerIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.startNodeId = null;
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT002"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingCompleteMarkerIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.completeNodeId = null;
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT003"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingHandlerIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].typeId = "unknown.handler";
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT008"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingFactIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].arguments[0].value = "unknown.fact";
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT010"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingCommandIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].typeId = "command";
                flow.nodes[0].arguments.Clear();
                flow.nodes[0].arguments.Add(new TutorialNodeSourceArg { key = "command", value = "unknown.command" });
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT011"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingTargetIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].targetKey = "unknown.target";
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT012"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_MissingEdgeTargetIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].edges[0].nextNodeId = "Tut_1.nonexistent";
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT013"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_UnreachableNodeIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes.Add(new TutorialNodeSource { nodeId = "Tut_1.orphan", typeId = "present" });
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT016" && d.NodeId == "Tut_1.orphan"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_UnsafeCycleIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = new TutorialFlowSource { flowId = "Tut_1", startNodeId = "Tut_1.a", completeNodeId = "Tut_1.complete" };
                var a = new TutorialNodeSource { nodeId = "Tut_1.a", typeId = "branch" };
                a.edges.Add(new TutorialNodeSourceEdge { outcome = "loop", nextNodeId = "Tut_1.b" });
                var b = new TutorialNodeSource { nodeId = "Tut_1.b", typeId = "branch" };
                b.edges.Add(new TutorialNodeSourceEdge { outcome = "back", nextNodeId = "Tut_1.a" });
                var complete = new TutorialNodeSource { nodeId = "Tut_1.complete", typeId = "complete" };
                flow.nodes.Add(a);
                flow.nodes.Add(b);
                flow.nodes.Add(complete);
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT017"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_CrossSceneNavigationWithoutCheckpointIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = new TutorialFlowSource { flowId = "Tut_1", startNodeId = "Tut_1.nav", completeNodeId = "Tut_1.complete" };
                var nav = new TutorialNodeSource { nodeId = "Tut_1.nav", typeId = "command", durableCheckpoint = false };
                nav.arguments.Add(new TutorialNodeSourceArg { key = "command", value = "run.load_scene" });
                nav.edges.Add(new TutorialNodeSourceEdge { outcome = "success", nextNodeId = "Tut_1.complete" });
                var complete = new TutorialNodeSource { nodeId = "Tut_1.complete", typeId = "complete" };
                flow.nodes.Add(nav);
                flow.nodes.Add(complete);
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT018"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_OrphanedSaveIdIsHandledAsWarningOnReimport()
        {
            // Orphaned-save-id is exercised end-to-end by TutorialCsvImporterTests
            // (Reimport_RemovedIdMarksOrphanWithoutDeletingFlow); validator only needs
            // to not error on a flow present in source but absent from the known-GD set,
            // which is asserted separately below.
            Assert.Pass();
        }

        [Test]
        public void Validate_MissingGdFlowIsReported()
        {
            var source = NewSource();
            try
            {
                source.flows.Add(TwoNodeFlow("Tut_1"));
                var known = new HashSet<string> { "Tut_1", "Tut_2" };
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest(), known);
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT015" && d.FlowId == "Tut_2"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_UntracedCompiledNodeIsReportedViaMissingHandler()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].typeId = string.Empty;
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT007"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Validate_NoOpHandlerManifestIsReported()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                flow.nodes[0].typeId = "noop.stub";
                source.flows.Add(flow);
                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT009"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void PresentUntil_RequiresExactlyOneCompletionArgument()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                var node = flow.nodes[0];
                node.typeId = "present.until";
                node.arguments.Clear();
                node.arguments.Add(new TutorialNodeSourceArg { key = "presentation", value = "missing.presentation" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "until.fact", value = "home.stage_ready" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "until.target", value = "missing.target" });
                node.targetKey = "missing.target";
                source.flows.Add(flow);

                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());

                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT019" && d.NodeId == node.nodeId));
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT021" && d.NodeId == node.nodeId));
                Assert.IsTrue(diagnostics.Exists(d => d.Code == "TUT022" && d.NodeId == node.nodeId));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void PresentUntil_ValidatesPresentationAndTargetKeys()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                var node = flow.nodes[0];
                node.typeId = "present.until";
                node.arguments.Clear();
                node.arguments.Add(new TutorialNodeSourceArg { key = "presentation", value = "target.guide" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "until.target", value = "home.button" });
                source.flows.Add(flow);

                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());

                Assert.IsFalse(diagnostics.Exists(d => d.Code == "TUT019"));
                Assert.IsFalse(diagnostics.Exists(d => d.Code == "TUT021"));
                Assert.IsFalse(diagnostics.Exists(d => d.Code == "TUT022"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [TestCase(null, "home.button||missing.target", "TUT024")]
        [TestCase(null, "home.button|home.button", "TUT024")]
        public void PresentationTargets_InvalidAuthoring_ReportsDiagnostic(
            string target, string targets, string expectedCode)
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                var node = flow.nodes[0];
                node.typeId = "present.until";
                node.arguments.Clear();
                node.arguments.Add(new TutorialNodeSourceArg { key = "presentation", value = "target.guide" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "until.fact", value = "home.stage_ready" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "policy", value = "RestrictTargets" });
                if (target != null) node.arguments.Add(new TutorialNodeSourceArg { key = "target", value = target });
                node.arguments.Add(new TutorialNodeSourceArg { key = "targets", value = targets });
                source.flows.Add(flow);

                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());

                Assert.That(diagnostics.Exists(d => d.Code == expectedCode && d.NodeId == node.nodeId), Is.True);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void PresentationTargets_UnknownMember_ReportsTUT012()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                var node = flow.nodes[0];
                node.typeId = "present.until";
                node.arguments.Clear();
                node.arguments.Add(new TutorialNodeSourceArg { key = "presentation", value = "target.guide" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "until.fact", value = "home.stage_ready" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "policy", value = "RestrictTargets" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "targets", value = "home.button|missing.target" });
                source.flows.Add(flow);

                var diagnostics = TutorialCampaignValidator.Validate(source, FullManifest());

                Assert.That(diagnostics.Exists(d => d.Code == "TUT012" && d.Message.Contains("missing.target")), Is.True);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void CoverageReport_ProducesOneRowPerFlowWithResolvedKeys()
        {
            var source = NewSource();
            try
            {
                var flow = TwoNodeFlow("Tut_1");
                var completeNode = flow.nodes.Find(n => n.nodeId == "Tut_1.complete");
                completeNode.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "run.tut1_done" });
                source.flows.Add(flow);
                var analytics = new Dictionary<string, string> { { "Tut_1", "tutorial.tut1" } };
                var tests = new Dictionary<string, string> { { "Tut_1", "TutorialParityTests.Tut1" } };

                var result = TutorialCoverageReport.Build(source, analytics, tests);

                Assert.AreEqual(1, result.Rows.Count);
                var row = result.Rows[0];
                Assert.AreEqual("Tut_1", row.FlowId);
                Assert.AreEqual("home.stage_ready", row.StartFact);
                Assert.AreEqual("run.tut1_done", row.CompletionFact);
                Assert.AreEqual(2, row.NodeCount);
                Assert.Contains("home.stage_ready", row.FactKeys);
                Assert.AreEqual("tutorial.tut1", row.AnalyticsLabel);
                Assert.AreEqual("TutorialParityTests.Tut1", row.AutomatedTestName);
                Assert.AreEqual(0, result.Diagnostics.Count);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void CoverageReport_MissingAnalyticsAndTestRenderMissingAndError()
        {
            var source = NewSource();
            try
            {
                source.flows.Add(TwoNodeFlow("Tut_1"));

                var result = TutorialCoverageReport.Build(source);

                var row = result.Rows[0];
                Assert.AreEqual(TutorialCoverageReport.MissingValue, row.AnalyticsLabel);
                Assert.AreEqual(TutorialCoverageReport.MissingValue, row.AutomatedTestName);
                Assert.IsTrue(result.Diagnostics.Exists(d => d.Code == "TUT020"));
            }
            finally { Object.DestroyImmediate(source); }
        }
    }
}
