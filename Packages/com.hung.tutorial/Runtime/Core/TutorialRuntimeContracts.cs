using System;
using System.Collections.Generic;

namespace Hung.Tutorial.Core
{
    [Serializable]
    public sealed class TutorialPresentationTargetGroup
    {
        readonly IReadOnlyList<object> _targets;
        public IReadOnlyList<object> Targets => _targets;
        public object Primary { get; }

        public TutorialPresentationTargetGroup(IEnumerable<object> targets)
            : this(null, targets)
        {
        }

        public TutorialPresentationTargetGroup(object primary, IEnumerable<object> targets)
        {
            if (targets == null) throw new ArgumentNullException(nameof(targets));
            object[] copy = new List<object>(targets).ToArray();
            if (copy.Length == 0)
                throw new ArgumentException("At least one presentation target is required", nameof(targets));
            if (Array.Exists(copy, target => target == null))
                throw new ArgumentException("Presentation targets cannot contain null", nameof(targets));
            _targets = Array.AsReadOnly(copy);
            Primary = primary ?? copy[0];
        }
    }

    public enum TutorialFlowKind { Replay = 0, Contextual = 1, Recovery = 2, Mandatory = 3 }
    public enum TutorialInteractionPolicy { Observe, Guide, RestrictTargets, PauseWorld, BlockAllInput }
    public enum TutorialNodeDisposition { Success, Defer, Retry, Fail }

    [Serializable]
    public readonly struct TutorialNodeResult
    {
        public TutorialNodeDisposition Disposition { get; }
        public string Edge { get; }
        public string Reason { get; }

        TutorialNodeResult(TutorialNodeDisposition disposition, string edge, string reason)
        {
            Disposition = disposition;
            Edge = edge ?? string.Empty;
            Reason = reason ?? string.Empty;
        }

        public static TutorialNodeResult Success(string edge = "success") =>
            new TutorialNodeResult(TutorialNodeDisposition.Success, edge, string.Empty);
        public static TutorialNodeResult Defer(string reason) =>
            new TutorialNodeResult(TutorialNodeDisposition.Defer, string.Empty, reason);
        public static TutorialNodeResult Retry(string reason) =>
            new TutorialNodeResult(TutorialNodeDisposition.Retry, string.Empty, reason);
        public static TutorialNodeResult Fail(string reason) =>
            new TutorialNodeResult(TutorialNodeDisposition.Fail, string.Empty, reason);
    }

    [Serializable]
    public readonly struct TutorialFlowRequest
    {
        public string FlowId { get; }
        public TutorialFlowKind Kind { get; }
        public int Priority { get; }
        public bool WriteProgress { get; }
        public IReadOnlyDictionary<string, string> Context { get; }

        public TutorialFlowRequest(string flowId, TutorialFlowKind kind,
            IReadOnlyDictionary<string, string> context = null, int? priority = null,
            bool writeProgress = true)
        {
            if (string.IsNullOrWhiteSpace(flowId)) throw new ArgumentException("Flow ID is required", nameof(flowId));
            FlowId = flowId;
            Kind = kind;
            Priority = priority ?? PriorityFor(kind);
            WriteProgress = writeProgress && kind != TutorialFlowKind.Replay;
            Context = context ?? new Dictionary<string, string>();
        }

        public static int PriorityFor(TutorialFlowKind kind) => kind switch
        {
            TutorialFlowKind.Mandatory => 400,
            TutorialFlowKind.Recovery => 300,
            TutorialFlowKind.Contextual => 200,
            _ => 100
        };
    }

    public interface ITutorialFactSource { bool Evaluate(string key, IReadOnlyDictionary<string, string> context); }
    public interface ITutorialCommandBus { TutorialNodeResult Execute(string key, IReadOnlyDictionary<string, string> args); }
    public interface ITutorialTargetResolver { bool TryResolve(string key, out object target); }
    public interface ITutorialPresenter { IDisposable Present(string presentationKey, object target, IReadOnlyDictionary<string, string> args); }
    public interface IInteractionController { IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets); }
    public interface ITutorialAnalytics { void Record(string eventName, string flowId, string nodeId, string detail); }
    public interface ITutorialNodeHandler { string TypeId { get; } TutorialNodeResult Execute(ITutorialNodeContext context); }

    public interface ITutorialNodeContext
    {
        string FlowId { get; }
        string NodeId { get; }
        IReadOnlyDictionary<string, string> Arguments { get; }
        ITutorialFactSource Facts { get; }
        ITutorialCommandBus Commands { get; }
        ITutorialTargetResolver Targets { get; }
        ITutorialPresenter Presenter { get; }
        IInteractionController Interaction { get; }

        /// <summary>
        /// The node's authored <c>targetKey</c> (empty when none). Node-level authoring, not an
        /// entry in <see cref="Arguments"/> — handlers that gate on a live target (wait.fact)
        /// need it to resolve and lease that target.
        /// </summary>
        string TargetKey { get; }

        /// <summary>The node's authored interaction policy, applied against <see cref="TargetKey"/>.</summary>
        TutorialInteractionPolicy InteractionPolicy { get; }

        void Own(IDisposable token);
        bool TryGetState<T>(string key, out T value);
        void SetState(string key, object value);
    }
}
