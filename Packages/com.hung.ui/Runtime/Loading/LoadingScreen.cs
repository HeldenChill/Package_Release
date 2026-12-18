using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>
    /// A canvas that covers the screen, runs work behind the cover, then reveals the result.
    /// The <see cref="UITransition"/> next to it is the look: intro covers, outro reveals.
    /// Make one empty subclass per prefab, because canvases are registered by type. Only one
    /// loading screen runs at a time; taps and the back key are blocked until it has gone.
    /// </summary>
    public abstract class LoadingScreen : UICanvas
    {
        // A long frame (heavy load, app in background) counts as one step of at most this much.
        private const float MaxStep = .1f;

        private static LoadingScreen active;

        [Tooltip("Shortest time between full cover and reveal, in unscaled seconds.")]
        [SerializeField] private float minHold = .5f;
        [Tooltip("Work that takes longer than this is dropped and the screen reveals anyway.")]
        [SerializeField] private float timeout = 15f;
        [SerializeField] private int sortingOrder = 31000;

        private UITransition look;
        private bool transitionDone;

        /// <summary>True while any loading screen is covering, loading or leaving.</summary>
        public static bool AnyBusy => active != null;
        public bool IsBusy => ReferenceEquals(active, this);

        /// <summary>0 to 1. Only for showing; the reveal waits for the work, not for this value.</summary>
        public float Progress { get; private set; }

        /// <summary>The screen is fully covered; the work starts after the next frame.</summary>
        public event Action Covered;
        /// <summary>The work is done and the cover starts to leave.</summary>
        public event Action Revealing;
        /// <summary>The cover has gone, or was cut short.</summary>
        public event Action Finished;

        internal static void ResetSession() => active = null;

        // Driven by Run, which needs to know when the intro has ended.
        protected override UITransition EnsureTransition() => null;

        protected override bool CanClose() => !IsBusy;

        public override void Hide()
        {
            if (!IsBusy) base.Hide();
        }

        public void SetProgress(float value) => Progress = Mathf.Clamp01(Mathf.Max(Progress, value));

        /// <summary>
        /// Covers, runs <paramref name="work"/>, then calls <paramref name="onReveal"/> as the cover starts
        /// to leave. Returns false, and runs nothing, when a loading screen is already busy.
        /// </summary>
        public bool Run(IEnumerator work, Action onReveal = null)
        {
            if (AnyBusy) return false;
            active = this;
            Progress = 0f;
            Open();
            Setup();
            if (!isActiveAndEnabled)
            {
                Debug.LogError($"[{GetType().Name}] cannot run under an inactive parent.");
                active = null;
                return false;
            }
            StartCoroutine(Sequence(work, onReveal));
            return true;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            // Unity ignores overrideSorting on an inactive object, so it is set here.
            if (Canvas == null) gameObject.AddComponent<Canvas>();
            Canvas.overrideSorting = true;
            Canvas.sortingOrder = sortingOrder;
            if (!TryGetComponent<GraphicRaycaster>(out _)) gameObject.AddComponent<GraphicRaycaster>();
            if (!TryGetComponent<Graphic>(out _))
            {
                var blocker = gameObject.AddComponent<Image>();
                blocker.color = Color.clear;
                blocker.canvasRenderer.cullTransparentMesh = true;
            }
        }

        private IEnumerator Sequence(IEnumerator work, Action onReveal)
        {
            if (look == null) look = GetComponent<UITransition>();

            yield return Play(intro: true);
            Raise(Covered);
            yield return null;   // the covered frame reaches the display before the work can stall

            float held = 0f;
            var step = new LoadingWork(work, timeout);
            while (step.MoveNext(Step))
            {
                held += Step;
                yield return step.Current;
            }
            if (step.Error != null) Debug.LogException(step.Error);
            if (step.TimedOut) Debug.LogError($"[{GetType().Name}] work was dropped after {timeout} s.");
            while (held < minHold)
            {
                yield return null;
                held += Step;
            }

            SetProgress(1f);
            Raise(Revealing);
            Raise(onReveal);
            yield return Play(intro: false);
            End();
            Close();
        }

        private static float Step => Mathf.Min(Time.unscaledDeltaTime, MaxStep);

        private IEnumerator Play(bool intro)
        {
            if (look == null) yield break;
            transitionDone = false;
            if (intro) look.PlayIntro(MarkDone);
            else look.PlayOutro(MarkDone);
            while (!transitionDone) yield return null;
        }

        private void MarkDone() => transitionDone = true;

        private void End()
        {
            if (!IsBusy) return;
            active = null;
            Raise(Finished);
        }

        // Switched off or destroyed halfway: the coroutine is dead, so nothing may stay locked.
        protected virtual void OnDisable()
        {
            if (!IsBusy) return;
            if (look != null) look.Interrupt();
            End();
        }

        // A broken listener must not leave the cover on screen.
        private static void Raise(Action listeners)
        {
            if (listeners == null) return;
            try { listeners(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
