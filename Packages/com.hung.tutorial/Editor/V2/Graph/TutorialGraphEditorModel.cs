using System;
using System.Collections.Generic;
using System.Linq;
using Hung.Tutorial.Editor.Authoring;

namespace Hung.Tutorial.Editor.Graph
{
    [Serializable]
    public sealed class TutorialGraphRankInfo
    {
        public string NodeId;
        public int Rank;
    }

    /// <summary>
    /// Testable editor logic for TutorialCampaignSourceSO, kept independent of EditorWindow/IMGUI
    /// so it can be unit tested without opening a window. Owns: source-graph mapping (flow/node
    /// lookup), edge edits, auto-layout rank calculation ignoring back-edges, node id allocation,
    /// and runtime-follow lookup (given a live flowId/nodeId pair, find the matching source node).
    /// </summary>
    public sealed class TutorialGraphEditorModel
    {
        public TutorialCampaignSourceSO Source { get; private set; }

        public void SetSource(TutorialCampaignSourceSO source) => Source = source;

        public TutorialFlowSource FindFlow(string flowId)
        {
            if (Source == null || string.IsNullOrEmpty(flowId)) return null;
            return Source.flows.Find(f => f.flowId == flowId);
        }

        public TutorialNodeSource FindNode(string flowId, string nodeId)
        {
            var flow = FindFlow(flowId);
            if (flow == null || string.IsNullOrEmpty(nodeId)) return null;
            return flow.nodes.Find(n => n.nodeId == nodeId);
        }

        /// <summary>Runtime-follow lookup: given a live flow/node id pair, resolve the matching source objects, or null if the graph doesn't (yet) contain them.</summary>
        public bool TryResolveRuntimeNode(string flowId, string nodeId, out TutorialFlowSource flow, out TutorialNodeSource node)
        {
            flow = FindFlow(flowId);
            node = flow != null ? FindNode(flowId, nodeId) : null;
            return flow != null && node != null;
        }

        public bool AddEdge(TutorialNodeSource from, string outcome, string toNodeId)
        {
            if (from == null || string.IsNullOrEmpty(outcome) || string.IsNullOrEmpty(toNodeId)) return false;
            if (from.edges.Exists(e => e.outcome == outcome)) return false;
            from.edges.Add(new TutorialNodeSourceEdge { outcome = outcome, nextNodeId = toNodeId });
            return true;
        }

        public bool RemoveEdge(TutorialNodeSource from, string outcome)
        {
            if (from == null) return false;
            return from.edges.RemoveAll(e => e.outcome == outcome) > 0;
        }

        public string AllocateNodeId(TutorialFlowSource flow, string prefix = "node")
        {
            if (flow == null) throw new ArgumentNullException(nameof(flow));
            var existing = new HashSet<string>(flow.nodes.Select(n => n.nodeId), StringComparer.Ordinal);
            int i = 0;
            string candidate;
            do { candidate = $"{flow.flowId}.{prefix}_{i:D4}"; i++; }
            while (existing.Contains(candidate));
            return candidate;
        }

        /// <summary>Adds a new node to the flow with a freshly allocated id. Returns the created node.</summary>
        public TutorialNodeSource AddNode(TutorialFlowSource flow, string typeId, string prefix = "node")
        {
            if (flow == null) throw new ArgumentNullException(nameof(flow));
            var node = new TutorialNodeSource { nodeId = AllocateNodeId(flow, prefix), typeId = typeId };
            flow.nodes.Add(node);
            return node;
        }

        public bool RemoveNode(TutorialFlowSource flow, string nodeId)
        {
            if (flow == null || string.IsNullOrEmpty(nodeId)) return false;
            int removed = flow.nodes.RemoveAll(n => n.nodeId == nodeId);
            if (removed == 0) return false;
            foreach (var node in flow.nodes)
                node.edges.RemoveAll(e => e.nextNodeId == nodeId);
            if (flow.startNodeId == nodeId) flow.startNodeId = null;
            if (flow.completeNodeId == nodeId) flow.completeNodeId = null;
            return true;
        }

        /// <summary>Auto-layout rank calculation: BFS depth from the flow's start node, ignoring back-edges (edges to an already-visited/ancestor node) so cycles don't loop forever.</summary>
        public Dictionary<string, int> CalculateRanks(TutorialFlowSource flow)
        {
            var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            if (flow == null || string.IsNullOrEmpty(flow.startNodeId)) return ranks;

            var nodesById = flow.nodes.ToDictionary(n => n.nodeId, StringComparer.Ordinal);
            if (!nodesById.ContainsKey(flow.startNodeId)) return ranks;

            var queue = new Queue<string>();
            queue.Enqueue(flow.startNodeId);
            ranks[flow.startNodeId] = 0;

            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                if (!nodesById.TryGetValue(current, out var node)) continue;
                int nextRank = ranks[current] + 1;

                foreach (var edge in node.edges)
                {
                    if (string.IsNullOrEmpty(edge.nextNodeId) || !nodesById.ContainsKey(edge.nextNodeId)) continue;
                    if (ranks.ContainsKey(edge.nextNodeId)) continue; // already visited: treat as back-edge, skip
                    ranks[edge.nextNodeId] = nextRank;
                    queue.Enqueue(edge.nextNodeId);
                }
            }

            // Any node unreachable from start still gets a rank so callers can lay it out (e.g. as an orphan row).
            int fallbackRank = ranks.Count > 0 ? ranks.Values.Max() + 1 : 0;
            foreach (var node in flow.nodes)
                if (!ranks.ContainsKey(node.nodeId)) ranks[node.nodeId] = fallbackRank;

            return ranks;
        }

        public List<TutorialGraphRankInfo> CalculateRanksAsList(TutorialFlowSource flow)
        {
            var ranks = CalculateRanks(flow);
            return ranks.Select(kv => new TutorialGraphRankInfo { NodeId = kv.Key, Rank = kv.Value })
                .OrderBy(r => r.Rank).ThenBy(r => r.NodeId, StringComparer.Ordinal)
                .ToList();
        }
    }
}
