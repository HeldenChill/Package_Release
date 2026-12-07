using System;
using System.Collections.Generic;
using System.Linq;

namespace Hung.Tutorial.Core
{
    public sealed class TutorialGraphBuildException : Exception
    {
        public TutorialGraphBuildException(string message) : base(message) { }
    }

    // Plain input DTOs so Core never depends on Unity serialization types.
    public sealed class TutorialFlowInput
    {
        public string Id;
        public TutorialFlowKind Kind;
        public string StartNodeId;
        public string EligibilityFact;
        public string NextFlowId;
        public List<TutorialNodeInput> Nodes = new List<TutorialNodeInput>();
    }

    public sealed class TutorialNodeInput
    {
        public string Id;
        public string TypeId;
        public bool DurableCheckpoint;
        public TutorialInteractionPolicy InteractionPolicy;
        public string TargetKey;
        public Dictionary<string, string> Arguments = new Dictionary<string, string>();
        public Dictionary<string, string> Edges = new Dictionary<string, string>();
    }

    public sealed class TutorialRuntimeNode
    {
        public string Id { get; }
        public string TypeId { get; }
        public bool DurableCheckpoint { get; }
        public TutorialInteractionPolicy InteractionPolicy { get; }
        public string TargetKey { get; }
        public IReadOnlyDictionary<string, string> Arguments { get; }
        public IReadOnlyDictionary<string, string> Edges { get; }

        internal TutorialRuntimeNode(TutorialNodeInput input)
        {
            Id = input.Id;
            TypeId = input.TypeId;
            DurableCheckpoint = input.DurableCheckpoint;
            InteractionPolicy = input.InteractionPolicy;
            TargetKey = input.TargetKey ?? string.Empty;
            Arguments = new Dictionary<string, string>(input.Arguments ?? new Dictionary<string, string>());
            Edges = new Dictionary<string, string>(input.Edges ?? new Dictionary<string, string>());
        }

        public bool TryGetNext(string outcome, out string nextNodeId) => Edges.TryGetValue(outcome, out nextNodeId);
    }

    public sealed class TutorialRuntimeFlow
    {
        public string Id { get; }
        public TutorialFlowKind Kind { get; }
        public string StartNodeId { get; }
        public string EligibilityFact { get; }
        public string NextFlowId { get; }
        public IReadOnlyCollection<TutorialRuntimeNode> Nodes { get; }

        readonly Dictionary<string, TutorialRuntimeNode> _byId;

        internal TutorialRuntimeFlow(TutorialFlowInput input)
        {
            Id = input.Id;
            Kind = input.Kind;
            StartNodeId = input.StartNodeId;
            EligibilityFact = input.EligibilityFact ?? string.Empty;
            NextFlowId = input.NextFlowId ?? string.Empty;

            _byId = new Dictionary<string, TutorialRuntimeNode>();
            foreach (TutorialNodeInput node in input.Nodes)
            {
                _byId[node.Id] = new TutorialRuntimeNode(node);
            }
            Nodes = _byId.Values.ToArray();
        }

        public TutorialRuntimeNode GetNode(string nodeId) => _byId[nodeId];
        public bool TryGetNode(string nodeId, out TutorialRuntimeNode node) => _byId.TryGetValue(nodeId, out node);
    }

    public sealed class TutorialGraph
    {
        public string CampaignId { get; }
        public int ContentVersion { get; }
        public IReadOnlyCollection<TutorialRuntimeFlow> Flows { get; }

        readonly Dictionary<string, TutorialRuntimeFlow> _byId;

        TutorialGraph(string campaignId, int contentVersion, Dictionary<string, TutorialRuntimeFlow> flows)
        {
            CampaignId = campaignId;
            ContentVersion = contentVersion;
            _byId = flows;
            Flows = flows.Values.ToArray();
        }

        public TutorialRuntimeFlow GetFlow(string flowId) => _byId[flowId];
        public bool TryGetFlow(string flowId, out TutorialRuntimeFlow flow) => _byId.TryGetValue(flowId, out flow);

        public static TutorialGraph Build(string campaignId, int contentVersion, IReadOnlyList<TutorialFlowInput> flowInputs)
        {
            Dictionary<string, TutorialRuntimeFlow> byId = new Dictionary<string, TutorialRuntimeFlow>();

            foreach (TutorialFlowInput flow in flowInputs)
            {
                if (byId.ContainsKey(flow.Id))
                    throw new TutorialGraphBuildException($"Duplicate flow id '{flow.Id}'.");

                HashSet<string> nodeIds = new HashSet<string>();
                foreach (TutorialNodeInput node in flow.Nodes)
                {
                    if (!nodeIds.Add(node.Id))
                        throw new TutorialGraphBuildException($"Duplicate node id '{node.Id}' in flow '{flow.Id}'.");
                }

                if (string.IsNullOrEmpty(flow.StartNodeId) || !nodeIds.Contains(flow.StartNodeId))
                    throw new TutorialGraphBuildException($"Flow '{flow.Id}' is missing start node '{flow.StartNodeId}'.");

                foreach (TutorialNodeInput node in flow.Nodes)
                {
                    foreach (KeyValuePair<string, string> edge in node.Edges)
                    {
                        if (!nodeIds.Contains(edge.Value))
                            throw new TutorialGraphBuildException(
                                $"Flow '{flow.Id}' node '{node.Id}' edge '{edge.Key}' targets missing node '{edge.Value}'.");
                    }
                }

                byId[flow.Id] = new TutorialRuntimeFlow(flow);
            }

            return new TutorialGraph(campaignId, contentVersion, byId);
        }
    }
}
