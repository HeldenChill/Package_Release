using System;
using System.Collections.Generic;
using UnityEngine;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Unity
{
    public sealed class TutorialRuntimeHost : MonoBehaviour
    {
        [SerializeField] TutorialCampaignSO campaign;
        [SerializeField] bool legacyCompatibilityMode = true;

        TutorialGraph _graph;
        TutorialHandlerRegistry _handlers;
        TutorialScheduler _scheduler;
        TutorialRunner _runner;
        bool _initialized;
        bool _newRuntimeActive;

        ITutorialFactSource _facts;
        ITutorialCommandBus _commands;
        ITutorialTargetResolver _targets;
        ITutorialPresenter _presenter;
        IInteractionController _interaction;
        ITutorialAnalytics _analytics;
        ITutorialProgressStore _progressStore;

        public bool IsRunning => _runner?.IsRunning ?? false;
        public string CurrentFlowId => _runner?.CurrentFlowId ?? string.Empty;
        public string CurrentNodeId => _runner?.CurrentNodeId ?? string.Empty;
        public event Action<string, string> NodeEntered;

        public TutorialRuntimeObservation CaptureObservation() =>
            _runner?.CaptureObservation() ?? TutorialRuntimeObservation.Inactive;

        public void ConfigurePorts(
            ITutorialFactSource facts,
            ITutorialCommandBus commands,
            ITutorialTargetResolver targets,
            ITutorialPresenter presenter,
            IInteractionController interaction,
            ITutorialAnalytics analytics,
            ITutorialProgressStore progressStore)
        {
            _facts = facts;
            _commands = commands;
            _targets = targets;
            _presenter = presenter;
            _interaction = interaction;
            _analytics = analytics;
            _progressStore = progressStore;
        }

        void Awake() => Initialize();

        // Idempotent, callable ahead of Unity's own Awake ordering: a composing MonoBehaviour
        // (e.g. PvmTutorialBootstrap) that must call ConfigurePorts before this host builds its
        // runner can force that ordering by calling this directly instead of relying on
        // GameObject/script execution order, which Unity does not otherwise guarantee.
        public void Initialize()
        {
            if (campaign == null) throw new ArgumentNullException(nameof(campaign));
            if (_initialized) return;

            _graph = BuildGraph(campaign);
            _handlers = new TutorialHandlerRegistry();
            TutorialBuiltInHandlers.RegisterAll(_handlers);
            _scheduler = new TutorialScheduler(_graph, _facts, _progressStore);
            _runner = new TutorialRunner(_graph, _handlers, _scheduler, _progressStore,
                _facts, _commands, _targets, _presenter, _interaction, _analytics);
            _runner.NodeEntered += (flowId, nodeId) => NodeEntered?.Invoke(flowId, nodeId);
            _initialized = true;
        }

        /// <summary>
        /// Master off-switch for every tutorial flow (QA/debug). Both entry points into the runner
        /// are gated on it: <see cref="Request"/> and the idle queue drain in Update. Nothing else
        /// starts a flow, so this alone suppresses the whole campaign.
        ///
        /// Static and settable before Initialize so a debug toggle can be flipped at boot, before
        /// any host exists. Turning it on mid-run also stops the flow that is currently active.
        /// </summary>
        public static bool TutorialsDisabled
        {
            get => _tutorialsDisabled;
            set
            {
                if (_tutorialsDisabled == value) return;
                _tutorialsDisabled = value;
                Debug.Log($"[Tutorial] TutorialsDisabled = {value}");
            }
        }

        static bool _tutorialsDisabled;

        /// <summary>
        /// Temporary HOLD on the tutorial runtime, distinct from <see cref="TutorialsDisabled"/>:
        /// a hold pauses the runner where it stands and resumes it, while the disable switch stops
        /// the running flow outright. Used to keep tutorial activity off screen during a cinematic
        /// beat the player has not finished watching (the gate open intro), regardless of which
        /// flow is running or which fact requested it — Tut_1 is requested from ConstructLevel's
        /// level-start timer and never waits on any trader fact, so per-fact gating cannot hold it.
        ///
        /// Delegates rather than a bool so the OWNER of each beat decides, without this assembly
        /// (L4) referencing the gameplay layer that runs it.
        ///
        /// A REGISTRY, not a single delegate: gate intros are only the first such beat, and a boss
        /// intro or level-complete cinematic must be able to hold the tutorial without knowing
        /// whether something else already does. A plain assignment would let the second registrant
        /// silently replace the first, so the tutorial would resume during a beat still running.
        /// The tutorial is held while ANY registered source says so.
        ///
        /// A hold does NOT block <see cref="Request"/>: a request made during a hold is accepted
        /// and parks in the scheduler queue, then drains when the hold lifts. Rejecting it would
        /// silently drop a mandatory flow whose one request site had already fired.
        /// </summary>
        /// <param name="source">Reads true while this activity is holding the tutorial.</param>
        public static void RegisterHold(Func<bool> source)
        {
            if (source == null || _holdSources.Contains(source)) return;
            _holdSources.Add(source);
        }

        /// <summary>Removes a source registered with <see cref="RegisterHold"/>.</summary>
        public static void UnregisterHold(Func<bool> source)
        {
            if (source == null) return;
            _holdSources.Remove(source);
        }

        static readonly List<Func<bool>> _holdSources = new List<Func<bool>>();

        /// <summary>True while any registered activity is holding the tutorial runtime.</summary>
        public static bool IsHeld
        {
            get
            {
                for (int i = 0; i < _holdSources.Count; i++)
                    if (_holdSources[i]())
                        return true;
                return false;
            }
        }

        static bool Held => IsHeld;

        public bool Request(TutorialFlowRequest request)
        {
            if (!_initialized) return false;
            if (TutorialsDisabled)
            {
                Debug.Log($"[Tutorial] Request('{request.FlowId}') ignored — tutorials disabled.");
                return false;
            }

            _newRuntimeActive = true;

            // Runner.Start() enters the first node immediately — it does NOT wait for a Tick — so
            // holding only the Update tick would let a flow requested mid-hold present anyway.
            // Park it in the scheduler instead; Update drains the queue in priority order the
            // moment the hold lifts. Returns true because the request WAS accepted: a caller like
            // RequestMandatoryFlow treats false as "already completed / refused" and will not ask
            // again, which would silently drop a mandatory flow.
            if (Held)
            {
                _scheduler?.Enqueue(request);
                return true;
            }

            return _runner.Start(request);
        }

        public void Stop(string reason)
        {
            _runner?.Stop(reason);
            _newRuntimeActive = false;
        }

        void Update()
        {
            if (_runner == null) return;
            if (TutorialsDisabled)
            {
                // Also stop a flow that was already running when the switch was flipped, so the
                // toggle takes effect immediately instead of only for the next flow.
                if (_runner.IsRunning) _runner.Stop("tutorials_disabled");
                return;
            }

            // Hold pauses the runner in place: no tick, no queue drain. Checked AFTER the
            // disable switch (a disable must still stop a running flow even while held) and
            // BEFORE the drain, so a flow requested during the hold waits in the queue rather
            // than starting behind the cinematic.
            if (Held) return;

            if (legacyCompatibilityMode && !_newRuntimeActive) return;
            if (!_runner.IsRunning)
            {
                if (_scheduler != null && _scheduler.TryTakeNext(out TutorialFlowRequest nextRequest))
                {
                    _runner.Start(nextRequest);
                    return;
                }
                return;
            }

            _runner.Tick();
        }

        void OnDestroy()
        {
            _runner?.Stop("destroy");
        }

        static TutorialGraph BuildGraph(TutorialCampaignSO source)
        {
            List<TutorialFlowInput> flows = new List<TutorialFlowInput>();
            foreach (TutorialFlowDefinition flow in source.flows)
            {
                TutorialFlowInput flowInput = new TutorialFlowInput
                {
                    Id = flow.id,
                    Kind = flow.kind,
                    StartNodeId = flow.startNodeId,
                    EligibilityFact = flow.eligibilityFact,
                    NextFlowId = flow.nextFlowId
                };

                foreach (TutorialNodeDefinition node in flow.nodes)
                {
                    TutorialNodeInput nodeInput = new TutorialNodeInput
                    {
                        Id = node.id,
                        TypeId = node.typeId,
                        DurableCheckpoint = node.durableCheckpoint,
                        InteractionPolicy = node.interactionPolicy,
                        TargetKey = node.targetKey
                    };

                    foreach (TutorialStringPair pair in node.arguments)
                        nodeInput.Arguments[pair.key] = pair.value;

                    foreach (TutorialEdgeDefinition edge in node.edges)
                        nodeInput.Edges[edge.outcome] = edge.nextNodeId;

                    flowInput.Nodes.Add(nodeInput);
                }

                flows.Add(flowInput);
            }

            return TutorialGraph.Build(source.campaignId, source.contentVersion, flows);
        }
    }
}
