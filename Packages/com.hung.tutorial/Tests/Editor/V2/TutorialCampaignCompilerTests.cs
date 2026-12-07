using NUnit.Framework;
using UnityEngine;
using Hung.Tutorial.Core;
using Hung.Tutorial.Editor.Authoring;
using Hung.Tutorial.Editor.Compile;
using UnityCampaign = Hung.Tutorial.Unity.TutorialCampaignSO;

namespace Tutorial.Tests
{
    public class TutorialCampaignCompilerTests
    {
        private static TutorialCampaignSourceSO NewSource(string campaignId = "main")
        {
            var s = ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();
            s.campaignId = campaignId;
            return s;
        }

        private static TutorialFlowSource MakeFlow(string flowId, Vector2 startPos, Vector2 completePos)
        {
            var flow = new TutorialFlowSource
            {
                flowId = flowId,
                kind = TutorialFlowKind.Mandatory,
                startNodeId = $"{flowId}.start",
                completeNodeId = $"{flowId}.complete",
            };
            var start = new TutorialNodeSource { nodeId = $"{flowId}.start", typeId = "wait.fact", editorPosition = startPos };
            start.arguments.Add(new TutorialNodeSourceArg { key = "b", value = "2" });
            start.arguments.Add(new TutorialNodeSourceArg { key = "a", value = "1" });
            start.edges.Add(new TutorialNodeSourceEdge { outcome = "z", nextNodeId = $"{flowId}.complete" });
            start.edges.Add(new TutorialNodeSourceEdge { outcome = "a", nextNodeId = $"{flowId}.complete" });
            flow.nodes.Add(start);

            var complete = new TutorialNodeSource { nodeId = $"{flowId}.complete", typeId = "complete", editorPosition = completePos };
            flow.nodes.Add(complete);
            return flow;
        }

        [Test]
        public void Compile_IdenticalSourceYieldsByteIdenticalJson()
        {
            var srcA = NewSource();
            var srcB = NewSource();
            var destA = ScriptableObject.CreateInstance<UnityCampaign>();
            var destB = ScriptableObject.CreateInstance<UnityCampaign>();
            try
            {
                srcA.flows.Add(MakeFlow("Tut_1", new Vector2(10, 20), new Vector2(200, 20)));
                srcB.flows.Add(MakeFlow("Tut_1", new Vector2(999, 999), new Vector2(1, 1)));

                var resultA = TutorialCampaignCompiler.Compile(srcA, destA);
                var resultB = TutorialCampaignCompiler.Compile(srcB, destB);

                Assert.IsTrue(resultA.Success);
                Assert.IsTrue(resultB.Success);

                string jsonA = TutorialCampaignCompiler.ToDeterministicJson(destA);
                string jsonB = TutorialCampaignCompiler.ToDeterministicJson(destB);

                Assert.AreEqual(jsonA, jsonB, "editor positions must not affect compiled output");
            }
            finally
            {
                Object.DestroyImmediate(srcA);
                Object.DestroyImmediate(srcB);
                Object.DestroyImmediate(destA);
                Object.DestroyImmediate(destB);
            }
        }

        [Test]
        public void Compile_FlowAndNodeOrderingDoesNotAffectOutput()
        {
            var srcForward = NewSource();
            var srcReversed = NewSource();
            var destForward = ScriptableObject.CreateInstance<UnityCampaign>();
            var destReversed = ScriptableObject.CreateInstance<UnityCampaign>();
            try
            {
                srcForward.flows.Add(MakeFlow("Tut_1", Vector2.zero, Vector2.zero));
                srcForward.flows.Add(MakeFlow("Tut_2", Vector2.zero, Vector2.zero));

                srcReversed.flows.Add(MakeFlow("Tut_2", Vector2.zero, Vector2.zero));
                srcReversed.flows.Add(MakeFlow("Tut_1", Vector2.zero, Vector2.zero));

                TutorialCampaignCompiler.Compile(srcForward, destForward);
                TutorialCampaignCompiler.Compile(srcReversed, destReversed);

                string jsonForward = TutorialCampaignCompiler.ToDeterministicJson(destForward);
                string jsonReversed = TutorialCampaignCompiler.ToDeterministicJson(destReversed);

                Assert.AreEqual(jsonForward, jsonReversed);
            }
            finally
            {
                Object.DestroyImmediate(srcForward);
                Object.DestroyImmediate(srcReversed);
                Object.DestroyImmediate(destForward);
                Object.DestroyImmediate(destReversed);
            }
        }

        [Test]
        public void Compile_DuplicateArgumentKeyBlocksCompile()
        {
            var src = NewSource();
            var dest = ScriptableObject.CreateInstance<UnityCampaign>();
            try
            {
                var flow = new TutorialFlowSource { flowId = "Tut_1", startNodeId = "Tut_1.start", completeNodeId = "Tut_1.complete" };
                var node = new TutorialNodeSource { nodeId = "Tut_1.start", typeId = "wait.fact" };
                node.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "a" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "b" });
                flow.nodes.Add(node);
                src.flows.Add(flow);

                var result = TutorialCampaignCompiler.Compile(src, dest);

                Assert.IsFalse(result.Success);
                Assert.IsTrue(result.Errors.Exists(e => e.NodeId == "Tut_1.start"));
            }
            finally
            {
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(dest);
            }
        }

        [Test]
        public void Compile_FailureLeavesDestinationUnchanged()
        {
            var src = NewSource();
            var dest = ScriptableObject.CreateInstance<UnityCampaign>();
            try
            {
                dest.campaignId = "untouched";
                dest.contentVersion = 42;

                var flow = new TutorialFlowSource { flowId = "Tut_1", startNodeId = "Tut_1.start", completeNodeId = "Tut_1.complete" };
                var node = new TutorialNodeSource { nodeId = "Tut_1.start", typeId = "wait.fact" };
                node.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "a" });
                node.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "b" });
                flow.nodes.Add(node);
                src.flows.Add(flow);

                var result = TutorialCampaignCompiler.Compile(src, dest);

                Assert.IsFalse(result.Success);
                Assert.AreEqual("untouched", dest.campaignId);
                Assert.AreEqual(42, dest.contentVersion);
                Assert.AreEqual(0, dest.flows.Count);
            }
            finally
            {
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(dest);
            }
        }
    }
}
