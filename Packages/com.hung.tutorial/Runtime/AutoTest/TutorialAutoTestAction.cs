using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;
using System.Collections.Generic;

namespace Hung.Tutorial.AutoTest
{
    [Serializable]
    public sealed class TutorialAutoTestAction
    {
        public string stepId;
        public string actionId;
        public string targetKey;
        public string identityId;
        // Optional authoritative Tutorial V2 node gate. Gesture actions that name one are not
        // dispatched until the live runner reaches it; this prevents a real UI control that is
        // already present from being clicked before its tutorial presentation owns the action.
        public string preconditionNodeId;
        public string expectedFactKey;
        // Legacy single-value identity check, retained for pilot compatibility. New canonical
        // scripts use expectedFields for multi-field exact-identity matching (e.g. petId AND
        // replacedPetId AND slot must all match, not just one).
        public string expectedFactValue;
        public List<TutorialAutoTestExpectedField> expectedFields = new();
        public float timeoutSeconds = 10f;
        public int moveFrames = 6;
        // Optional fact gate checked after preconditionNodeId and before delayBeforeGestureSeconds:
        // the gesture waits until this fact (with every gateFields entry matching) is raised. Lets a
        // step follow a live signal such as a dialog line instead of a fixed delay.
        public string gateFactKey;
        public List<TutorialAutoTestExpectedField> gateFields = new();
        public float delayBeforeGestureSeconds;
        // Real elapsed presentation time for TraderDrag only; 0 for every other action.
        public float dragDurationSeconds;
    }
}
