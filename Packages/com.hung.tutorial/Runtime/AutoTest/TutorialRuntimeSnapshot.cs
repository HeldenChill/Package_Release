using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;

namespace Hung.Tutorial.AutoTest
{
    [Serializable]
    public sealed class TutorialRuntimeSnapshot
    {
        public const string ExtensionId = "pvm.tutorial.runtime";

        public bool bootstrapPresent;
        public string activeFlowId;
        public string activeNodeId;
        public string activeNodeTypeId;
        public bool activeNodeIsDurableCheckpoint;
        public string durableResumeNodeId;
        public string authoredPresentationKey;
        public string authoredInteractionPolicy;
        public string[] authoredTargetKeys;
        public string effectivePresentationKey;
        public string effectiveInteractionPolicy;
        public int effectiveTargetCount;
        public bool worldPaused;
        public string carriedItemId;
        public string carriedPetId;
        public string observedFactKey;
        public string observedFactIdentityJson;
        public string tutorialReceiptKey;
        public string tutorialReceiptState;
        public string tutorialReceiptRewardId;
        public TutorialReachedNodeSnapshot[] reachedNodes;

        // Save shape captured right after this case's per-case reset (BUG-0560). Across a suite
        // these must stay constant per case and match that case's isolated run; a climbing
        // stateBaselineNormalLevelIndex means persisted state is leaking between cases again.
        // -1 means the reset never ran for this case.
        public int stateBaselineNormalLevelIndex;
        public int stateBaselineUnlockedIdCount;
        public int stateBaselineCompletedFlowCount;
    }
}
