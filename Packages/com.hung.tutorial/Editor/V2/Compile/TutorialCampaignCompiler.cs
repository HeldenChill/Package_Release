using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Hung.Tutorial.Editor.Authoring;
using UnityCampaign = Hung.Tutorial.Unity.TutorialCampaignSO;
using UnityFlow = Hung.Tutorial.Unity.TutorialFlowDefinition;
using UnityNode = Hung.Tutorial.Unity.TutorialNodeDefinition;
using UnityEdge = Hung.Tutorial.Unity.TutorialEdgeDefinition;
using UnityStringPair = Hung.Tutorial.Unity.TutorialStringPair;

namespace Hung.Tutorial.Editor.Compile
{
    public sealed class TutorialCompileDiagnostic
    {
        public string FlowId;
        public string NodeId;
        public string Message;

        public TutorialCompileDiagnostic(string flowId, string nodeId, string message)
        {
            FlowId = flowId;
            NodeId = nodeId;
            Message = message;
        }
    }

    public sealed class TutorialCompileResult
    {
        public List<TutorialCompileDiagnostic> Errors { get; } = new List<TutorialCompileDiagnostic>();
        public bool Success => Errors.Count == 0;
    }

    /// <summary>
    /// Deterministically compiles a TutorialCampaignSourceSO into a runtime TutorialCampaignSO.
    /// Flows/nodes/argument-keys/edge-outcomes are sorted ordinally so output is stable
    /// regardless of source authoring order. Editor-only fields (editorPosition, GD trace)
    /// are never copied. Writes to destination only after full in-memory validation succeeds;
    /// on failure destination bytes are left untouched.
    /// </summary>
    public static class TutorialCampaignCompiler
    {
        public static TutorialCompileResult Compile(TutorialCampaignSourceSO source, UnityCampaign destination)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (destination == null) throw new ArgumentNullException(nameof(destination));

            var result = new TutorialCompileResult();
            var compiledFlows = new List<UnityFlow>();

            var sortedFlows = source.flows
                .OrderBy(f => f.flowId, StringComparer.Ordinal)
                .ToList();

            foreach (var flowSource in sortedFlows)
            {
                var compiledFlow = new UnityFlow
                {
                    id = flowSource.flowId,
                    kind = flowSource.kind,
                    startNodeId = flowSource.startNodeId,
                    eligibilityFact = flowSource.eligibilityFact,
                    nextFlowId = flowSource.nextFlowId,
                };

                var sortedNodes = flowSource.nodes
                    .OrderBy(n => n.nodeId, StringComparer.Ordinal)
                    .ToList();

                foreach (var nodeSource in sortedNodes)
                {
                    var seenArgKeys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var arg in nodeSource.arguments)
                    {
                        if (!seenArgKeys.Add(arg.key))
                        {
                            result.Errors.Add(new TutorialCompileDiagnostic(
                                flowSource.flowId, nodeSource.nodeId,
                                $"Duplicate argument key '{arg.key}'"));
                        }
                    }

                    var compiledNode = new UnityNode
                    {
                        id = nodeSource.nodeId,
                        typeId = nodeSource.typeId,
                        durableCheckpoint = nodeSource.durableCheckpoint,
                        interactionPolicy = nodeSource.policy,
                        targetKey = nodeSource.targetKey,
                    };

                    compiledNode.arguments = nodeSource.arguments
                        .OrderBy(a => a.key, StringComparer.Ordinal)
                        .Select(a => new UnityStringPair { key = a.key, value = a.value })
                        .ToList();

                    compiledNode.edges = nodeSource.edges
                        .OrderBy(e => e.outcome, StringComparer.Ordinal)
                        .Select(e => new UnityEdge { outcome = e.outcome, nextNodeId = e.nextNodeId })
                        .ToList();

                    compiledFlow.nodes.Add(compiledNode);
                }

                compiledFlows.Add(compiledFlow);
            }

            if (!result.Success)
                return result;

            destination.contentVersion = source.contentVersion;
            destination.campaignId = source.campaignId;
            destination.flows = compiledFlows;

            EditorUtility.SetDirty(destination);

            return result;
        }

        /// <summary>Byte-for-byte deterministic JSON representation of a compiled campaign, for identity tests.</summary>
        public static string ToDeterministicJson(UnityCampaign campaign) => EditorJsonUtility.ToJson(campaign);
    }
}
