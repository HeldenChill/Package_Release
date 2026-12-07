using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

namespace Hung.Tutorial.Presentation.UGUI
{
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        [SerializeField] CanvasGroup root;
        [SerializeField] RectTransform hand;
        [SerializeField] RectTransform highlight;
        [SerializeField] TMP_Text body;
        [SerializeField] RawImage videoSurface;
        [SerializeField] VideoPlayer videoPlayer;

        public void ShowText(string text)
        {
            SetRootVisible(true);
            if (body != null) body.text = text;
        }

        public void ShowHand(RectTransform target)
        {
            SetRootVisible(true);
            if (hand == null) return;
            hand.gameObject.SetActive(true);
            if (target != null) hand.position = target.position;
        }

        public void ShowHighlight(RectTransform target)
        {
            SetRootVisible(true);
            if (highlight == null) return;
            highlight.gameObject.SetActive(true);
            if (target != null)
            {
                highlight.position = target.position;
                highlight.sizeDelta = target.rect.size;
            }
        }

        public void ShowCallout(RectTransform target, string text)
        {
            ShowHighlight(target);
            ShowText(text);
        }

        public void ShowVideo(string clipUrl)
        {
            SetRootVisible(true);
            if (videoPlayer == null || videoSurface == null) return;
            videoSurface.gameObject.SetActive(true);
            videoPlayer.url = clipUrl;
            videoPlayer.Play();
        }

        public void Hide()
        {
            if (hand != null) hand.gameObject.SetActive(false);
            if (highlight != null) highlight.gameObject.SetActive(false);
            if (videoSurface != null) videoSurface.gameObject.SetActive(false);
            if (videoPlayer != null && videoPlayer.isPlaying) videoPlayer.Stop();
            SetRootVisible(false);
        }

        void SetRootVisible(bool visible)
        {
            if (root == null) return;
            root.alpha = visible ? 1f : 0f;
            root.blocksRaycasts = visible;
            root.interactable = visible;
        }
    }
}
