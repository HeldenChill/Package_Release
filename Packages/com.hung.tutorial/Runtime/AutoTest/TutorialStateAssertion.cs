using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;

namespace Hung.Tutorial.AutoTest
{
    /// <summary>
    /// Passes once the tutorial's active flow/node matches the expected pair — read from
    /// stringParam (flow) and stringParam2 (node, i.e. the durable checkpoint being awaited).
    /// Stateful across samples: latches Passed the first tick the match is observed and stays
    /// Passed thereafter (same pattern as PetAttackingAssertion) — the flow legitimately moves
    /// past the awaited node on the very next tick, so a single point-in-time re-check at the
    /// end of the case would otherwise flip a genuinely-passing case red.
    ///
    /// Blank stringParam/stringParam2 is a malformed configuration and fails immediately rather
    /// than waiting out the timeout. A missing pvm.tutorial.runtime extension (bootstrap not
    /// present yet, or driver hasn't captured a snapshot) is not itself a failure — it stays
    /// Inconclusive until the configured timeout elapses.
    /// </summary>
    public sealed class TutorialStateAssertion : AutoTestAssertionBase
    {
        public override string Id => "pvm.tutorial.state.reached_" +
            (config != null && !string.IsNullOrEmpty(config.stringParam) ? config.stringParam : "?") + "_" +
            (config != null && !string.IsNullOrEmpty(config.stringParam2) ? config.stringParam2 : "?");

        bool _latched;

        public TutorialStateAssertion(AutoTestAssertionConfig config) : base(config) { }

        public override void OnTestStarted(AutoTestContext context)
        {
            _latched = false;
        }

        public override AutoTestAssertionResult Evaluate(RuntimeSnapshot snapshot, AutoTestContext context)
        {
            string expectedFlow = config != null ? config.stringParam : null;
            string expectedNode = config != null ? config.stringParam2 : null;

            if (string.IsNullOrEmpty(expectedFlow) || string.IsNullOrEmpty(expectedNode))
                return AutoTestAssertionResult.Failed(Id, "TutorialStateAssertion: stringParam (flow) and stringParam2 (node) are both required.");

            if (_latched)
                return AutoTestAssertionResult.Passed(Id);

            bool hasExtension = snapshot != null &&
                snapshot.TryGetExtension(TutorialRuntimeSnapshot.ExtensionId, out TutorialRuntimeSnapshot dto) &&
                dto != null && dto.bootstrapPresent;

            if (hasExtension)
            {
                snapshot.TryGetExtension(TutorialRuntimeSnapshot.ExtensionId, out TutorialRuntimeSnapshot observed);
                if (observed.activeFlowId == expectedFlow &&
                    (observed.activeNodeId == expectedNode || observed.durableResumeNodeId == expectedNode))
                {
                    _latched = true;
                    return new AutoTestAssertionResult
                    {
                        assertionId = Id,
                        status = AutoTestAssertionStatus.Passed,
                        message = string.Empty,
                        evidence = BuildEvidence(observed, context)
                    };
                }

                TutorialReachedNodeSnapshot reached = FindReachedNode(observed, expectedFlow, expectedNode);
                if (reached != null)
                {
                    _latched = true;
                    return new AutoTestAssertionResult
                    {
                        assertionId = Id,
                        status = AutoTestAssertionStatus.Passed,
                        message = string.Empty,
                        evidence = BuildReachedEvidence(reached, context)
                    };
                }
            }

            if (context != null && context.ElapsedSeconds >= (config != null ? config.timeoutSeconds : 0f))
            {
                return AutoTestAssertionResult.Failed(Id,
                    $"Tutorial never reached flow '{expectedFlow}' node '{expectedNode}' within {(config != null ? config.timeoutSeconds : 0f)}s.");
            }

            return new AutoTestAssertionResult
            {
                assertionId = Id,
                status = AutoTestAssertionStatus.Inconclusive,
                message = "Waiting for tutorial state.",
                evidence = string.Empty
            };
        }

        static string BuildEvidence(TutorialRuntimeSnapshot observed, AutoTestContext context)
        {
            float elapsed = context != null ? context.ElapsedSeconds : 0f;
            return "{\"flowId\":\"" + Escape(observed.activeFlowId) + "\"," +
                   "\"nodeId\":\"" + Escape(observed.activeNodeId) + "\"," +
                   "\"checkpointId\":\"" + Escape(observed.durableResumeNodeId) + "\"," +
                   "\"elapsedSeconds\":" + elapsed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}";
        }

        static TutorialReachedNodeSnapshot FindReachedNode(
            TutorialRuntimeSnapshot observed, string expectedFlow, string expectedNode)
        {
            if (observed.reachedNodes == null)
                return null;

            for (int i = 0; i < observed.reachedNodes.Length; i++)
            {
                TutorialReachedNodeSnapshot reached = observed.reachedNodes[i];
                if (reached != null &&
                    string.Equals(reached.flowId, expectedFlow, StringComparison.Ordinal) &&
                    string.Equals(reached.nodeId, expectedNode, StringComparison.Ordinal))
                    return reached;
            }

            return null;
        }

        static string BuildReachedEvidence(TutorialReachedNodeSnapshot reached, AutoTestContext context)
        {
            float elapsed = context != null ? context.ElapsedSeconds : 0f;
            return "{\"flowId\":\"" + Escape(reached.flowId) + "\"," +
                   "\"nodeId\":\"" + Escape(reached.nodeId) + "\"," +
                   "\"source\":\"reachedNodeJournal\"," +
                   "\"frame\":" + reached.frame + "," +
                   "\"realtime\":" + reached.realtime.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," +
                   "\"elapsedSeconds\":" + elapsed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}";
        }

        static string Escape(string value) =>
            (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
