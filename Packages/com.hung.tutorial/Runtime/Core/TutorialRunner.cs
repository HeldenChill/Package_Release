using System;
using System.Collections.Generic;

namespace Hung.Tutorial.Core
{
    public sealed class TutorialRunner
    {
        readonly TutorialGraph _graph;
        readonly TutorialHandlerRegistry _handlers;
        readonly TutorialScheduler _scheduler;
        readonly ITutorialProgressStore _progressStore;
        readonly ITutorialFactSource _facts;
        readonly ITutorialCommandBus _commands;
        readonly ITutorialTargetResolver _targets;
        readonly ITutorialPresenter _presenter;
        readonly IInteractionController _interaction;
        readonly ITutorialAnalytics _analytics;

        TutorialFlowRequest _request;
        TutorialRuntimeFlow _flow;
        TutorialNodeScope _scope;

        public bool IsRunning { get; private set; }
        public string CurrentFlowId { get; private set; } = string.Empty;
        public string CurrentNodeId { get; private set; } = string.Empty;
        public event Action<string, string> NodeEntered;

        public TutorialRunner(
            TutorialGraph graph,
            TutorialHandlerRegistry handlers,
            TutorialScheduler scheduler,
            ITutorialProgressStore progressStore,
            ITutorialFactSource facts,
            ITutorialCommandBus commands,
            ITutorialTargetResolver targets,
            ITutorialPresenter presenter,
            IInteractionController interaction,
            ITutorialAnalytics analytics)
        {
            _graph = graph;
            _handlers = handlers;
            _scheduler = scheduler;
            _progressStore = progressStore;
            _facts = facts;
            _commands = commands;
            _targets = targets;
            _presenter = presenter;
            _interaction = interaction;
            _analytics = analytics;
        }

        public bool Start(TutorialFlowRequest request)
        {
            if (!_graph.TryGetFlow(request.FlowId, out TutorialRuntimeFlow flow))
                return false;

            _request = request;
            _flow = flow;

            string startNodeId = flow.StartNodeId;

            if (request.WriteProgress)
            {
                TutorialProgress progress = _progressStore?.Load();
                if (progress != null && progress.ActiveFlowId == request.FlowId && !string.IsNullOrEmpty(progress.CurrentNodeId))
                    startNodeId = progress.CurrentNodeId;
            }

            _scheduler?.MarkActive(request.FlowId);
            IsRunning = true;
            CurrentFlowId = request.FlowId;
            if (startNodeId == flow.StartNodeId)
                _analytics?.Record("tutorial.flow.started", CurrentFlowId, startNodeId, string.Empty);
            EnterNode(startNodeId);
            return true;
        }

        void EnterNode(string nodeId)
        {
            CurrentNodeId = nodeId;
            NodeEntered?.Invoke(CurrentFlowId, nodeId);
            TutorialRuntimeNode node = _flow.GetNode(nodeId);
            _scope = new TutorialNodeScope(
                CurrentFlowId, nodeId, node.Arguments, _facts, _commands, _targets, _presenter, _interaction, _analytics,
                node.TargetKey, node.InteractionPolicy);
        }

        public TutorialNodeResult Tick()
        {
            if (!IsRunning) return TutorialNodeResult.Fail("not.running");

            TutorialRuntimeNode node = _flow.GetNode(CurrentNodeId);
            ITutorialNodeHandler handler = _handlers.GetRequired(node.TypeId);

            TutorialNodeResult result;
            try
            {
                result = handler.Execute(_scope);
            }
            catch (Exception ex)
            {
                _analytics?.Record("tutorial.node.exception", CurrentFlowId, CurrentNodeId, ex.Message);
                DisposeScope();
                Stop("exception");
                return TutorialNodeResult.Fail(ex.Message);
            }

            switch (result.Disposition)
            {
                case TutorialNodeDisposition.Retry:
                    return result;

                case TutorialNodeDisposition.Defer:
                    DisposeScope();
                    RequeueCurrent();
                    _analytics?.Record("tutorial.node.deferred", CurrentFlowId, CurrentNodeId, result.Reason);
                    return result;

                case TutorialNodeDisposition.Fail:
                    DisposeScope();
                    _analytics?.Record("tutorial.node.failed", CurrentFlowId, CurrentNodeId, result.Reason);
                    ReleaseActiveOnly();
                    IsRunning = false;
                    return result;

                case TutorialNodeDisposition.Success:
                    return HandleSuccess(node, result);

                default:
                    return result;
            }
        }

        TutorialNodeResult HandleSuccess(TutorialRuntimeNode node, TutorialNodeResult result)
        {
            bool isCompleteNode = node.TypeId == "complete";

            if (isCompleteNode)
            {
                DisposeScope();
                if (_request.WriteProgress)
                {
                    TutorialProgress progress = _progressStore?.Load() ?? new TutorialProgress();
                    progress.MarkCompleted(CurrentFlowId, _flow.Kind);
                    progress.ActiveFlowId = string.Empty;
                    progress.CurrentNodeId = string.Empty;
                    _progressStore?.Save(progress);
                }

                _analytics?.Record("tutorial.flow.completed", CurrentFlowId, CurrentNodeId, string.Empty);

                string finishedFlowId = CurrentFlowId;
                string nextFlowId = _flow.NextFlowId;
                _scheduler?.ReleaseActive(finishedFlowId);

                IsRunning = false;
                CurrentFlowId = string.Empty;
                CurrentNodeId = string.Empty;

                if (!string.IsNullOrEmpty(nextFlowId))
                    _scheduler?.Enqueue(new TutorialFlowRequest(nextFlowId, TutorialFlowKind.Mandatory));

                return result;
            }

            if (!node.TryGetNext(result.Edge, out string nextNodeId))
            {
                DisposeScope();
                _analytics?.Record("tutorial.node.failed", CurrentFlowId, CurrentNodeId, $"no edge for '{result.Edge}'");
                ReleaseActiveOnly();
                IsRunning = false;
                return TutorialNodeResult.Fail($"no edge for '{result.Edge}'");
            }

            DisposeScope();

            TutorialRuntimeNode nextNode = _flow.GetNode(nextNodeId);
            if (_request.WriteProgress && nextNode.DurableCheckpoint)
            {
                TutorialProgress progress = _progressStore?.Load() ?? new TutorialProgress();
                progress.ActiveFlowId = CurrentFlowId;
                progress.CurrentNodeId = nextNodeId;
                _progressStore?.Save(progress);
            }

            _analytics?.Record("tutorial.node.completed", CurrentFlowId, CurrentNodeId, nextNodeId);

            EnterNode(nextNodeId);
            return result;
        }

        void RequeueCurrent()
        {
            _scheduler?.ReleaseActive(CurrentFlowId);
            _scheduler?.Enqueue(_request);
            IsRunning = false;
        }

        void ReleaseActiveOnly()
        {
            _scheduler?.ReleaseActive(CurrentFlowId);
        }

        void DisposeScope()
        {
            _scope?.Dispose();
            _scope = null;
        }

        public void Stop(string reason)
        {
            try
            {
                if (IsRunning)
                    _analytics?.Record("tutorial.flow.stopped", CurrentFlowId, CurrentNodeId, reason);
            }
            finally
            {
                DisposeScope();
                if (IsRunning) _scheduler?.ReleaseActive(CurrentFlowId);
                IsRunning = false;
            }
        }

        // Structural, read-only observation for diagnostics (e.g. AutoTest). Reads only the
        // current node's authored shape and the progress store's durable resume point; never
        // exposes _scope, handlers, ports, mutable arguments, facts, or commands.
        public TutorialRuntimeObservation CaptureObservation()
        {
            if (!IsRunning)
                return TutorialRuntimeObservation.Inactive;

            TutorialRuntimeNode node = _flow.GetNode(CurrentNodeId);

            string durableResumeNodeId = string.Empty;
            TutorialProgress progress = _progressStore?.Load();
            if (progress != null && progress.ActiveFlowId == CurrentFlowId)
                durableResumeNodeId = progress.CurrentNodeId ?? string.Empty;

            HashSet<string> targetKeys = new HashSet<string>(System.StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(node.TargetKey))
                targetKeys.Add(node.TargetKey);
            if (node.Arguments.TryGetValue("target", out string singleTarget) && !string.IsNullOrEmpty(singleTarget))
                targetKeys.Add(singleTarget);
            if (node.Arguments.TryGetValue("targets", out string pipedTargets) && !string.IsNullOrEmpty(pipedTargets))
            {
                foreach (string key in pipedTargets.Split('|'))
                {
                    if (!string.IsNullOrEmpty(key))
                        targetKeys.Add(key);
                }
            }

            node.Arguments.TryGetValue("presentation", out string presentationKey);

            return new TutorialRuntimeObservation(
                isRunning: true,
                flowId: CurrentFlowId,
                nodeId: CurrentNodeId,
                nodeTypeId: node.TypeId,
                nodeIsDurableCheckpoint: node.DurableCheckpoint,
                durableResumeNodeId: durableResumeNodeId,
                authoredInteractionPolicy: node.InteractionPolicy,
                authoredPresentationKey: presentationKey ?? string.Empty,
                authoredTargetKeys: new List<string>(targetKeys));
        }
    }
}
