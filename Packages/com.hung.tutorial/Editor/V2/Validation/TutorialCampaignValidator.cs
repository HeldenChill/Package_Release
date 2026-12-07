using System;
using System.Collections.Generic;
using System.Linq;
using Hung.Tutorial.Editor.Authoring;

namespace Hung.Tutorial.Editor.Validation
{
    public enum TutorialDiagnosticSeverity { Info, Warning, Error }

    [Serializable]
    public sealed class TutorialValidationDiagnostic
    {
        public TutorialDiagnosticSeverity Severity;
        public string Code;
        public string FlowId;
        public string NodeId;
        public string Message;
        public string SourceRow;

        public TutorialValidationDiagnostic(TutorialDiagnosticSeverity severity, string code,
            string flowId, string nodeId, string message, string sourceRow = null)
        {
            Severity = severity;
            Code = code;
            FlowId = flowId;
            NodeId = nodeId;
            Message = message;
            SourceRow = sourceRow ?? string.Empty;
        }
    }

    /// <summary>
    /// Declares which handler/fact/command/target/presentation keys the running game
    /// actually supports, so the validator can flag graphs that reference capabilities
    /// nobody implements. Built by the caller from the real port registrations.
    /// </summary>
    public sealed class TutorialCapabilityManifest
    {
        public HashSet<string> HandlerTypeIds { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> FactKeys { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> CommandKeys { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> TargetKeys { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> PresentationKeys { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Handler type ids whose Execute is a documented no-op placeholder (e.g. stubbed migration handlers).</summary>
        public HashSet<string> NoOpHandlerTypeIds { get; } = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Release-blocking diagnostics for a TutorialCampaignSourceSO: structural graph errors
    /// (duplicate ids, missing markers, unreachable nodes, unsafe cycles) and capability
    /// errors (referencing a handler/fact/command/target/presentation key nothing implements).
    /// </summary>
    public static class TutorialCampaignValidator
    {
        public static List<TutorialValidationDiagnostic> Validate(
            TutorialCampaignSourceSO source, TutorialCapabilityManifest manifest, HashSet<string> knownGdFlowIds = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));

            var diagnostics = new List<TutorialValidationDiagnostic>();
            var flowIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var flow in source.flows)
            {
                if (!flowIds.Add(flow.flowId))
                {
                    diagnostics.Add(Err("TUT001", flow.flowId, null, $"Duplicate flow id '{flow.flowId}'"));
                    continue;
                }

                if (string.IsNullOrEmpty(flow.startNodeId))
                    diagnostics.Add(Err("TUT002", flow.flowId, null, "Flow is missing a start node id"));
                if (string.IsNullOrEmpty(flow.completeNodeId))
                    diagnostics.Add(Err("TUT003", flow.flowId, null, "Flow is missing a complete node id"));

                var nodeIds = new HashSet<string>(StringComparer.Ordinal);
                var nodesById = new Dictionary<string, TutorialNodeSource>(StringComparer.Ordinal);
                foreach (var node in flow.nodes)
                {
                    if (!nodeIds.Add(node.nodeId))
                    {
                        diagnostics.Add(Err("TUT004", flow.flowId, node.nodeId, $"Duplicate node id '{node.nodeId}'"));
                        continue;
                    }
                    nodesById[node.nodeId] = node;
                }

                if (!string.IsNullOrEmpty(flow.startNodeId) && !nodesById.ContainsKey(flow.startNodeId))
                    diagnostics.Add(Err("TUT005", flow.flowId, flow.startNodeId, $"Start node '{flow.startNodeId}' does not exist"));
                if (!string.IsNullOrEmpty(flow.completeNodeId) && !nodesById.ContainsKey(flow.completeNodeId))
                    diagnostics.Add(Err("TUT006", flow.flowId, flow.completeNodeId, $"Complete node '{flow.completeNodeId}' does not exist"));

                foreach (var node in flow.nodes)
                {
                    if (string.IsNullOrEmpty(node.typeId))
                        diagnostics.Add(Err("TUT007", flow.flowId, node.nodeId, "Node is missing a handler type id"));
                    else if (!manifest.HandlerTypeIds.Contains(node.typeId))
                        diagnostics.Add(Err("TUT008", flow.flowId, node.nodeId, $"Handler '{node.typeId}' is not registered"));
                    else if (manifest.NoOpHandlerTypeIds.Contains(node.typeId))
                        diagnostics.Add(Err("TUT009", flow.flowId, node.nodeId, $"Handler '{node.typeId}' is a documented no-op stub"));

                    foreach (var arg in node.arguments)
                    {
                        if (arg.key == "fact" && !string.IsNullOrEmpty(arg.value) && !manifest.FactKeys.Contains(arg.value))
                            diagnostics.Add(Err("TUT010", flow.flowId, node.nodeId, $"Fact '{arg.value}' is not registered"));
                        if (arg.key == "command" && !string.IsNullOrEmpty(arg.value) && !manifest.CommandKeys.Contains(arg.value))
                            diagnostics.Add(Err("TUT011", flow.flowId, node.nodeId, $"Command '{arg.value}' is not registered"));
                    }

                    if (!string.IsNullOrEmpty(node.targetKey) && !manifest.TargetKeys.Contains(node.targetKey))
                        diagnostics.Add(Err("TUT012", flow.flowId, node.nodeId, $"Target '{node.targetKey}' is not registered"));

                    if (node.typeId == "present.until")
                        CheckPresentUntil(flow, node, manifest, diagnostics);
                    if (node.typeId == "present" || node.typeId == "present.until")
                        CheckPresentationTargets(flow, node, manifest, diagnostics);

                    foreach (var edge in node.edges)
                    {
                        if (string.IsNullOrEmpty(edge.nextNodeId) || !nodesById.ContainsKey(edge.nextNodeId))
                            diagnostics.Add(Err("TUT013", flow.flowId, node.nodeId,
                                $"Edge '{edge.outcome}' points at missing node '{edge.nextNodeId}'"));
                    }
                }

                CheckReachability(flow, nodesById, diagnostics);
                CheckUnsafeCycles(flow, nodesById, diagnostics);
                CheckCrossSceneWithoutCheckpoint(flow, diagnostics);

                if (!string.IsNullOrEmpty(flow.nextFlowId) && !flowIds.Contains(flow.nextFlowId) &&
                    !source.flows.Any(f => f.flowId == flow.nextFlowId))
                {
                    diagnostics.Add(Err("TUT014", flow.flowId, null, $"nextFlowId '{flow.nextFlowId}' does not exist"));
                }
            }

            if (knownGdFlowIds != null)
            {
                foreach (var gdId in knownGdFlowIds)
                {
                    if (!flowIds.Contains(gdId))
                        diagnostics.Add(Err("TUT015", gdId, null, $"GD flow '{gdId}' has not been imported"));
                }
            }

            return diagnostics;
        }

        private static void CheckReachability(TutorialFlowSource flow,
            Dictionary<string, TutorialNodeSource> nodesById, List<TutorialValidationDiagnostic> diagnostics)
        {
            if (string.IsNullOrEmpty(flow.startNodeId) || !nodesById.ContainsKey(flow.startNodeId)) return;

            var reachable = new HashSet<string>(StringComparer.Ordinal);
            var stack = new Stack<string>();
            stack.Push(flow.startNodeId);
            reachable.Add(flow.startNodeId);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (!nodesById.TryGetValue(current, out var node)) continue;
                foreach (var edge in node.edges)
                {
                    if (string.IsNullOrEmpty(edge.nextNodeId)) continue;
                    if (reachable.Add(edge.nextNodeId)) stack.Push(edge.nextNodeId);
                }
            }

            foreach (var node in flow.nodes)
            {
                if (!reachable.Contains(node.nodeId))
                    diagnostics.Add(Err("TUT016", flow.flowId, node.nodeId,
                        $"Node '{node.nodeId}' is unreachable from start node '{flow.startNodeId}'"));
            }
        }

        private static void CheckUnsafeCycles(TutorialFlowSource flow,
            Dictionary<string, TutorialNodeSource> nodesById, List<TutorialValidationDiagnostic> diagnostics)
        {
            var visiting = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);

            void Visit(string nodeId)
            {
                if (visited.Contains(nodeId)) return;
                if (!nodesById.TryGetValue(nodeId, out var node)) return;
                if (visiting.Contains(nodeId))
                {
                    diagnostics.Add(Err("TUT017", flow.flowId, nodeId, $"Unsafe cycle detected through node '{nodeId}'"));
                    return;
                }
                visiting.Add(nodeId);
                foreach (var edge in node.edges)
                {
                    if (string.IsNullOrEmpty(edge.nextNodeId)) continue;
                    if (edge.nextNodeId == nodeId) continue;
                    Visit(edge.nextNodeId);
                }
                visiting.Remove(nodeId);
                visited.Add(nodeId);
            }

            if (!string.IsNullOrEmpty(flow.startNodeId)) Visit(flow.startNodeId);
        }

        private static void CheckPresentUntil(TutorialFlowSource flow, TutorialNodeSource node,
            TutorialCapabilityManifest manifest, List<TutorialValidationDiagnostic> diagnostics)
        {
            string presentation = null, factKey = null, targetKey = null;
            foreach (var arg in node.arguments)
            {
                if (arg.key == "presentation") presentation = arg.value;
                else if (arg.key == "until.fact") factKey = arg.value;
                else if (arg.key == "until.target") targetKey = arg.value;
            }

            bool hasFact = !string.IsNullOrEmpty(factKey);
            bool hasTarget = !string.IsNullOrEmpty(targetKey);
            if (hasFact == hasTarget)
                diagnostics.Add(Err("TUT019", flow.flowId, node.nodeId,
                    "present.until requires exactly one of 'until.fact' or 'until.target'"));

            if (!string.IsNullOrEmpty(presentation) && !manifest.PresentationKeys.Contains(presentation))
                diagnostics.Add(Err("TUT021", flow.flowId, node.nodeId, $"Presentation '{presentation}' is not registered"));

            if (hasFact && !manifest.FactKeys.Contains(factKey))
                diagnostics.Add(Err("TUT010", flow.flowId, node.nodeId, $"Fact '{factKey}' is not registered"));

            if (hasTarget && !manifest.TargetKeys.Contains(targetKey))
                diagnostics.Add(Err("TUT022", flow.flowId, node.nodeId, $"Target '{targetKey}' is not registered"));
        }

        private static void CheckPresentationTargets(TutorialFlowSource flow, TutorialNodeSource node,
            TutorialCapabilityManifest manifest, List<TutorialValidationDiagnostic> diagnostics)
        {
            string single = node.arguments.FirstOrDefault(arg => arg.key == "target")?.value;
            string many = node.arguments.FirstOrDefault(arg => arg.key == "targets")?.value;
            bool hasSingle = !string.IsNullOrWhiteSpace(single);
            bool hasMany = !string.IsNullOrWhiteSpace(many);
            string[] keys = hasMany ? many.Split('|') : Array.Empty<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            bool invalid = false;
            if (hasSingle && !manifest.TargetKeys.Contains(single.Trim()))
                diagnostics.Add(Err("TUT012", flow.flowId, node.nodeId, $"Target '{single.Trim()}' is not registered"));
            foreach (string rawKey in keys)
            {
                string key = rawKey.Trim();
                if (key.Length == 0 || !seen.Add(key)) { invalid = true; continue; }
                if (!manifest.TargetKeys.Contains(key))
                    diagnostics.Add(Err("TUT012", flow.flowId, node.nodeId, $"Target '{key}' is not registered"));
            }

            if (invalid)
                diagnostics.Add(Err("TUT024", flow.flowId, node.nodeId,
                    "Presentation 'targets' must contain unique non-empty keys"));
        }

        private static void CheckCrossSceneWithoutCheckpoint(TutorialFlowSource flow, List<TutorialValidationDiagnostic> diagnostics)
        {
            bool sawDurableCheckpoint = false;
            foreach (var node in flow.nodes)
            {
                if (node.durableCheckpoint) sawDurableCheckpoint = true;
                bool looksLikeSceneNav = node.typeId == "command" &&
                    node.arguments.Any(a => a.key == "command" && a.value != null && a.value.Contains("scene"));
                if (looksLikeSceneNav && !sawDurableCheckpoint)
                {
                    diagnostics.Add(Err("TUT018", flow.flowId, node.nodeId,
                        "Scene navigation node has no preceding durable checkpoint"));
                }
            }
        }

        private static TutorialValidationDiagnostic Err(string code, string flowId, string nodeId, string message) =>
            new TutorialValidationDiagnostic(TutorialDiagnosticSeverity.Error, code, flowId, nodeId, message);
    }
}
