using System;
using System.Collections.Generic;

namespace Hung.Tutorial.Kit
{
    // Owns the lifetime of every EventBus subscription a domain adapter registers on behalf of
    // the tutorial system, so TutorialKit_Bootstrap can unsubscribe everything in one call on
    // destruction regardless of which domain adapters happened to be active. Domain adapters
    // call Bind with their own subscribe/unsubscribe pair instead of touching EventBus directly,
    // so this bridge is the single place all tutorial event wiring is torn down.
    public class TutorialEventBridge : IDisposable
    {
        readonly TutorialFactSource _facts;
        readonly List<Action> _unbinders = new();
        bool _disposed;

        public TutorialEventBridge(TutorialFactSource facts)
        {
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
        }

        // subscribe is invoked immediately; unsubscribe is stored and invoked on Dispose.
        public void Bind(Action subscribe, Action unsubscribe)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(TutorialEventBridge));
            subscribe();
            _unbinders.Add(unsubscribe);
        }

        // Called by the runner's checkpoint-advancement path (after a node succeeds), not by
        // Evaluate — consuming a one-shot event fact must never happen as a side effect of a
        // read.
        public void Acknowledge(string factKey) => _facts.Acknowledge(factKey);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = _unbinders.Count - 1; i >= 0; i--)
            {
                try { _unbinders[i](); }
                catch (Exception e) { UnityEngine.Debug.LogError($"[TutorialEventBridge] Unbind failed: {e}"); }
            }
            _unbinders.Clear();
        }
    }
}
