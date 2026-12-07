using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.AutoTest
{
    // Layer-6-only state preparation for replaying an isolated flow. Production tutorial
    // progress remains append-only during normal gameplay; only the AutoTest executor calls this.
    public static class TutorialIsolatedProgressReset
    {
        public static void Reset(ITutorialProgressStore store, string flowId)
        {
            if (store == null)
                throw new ArgumentNullException(nameof(store));
            if (string.IsNullOrEmpty(flowId))
                throw new ArgumentException("Flow ID must be non-empty.", nameof(flowId));

            TutorialProgress progress = store.Load() ?? new TutorialProgress();
            progress.CompletedMandatoryFlowIds.RemoveAll(id => string.Equals(id, flowId, StringComparison.Ordinal));
            progress.CompletedContextualFlowIds.RemoveAll(id => string.Equals(id, flowId, StringComparison.Ordinal));

            if (string.Equals(progress.ActiveFlowId, flowId, StringComparison.Ordinal))
            {
                progress.ActiveFlowId = string.Empty;
                progress.CurrentNodeId = string.Empty;
            }

            if (string.Equals(progress.PendingMandatoryFlowId, flowId, StringComparison.Ordinal))
                progress.PendingMandatoryFlowId = string.Empty;

            store.Save(progress);
        }
    }
}
