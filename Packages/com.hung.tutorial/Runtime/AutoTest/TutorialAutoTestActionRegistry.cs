using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;
using System.Collections.Generic;

namespace Hung.Tutorial.AutoTest
{
    public enum TutorialAutoTestActionKind
    {
        // Requires targetKey — resolves through TutorialTargetResolver and dispatches a real
        // UGUI/world-pointer gesture (click, drag, etc).
        Gesture,
        // No target — waits on an authoritative fact/state transition only.
        Wait
    }

    /// <summary>
    /// Registry of action IDs an authored TutorialAutoTestScript may reference. Ordinal keys,
    /// duplicate registration rejected. Actions here are the *executor* vocabulary (click,
    /// drag, wait-for-fact) — never a domain mutation shortcut; see
    /// TutorialAutoTestScriptValidator's forbidden-ID list for what must never appear.
    /// </summary>
    public static class TutorialAutoTestActionRegistry
    {
        static readonly Dictionary<string, TutorialAutoTestActionKind> kinds = new(StringComparer.Ordinal);

        public static void Register(string actionId, TutorialAutoTestActionKind kind)
        {
            if (string.IsNullOrWhiteSpace(actionId))
                throw new ArgumentException("Action id must not be blank.", nameof(actionId));

            string trimmed = actionId.Trim();
            if (kinds.ContainsKey(trimmed))
                throw new InvalidOperationException($"Action id '{trimmed}' is already registered.");

            kinds[trimmed] = kind;
        }

        public static bool TryGetKind(string actionId, out TutorialAutoTestActionKind kind)
        {
            kind = default;
            if (string.IsNullOrWhiteSpace(actionId))
                return false;
            return kinds.TryGetValue(actionId.Trim(), out kind);
        }

        public static bool IsRegistered(string actionId) => TryGetKind(actionId, out _);

        /// <summary>Test hook: clears every registration.</summary>
        public static void ResetForTests() => kinds.Clear();
    }
}
