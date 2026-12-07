using UIButton = global::Hung.UI.UIButton;
using UIAnim = global::Hung.UI.UIAnim;
using Hung.UI.Scoping;
using Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hung.DesignPattern;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Hung.Utilities;
using Hung.Utilities.Timer;

namespace Hung.UI
{
    /// <summary>Tutorial popup: plays one tutorial video with a description, closed by "Tap to Close".</summary>
    public class ShowContentPopup : BasePopup
    {
        // Outlives every context: opened from both Home and Gameplay, or drives the transition itself.
        public override UiScope Scope => UiScope.Global;

        [SerializeField]
        VideoPlayer videoPlayer;
        [SerializeField]
        UIButton confirmButton;
        [SerializeField]
        TMP_Text descriptionTxt;
        [SerializeField]
        GameObject videoParent;
        [SerializeField]
        GameObject tabs; // one tab per video; pointless with a single video
        [SerializeField]
        List<RectTransform> layoutElements;
        [SerializeField]
        float minCloseTime = 2f; // Tap to Close stays hidden, and Close() is refused, until this elapses
        STimer cdTimer;
        bool isOpen = false;

        // V2 confirmation-aware close (Tutorial Task 9).
        int _v2CycleId;
        bool _v2ConfirmedCloseEmitted;
        bool _v2Active;
        string _v2PopupId = "tutorial.content_popup";

        /// <summary>
        /// True once this popup is actually on screen — the open animation has finished and the
        /// content is at full scale.
        ///
        /// The tutorial bridge waits on this before applying a PauseWorld freeze. UIScaleAnim and
        /// UIAlphaAnim drive the open with plain DOTween tweens that have no SetUpdate(true), so
        /// they run on SCALED time: freezing before the reveal completes freezes the reveal itself,
        /// and the player sees a frozen game with no popup.
        /// </summary>
        public bool IsFullyShown => isOpen && _v2Shown;

        bool _v2Shown;

        /// <summary>
        /// Raised once the open animation has finished and <see cref="IsFullyShown"/> has turned
        /// true. The tutorial bridge subscribes so it can apply a deferred PauseWorld freeze at
        /// exactly that moment, rather than polling every frame for a one-shot transition.
        /// </summary>
        public event System.Action FullyShown;

        /// <summary>
        /// The confirm button, for AutoTest's fake pointer (Tut_18's lock explainer is the first
        /// content popup an automated case has to dismiss). Returns null until
        /// <c>minCloseTime</c> has elapsed: Open() deactivates the button and a timer re-enables
        /// it, so a case that clicks too early finds nothing and Close() would refuse anyway
        /// (its own `cdTimer.IsStart` guard). Callers must gate on activeInHierarchy, not on
        /// the reference alone.
        /// </summary>
        public RectTransform ConfirmButtonTarget =>
            confirmButton != null && confirmButton.gameObject.activeInHierarchy
                ? confirmButton.transform as RectTransform
                : null;

        /// <summary>V2: open tagged with a semantic popup id for the close-event correlation below.</summary>
        public void OpenV2(string popupId)
        {
            _v2PopupId = string.IsNullOrEmpty(popupId) ? "tutorial.content_popup" : popupId;
            _v2CycleId++;
            _v2ConfirmedCloseEmitted = false;
            _v2Active = true;
            _v2Shown = false;
            Open(null);
        }

        /// <summary>Raised once per open cycle when the user confirms/dismisses the popup; arg = popup id.
        /// Games re-raise it on their own event bus (PvM: TutorialV2PopupClosedEvent).</summary>
        public static event System.Action<string> UserClosed;

        /// <summary>V2: user-confirmed close. Raises <see cref="UserClosed"/> once per open cycle.</summary>
        public void Confirm()
        {
            Close();
        }

        /// <summary>One confirmed-close fact per open cycle. Called from Close so every user dismissal
        /// (Tap to Close, background tap) completes the flow and releases its PauseWorld lease.</summary>
        void EmitConfirmedClose()
        {
            if (!_v2Active) return;
            _v2Active = false;
            if (_v2ConfirmedCloseEmitted) return;
            _v2ConfirmedCloseEmitted = true;
            UserClosed?.Invoke(_v2PopupId);
        }

        /// <summary>V2: dismiss without publishing a confirmed-close fact (interruption/scene unload).</summary>
        public void DismissWithoutConfirmation()
        {
            _v2Active = false;
            Close();
        }

        protected void Awake()
        {
            cdTimer = TimerManager.Ins.PopSTimer();
            confirmButton._OnClick += OnConfirmButtonClick;
        }
        protected override void OnDestroy()
        {
            base.OnDestroy();
            confirmButton._OnClick -= OnConfirmButtonClick;
        }
        public override void Open(object param)
        {
            base.Open(param);
            SetVideoCount(1); // the popup plays one clip per open
            // MUST be unscaled. Tut_opt_3 presents this under TutorialInteractionPolicy.PauseWorld
            // (Time.timeScale = 0), and STimer defaults to scaled Time.deltaTime — so this timer
            // never elapsed, the confirm button never appeared, Close()'s `cdTimer.IsStart` guard
            // never released, and the flow hung forever with the world still frozen.
            cdTimer.IsUnscaleTime = true;
            cdTimer.Start(minCloseTime, () => confirmButton.gameObject.SetActive(true));
            confirmButton.gameObject.SetActive(false);
            isOpen = true;
            DevLog.Log(DevId.System, "OPEN - VIDEO");
        }
        public override void Close()
        {
            if (!isOpen || cdTimer.IsStart) return;
            isOpen = false;
            videoPlayer.Stop();
            base.Close();
            DevLog.Log(DevId.System, "CLOSE - VIDEO");
            EmitConfirmedClose();
        }
        protected override void OnAnimExit(int id, int anim)
        {
            base.OnAnimExit(id, anim);
            switch (anim)
            {
                case (int)UIAnim.ANIM.SHOW:
                    // The reveal finished, so a PauseWorld freeze can now safely stop the world
                    // without stopping this popup's own (scaled-time) open animation.
                    if (!_v2Shown)
                    {
                        _v2Shown = true;
                        FullyShown?.Invoke();
                    }
                    break;
            }
        }
        public Task PrepareVideo(string clipName)
        {
            videoPlayer.url = $"{Application.streamingAssetsPath}/Tutorial/{clipName}";
            return PrepareAndPark();
        }

        /// <summary>Prepares the assigned clip and parks it on its first frame, popup hidden at scale zero.</summary>
        async Task PrepareAndPark()
        {
            videoPlayer.isLooping = true;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = false;
            gameObject.SetActive(true);
            videoParent.SetActive(true);
            RebuildLayouts();
            transform.localScale = Vector3.zero;
            await Task.Yield();
            string prepareError = null;
            VideoPlayer.ErrorEventHandler onError = (_, message) => prepareError = message;
            videoPlayer.errorReceived += onError;
            try
            {
                videoPlayer.Prepare();
                while (!videoPlayer.isPrepared)
                {
                    if (prepareError != null) throw new System.Exception(prepareError);
                    await Task.Yield();
                }
            }
            finally
            {
                videoPlayer.errorReceived -= onError;
            }
            if (videoPlayer.canStep)
                videoPlayer.StepForward();
            await Task.Yield();
            videoPlayer.Pause();
        }
        public IEnumerator ShowVideo(string description = null)
        {
            transform.localScale = Vector3.one;
            descriptionTxt.text = description;
            RebuildLayouts();

            while (!videoPlayer.isPrepared)
                yield return null;
            DevLog.Log(DevId.System, $"Play Videos - {videoPlayer.clip} - {videoPlayer.url}");
            videoPlayer.SetDirectAudioMute(0, true);
            videoPlayer.isLooping = true;
            videoPlayer.Play();
        }

        public void SetDescription(string description)
        {
            descriptionTxt.text = description;
        }

        /// <summary>Tabs switch between videos, so they only show when there is more than one.</summary>
        public void SetVideoCount(int count)
        {
            if (tabs != null) tabs.SetActive(count > 1);
        }

        /// <summary>
        /// V2 video entry point for Tut_opt_3 (relocate explainer). Sequences the two halves that
        /// already existed but were never wired to the tutorial bridge: PrepareVideo resolves the
        /// clip and parks on its first frame, ShowVideo starts playback.
        ///
        /// Degrades to the plain content popup when the clip is missing, empty or unresolvable —
        /// the video is a placeholder until the real relocate clip is authored, so a missing file
        /// must never stall the flow or leave an invisible popup. It warns rather than throwing,
        /// and the player can still read the text and confirm, which is what completes the flow.
        ///
        /// Note PrepareVideo leaves localScale at ZERO and ShowVideo is what restores it — calling
        /// prepare without show yields an open-but-invisible popup, which is exactly the kind of
        /// silent failure this flow must not have.
        /// </summary>
        public async void PlayTutorialVideo(string clipName, string description, string popupId)
        {
            OpenV2(popupId);
            if (!string.IsNullOrEmpty(description)) SetDescription(description);

            if (string.IsNullOrEmpty(clipName))
            {
                ShowTextOnlyFallback();
                return;
            }

            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "Tutorial", clipName);
#if UNITY_ANDROID && !UNITY_EDITOR
            // streamingAssetsPath is a jar: URL inside the APK on Android; File.Exists is always false there.
            // VideoPlayer reads it fine, and a failed prepare is caught below.
            bool exists = true;
#else
            bool exists = System.IO.File.Exists(path);
#endif

            if (!exists)
            {
                ShowTextOnlyFallback();
                return;
            }

            try
            {
                // PrepareVideo awaits Task.Yield() until isPrepared. Those continuations ride the
                // player loop rather than scaled time, so this still completes while Tut_opt_3
                // holds a PauseWorld lease (timeScale == 0) — verified in play, not assumed.
                await PrepareVideo(clipName);
                if (this == null || !isOpen) return; // torn down mid-await
                StartCoroutine(ShowVideo(description));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ShowContentPopup] Clip '{clipName}' failed to prepare, showing text only: {e.Message}");
                ShowTextOnlyFallback();
            }
        }

        /// <summary>
        /// Text-only presentation for a missing/failed video: the popup must still be VISIBLE and
        /// confirmable, because the flow completes on the player's confirm, not on playback.
        /// </summary>
        void ShowTextOnlyFallback()
        {
            transform.localScale = Vector3.one; // PrepareVideo may have zeroed it
            videoParent.SetActive(false);
            RebuildLayouts();
        }

        void RebuildLayouts()
        {
            for (int i = 0; i < layoutElements.Count; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(layoutElements[i]);
            }
        }
        private void OnConfirmButtonClick(int obj)
        {
            Close();
        }
    }
}
