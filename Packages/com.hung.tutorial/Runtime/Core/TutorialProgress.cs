using System;
using System.Collections.Generic;
using System.Linq;

namespace Hung.Tutorial.Core
{
    [Serializable]
    public sealed class TutorialProgress
    {
        public int SchemaVersion = 1;
        public int CampaignContentVersion;
        public string ActiveFlowId = string.Empty;
        public string CurrentNodeId = string.Empty;
        public string PendingMandatoryFlowId = string.Empty;
        public List<string> CompletedMandatoryFlowIds = new List<string>();
        public List<string> CompletedContextualFlowIds = new List<string>();
        public List<TutorialProgressMetadata> Metadata = new List<TutorialProgressMetadata>();

        public TutorialProgress Clone()
        {
            return new TutorialProgress
            {
                SchemaVersion = SchemaVersion,
                CampaignContentVersion = CampaignContentVersion,
                ActiveFlowId = ActiveFlowId,
                CurrentNodeId = CurrentNodeId,
                PendingMandatoryFlowId = PendingMandatoryFlowId,
                CompletedMandatoryFlowIds = new List<string>(CompletedMandatoryFlowIds),
                CompletedContextualFlowIds = new List<string>(CompletedContextualFlowIds),
                Metadata = Metadata.Select(m => new TutorialProgressMetadata { Key = m.Key, Value = m.Value }).ToList()
            };
        }

        public bool IsCompleted(string flowId) =>
            CompletedMandatoryFlowIds.Contains(flowId) || CompletedContextualFlowIds.Contains(flowId);

        public void MarkCompleted(string flowId, TutorialFlowKind kind)
        {
            List<string> target = kind == TutorialFlowKind.Contextual ? CompletedContextualFlowIds : CompletedMandatoryFlowIds;
            HashSet<string> set = new HashSet<string>(target) { flowId };
            target.Clear();
            target.AddRange(set.OrderBy(x => x, StringComparer.Ordinal));
        }

    }

    [Serializable] public sealed class TutorialProgressMetadata { public string Key; public string Value; }

    public interface ITutorialProgressStore
    {
        TutorialProgress Load();
        void Save(TutorialProgress progress);
    }

    public interface ITutorialProgressMigrator
    {
        TutorialProgress Migrate(TutorialProgress source, int targetSchemaVersion, int targetContentVersion);
    }
}
