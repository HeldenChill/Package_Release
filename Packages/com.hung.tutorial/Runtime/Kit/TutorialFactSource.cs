using System.Collections.Generic;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Kit
{
    // Two fact shapes:
    //  - Durable: a boolean that stays true/false until a domain adapter changes it
    //    (e.g. "is Stage 2 currently active"). SetDurable/ClearDurable.
    //  - Event: a one-shot occurrence (e.g. "merge just completed"). RaiseEvent bumps a
    //    per-key sequence number; Evaluate reports true once the sequence has advanced past
    //    the last acknowledged value for that key+context. The runner's own checkpoint
    //    advancement is what is allowed to call Acknowledge — Evaluate itself never consumes,
    //    so re-evaluating the same node (retry/resume) sees the same answer until the flow
    //    genuinely progresses.
    public class TutorialFactSource : ITutorialFactSource
    {
        readonly Dictionary<string, bool> _durable = new();
        readonly Dictionary<string, int> _eventSequence = new();
        readonly Dictionary<string, int> _acknowledged = new();
        // Identity payload attached to the most recent raise of an event fact (e.g. which pet
        // was dragged). A node authored with a "expect.<field>" arg is checking that this raise
        // matches a specific identity, not just "something happened" — e.g. args
        // {"expect.petId": "Puppy"} only reads true if the last RaiseEvent's identity had
        // petId=Puppy. Facts authored without any "expect.*" arg ignore identity entirely.
        readonly Dictionary<string, IReadOnlyDictionary<string, string>> _identity = new();

        public void SetDurable(string key, bool value) => _durable[key] = value;

        public void RaiseEvent(string key, IReadOnlyDictionary<string, string> identity = null)
        {
            _eventSequence.TryGetValue(key, out int seq);
            _eventSequence[key] = seq + 1;
            _identity[key] = identity;
        }

        public void Acknowledge(string key)
        {
            if (_eventSequence.TryGetValue(key, out int seq))
                _acknowledged[key] = seq;
        }

        // Diagnostic-only observation of the identity attached to the most recent raise of
        // factKey (e.g. which pet/item was involved). Never acknowledges or consumes the event —
        // Evaluate's own sequence/acknowledged bookkeeping is untouched by calling this.
        public bool TryGetLastIdentity(string factKey, out IReadOnlyDictionary<string, string> identity)
        {
            if (_identity.TryGetValue(factKey, out IReadOnlyDictionary<string, string> raised) && raised != null)
            {
                identity = new Dictionary<string, string>(raised, System.StringComparer.Ordinal);
                return true;
            }

            identity = new Dictionary<string, string>(System.StringComparer.Ordinal);
            return false;
        }

        public bool Evaluate(string key, IReadOnlyDictionary<string, string> context)
        {
            if (_durable.TryGetValue(key, out bool durableValue))
                return durableValue;

            if (_eventSequence.TryGetValue(key, out int seq))
            {
                _acknowledged.TryGetValue(key, out int ack);
                if (seq <= ack)
                    return false;
                return IdentityMatches(key, context);
            }

            return false;
        }

        bool IdentityMatches(string key, IReadOnlyDictionary<string, string> context)
        {
            if (context == null)
                return true;

            _identity.TryGetValue(key, out IReadOnlyDictionary<string, string> raisedIdentity);
            foreach (var kv in context)
            {
                if (!kv.Key.StartsWith("expect.", System.StringComparison.Ordinal))
                    continue;
                string field = kv.Key.Substring("expect.".Length);
                if (raisedIdentity == null || !raisedIdentity.TryGetValue(field, out string actual) || actual != kv.Value)
                    return false;
            }
            return true;
        }
    }
}
