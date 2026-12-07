using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Kit
{
    // Domain installers (GameplayOnboardingTutorialAdapter, HomeTutorialAdapter, ...) register
    // one delegate per command key during their own lifecycle and unregister on teardown.
    // A duplicate registration is a wiring bug (two installers claiming the same command) and
    // throws immediately rather than silently overwriting. A missing key at execute time is a
    // normal authoring/runtime situation (command not relevant this scene) and fails explicitly
    // instead of throwing, so the graph can react (Fail disposition) rather than crash.
    public class TutorialCommandBus : ITutorialCommandBus
    {
        public const string DefaultUnsupportedCommandPrefix = "tutorial.unsupported_command";

        readonly Dictionary<string, Func<IReadOnlyDictionary<string, string>, TutorialNodeResult>> _handlers = new();
        readonly string _unsupportedPrefix;

        public TutorialCommandBus(string unsupportedCommandPrefix = DefaultUnsupportedCommandPrefix)
        {
            _unsupportedPrefix = unsupportedCommandPrefix;
        }

        public void Register(string key, Func<IReadOnlyDictionary<string, string>, TutorialNodeResult> handler)
        {
            if (_handlers.ContainsKey(key))
                throw new InvalidOperationException($"TutorialCommandBus: duplicate registration for '{key}'.");
            _handlers[key] = handler;
        }

        public void Unregister(string key) => _handlers.Remove(key);

        public TutorialNodeResult Execute(string key, IReadOnlyDictionary<string, string> args)
        {
            if (_handlers.TryGetValue(key, out var handler))
                return handler(args);
            return TutorialNodeResult.Fail($"{_unsupportedPrefix}:{key}");
        }
    }
}
