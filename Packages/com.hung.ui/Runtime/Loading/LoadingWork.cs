using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Hung.UI.Tests")]
[assembly: InternalsVisibleTo("Hung.UI.PlayModeTests")]

namespace Hung.UI
{
    /// <summary>
    /// Steps a coroutine by hand, so an exception or an endless wait ends the work instead of the caller.
    /// Nested enumerators, custom yield instructions and async operations are polled here. Other yield
    /// instructions (WaitForSeconds, a started Coroutine) go to Unity through <see cref="Current"/>; the
    /// timeout cannot cut those short.
    /// </summary>
    internal sealed class LoadingWork
    {
        private readonly Stack<IEnumerator> stack = new();
        private readonly float timeout;
        private AsyncOperation operation;
        private float elapsed;

        public LoadingWork(IEnumerator root, float timeout)
        {
            this.timeout = timeout;
            if (root != null) stack.Push(root);
        }

        /// <summary>What the host coroutine must yield: an instruction only Unity can wait for, or null.</summary>
        public object Current { get; private set; }
        public Exception Error { get; private set; }
        public bool TimedOut { get; private set; }

        /// <summary>Runs up to the next wait. False when the work is done, failed or out of time.</summary>
        public bool MoveNext(float dt)
        {
            Current = null;
            elapsed += dt;
            if (stack.Count > 0 && elapsed >= timeout)
            {
                TimedOut = true;
                Stop();
                return false;
            }

            if (operation != null)
            {
                if (!operation.isDone) return true;
                operation = null;
            }

            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                object value;
                try
                {
                    if (!top.MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    value = top.Current;
                }
                catch (Exception e)
                {
                    Error = e;
                    Stop();
                    return false;
                }

                switch (value)
                {
                    case IEnumerator nested:
                        stack.Push(nested);
                        continue;
                    case AsyncOperation pending:
                        if (pending.isDone) continue;
                        operation = pending;
                        return true;
                    default:
                        Current = value as YieldInstruction;
                        return true;
                }
            }
            return false;
        }

        private void Stop()
        {
            operation = null;
            while (stack.Count > 0)
            {
                // Runs the finally blocks of work that was cut short.
                try { (stack.Pop() as IDisposable)?.Dispose(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
