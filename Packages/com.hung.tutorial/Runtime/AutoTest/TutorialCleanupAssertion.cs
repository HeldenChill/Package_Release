using Hung.AutoTest;
using Hung.Tutorial.Kit;
namespace Hung.Tutorial.AutoTest
{
    /// <summary>
    /// Verifies tutorial UI/interaction leases were actually released after a scenario ends —
    /// no lingering presentation, restriction, or world-pause. Reads only the effective (not
    /// authored) fields of pvm.tutorial.runtime, since those are what the UI bridge is actually
    /// holding right now. A missing extension is treated as "nothing to clean up" (Passed) —
    /// the same as bootstrap never having been present.
    /// </summary>
    public sealed class TutorialCleanupAssertion : AutoTestAssertionBase
    {
        public override string Id => "pvm.tutorial.cleanup.restored";

        public TutorialCleanupAssertion(AutoTestAssertionConfig config) : base(config) { }

        public override AutoTestAssertionResult Evaluate(RuntimeSnapshot snapshot, AutoTestContext context)
        {
            if (snapshot == null || !snapshot.TryGetExtension(TutorialRuntimeSnapshot.ExtensionId, out TutorialRuntimeSnapshot dto) || dto == null || !dto.bootstrapPresent)
                return AutoTestAssertionResult.Passed(Id);

            if (!string.IsNullOrEmpty(dto.activeFlowId))
            {
                return new AutoTestAssertionResult
                {
                    assertionId = Id,
                    status = AutoTestAssertionStatus.Inconclusive,
                    message = $"Tutorial flow '{dto.activeFlowId}' is still active; cleanup has not started.",
                    evidence = string.Empty
                };
            }

            if (!string.IsNullOrEmpty(dto.effectivePresentationKey))
                return AutoTestAssertionResult.Failed(Id, $"Presentation '{dto.effectivePresentationKey}' still active after cleanup.");

            if (!string.IsNullOrEmpty(dto.effectiveInteractionPolicy))
                return AutoTestAssertionResult.Failed(Id, $"Interaction restriction '{dto.effectiveInteractionPolicy}' still active after cleanup.");

            if (dto.effectiveTargetCount > 0)
                return AutoTestAssertionResult.Failed(Id, $"{dto.effectiveTargetCount} interaction target(s) still restricted after cleanup.");

            if (dto.worldPaused)
                return AutoTestAssertionResult.Failed(Id, "World is still paused (Time.timeScale override) after cleanup.");

            return AutoTestAssertionResult.Passed(Id);
        }
    }
}
