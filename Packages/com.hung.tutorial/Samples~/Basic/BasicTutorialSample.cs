using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Hung.Tutorial.Core;
using Hung.Tutorial.Unity;
using Hung.Tutorial.Defaults.Unity;
using Hung.Tutorial.Presentation.UGUI;

namespace Hung.Tutorial.Samples.Basic
{
    public sealed class BasicTutorialSample : MonoBehaviour,
        ITutorialFactSource, ITutorialCommandBus, ITutorialTargetResolver, ITutorialAnalytics
    {
        [SerializeField] TutorialRuntimeHost host;
        [SerializeField] TutorialOverlayView overlayView;
        [SerializeField] Button sampleButton;

        readonly Dictionary<string, bool> _facts = new Dictionary<string, bool>();
        ITutorialProgressStore _progressStore;

        void Awake()
        {
            _facts["sample.ready"] = true;
            _facts["sample.clicked"] = false;

            UnityInteractionController interaction = new UnityInteractionController();
            UGuiTutorialPresenter presenter = new UGuiTutorialPresenter(overlayView, this);
            _progressStore = new InMemoryTutorialProgressStore();

            host.ConfigurePorts(this, this, this, presenter, interaction, this, _progressStore);

            if (sampleButton != null)
                sampleButton.onClick.AddListener(OnSampleButtonClicked);
        }

        void Start()
        {
            if (_progressStore.Load().IsCompleted("sample.first_click")) return;
            host.Request(new TutorialFlowRequest("sample.first_click", TutorialFlowKind.Mandatory));
        }

        void OnSampleButtonClicked()
        {
            _facts["sample.clicked"] = true;
        }

        public bool Evaluate(string key, IReadOnlyDictionary<string, string> context) =>
            _facts.TryGetValue(key, out bool value) && value;

        public TutorialNodeResult Execute(string key, IReadOnlyDictionary<string, string> args) =>
            TutorialNodeResult.Success();

        public bool TryResolve(string key, out object target)
        {
            if (key == "sample.button" && sampleButton != null)
            {
                target = sampleButton.GetComponent<RectTransform>();
                return true;
            }

            target = null;
            return false;
        }

        public void Record(string eventName, string flowId, string nodeId, string detail)
        {
            Debug.Log($"[TutorialSample] {eventName} flow={flowId} node={nodeId} detail={detail}");
        }
    }
}
