using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using UnityEngine;

namespace Hung.Tutorial.Kit
{
    // Factories are invoked fresh on every TryResolve call — never cache the returned object
    // across scene unload. A factory that returns a destroyed/null UnityEngine.Object is treated
    // as "not currently resolvable" (false), not an error: the authored graph is expected to
    // Defer/Retry on that, since the true target can appear later (canvas not yet opened, cell
    // not yet spawned).
    public class TutorialTargetResolver : ITutorialTargetResolver
    {
        readonly Dictionary<string, Func<object>> _factories = new();

        public void Register(string key, Func<object> factory)
        {
            if (_factories.ContainsKey(key))
                throw new InvalidOperationException($"TutorialTargetResolver: duplicate registration for '{key}'.");
            _factories[key] = factory;
        }

        public void Unregister(string key) => _factories.Remove(key);

        public bool TryResolve(string key, out object target)
        {
            target = null;
            if (!_factories.TryGetValue(key, out var factory))
                return false;

            object candidate = factory();
            if (candidate == null)
                return false;

            if (candidate is UnityEngine.Object unityObject && unityObject == null)
                return false;

            target = candidate;
            return true;
        }
    }
}
