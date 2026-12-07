using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Hung.Tutorial.Core;
using Hung.Tutorial.Editor.Authoring;

namespace Tutorial.Tests
{
    public class TutorialCampaignSourceTests
    {
        [Test]
        public void EditorJsonUtility_Roundtrip_PreservesAllFields()
        {
            var source = ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();
            try
            {
                var flow = new TutorialFlowSource
                {
                    flowId = "Tut_1",
                    startNodeId = "Tut_1.start",
                    completeNodeId = "Tut_1.complete",
                    trace = new TutorialGdTrace
                    {
                        gdName = "Onboarding",
                        location = "Home",
                        description = "First time flow",
                        figmaLink = "https://figma.example/Tut_1"
                    }
                };

                var startNode = new TutorialNodeSource
                {
                    nodeId = "Tut_1.start",
                    typeId = "wait.fact",
                    editorPosition = new Vector2(10f, 20f),
                    policy = TutorialInteractionPolicy.Guide,
                    targetKey = "home.button",
                };
                startNode.arguments.Add(new TutorialNodeSourceArg { key = "fact", value = "home.stage_ready" });
                startNode.edges.Add(new TutorialNodeSourceEdge { outcome = "success", nextNodeId = "Tut_1.complete" });
                flow.nodes.Add(startNode);

                var completeNode = new TutorialNodeSource
                {
                    nodeId = "Tut_1.complete",
                    typeId = "complete",
                    editorPosition = new Vector2(200f, 20f),
                    policy = TutorialInteractionPolicy.Observe,
                };
                flow.nodes.Add(completeNode);

                source.flows.Add(flow);

                string json = EditorJsonUtility.ToJson(source);
                var roundtripped = ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();
                try
                {
                    EditorJsonUtility.FromJsonOverwrite(json, roundtripped);

                    Assert.AreEqual(1, roundtripped.flows.Count);
                    var rFlow = roundtripped.flows[0];
                    Assert.AreEqual("Tut_1", rFlow.flowId);
                    Assert.AreEqual("Tut_1.start", rFlow.startNodeId);
                    Assert.AreEqual("Tut_1.complete", rFlow.completeNodeId);
                    Assert.AreEqual("Onboarding", rFlow.trace.gdName);
                    Assert.AreEqual("Home", rFlow.trace.location);
                    Assert.AreEqual("First time flow", rFlow.trace.description);
                    Assert.AreEqual("https://figma.example/Tut_1", rFlow.trace.figmaLink);

                    Assert.AreEqual(2, rFlow.nodes.Count);
                    var rStart = rFlow.nodes[0];
                    Assert.AreEqual("Tut_1.start", rStart.nodeId);
                    Assert.AreEqual(new Vector2(10f, 20f), rStart.editorPosition);
                    Assert.AreEqual(TutorialInteractionPolicy.Guide, rStart.policy);
                    Assert.AreEqual("home.button", rStart.targetKey);
                    Assert.AreEqual(1, rStart.arguments.Count);
                    Assert.AreEqual("fact", rStart.arguments[0].key);
                    Assert.AreEqual("home.stage_ready", rStart.arguments[0].value);
                    Assert.AreEqual(1, rStart.edges.Count);
                    Assert.AreEqual("success", rStart.edges[0].outcome);
                    Assert.AreEqual("Tut_1.complete", rStart.edges[0].nextNodeId);
                }
                finally
                {
                    Object.DestroyImmediate(roundtripped);
                }
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
