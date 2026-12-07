using Hung.AutoTest;
using Hung.Tutorial.Kit;
using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.AutoTest
{
    [Serializable]
    public sealed class TutorialReachedNodeSnapshot
    {
        public string flowId;
        public string nodeId;
        public int frame;
        public float realtime;
    }

    /// <summary>
    /// AutoTest-run-scoped history of real TutorialRunner observations. This bridges nodes that
    /// are shorter than AutoTest's snapshot interval without changing tutorial timing or progress.
    /// </summary>
    public static class TutorialObservationJournal
    {
        static readonly List<TutorialReachedNodeSnapshot> reachedNodes = new();

        /// <summary>
        /// Save shape captured right after the per-case reset (BUG-0560). -1 means "not captured",
        /// which is itself the signal that the reset never ran for this case.
        /// </summary>
        public static int StateBaselineNormalLevelIndex { get; private set; } = -1;
        public static int StateBaselineUnlockedIdCount { get; private set; } = -1;
        public static int StateBaselineCompletedFlowCount { get; private set; } = -1;

        public static void RecordStateBaseline(int normalLevelIndex, int unlockedIdCount, int completedFlowCount)
        {
            StateBaselineNormalLevelIndex = normalLevelIndex;
            StateBaselineUnlockedIdCount = unlockedIdCount;
            StateBaselineCompletedFlowCount = completedFlowCount;
        }

        public static void Record(string flowId, string nodeId, int frame, float realtime)
        {
            if (string.IsNullOrEmpty(flowId) || string.IsNullOrEmpty(nodeId))
                return;

            for (int i = 0; i < reachedNodes.Count; i++)
            {
                if (string.Equals(reachedNodes[i].flowId, flowId, StringComparison.Ordinal) &&
                    string.Equals(reachedNodes[i].nodeId, nodeId, StringComparison.Ordinal))
                    return;
            }

            reachedNodes.Add(new TutorialReachedNodeSnapshot
            {
                flowId = flowId,
                nodeId = nodeId,
                frame = frame,
                realtime = realtime
            });
        }

        public static void Record(TutorialRuntimeObservation observation, int frame, float realtime)
        {
            if (observation == null || !observation.IsRunning)
                return;

            Record(observation.FlowId, observation.NodeId, frame, realtime);
        }

        public static TutorialReachedNodeSnapshot[] Capture() => reachedNodes.ToArray();

        public static bool Contains(string flowId, string nodeId)
        {
            for (int i = 0; i < reachedNodes.Count; i++)
                if (string.Equals(reachedNodes[i].flowId, flowId, StringComparison.Ordinal) &&
                    string.Equals(reachedNodes[i].nodeId, nodeId, StringComparison.Ordinal))
                    return true;
            return false;
        }

        public static void Clear()
        {
            reachedNodes.Clear();

            // Reset the baseline with the nodes: Cleanup runs per case, so leaving these set would
            // let a case whose reset never ran inherit the previous case's numbers and read clean.
            StateBaselineNormalLevelIndex = -1;
            StateBaselineUnlockedIdCount = -1;
            StateBaselineCompletedFlowCount = -1;
        }
    }
}
