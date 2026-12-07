using UISCanvas = global::Hung.UI.UISCanvas;
using Hung.UI.Scoping;
using Utilities;
using System.Collections.Generic;
using Hung.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    public class CallOutCanvas : UISCanvas
    {
        // Outlives every context: opened from both Home and Gameplay, or drives the transition itself.
        public override UiScope Scope => UiScope.Global;

        [SerializeField] protected RectTransform calloutTemplate;
        [SerializeField] protected TutorialMaskRaycastImage backgroundMask;
        [SerializeField, Min(1f)] float gradientWidth = 64f;
        [SerializeField, Range(0f, 1f)] float dimWeight = 1f;

        public bool IsInputBlocking => isActiveAndEnabled &&
            backgroundMask != null && backgroundMask.raycastTarget;

        readonly List<RectTransform> _runtimeFrames = new List<RectTransform>();
        readonly List<Image> _runtimeImages = new List<Image>();
        readonly Vector4[] _gradientRects = new Vector4[64];
        Material _gradientMaterial;
        readonly List<RectTransform> _v2Targets = new List<RectTransform>();
        readonly List<TutorialCalloutSettings> _v2Settings = new List<TutorialCalloutSettings>();
        bool _v2Active;

        protected void Awake()
        {
            if (calloutTemplate == null) { Debug.LogError("CallOutCanvas requires a calloutTemplate.", this); return; }
            Image image = calloutTemplate.GetComponent<Image>();
            if (image == null) { Debug.LogError("CallOutCanvas calloutTemplate requires an Image.", this); return; }
            calloutTemplate.gameObject.SetActive(false);
            if (backgroundMask != null && backgroundMask.material != null)
            {
                _gradientMaterial = Instantiate(backgroundMask.material);
                backgroundMask.material = _gradientMaterial;
            }
            LogMaterialState("Awake");
        }

        void LateUpdate()
        {
            if (!_v2Active) return;
            for (int i = 0; i < _v2Targets.Count; i++)
                if (_v2Targets[i] == null) { SetFrameCount(0); return; }

            SetFrameCount(_v2Targets.Count);
            for (int i = 0; i < _v2Targets.Count; i++)
            {
                RectTransform target = _v2Targets[i];
                RectTransform frame = _runtimeFrames[i];
                TutorialCalloutSettings settings = _v2Settings[i];
                // Target's CENTRE, not its pivot position — and this is the live path: it runs every
                // frame for ShowTargets. The frame keeps the
                // template's (0.5,0.5) pivot, so assigning target.position put the frame's centre on
                // the target's PIVOT: identical for a (0.5,0.5) target (every shipped callout) but
                // off by half the rect for Tut_17's x2 speed button, whose pivot is (1,1).
                frame.position = target.TransformPoint(target.rect.center);
                frame.anchoredPosition += settings.Offset;
                frame.sizeDelta = target.rect.size + settings.Padding;
            }
            UpdateGradientMaterial();
        }

        public bool ShowTargets(IReadOnlyList<RectTransform> targets, Vector2 padding = default)
        {
            if (targets == null) return false;
            var settings = new List<TutorialCalloutSettings>(targets.Count);
            for (int i = 0; i < targets.Count; i++)
                settings.Add(new TutorialCalloutSettings(Vector2.zero, padding));
            return ShowTargets(targets, settings);
        }

        public bool ShowTargets(IReadOnlyList<RectTransform> targets,
            IReadOnlyList<TutorialCalloutSettings> settings)
        {
            if (targets == null || targets.Count == 0 || settings == null
                || settings.Count != targets.Count || calloutTemplate == null)
                return false;
            for (int i = 0; i < targets.Count; i++) if (targets[i] == null) return false;
            _v2Targets.Clear();
            _v2Settings.Clear();
            for (int i = 0; i < targets.Count; i++) _v2Targets.Add(targets[i]);
            for (int i = 0; i < settings.Count; i++) _v2Settings.Add(settings[i]);
            _v2Active = true;
            SetFrameCount(_v2Targets.Count);
            LogMaterialState("ShowTargets");
            Open(null);
            return true;
        }

        public void SetInteraction(bool blocking, IReadOnlyList<RectTransform> masks)
        {
            if (backgroundMask == null) return;
            backgroundMask.raycastTarget = blocking;
            SetMasks(masks);
        }

        public void SetMasks(IReadOnlyList<RectTransform> masks) => backgroundMask?.SetMaskTargets(masks);

        public void HideV2()
        {
            _v2Active = false;
            _v2Targets.Clear();
            _v2Settings.Clear();
            SetMasks(null);
            if (backgroundMask != null) backgroundMask.raycastTarget = false;
            SetFrameCount(0);
            UpdateGradientMaterial();
            CloseDirectly();
        }

        void EnsureFrameCount(int count)
        {
            if (calloutTemplate == null) return;
            while (_runtimeFrames.Count < count)
            {
                RectTransform frame = Instantiate(calloutTemplate, transform, false);
                frame.name = $"Callout ({_runtimeFrames.Count + 1})";
                frame.gameObject.SetActive(false);
                _runtimeFrames.Add(frame);
                _runtimeImages.Add(frame.GetComponent<Image>());

            }
        }

        void SetFrameCount(int activeCount)
        {
            EnsureFrameCount(activeCount);
            for (int i = 0; i < _runtimeFrames.Count; i++)
                _runtimeFrames[i].gameObject.SetActive(i < activeCount);
        }

        void UpdateGradientMaterial()
        {
            if (_gradientMaterial == null || backgroundMask == null) return;
            int requestedCount = _v2Active ? _v2Targets.Count : 0;
            int count = Mathf.Min(requestedCount, _gradientRects.Length);
            RectTransform background = backgroundMask.rectTransform;
            for (int i = 0; i < count; i++)
            {
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                    background, _runtimeFrames[i]);
                _gradientRects[i] = new Vector4(bounds.center.x, bounds.center.y,
                    bounds.extents.x, bounds.extents.y);
            }
            _gradientMaterial.SetInt("_CalloutCount", count);
            float weight = Mathf.Clamp01(dimWeight);
            _gradientMaterial.SetFloat("_GradientWidth", gradientWidth * weight);
            _gradientMaterial.SetFloat("_DimWeight", weight);
            _gradientMaterial.SetVectorArray("_CalloutRects", _gradientRects);
        }

        void LogMaterialState(string stage)
        {
            string bg = backgroundMask == null ? "backgroundMask=NULL" :
                $"bg.material={(backgroundMask.material == null ? "NULL" : backgroundMask.material.name)}";
        }

        public override void Close()
        {
            base.Close();
            DevLog.Log(DevId.Hung, "Call Out Close!");
        }
    }
}
