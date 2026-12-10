using UICanvas = global::Hung.UI.UICanvas;
using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using Hung.UI;
using UnityEngine;

namespace Hung.Tutorial.Kit
{
    public interface ITutorialWorldDisplay
    {
        void ShowRectangle(TutorialWorldHighlightTarget target);
        void ShowPlacementGuide(TutorialWorldPlacementGuideTarget target);
        void Hide();
    }

    /// <summary>World display that shows nothing; the default when a game has no world overlays.</summary>
    public sealed class NullTutorialWorldDisplay : ITutorialWorldDisplay
    {
        public static readonly NullTutorialWorldDisplay Instance = new NullTutorialWorldDisplay();
        public void ShowRectangle(TutorialWorldHighlightTarget target) { }
        public void ShowPlacementGuide(TutorialWorldPlacementGuideTarget target) { }
        public void Hide() { }
    }

    // Bridges Tutorial Core's ITutorialPresenter/IInteractionController to the three shared V2
    // presentation views (TutorialActionsCanvas hand, CallOutCanvas highlight, ShowContentPopup)
    // via the game IUIAcquisitionService, and to input restriction via the callout's raycast mask
    // plus Time.timeScale for PauseWorld. Owns no scene objects directly — UIManager keeps
    // owning the instantiated canvases; this only Hide()s/DismissWithoutConfirmation()s them.
    // Read-only snapshot of what is actually active in the bridge right now — as opposed to
    // TutorialRuntimeObservation's authored-on-the-node view, which can diverge (e.g. a node
    // authors Guide but the presenter never resolved a target, so nothing is effectively shown).
    public readonly struct TutorialUiObservation
    {
        public string PresentationKey { get; }
        public TutorialInteractionPolicy? EffectivePolicy { get; }
        public int EffectiveTargetCount { get; }
        public bool IsWorldPaused { get; }

        public TutorialUiObservation(string presentationKey, TutorialInteractionPolicy? effectivePolicy, int effectiveTargetCount, bool isWorldPaused)
        {
            PresentationKey = presentationKey ?? string.Empty;
            EffectivePolicy = effectivePolicy;
            EffectiveTargetCount = effectiveTargetCount;
            IsWorldPaused = isWorldPaused;
        }

        public static readonly TutorialUiObservation Empty = new TutorialUiObservation(string.Empty, null, 0, false);
    }

    public class TutorialUiBridge : ITutorialPresenter, IInteractionController, IDisposable
    {
        readonly ITutorialWorldDisplay _worldDisplay;
        readonly Func<float> _realtimeProvider;
        TutorialActionsCanvas _hand;
        CallOutCanvas _callout;
        ShowContentPopup _content;
        readonly CanvasRequestState _handRequest = new CanvasRequestState();
        readonly CanvasRequestState _calloutRequest = new CanvasRequestState();
        readonly CanvasRequestState _contentRequest = new CanvasRequestState();
        bool _disposed;

        const int MaxCanvasLoadAttempts = 3;
        const float CanvasLoadRetryDelaySeconds = 0.5f;
        public const string DefaultHandCanvasAddress = "UI/Hung.UI.TutorialActionsCanvas.prefab";
        public const string DefaultCalloutCanvasAddress = "UI/Hung.UI.CallOutCanvas.prefab";
        public const string DefaultContentCanvasAddress = "UI/Hung.UI.ShowContentPopup.prefab";
        readonly IUIAcquisitionService _canvasSource;
        readonly string HandCanvasAddress;
        readonly string CalloutCanvasAddress;
        readonly string ContentCanvasAddress;

        sealed class CanvasRequestState
        {
            public bool Requested;
            public int Attempts;
            public float NextAttemptAt;
            public string TerminalDiagnostic;
        }

        int _nextPresentationId = 1;
        int _visiblePresentationId;
        string _visiblePresentationKey = string.Empty;
        TutorialInteractionPolicy? _effectivePolicy;
        int _effectiveTargetCount;

        public TutorialUiObservation CaptureObservation() =>
            new TutorialUiObservation(_visiblePresentationKey, _effectivePolicy, _effectiveTargetCount, _pausedTimeScaleCaptured);

        sealed class InteractionLease
        {
            public int Id;
            public TutorialInteractionPolicy Policy;
            public IReadOnlyList<RectTransform> Targets;
            public bool Disposed;
        }

        readonly List<InteractionLease> _interactionLeases = new List<InteractionLease>();
        int _nextInteractionId = 1;
        bool _pausedTimeScaleCaptured;
        float _capturedTimeScale = 1f;

        /// <summary>
        /// Gates the PauseWorld freeze on the presentation being visible. Null means "pause
        /// immediately" (every existing PauseWorld caller keeps its old behaviour); a non-null gate
        /// returning false defers the freeze until it turns true. Set while a content/video popup
        /// is opening, because its open animation runs on scaled time and would be frozen by the
        /// very pause it is supposed to precede.
        /// </summary>
        System.Func<bool> _pauseGate;

        /// <summary>Where canvases come from; <see cref="ResourcesTutorialCanvasSource.Instance"/> when the
        /// constructor got null (the package ships its canvases under Resources/UI).</summary>
        public IUIAcquisitionService CanvasSource => _canvasSource;

        /// <param name="canvasSource">Null uses <see cref="ResourcesTutorialCanvasSource.Instance"/>.</param>
        public TutorialUiBridge(
            IUIAcquisitionService canvasSource = null,
            ITutorialWorldDisplay worldDisplay = null,
            Func<float> realtimeProvider = null,
            string handCanvasAddress = null,
            string calloutCanvasAddress = null,
            string contentCanvasAddress = null)
        {
            _canvasSource = canvasSource ?? ResourcesTutorialCanvasSource.Instance;
            _worldDisplay = worldDisplay ?? NullTutorialWorldDisplay.Instance;
            HandCanvasAddress = handCanvasAddress ?? DefaultHandCanvasAddress;
            CalloutCanvasAddress = calloutCanvasAddress ?? DefaultCalloutCanvasAddress;
            ContentCanvasAddress = contentCanvasAddress ?? DefaultContentCanvasAddress;
            _realtimeProvider = realtimeProvider ?? (() => Time.realtimeSinceStartup);
        }

        public IDisposable Present(string presentationKey, object target, IReadOnlyDictionary<string, string> args)
        {
            DropDestroyedViews();
            _visiblePresentationKey = presentationKey ?? string.Empty;
            switch (presentationKey)
            {
                case TutorialPresentationKeys.TargetRequired:
                    EnsureHandRequested();
                    EnsureCalloutRequested();
                    ThrowIfTerminal(_handRequest);
                    ThrowIfTerminal(_calloutRequest);
                    if (_hand == null || _callout == null) return null;
                    return ShowPointPresentation(target, withCallout: true,
                        offset: ReadVector2(args, "offset.x", "offset.y"),
                        padding: ReadVector2(args, "padding.x", "padding.y"), args: args);

                // Guide = point the hand, no framing highlight. Used mid-gesture (Tut_1.drop_guide),
                // where a callout would re-open the frame the drag just dismissed.
                case TutorialPresentationKeys.TargetGuide:
                    EnsureHandRequested();
                    ThrowIfTerminal(_handRequest);
                    if (_hand == null) return null;
                    return ShowPointPresentation(target, withCallout: false,
                        offset: ReadVector2(args, "offset.x", "offset.y"),
                        padding: ReadVector2(args, "padding.x", "padding.y"), args: args);

                case TutorialPresentationKeys.HandDrag:
                    EnsureHandRequested();
                    EnsureCalloutRequested();
                    ThrowIfTerminal(_handRequest);
                    ThrowIfTerminal(_calloutRequest);
                    if (_hand == null || _callout == null) return null;
                    return ShowDragPresentation(target, args);

                case TutorialPresentationKeys.WorldRectangle:
                    return ShowWorldRectanglePresentation(target);

                case TutorialPresentationKeys.SoftLock:
                    EnsureHandRequested();
                    ThrowIfTerminal(_handRequest);
                    if (_hand == null) return null;
                    return ShowSoftLockPresentation(target, ReadVector2(args, "padding.x", "padding.y"));

                case TutorialPresentationKeys.WorldPlacementGuide:
                    return ShowWorldPlacementGuidePresentation(target);

                case TutorialPresentationKeys.ContentPopup:
                case TutorialPresentationKeys.VideoPopup:
                    EnsureContentRequested();
                    ThrowIfTerminal(_contentRequest);
                    if (_content == null) return null;
                    return ShowContentPresentation(presentationKey, args);

                default:
                    throw new InvalidOperationException($"TutorialUiBridge: unknown presentation key '{presentationKey}'");
            }
        }

        // Soft callout: lock brackets around one UI target. Takes no interaction lease, so author the
        // node with the Guide policy (or none) and the player stays free to ignore it.
        IDisposable ShowSoftLockPresentation(object target, Vector2 padding)
        {
            if (target is not RectTransform rect || rect == null)
                return null;
            _hand.ShowSoftLock(rect, padding);
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: false, hidesCallout: false,
                hidesContent: false, hidesSoftLock: true);
        }

        IDisposable ShowWorldRectanglePresentation(object target)
        {
            if (target is not TutorialWorldHighlightTarget worldTarget)
                return null;
            _worldDisplay.ShowRectangle(worldTarget);
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: false, hidesCallout: false,
                hidesContent: false, hidesWorld: true);
        }

        IDisposable ShowWorldPlacementGuidePresentation(object target)
        {
            if (target is not TutorialWorldPlacementGuideTarget guideTarget
                || guideTarget.Source == null
                || guideTarget.Highlight == null)
                return null;
            _worldDisplay.ShowPlacementGuide(guideTarget);
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: false, hidesCallout: false,
                hidesContent: false, hidesWorld: true);
        }

        // Optional per-node tuning, authored as node arguments so each flow carries its own values
        // and no code change is needed to nudge one callout:
        //   offset.x / offset.y    move the highlight in UI units (world objects report their
        //                          ORIGIN, which is rarely the visual centre of a Gate or terrain
        //                          block, so this is what re-centres it)
        //   padding.x / padding.y  grow (or shrink, if negative) the frame around the target
        // Absent or unparsable arguments mean zero, i.e. exactly the previous behaviour.
        static Vector2 ReadVector2(IReadOnlyDictionary<string, string> args, string xKey, string yKey)
        {
            if (args == null) return Vector2.zero;
            float x = 0f, y = 0f;
            if (args.TryGetValue(xKey, out string rawX))
                float.TryParse(rawX, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out x);
            if (args.TryGetValue(yKey, out string rawY))
                float.TryParse(rawY, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out y);
            return new Vector2(x, y);
        }

        static List<TutorialCalloutSettings> ReadCalloutSettings(
            IReadOnlyDictionary<string, string> args, int count)
        {
            var settings = new List<TutorialCalloutSettings>(count);
            for (int i = 0; i < count; i++)
            {
                string prefix = $"callout.{i}.";
                settings.Add(new TutorialCalloutSettings(
                    ReadVector2(args, prefix + "offset.x", prefix + "offset.y"),
                    ReadVector2(args, prefix + "padding.x", prefix + "padding.y")));
            }
            return settings;
        }

        IDisposable ShowPointPresentation(object target, bool withCallout,
            Vector2 offset = default, Vector2 padding = default,
            IReadOnlyDictionary<string, string> args = null)
        {
            bool isGroup = target is TutorialPresentationTargetGroup;
            if (!TryGetRectTargets(target, out RectTransform rect, out List<RectTransform> rectTargets))
            {
                // "Created but invisible" vs "never created" is the split the playbook demands be
                // resolved before investigating any presentation bug. A null rect is the latter.
                return null;
            }

            // Applied to the anchor itself so the hand AND the callout frame both move, and so a
            // world-following anchor keeps the offset every frame it re-projects.
            if (offset != Vector2.zero)
                TutorialWorldTargetAnchor.SetProjectionOffset(rect, offset);

            if (withCallout)
            {
                bool shown = isGroup
                    ? _callout.ShowTargets(rectTargets, ReadCalloutSettings(args, rectTargets.Count))
                    : _callout.ShowTargets(rectTargets, padding);
                if (!shown) return null;
            }
            Vector2 handOffset = isGroup
                ? ReadVector2(args, "hand.0.offset.x", "hand.0.offset.y")
                : Vector2.zero;
            _hand.ShowPoint(rect, handOffset);
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: true, hidesCallout: withCallout, hidesContent: false);
        }

        static bool TryGetRectTargets(object target, out RectTransform primary, out List<RectTransform> all)
        {
            all = new List<RectTransform>();
            if (target is TutorialPresentationTargetGroup group)
            {
                foreach (object item in group.Targets)
                {
                    if (item is not RectTransform rect || rect == null)
                    {
                        primary = null;
                        all.Clear();
                        return false;
                    }
                    all.Add(rect);
                }
            }
            else if (target is RectTransform rect && rect != null)
            {
                all.Add(rect);
            }
            else
            {
                primary = null;
                return false;
            }

            primary = all.Count > 0 ? all[0] : null;
            return primary != null;
        }

        IDisposable ShowDragPresentation(object target, IReadOnlyDictionary<string, string> args)
        {
            IReadOnlyList<object> calloutTargets = null;
            if (target is TutorialPresentationTargetGroup group)
            {
                target = group.Primary;
                calloutTargets = group.Targets;
            }

            if (target is not TutorialDragPresentationTarget dragTarget
                || dragTarget.Start == null
                || dragTarget.End == null
                || dragTarget.HighlightFrame == null)
                return null;

            var calloutRects = new List<RectTransform>();
            if (calloutTargets != null)
            {
                foreach (object item in calloutTargets)
                {
                    if (item is not RectTransform rect || rect == null) return null;
                    calloutRects.Add(rect);
                }
            }
            else
            {
                calloutRects.Add(dragTarget.HighlightFrame);
            }

            // "callout=false" (Tut_21/Tut_22): hand + world rectangle only, no frame (owner: no callout).
            bool withCallout = !(args != null && args.TryGetValue("callout", out string calloutArg)
                && string.Equals(calloutArg, "false", StringComparison.OrdinalIgnoreCase));

            // Authored callout targets may frame both drag ends. Legacy singular data keeps framing
            // HighlightFrame only. Lease teardown still clears every pooled frame together.
            if (withCallout)
            {
                bool shown = calloutTargets != null
                    ? _callout.ShowTargets(calloutRects, ReadCalloutSettings(args, calloutRects.Count))
                    : _callout.ShowTargets(calloutRects);
                if (!shown) return null;
            }
            if (dragTarget.WorldHighlight != null)
                _worldDisplay.ShowRectangle(dragTarget.WorldHighlight);
            _hand.ShowDrag(
                dragTarget.Start,
                dragTarget.End,
                ReadVector2(args, "hand.0.offset.x", "hand.0.offset.y"),
                ReadVector2(args, "hand.1.offset.x", "hand.1.offset.y"),
                dragTarget.GhostSprite);
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: true, hidesCallout: withCallout,
                hidesContent: false, hidesWorld: dragTarget.WorldHighlight != null);
        }

        IDisposable ShowContentPresentation(string presentationKey, IReadOnlyDictionary<string, string> args)
        {
            args ??= new Dictionary<string, string>();
            args.TryGetValue("popupId", out string popupId);
            args.TryGetValue("content", out string content);

            // video.popup was a registered key whose handler was byte-identical to content.popup:
            // presentationKey came in and was never read, so authoring a video node silently got a
            // text popup. Reading it here is what makes the two keys actually differ.
            if (presentationKey == TutorialPresentationKeys.VideoPopup)
            {
                args.TryGetValue("video", out string clipName);

                // Hold the world running until the popup is genuinely on screen: its open animation
                // is a scaled-time DOTween tween, so pausing first would freeze the reveal itself.
                // ShowContentPopup.IsFullyShown flips true once that animation has finished, and
                // FullyShown fires at that moment so the freeze lands without any per-frame polling.
                ShowContentPopup contentView = _content;
                _pauseGate = () => contentView != null && contentView.IsFullyShown;
                contentView.FullyShown -= OnContentFullyShown;
                contentView.FullyShown += OnContentFullyShown;

                // Missing/unresolvable clips degrade to text inside PlayTutorialVideo — the clip is
                // a placeholder until the real one is authored and must never stall the flow.
                _content.PlayTutorialVideo(clipName, content, popupId);
            }
            else
            {
                _content.OpenV2(popupId);
                if (!string.IsNullOrEmpty(content)) _content.SetDescription(content);
            }
            int id = _nextPresentationId++;
            _visiblePresentationId = id;
            return new PresentationLease(this, id, hidesHand: false, hidesCallout: false, hidesContent: true);
        }

        // Unity's fake-null: a destroyed component satisfies `== null` but still THROWS
        // MissingReferenceException through `?.` (which is a plain C# null check that ignores
        // Unity's operator overload). UIManager.DestroyAllUI destroys these shared canvases on
        // scene teardown while this bridge keeps its cached references, so every `_callout?.X`
        // in Recompute/leases was a live crash. Normalising to real null here makes the
        // existing `== null` guards re-request the canvas instead of touching a dead one.
        void DropDestroyedViews()
        {
            if (_hand == null) _hand = null;
            if (_callout == null) _callout = null;
            if (_content == null) _content = null;
        }

        void EnsureHandRequested()
        {
            DropDestroyedViews();
            if (_hand != null) return;
            RequestCanvas<TutorialActionsCanvas>(HandCanvasAddress, _handRequest, view =>
            {
                if (_disposed) { view.Hide(); return; }
                _hand = view;
            });
        }

        void EnsureCalloutRequested()
        {
            DropDestroyedViews();
            if (_callout != null) return;
            RequestCanvas<CallOutCanvas>(CalloutCanvasAddress, _calloutRequest, view =>
            {
                if (_disposed) { view.HideV2(); return; }
                _callout = view;
            });
        }

        void EnsureContentRequested()
        {
            DropDestroyedViews();
            if (_content != null) return;
            RequestCanvas<ShowContentPopup>(ContentCanvasAddress, _contentRequest, view =>
            {
                if (_disposed) { view.DismissWithoutConfirmation(); return; }
                _content = view;
            });
        }

        async void RequestCanvas<T>(string address, CanvasRequestState state, Action<T> onSuccess)
            where T : UICanvas
        {
            if (state.Requested || state.TerminalDiagnostic != null ||
                _realtimeProvider() < state.NextAttemptAt)
                return;

            state.Requested = true;
            state.Attempts++;
            global::Hung.UI.UIAcquireResult<T> result;
            try
            {
                result = await _canvasSource.AcquireAsync<T>(address);
            }
            catch (Exception exception)
            {
                result = global::Hung.UI.UIAcquireResult<T>.Failed(
                    address, global::Hung.UI.UIAcquireFailure.LoadFailed, exception.Message);
            }
            finally
            {
                state.Requested = false;
            }

            if (result.Succeeded)
            {
                state.Attempts = 0;
                state.NextAttemptAt = 0f;
                state.TerminalDiagnostic = null;
                onSuccess(result.Canvas);
                return;
            }

            string diagnostic = string.IsNullOrEmpty(result.Diagnostic)
                ? result.Failure.ToString()
                : $"{result.Failure}: {result.Diagnostic}";
            if (state.Attempts >= MaxCanvasLoadAttempts)
            {
                state.TerminalDiagnostic =
                    $"Tutorial UI canvas '{address}' failed after {state.Attempts} attempts: {diagnostic}";
                return;
            }

            state.NextAttemptAt = _realtimeProvider() + CanvasLoadRetryDelaySeconds;
        }

        static void ThrowIfTerminal(CanvasRequestState state)
        {
            if (!string.IsNullOrEmpty(state.TerminalDiagnostic))
                throw new InvalidOperationException(state.TerminalDiagnostic);
        }

        sealed class PresentationLease : IDisposable
        {
            readonly TutorialUiBridge _bridge;
            readonly int _id;
            readonly bool _hidesHand, _hidesCallout, _hidesContent;
            bool _disposed;

            readonly bool _hidesWorld;
            readonly bool _hidesSoftLock;

            public PresentationLease(TutorialUiBridge bridge, int id, bool hidesHand, bool hidesCallout, bool hidesContent, bool hidesWorld = false, bool hidesSoftLock = false)
            {
                _hidesSoftLock = hidesSoftLock;
                _bridge = bridge;
                _id = id;
                _hidesHand = hidesHand;
                _hidesCallout = hidesCallout;
                _hidesContent = hidesContent;
                _hidesWorld = hidesWorld;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                if (_bridge._visiblePresentationId != _id) return; // superseded by a newer lease; no-op
                _bridge.DropDestroyedViews();
                if (_hidesHand) _bridge._hand?.Hide();
                if (_hidesCallout) _bridge._callout?.HideV2();
                if (_hidesContent) _bridge._content?.DismissWithoutConfirmation();
                if (_hidesWorld) _bridge._worldDisplay.Hide();
                if (_hidesSoftLock) _bridge._hand?.HideSoftLock();
                _bridge._visiblePresentationKey = string.Empty;
            }
        }

        public IDisposable Acquire(TutorialInteractionPolicy policy, IReadOnlyList<object> targets)
        {
            List<RectTransform> rectTargets = new List<RectTransform>();
            if (targets != null)
            {
                foreach (object t in targets)
                {
                    if (t == null) continue;
                    if (t is RectTransform rt) rectTargets.Add(rt);
                    else if (t is TutorialDragPresentationTarget dragTarget)
                        rectTargets.AddRange(dragTarget.AllowedTargets);
                    else if (t is TutorialWorldHighlightTarget
                             && policy == TutorialInteractionPolicy.Guide) { }
                    else if (t is TutorialWorldPlacementGuideTarget
                             && policy == TutorialInteractionPolicy.Guide) { }
                    else throw new InvalidOperationException(
                        $"TutorialUiBridge: interaction target must be a RectTransform, got {t.GetType()}");
                }
            }

            var lease = new InteractionLease { Id = _nextInteractionId++, Policy = policy, Targets = rectTargets };
            _interactionLeases.Add(lease);
            Recompute();
            return new InteractionToken(this, lease);
        }

        sealed class InteractionToken : IDisposable
        {
            readonly TutorialUiBridge _bridge;
            readonly InteractionLease _lease;
            bool _disposed;

            public InteractionToken(TutorialUiBridge bridge, InteractionLease lease)
            {
                _bridge = bridge;
                _lease = lease;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _lease.Disposed = true;
                _bridge.Recompute();
            }
        }

        /// <summary>
        /// The deferred-pause trigger: the content popup finished animating in, so re-run Recompute
        /// and let the PauseWorld lease (which has been held but not applied) freeze the world now.
        /// </summary>
        void OnContentFullyShown()
        {
            Recompute();
        }

        void Recompute()
        {
            DropDestroyedViews();
            InteractionLease effective = null;
            for (int i = _interactionLeases.Count - 1; i >= 0; i--)
            {
                if (!_interactionLeases[i].Disposed) { effective = _interactionLeases[i]; break; }
            }

            bool anyPauseWorldActive = false;
            foreach (var lease in _interactionLeases)
            {
                if (!lease.Disposed && lease.Policy == TutorialInteractionPolicy.PauseWorld)
                    anyPauseWorldActive = true;
            }

            // Defer the freeze until the presentation is actually ON SCREEN. A PauseWorld lease is
            // acquired the moment the node is entered, but the popup that lease belongs to still
            // has to open. UIAnim tweens are unscaled since com.hung.ui 0.8.0, so freezing first no
            // longer stalls the reveal; the gate is kept as a presentation-order choice (popup is
            // fully on screen before the world stops), and as protection for any scaled tween
            // inside the popup content (video, STimer).
            bool pauseReady = anyPauseWorldActive && (_pauseGate == null || _pauseGate());

            if (pauseReady && !_pausedTimeScaleCaptured)
            {
                _capturedTimeScale = Time.timeScale;
                _pausedTimeScaleCaptured = true;
                Time.timeScale = 0f;
            }
            else if (!anyPauseWorldActive && _pausedTimeScaleCaptured)
            {
                Time.timeScale = _capturedTimeScale;
                _pausedTimeScaleCaptured = false;
            }

            if (!anyPauseWorldActive && _pauseGate != null)
            {
                // Drop the gate with the lease that needed it. Leaving it set would make the NEXT
                // PauseWorld presentation wait on a popup that is no longer opening.
                _pauseGate = null;
                if (_content != null) _content.FullyShown -= OnContentFullyShown;
            }

            if (effective == null)
            {
                _callout?.SetInteraction(false, Array.Empty<RectTransform>());
                _effectivePolicy = null;
                _effectiveTargetCount = 0;
                return;
            }

            _effectivePolicy = effective.Policy;
            _effectiveTargetCount = effective.Targets?.Count ?? 0;

            switch (effective.Policy)
            {
                case TutorialInteractionPolicy.Guide:
                    _callout?.SetInteraction(false, Array.Empty<RectTransform>());
                    break;
                case TutorialInteractionPolicy.RestrictTargets:
                    _callout?.SetInteraction(true, effective.Targets);
                    break;
                case TutorialInteractionPolicy.BlockAllInput:
                case TutorialInteractionPolicy.PauseWorld:
                    _callout?.SetInteraction(true, Array.Empty<RectTransform>());
                    break;
                case TutorialInteractionPolicy.Observe:
                    _callout?.SetInteraction(false, Array.Empty<RectTransform>());
                    break;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            for (int i = 0; i < _interactionLeases.Count; i++) _interactionLeases[i].Disposed = true;
            if (_pausedTimeScaleCaptured)
            {
                Time.timeScale = _capturedTimeScale;
                _pausedTimeScaleCaptured = false;
            }
            // Drop the deferred-pause subscription: the popup outlives this bridge, so a retained
            // handler would call back into a torn-down instance on the next open.
            _pauseGate = null;
            DropDestroyedViews();
            if (_content != null) _content.FullyShown -= OnContentFullyShown;
            _effectivePolicy = null;
            _effectiveTargetCount = 0;
            _visiblePresentationKey = string.Empty;

            DropDestroyedViews();
            _hand?.HideSoftLock();
            _hand?.Hide();
            _callout?.HideV2();
            _content?.DismissWithoutConfirmation();
            _worldDisplay.Hide();
        }
    }
}
