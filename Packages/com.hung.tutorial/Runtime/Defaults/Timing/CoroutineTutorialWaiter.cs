using System;
using System.Collections;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using UnityEngine;

namespace Hung.Tutorial.Defaults.Unity
{
    public sealed class CoroutineTutorialWaiter : MonoBehaviour, ITutorialWaiter
    {
        readonly Dictionary<WaitToken, Coroutine> _active = new Dictionary<WaitToken, Coroutine>();

        public IDisposable Wait(float seconds, bool unscaled, Action completed)
        {
            WaitToken token = new WaitToken(this);
            Coroutine routine = StartCoroutine(RunWait(seconds, unscaled, completed, token));
            _active[token] = routine;
            return token;
        }

        void CancelInternal(WaitToken token)
        {
            if (_active.TryGetValue(token, out Coroutine routine))
            {
                if (routine != null) StopCoroutine(routine);
                _active.Remove(token);
            }
        }

        IEnumerator RunWait(float seconds, bool unscaled, Action completed, WaitToken token)
        {
            if (unscaled)
                yield return new WaitForSecondsRealtime(seconds);
            else
                yield return new WaitForSeconds(seconds);

            _active.Remove(token);
            completed?.Invoke();
        }

        void OnDestroy()
        {
            _active.Clear();
        }

        sealed class WaitToken : IDisposable
        {
            CoroutineTutorialWaiter _owner;

            public WaitToken(CoroutineTutorialWaiter owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner == null) return;
                _owner.CancelInternal(this);
                _owner = null;
            }
        }
    }
}
