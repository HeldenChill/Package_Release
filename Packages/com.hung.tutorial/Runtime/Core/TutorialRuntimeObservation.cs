using System.Collections.Generic;

namespace Hung.Tutorial.Core
{
    // Structural, read-only observation of runner state — the only Tutorial Core surface an
    // outside diagnostic (e.g. AutoTest) may read. Never carries mutable node arguments, facts,
    // commands, or ports; those stay behind TutorialNodeScope.
    public sealed class TutorialRuntimeObservation
    {
        public bool IsRunning { get; }
        public string FlowId { get; }
        public string NodeId { get; }
        public string NodeTypeId { get; }
        public bool NodeIsDurableCheckpoint { get; }
        public string DurableResumeNodeId { get; }
        public TutorialInteractionPolicy AuthoredInteractionPolicy { get; }
        public string AuthoredPresentationKey { get; }
        public IReadOnlyList<string> AuthoredTargetKeys { get; }

        public static readonly TutorialRuntimeObservation Inactive = new TutorialRuntimeObservation(
            isRunning: false,
            flowId: string.Empty,
            nodeId: string.Empty,
            nodeTypeId: string.Empty,
            nodeIsDurableCheckpoint: false,
            durableResumeNodeId: string.Empty,
            authoredInteractionPolicy: TutorialInteractionPolicy.Observe,
            authoredPresentationKey: string.Empty,
            authoredTargetKeys: System.Array.Empty<string>());

        public TutorialRuntimeObservation(
            bool isRunning,
            string flowId,
            string nodeId,
            string nodeTypeId,
            bool nodeIsDurableCheckpoint,
            string durableResumeNodeId,
            TutorialInteractionPolicy authoredInteractionPolicy,
            string authoredPresentationKey,
            IReadOnlyList<string> authoredTargetKeys)
        {
            IsRunning = isRunning;
            FlowId = flowId ?? string.Empty;
            NodeId = nodeId ?? string.Empty;
            NodeTypeId = nodeTypeId ?? string.Empty;
            NodeIsDurableCheckpoint = nodeIsDurableCheckpoint;
            DurableResumeNodeId = durableResumeNodeId ?? string.Empty;
            AuthoredInteractionPolicy = authoredInteractionPolicy;
            AuthoredPresentationKey = authoredPresentationKey ?? string.Empty;
            AuthoredTargetKeys = authoredTargetKeys ?? System.Array.Empty<string>();
        }
    }
}
