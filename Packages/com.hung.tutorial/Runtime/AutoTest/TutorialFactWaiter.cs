using Hung.AutoTest;
using System.Collections.Generic;
using Hung.Tutorial.Kit;

namespace Hung.Tutorial.AutoTest
{
    // Thin poll wrapper over TutorialFactSource.Evaluate — a dispatched pointer event is
    // never itself completion evidence, only the authoritative fact/state transition it causes
    // is. No polling interval: callers re-check once per yielded frame, same cadence as the
    // scenario executor and every other AutoTest wait loop in this codebase.
    public static class TutorialFactWaiter
    {
        public static bool IsSatisfied(TutorialFactSource facts, string factKey, string expectedValue)
        {
            if (facts == null || string.IsNullOrEmpty(factKey))
                return false;

            IReadOnlyDictionary<string, string> context = null;
            if (!string.IsNullOrEmpty(expectedValue))
                context = new Dictionary<string, string> { ["expect.value"] = expectedValue };

            return facts.Evaluate(factKey, context);
        }

        // Canonical multi-field path: every named expectedFields entry must match the raised
        // identity exactly (see TutorialFactSource.IdentityMatches's expect.* contract). A
        // single mismatched field fails the whole check — this is not a subset/best-effort match.
        public static bool IsSatisfied(TutorialFactSource facts, TutorialAutoTestAction action)
        {
            if (facts == null || action == null || string.IsNullOrEmpty(action.expectedFactKey))
                return false;

            if (action.expectedFields != null && action.expectedFields.Count > 0)
            {
                var context = new Dictionary<string, string>(System.StringComparer.Ordinal);
                foreach (TutorialAutoTestExpectedField field in action.expectedFields)
                    context["expect." + field.key] = field.value;

                return facts.Evaluate(action.expectedFactKey, context);
            }

            return IsSatisfied(facts, action.expectedFactKey, action.expectedFactValue);
        }
    }
}
