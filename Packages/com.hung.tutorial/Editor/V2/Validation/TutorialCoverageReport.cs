using System;
using System.Collections.Generic;
using System.Linq;
using Hung.Tutorial.Editor.Authoring;

namespace Hung.Tutorial.Editor.Validation
{
    [Serializable]
    public sealed class TutorialCoverageRow
    {
        public string FlowId;
        public string StartFact;
        public string CompletionFact;
        public int NodeCount;
        public List<string> HandlerKeys = new List<string>();
        public List<string> FactKeys = new List<string>();
        public List<string> CommandKeys = new List<string>();
        public List<string> TargetKeys = new List<string>();
        public string AnalyticsLabel;
        public string AutomatedTestName;

        public bool HasMissingValues =>
            StartFact == TutorialCoverageReport.MissingValue || CompletionFact == TutorialCoverageReport.MissingValue ||
            AnalyticsLabel == TutorialCoverageReport.MissingValue || AutomatedTestName == TutorialCoverageReport.MissingValue;
    }

    public sealed class TutorialCoverageResult
    {
        public List<TutorialCoverageRow> Rows { get; } = new List<TutorialCoverageRow>();
        public List<TutorialValidationDiagnostic> Diagnostics { get; } = new List<TutorialValidationDiagnostic>();
    }

    /// <summary>
    /// One row per GD flow describing what implements it: start/completion facts,
    /// node count, and the handler/fact/command/target keys it touches. A row field
    /// that cannot be resolved renders "MISSING" and raises an error diagnostic —
    /// this is the release gate for "every GD flow has something behind it".
    /// </summary>
    public static class TutorialCoverageReport
    {
        public const string MissingValue = "MISSING";

        public static TutorialCoverageResult Build(TutorialCampaignSourceSO source,
            IReadOnlyDictionary<string, string> analyticsLabelsByFlowId = null,
            IReadOnlyDictionary<string, string> automatedTestNamesByFlowId = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var result = new TutorialCoverageResult();

            foreach (var flow in source.flows.OrderBy(f => f.flowId, StringComparer.Ordinal))
            {
                var row = new TutorialCoverageRow
                {
                    FlowId = flow.flowId,
                    NodeCount = flow.nodes.Count,
                };

                row.StartFact = ResolveStartFact(flow);
                row.CompletionFact = ResolveCompletionFact(flow);

                var handlerKeys = new SortedSet<string>(StringComparer.Ordinal);
                var factKeys = new SortedSet<string>(StringComparer.Ordinal);
                var commandKeys = new SortedSet<string>(StringComparer.Ordinal);
                var targetKeys = new SortedSet<string>(StringComparer.Ordinal);

                foreach (var node in flow.nodes)
                {
                    if (!string.IsNullOrEmpty(node.typeId)) handlerKeys.Add(node.typeId);
                    if (!string.IsNullOrEmpty(node.targetKey)) targetKeys.Add(node.targetKey);
                    foreach (var arg in node.arguments)
                    {
                        if (arg.key == "fact" && !string.IsNullOrEmpty(arg.value)) factKeys.Add(arg.value);
                        if (arg.key == "command" && !string.IsNullOrEmpty(arg.value)) commandKeys.Add(arg.value);
                    }
                }

                row.HandlerKeys = handlerKeys.ToList();
                row.FactKeys = factKeys.ToList();
                row.CommandKeys = commandKeys.ToList();
                row.TargetKeys = targetKeys.ToList();

                row.AnalyticsLabel = ResolveOrMissing(analyticsLabelsByFlowId, flow.flowId);
                row.AutomatedTestName = ResolveOrMissing(automatedTestNamesByFlowId, flow.flowId);

                if (row.HasMissingValues)
                {
                    result.Diagnostics.Add(new TutorialValidationDiagnostic(
                        TutorialDiagnosticSeverity.Error, "TUT020", flow.flowId, null,
                        $"Coverage for '{flow.flowId}' has missing values: " +
                        $"start={row.StartFact} completion={row.CompletionFact} " +
                        $"analytics={row.AnalyticsLabel} test={row.AutomatedTestName}"));
                }

                result.Rows.Add(row);
            }

            return result;
        }

        private static string ResolveStartFact(TutorialFlowSource flow)
        {
            if (!string.IsNullOrEmpty(flow.trace?.normalizedStartFact)) return flow.trace.normalizedStartFact;

            if (!string.IsNullOrEmpty(flow.startNodeId))
            {
                var startNode = flow.nodes.FirstOrDefault(n => n.nodeId == flow.startNodeId);
                var factArg = startNode?.arguments.FirstOrDefault(a => a.key == "fact");
                if (!string.IsNullOrEmpty(factArg?.value)) return factArg.value;
            }

            return MissingValue;
        }

        private static string ResolveCompletionFact(TutorialFlowSource flow)
        {
            if (!string.IsNullOrEmpty(flow.trace?.normalizedCompleteFact)) return flow.trace.normalizedCompleteFact;

            if (!string.IsNullOrEmpty(flow.completeNodeId))
            {
                var completeNode = flow.nodes.FirstOrDefault(n => n.nodeId == flow.completeNodeId);
                var factArg = completeNode?.arguments.FirstOrDefault(a => a.key == "fact");
                if (!string.IsNullOrEmpty(factArg?.value)) return factArg.value;
            }

            return MissingValue;
        }

        private static string ResolveOrMissing(IReadOnlyDictionary<string, string> map, string key)
        {
            if (map != null && map.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value)) return value;
            return MissingValue;
        }
    }
}
