using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using UnityEngine;

namespace Hung.Tutorial.Defaults.Unity
{
    public sealed class UnityInteractionController : IInteractionController
    {
        int _pauseCount;
        float _capturedTimeScale;

        int _blockAllInputCount;
        readonly List<object> _restrictTokenStack = new List<object>();

        public bool BlockAllInputActive => _blockAllInputCount > 0;
        public IReadOnlyList<object> AllowedTargets =>
            _restrictTokenStack.Count > 0 ? (List<object>)_restrictTokenStack[^1] : Array.Empty<object>();

        public IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets)
        {
            switch (policy)
            {
                case TutorialInteractionPolicy.PauseWorld:
                    return AcquirePauseWorld();
                case TutorialInteractionPolicy.BlockAllInput:
                    return AcquireBlockAllInput();
                case TutorialInteractionPolicy.RestrictTargets:
                    return AcquireRestrictTargets(targets);
                case TutorialInteractionPolicy.Observe:
                case TutorialInteractionPolicy.Guide:
                default:
                    return NoOpToken.Instance;
            }
        }

        IDisposable AcquirePauseWorld()
        {
            if (_pauseCount == 0)
                _capturedTimeScale = Time.timeScale;

            _pauseCount++;
            Time.timeScale = 0f;

            return new ActionToken(() =>
            {
                _pauseCount--;
                if (_pauseCount <= 0)
                {
                    _pauseCount = 0;
                    Time.timeScale = _capturedTimeScale;
                }
            });
        }

        IDisposable AcquireBlockAllInput()
        {
            _blockAllInputCount++;
            return new ActionToken(() =>
            {
                _blockAllInputCount--;
                if (_blockAllInputCount < 0) _blockAllInputCount = 0;
            });
        }

        IDisposable AcquireRestrictTargets(IReadOnlyList<object> targets)
        {
            List<object> snapshot = new List<object>(targets ?? Array.Empty<object>());
            _restrictTokenStack.Add(snapshot);

            return new ActionToken(() => _restrictTokenStack.Remove(snapshot));
        }

        sealed class ActionToken : IDisposable
        {
            Action _onDispose;

            public ActionToken(Action onDispose) => _onDispose = onDispose;

            public void Dispose()
            {
                Action action = _onDispose;
                _onDispose = null;
                action?.Invoke();
            }
        }

        sealed class NoOpToken : IDisposable
        {
            public static readonly NoOpToken Instance = new NoOpToken();
            public void Dispose() { }
        }
    }
}
