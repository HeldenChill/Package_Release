using UISCanvas = global::Hung.UI.UISCanvas;
using Hung.UI.Scoping;
using Utilities;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    public class TutorialActionsCanvas : UISCanvas
    {
        // Outlives every context: opened from both Home and Gameplay, or drives the transition itself.
        public override UiScope Scope => UiScope.Global;

        [SerializeField]
        protected RectTransform handRectTf;
        [SerializeField]
        protected CanvasGroup handCanvasGroup;
        [SerializeField]
        protected RectTransform rect;
        protected DG.Tweening.Sequence handSeq;

        // V2 live-target hand API (Tutorial Task 9).
        RectTransform _v2PointTarget;
        RectTransform _v2DragStart;
        RectTransform _v2DragEnd;
        Vector2 _v2DragStartOffset;
        Vector2 _v2DragEndOffset;
        Vector2 _v2Offset;
        Vector2 _v2PointBounceOffset;
        bool _v2Active;

        // Juicy drag loop (owner-approved demo, 2026-12-04): driven by TutorialDragHandPose each frame.
        bool _dragLoop;
        float _dragTime;
        float _dragLastTime;
        Sprite _dragGhostSprite;
        Vector3 _handBaseScale = Vector3.one;
        bool _handBaseCaptured;
        Image _ghost;
        readonly List<Image> _rings = new List<Image>();
        readonly List<float> _ringAge = new List<float>();
        readonly List<float> _ringSize = new List<float>();
        readonly List<Image> _trail = new List<Image>();
        readonly List<Vector2> _trailPos = new List<Vector2>();
        static Sprite s_circle, s_ring;
        const int TrailCount = 7;
        const float DemoStageWidth = 420f;

        void LateUpdate()
        {
            if (!_v2Active || handRectTf == null) return;
            if (_dragLoop)
            {
                UpdateDragLoop();
                return;
            }
            if (_v2PointTarget != null)
            {
                // Target's CENTRE, not its pivot position. RectTransform.position is the PIVOT's
                // world position, so pointing at it is only correct for a (0.5,0.5) target — true
                // for every hand target until Tut_17's x2 speed button, whose pivot is (1,1) (its
                // Function row convention). There the hand pointed at the button's top-right corner.
                // Identical result for every (0.5,0.5) target, so no shipped flow needs re-tuning.
                handRectTf.position = CentreOf(_v2PointTarget);
                handRectTf.anchoredPosition += _v2Offset + _v2PointBounceOffset;
            }
        }

        /// <summary>V2: point the hand at a live target until told otherwise. Loops a bob animation.</summary>
        public void ShowPoint(RectTransform target, Vector2 offset = default)
        {
            if (target == null) return;
            KillV2Sequence();
            ResetV2VisualState();
            _v2PointTarget = target;
            _v2DragStart = null;
            _v2DragEnd = null;
            _v2DragStartOffset = default;
            _v2DragEndOffset = default;
            _v2Offset = offset;
            _v2Active = true;
            // GetAddressableUI instantiates canvases inactive (preload), so showing owns activation.
            // OpenV2, not Open(object): that override is the legacy V1 path and resets hand state.
            OpenV2();
            handRectTf.gameObject.SetActive(true);
            handRectTf.position = CentreOf(target);
            handSeq = DOTween.Sequence();
            handSeq.Append(DOTween.To(
                    () => _v2PointBounceOffset,
                    value => _v2PointBounceOffset = value,
                    Vector2.down * 20f,
                    0.35f))
                .Append(DOTween.To(
                    () => _v2PointBounceOffset,
                    value => _v2PointBounceOffset = value,
                    Vector2.zero,
                    0.35f))
                .SetLoops(-1, LoopType.Restart);
        }

        /// <summary>V2: animate the hand dragging from one live target to another, looping.</summary>
        public void ShowDrag(RectTransform start, RectTransform end,
            Vector2 startOffset = default, Vector2 endOffset = default, Sprite ghostSprite = null)
        {
            if (start == null || end == null) return;
            KillV2Sequence();
            ResetV2VisualState();
            _v2PointTarget = null;
            _v2DragStart = start;
            _v2DragEnd = end;
            _v2DragStartOffset = startOffset;
            _v2DragEndOffset = endOffset;
            _v2Active = true;
            // GetAddressableUI instantiates canvases inactive (preload), so showing owns activation.
            // OpenV2, not Open(object): that override is the legacy V1 path and resets hand state.
            OpenV2();
            handRectTf.gameObject.SetActive(true);
            Vector3 startPosition = ResolveHandPosition(start, startOffset);
            Vector3 endPosition = ResolveHandPosition(end, endOffset);
            handRectTf.position = startPosition;
            if (handCanvasGroup != null) handCanvasGroup.alpha = 0;
            _dragGhostSprite = ghostSprite;
            _dragTime = 0f;
            _dragLastTime = 0f;
            _trailPos.Clear();
            _dragLoop = true;
            UpdateDragLoop();
        }

        void UpdateDragLoop()
        {
            var parent = handRectTf.parent as RectTransform;
            if (parent == null || _v2DragStart == null || _v2DragEnd == null) return;
            // Live ends: re-read both targets every frame (a world-projected anchor can move).
            Vector2 a = parent.InverseTransformPoint(ResolveHandPosition(_v2DragStart, _v2DragStartOffset));
            Vector2 b = parent.InverseTransformPoint(ResolveHandPosition(_v2DragEnd, _v2DragEndOffset));
            Rect area = rect != null ? rect.rect : parent.rect;
            float w = Mathf.Max(1f, area.width), h = Mathf.Max(1f, area.height);

            _dragLastTime = _dragTime;
            _dragTime += Time.unscaledDeltaTime;
            TutorialDragHandPose.Pose p = TutorialDragHandPose.Evaluate(_dragTime, _dragLastTime, a, b, w, h);

            handRectTf.localPosition = p.Hand;
            handRectTf.localScale = _handBaseScale * p.HandScale;
            handRectTf.localRotation = Quaternion.Euler(0f, 0f, p.HandRotation);
            if (handCanvasGroup != null) handCanvasGroup.alpha = p.HandAlpha;

            float unit = w / DemoStageWidth;
            UpdateGhost(p, parent);
            if (p.PressRing) SpawnRing(parent, a, 0.22f * w);
            if (p.DropRing) SpawnRing(parent, b, 0.30f * w);
            UpdateRings(unit);
            UpdateTrail(parent, p, unit);
        }

        void UpdateGhost(TutorialDragHandPose.Pose p, RectTransform parent)
        {
            if (_dragGhostSprite == null)
            {
                if (_ghost != null) _ghost.enabled = false;
                return;
            }
            if (_ghost == null)
            {
                _ghost = NewImage("TutorialDragGhost", parent, null, 0f);
                _ghost.preserveAspect = true;
            }
            _ghost.sprite = _dragGhostSprite;
            _ghost.enabled = true;
            // Demo ghost is 17/22 of the hand's width. Draw order is set once at creation (behind the hand).
            float size = handRectTf.rect.width * _handBaseScale.x * (17f / 22f);
            _ghost.rectTransform.sizeDelta = new Vector2(size, size);
            _ghost.rectTransform.localPosition = p.Ghost;
            _ghost.rectTransform.localScale = Vector3.one * p.GhostScale;
            _ghost.color = new Color(1f, 1f, 1f, p.GhostAlpha);
        }

        void SpawnRing(RectTransform parent, Vector2 at, float size)
        {
            int i = _ringAge.FindIndex(age => age < 0f);
            if (i < 0)
            {
                _rings.Add(NewImage("TutorialDragRing", parent, RingSprite(), RingHdr));
                _ringAge.Add(-1f);
                _ringSize.Add(0f);
                i = _rings.Count - 1;
            }
            _rings[i].rectTransform.localPosition = at;
            _ringAge[i] = 0f;
            _ringSize[i] = size;
            _rings[i].enabled = true;
        }

        void UpdateRings(float unit)
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                if (_ringAge[i] < 0f) continue;
                _ringAge[i] += Time.unscaledDeltaTime;
                float dur = _ringSize[i] > 0.25f * unit * DemoStageWidth ? 0.45f : 0.35f;
                float k = _ringAge[i] / dur;
                if (k >= 1f)
                {
                    _ringAge[i] = -1f;
                    _rings[i].enabled = false;
                    continue;
                }
                float s = _ringSize[i] * (0.4f + 0.6f * (1f - Mathf.Pow(1f - k, 3f)));
                _rings[i].rectTransform.sizeDelta = new Vector2(s, s);
                _rings[i].color = new Color(1f, 1f, 1f, 1f - k);
            }
        }

        void UpdateTrail(RectTransform parent, TutorialDragHandPose.Pose p, float unit)
        {
            while (_trail.Count < TrailCount)
                _trail.Add(NewImage("TutorialDragTrail", parent, CircleSprite(), TrailHdr));
            _trailPos.Insert(0, p.Hand);
            if (_trailPos.Count > TrailCount) _trailPos.RemoveAt(_trailPos.Count - 1);
            float dot = 10f * unit;
            for (int i = 0; i < _trail.Count; i++)
            {
                bool on = i < _trailPos.Count && p.HandAlpha > 0.5f;
                _trail[i].enabled = on;
                if (!on) continue;
                _trail[i].rectTransform.localPosition = _trailPos[i];
                _trail[i].rectTransform.sizeDelta = new Vector2(dot, dot);
                _trail[i].rectTransform.localScale = Vector3.one * (1f - i * 0.1f);
                _trail[i].color = new Color(1f, 1f, 1f, Mathf.Max(0f, 0.5f - i * 0.07f));
            }
        }

        // Bloom (owner 2026-12-04): rings and trail use SkillCardFx mode 6 (SpriteHdr), the material the
        // Ascend face bloom uses; values above 1 feed post bloom. First pass, owner tunes by eye.
        const float RingHdr = 1.6f;
        const float TrailHdr = 1.4f;
        const string HdrShader = "Hung/UI/SkillCardFx";
        static readonly Dictionary<float, Material> s_hdrMats = new Dictionary<float, Material>();

        static Material HdrMaterial(float hdr)
        {
            if (hdr <= 0f) return null;
            if (s_hdrMats.TryGetValue(hdr, out Material m) && m != null) return m;
            Shader sh = Shader.Find(HdrShader);
            if (sh == null) return null;
            m = new Material(sh) { name = "TutorialDragHdr" + hdr };
            m.SetFloat("_Mode", 6f);
            m.SetFloat("_Hdr", hdr);
            s_hdrMats[hdr] = m;
            return m;
        }

        Image NewImage(string name, RectTransform parent, Sprite sprite, float hdr)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.material = HdrMaterial(hdr);
            img.enabled = false;
            // Once, here: behind the hand. Re-ordering every frame made the effects blink over the hand.
            rt.SetSiblingIndex(handRectTf.GetSiblingIndex());
            return img;
        }

        // Plain white shapes made once in code: the demo's ring and dot are CSS circles, no art.
        static Sprite CircleSprite() => s_circle != null ? s_circle : (s_circle = MakeCircle(64, 0f));
        static Sprite RingSprite() => s_ring != null ? s_ring : (s_ring = MakeCircle(128, 0.09f));

        static Sprite MakeCircle(int size, float ringWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f, inner = ringWidth > 0f ? r * (1f - ringWidth * 2f) : -1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float outerA = Mathf.Clamp01(r - d);
                float innerA = inner < 0f ? 1f : Mathf.Clamp01(d - inner);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, outerA * innerA));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        void StopDragLoop()
        {
            _dragLoop = false;
            _dragGhostSprite = null;
            _trailPos.Clear();
            if (_ghost != null) _ghost.enabled = false;
            for (int i = 0; i < _rings.Count; i++) { _rings[i].enabled = false; _ringAge[i] = -1f; }
            for (int i = 0; i < _trail.Count; i++) _trail[i].enabled = false;
            if (handRectTf != null && _handBaseCaptured)
            {
                handRectTf.localScale = _handBaseScale;
                handRectTf.localRotation = Quaternion.identity;
            }
        }

        Vector3 ResolveHandPosition(RectTransform target, Vector2 offset)
        {
            // Both drag endpoints funnel through here, so the centring rule is applied once at the
            // shared chokepoint rather than at each call site. See the LateUpdate comment.
            handRectTf.position = CentreOf(target);
            handRectTf.anchoredPosition += offset;
            return handRectTf.position;
        }

        /// <summary>
        /// A rect's centre in world space. `RectTransform.position` is the PIVOT's world position,
        /// which equals the centre only for a (0.5,0.5) pivot — so aiming the hand at it misses any
        /// target authored with another pivot (BUG: Tut_17 x2 speed button, pivot (1,1), 2026-09-18).
        /// </summary>
        static Vector3 CentreOf(RectTransform rt) => rt.TransformPoint(rt.rect.center);

        /// <summary>
        /// V2 activation. Deliberately NOT the Open(object) override below, which force-hides handRectTf.
        /// </summary>
        void OpenV2()
        {
            UpdateUI();
            gameObject.SetActive(true);
            Show();
        }

        /// <summary>V2: stop and hide the hand, clearing both point and drag state.</summary>
        public void Hide()
        {
            KillV2Sequence();
            ResetV2VisualState();
            _v2PointTarget = null;
            _v2DragStart = null;
            _v2DragEnd = null;
            _v2DragStartOffset = default;
            _v2DragEndOffset = default;
            _v2Active = false;
            if (handRectTf != null) handRectTf.gameObject.SetActive(false);
            // Symmetric with ShowPoint/ShowDrag's Open(). CloseDirectly skips UISCanvas.Close's hide
            // animation, so the hand disappears on the same frame the gesture starts.
            // The soft lock shares this canvas; keep it open while the lock is showing.
            if (!IsSoftLockShowing) CloseDirectly();
        }

        // V2 soft callout: Boss Alert style lock brackets on a live target, no input block.
        TutorialSoftLockCallout _softLock;

        public bool IsSoftLockShowing => _softLock != null && _softLock.IsShowing;

        /// <summary>V2: lock gold brackets onto a live target until HideSoftLock. Never blocks input.</summary>
        public void ShowSoftLock(RectTransform target, Vector2 padding = default)
        {
            if (target == null) return;
            if (_softLock == null)
            {
                var go = new GameObject("TutorialSoftLock", typeof(RectTransform), typeof(CanvasRenderer));
                var parent = rect != null ? rect : (RectTransform)transform;
                go.transform.SetParent(parent, false);
                go.layer = parent.gameObject.layer;
                _softLock = go.AddComponent<TutorialSoftLockCallout>();
                _softLock.raycastTarget = false;
            }
            // Draw under the hand so a hand pointing at the same target stays on top.
            if (handRectTf != null && handRectTf.parent == _softLock.transform.parent)
                _softLock.transform.SetSiblingIndex(handRectTf.GetSiblingIndex());
            if (!_v2Active) OpenV2();
            _softLock.Show(target, padding);
        }

        /// <summary>V2: hide the soft lock; closes the canvas only when the hand is not in use.</summary>
        public void HideSoftLock()
        {
            if (_softLock != null) _softLock.Hide();
            if (!_v2Active) CloseDirectly();
        }

        void KillV2Sequence()
        {
            handSeq?.Kill();
            handSeq = null;
        }

        void ResetV2VisualState()
        {
            if (!_handBaseCaptured && handRectTf != null)
            {
                _handBaseScale = handRectTf.localScale;
                _handBaseCaptured = true;
            }
            StopDragLoop();
            _v2PointBounceOffset = default;
            if (handCanvasGroup != null) handCanvasGroup.alpha = 1f;
        }

        public override void Open(object data)
        {
            base.Open(data);
            handRectTf.gameObject.SetActive(false);
        }
        public override void Close()
        {
            handSeq?.Kill();
            base.Close();
            handRectTf.gameObject.SetActive(false);
        }
    }
}
