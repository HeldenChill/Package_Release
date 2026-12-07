using System;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Kit
{
    /// <summary>
    /// Buffers Level-owned tutorial progress until its stage has authoritatively completed.
    /// All values crossing this boundary are cloned so Tutorial Core cannot mutate either view
    /// without an explicit Save call.
    ///
    /// Lesson checkpoints (BUG-261019-043c, option B): when the session completes a lesson's
    /// closing flow, that lesson's flows are committed durably at once, so a lost stage never
    /// replays a finished lesson. Only the lesson's completion ids are written — every other
    /// session change (metadata, contextual completions, runner position) still waits for the
    /// stage win. A half-finished lesson is never committed: a retry rebuilds the board, so
    /// e.g. Tut_2 has no Tut_1 Puppy to merge and the whole opening must replay.
    /// </summary>
    public class StageSessionTutorialProgressStore : ITutorialProgressStore
    {
        public sealed class LessonCheckpoint
        {
            public readonly string ClosingFlowId;
            public readonly string[] FlowIds;

            public LessonCheckpoint(string closingFlowId, params string[] flowIds)
            {
                ClosingFlowId = closingFlowId;
                FlowIds = flowIds;
            }
        }

        readonly ITutorialProgressStore _backing;
        readonly LessonCheckpoint[] _lessons;
        TutorialProgress _durableBaseline;
        TutorialProgress _sessionView;
        int _stageIndex = -1;
        bool _active;

        public bool IsActive => _active;
        public int ActiveStageIndex => _stageIndex;

        public StageSessionTutorialProgressStore(ITutorialProgressStore backing, LessonCheckpoint[] lessons)
        {
            _backing = backing ?? throw new ArgumentNullException(nameof(backing));
            _lessons = lessons ?? throw new ArgumentNullException(nameof(lessons));
        }

        public void BeginStage(int stageIndex)
        {
            if (_active && _stageIndex == stageIndex)
                return;

            _durableBaseline = _backing.Load().Clone();
            _sessionView = _durableBaseline.Clone();
            _stageIndex = stageIndex;
            _active = true;
        }

        public TutorialProgress Load()
            => (_active ? _sessionView : _backing.Load()).Clone();

        public void Save(TutorialProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (_active)
            {
                _sessionView = progress.Clone();
                CommitFinishedLessons();
                return;
            }

            _backing.Save(progress);
        }

        void CommitFinishedLessons()
        {
            bool committed = false;
            foreach (LessonCheckpoint lesson in _lessons)
            {
                if (!_sessionView.IsCompleted(lesson.ClosingFlowId) || _durableBaseline.IsCompleted(lesson.ClosingFlowId))
                    continue;

                foreach (string flowId in lesson.FlowIds)
                {
                    if (_sessionView.CompletedMandatoryFlowIds.Contains(flowId))
                        _durableBaseline.MarkCompleted(flowId, TutorialFlowKind.Mandatory);
                }
                committed = true;
            }

            if (committed)
                _backing.Save(_durableBaseline.Clone());
        }

        public bool FlushStage(int stageIndex)
        {
            if (!_active || _stageIndex != stageIndex)
                return false;

            _backing.Save(_sessionView);
            ClearSession();
            return true;
        }

        public void DiscardStage(int stageIndex)
        {
            if (_active && _stageIndex == stageIndex)
                ClearSession();
        }

        void ClearSession()
        {
            _durableBaseline = null;
            _sessionView = null;
            _stageIndex = -1;
            _active = false;
        }
    }
}
