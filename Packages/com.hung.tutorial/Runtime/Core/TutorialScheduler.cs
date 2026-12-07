using System.Collections.Generic;
using System.Linq;

namespace Hung.Tutorial.Core
{
    public sealed class TutorialScheduler
    {
        struct Entry
        {
            public TutorialFlowRequest Request;
            public long Sequence;
        }

        readonly TutorialGraph _graph;
        readonly ITutorialFactSource _facts;
        readonly ITutorialProgressStore _progressStore;
        readonly List<Entry> _queue = new List<Entry>();
        long _nextSequence;

        public string ActiveFlowId { get; private set; } = string.Empty;
        public int QueuedCount => _queue.Count;

        public TutorialScheduler(TutorialGraph graph, ITutorialFactSource facts, ITutorialProgressStore progressStore)
        {
            _graph = graph;
            _facts = facts;
            _progressStore = progressStore;
        }

        public void Enqueue(TutorialFlowRequest request)
        {
            _queue.Add(new Entry { Request = request, Sequence = _nextSequence++ });
        }

        public void MarkActive(string flowId) => ActiveFlowId = flowId;

        public void ReleaseActive(string flowId)
        {
            if (ActiveFlowId == flowId) ActiveFlowId = string.Empty;
        }

        public bool TryTakeNext(out TutorialFlowRequest request)
        {
            request = default;

            if (!string.IsNullOrEmpty(ActiveFlowId))
                return false;

            List<Entry> ordered = _queue
                .OrderByDescending(e => e.Request.Priority)
                .ThenBy(e => e.Sequence)
                .ToList();

            TutorialProgress progress = _progressStore?.Load();

            foreach (Entry entry in ordered)
            {
                TutorialFlowRequest candidate = entry.Request;

                if (!_graph.TryGetFlow(candidate.FlowId, out TutorialRuntimeFlow flow))
                {
                    _queue.Remove(entry);
                    continue;
                }

                if (progress != null && progress.IsCompleted(candidate.FlowId))
                {
                    _queue.Remove(entry);
                    continue;
                }

                bool eligible = string.IsNullOrEmpty(flow.EligibilityFact)
                    || (_facts?.Evaluate(flow.EligibilityFact, candidate.Context) ?? true);

                if (!eligible)
                {
                    if (candidate.Kind == TutorialFlowKind.Mandatory)
                    {
                        // Leave mandatory requests queued; they become eligible later.
                        continue;
                    }

                    _queue.Remove(entry);
                    continue;
                }

                _queue.Remove(entry);
                request = candidate;
                return true;
            }

            return false;
        }
    }
}
