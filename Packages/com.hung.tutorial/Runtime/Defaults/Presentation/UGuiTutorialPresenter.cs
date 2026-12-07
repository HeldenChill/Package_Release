using System;
using System.Collections.Generic;
using Hung.Tutorial.Core;
using UnityEngine;

namespace Hung.Tutorial.Presentation.UGUI
{
    public sealed class UGuiTutorialPresenter : ITutorialPresenter
    {
        readonly TutorialOverlayView _view;
        readonly ITutorialAnalytics _analytics;

        public UGuiTutorialPresenter(TutorialOverlayView view, ITutorialAnalytics analytics = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _analytics = analytics;
        }

        public IDisposable Present(string presentationKey, object target, IReadOnlyDictionary<string, string> args)
        {
            args ??= new Dictionary<string, string>();
            string text = args.TryGetValue("text", out string t) ? t : string.Empty;
            RectTransform rect = target as RectTransform;

            switch (presentationKey)
            {
                case "text":
                    _view.ShowText(text);
                    break;
                case "hand.point":
                case "hand.drag":
                    _view.ShowHand(rect);
                    break;
                case "highlight":
                    _view.ShowHighlight(rect);
                    break;
                case "callout":
                    _view.ShowCallout(rect, text);
                    break;
                case "video":
                    string url = args.TryGetValue("url", out string u) ? u : string.Empty;
                    _view.ShowVideo(url);
                    break;
                default:
                    _analytics?.Record("tutorial.presenter.unknown_key", string.Empty, string.Empty, presentationKey);
                    _view.Hide();
                    return new HideToken(_view, alreadyHidden: true);
            }

            return new HideToken(_view, alreadyHidden: false);
        }

        sealed class HideToken : IDisposable
        {
            TutorialOverlayView _view;
            bool _alreadyHidden;

            public HideToken(TutorialOverlayView view, bool alreadyHidden)
            {
                _view = view;
                _alreadyHidden = alreadyHidden;
            }

            public void Dispose()
            {
                if (_view == null) return;
                if (!_alreadyHidden) _view.Hide();
                _view = null;
            }
        }
    }
}
