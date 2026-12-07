using System;
using System.Collections.Generic;

namespace Hung.Tutorial.Core
{
    public sealed class TutorialNodeScope : ITutorialNodeContext, IDisposable
    {
        public string FlowId { get; }
        public string NodeId { get; }
        public IReadOnlyDictionary<string, string> Arguments { get; }
        public ITutorialFactSource Facts { get; }
        public ITutorialCommandBus Commands { get; }
        public ITutorialTargetResolver Targets { get; }
        public ITutorialPresenter Presenter { get; }
        public IInteractionController Interaction { get; }
        public string TargetKey { get; }
        public TutorialInteractionPolicy InteractionPolicy { get; }

        readonly ITutorialAnalytics _analytics;
        readonly List<IDisposable> _owned = new List<IDisposable>();
        readonly Dictionary<string, object> _state = new Dictionary<string, object>(StringComparer.Ordinal);
        bool _disposed;

        public TutorialNodeScope(
            string flowId,
            string nodeId,
            IReadOnlyDictionary<string, string> arguments,
            ITutorialFactSource facts,
            ITutorialCommandBus commands,
            ITutorialTargetResolver targets,
            ITutorialPresenter presenter,
            IInteractionController interaction,
            ITutorialAnalytics analytics,
            string targetKey = "",
            TutorialInteractionPolicy interactionPolicy = TutorialInteractionPolicy.Observe)
        {
            FlowId = flowId;
            NodeId = nodeId;
            Arguments = arguments ?? new Dictionary<string, string>();
            Facts = facts;
            Commands = commands;
            Targets = targets;
            Presenter = presenter;
            Interaction = interaction;
            _analytics = analytics;
            TargetKey = targetKey ?? string.Empty;
            InteractionPolicy = interactionPolicy;
        }

        public bool TryGetState<T>(string key, out T value)
        {
            if (_state.TryGetValue(key, out object raw) && raw is T typed)
            {
                value = typed;
                return true;
            }
            value = default;
            return false;
        }

        public void SetState(string key, object value)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("State key is required", nameof(key));
            _state[key] = value;
        }

        public void Own(IDisposable token)
        {
            if (token == null) throw new ArgumentNullException(nameof(token));

            if (_disposed)
            {
                token.Dispose();
                return;
            }

            _owned.Add(token);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            List<Exception> errors = null;
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                try
                {
                    _owned[i].Dispose();
                }
                catch (Exception ex)
                {
                    errors ??= new List<Exception>();
                    errors.Add(ex);
                }
            }
            _owned.Clear();
            _state.Clear();

            if (errors != null)
            {
                AggregateException aggregate = new AggregateException(errors);
                _analytics?.Record("tutorial.scope.dispose_error", FlowId, NodeId, aggregate.Message);
            }
        }
    }
}
