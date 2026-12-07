using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>One frame of the soft lock brackets. Spread is the extra gap outside the target, in UI units.</summary>
    public struct TutorialSoftLockPose
    {
        public float Spread;
        public float Alpha;
        public bool White;
        public float PulseK;     // 0..1 progress of the outward pulse ring, negative when none
    }

    /// <summary>
    /// The Boss Alert "Radar Lock" brackets, softened for a tutorial hint: centred on the target from
    /// the first frame (no dodge), converge, lock with a white flash and a blink, then breathe and send
    /// a slow outward pulse until hidden. Pure function of unscaled time since show.
    /// </summary>
    public static class TutorialSoftLockTimeline
    {
        public const float AppearAt = 0.04f;
        public const float LockAt = 0.62f;
        public const float SettledAt = 1.0f;
        public const float StartSpread = 160f;
        public const float BreathAmplitude = 6f;
        public const float BreathPeriod = 1.1f;
        public const float PulsePeriod = 1.6f;
        public const float PulseDuration = 0.7f;

        public static TutorialSoftLockPose Evaluate(float t)
        {
            var p = new TutorialSoftLockPose { PulseK = -1f };
            if (t < AppearAt) { p.Alpha = 0f; p.Spread = StartSpread; return p; }

            if (t < 0.36f) p.Spread = Mathf.Lerp(StartSpread, 0f, InCubic(Seg(t, AppearAt, 0.36f)));
            else if (t < 0.46f) p.Spread = Mathf.Lerp(0f, 18f, OutCubic(Seg(t, 0.36f, 0.46f)));
            else if (t < LockAt) p.Spread = Mathf.Lerp(18f, 0f, InCubic(Seg(t, 0.46f, LockAt)));
            else if (t < SettledAt) p.Spread = 0f;
            else
            {
                float phase = (t - SettledAt) / BreathPeriod * Mathf.PI * 2f;
                p.Spread = BreathAmplitude * (0.5f - 0.5f * Mathf.Cos(phase));
                float since = (t - SettledAt) % PulsePeriod;
                if (since < PulseDuration) p.PulseK = since / PulseDuration;
            }

            bool flash = t >= LockAt && t < LockAt + 0.08f;
            bool blinkOff = t > LockAt + 0.08f && t < LockAt + 0.24f
                            && Mathf.FloorToInt((t - LockAt) / 0.045f) % 2 == 0;
            p.White = flash;
            p.Alpha = Seg(t, AppearAt, AppearAt + 0.1f) * (blinkOff ? 0.25f : 1f);
            return p;
        }

        static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float InCubic(float k) => k * k * k;
        static float OutCubic(float k) { float u = 1f - k; return 1f - u * u * u; }
    }

    /// <summary>
    /// Non-blocking tutorial callout: four corner brackets that lock onto a live RectTransform.
    /// Created at runtime under TutorialActionsCanvas; never a raycast target.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialSoftLockCallout : MaskableGraphic
    {
        // Warm gold: reads as "look here" on the trader panel and the grass, distinct from the
        // boss alert red (danger) and the rarity colours.
        public static readonly Color Gold = new Color(1f, 0.80f, 0.18f, 1f);
        // Owner pick 2026-12-02 (option B): cyan contrasts with the gold price tag, grass and panels.
        public static readonly Color Cyan = new Color(0.25f, 0.88f, 1f, 1f);
        static readonly Color Shadow = new Color(0.16f, 0.09f, 0f, 0.35f);
        // Owner 2026-12-02: lines x1.25 of the first cut, light bloom halo.
        const float Width = 8.75f;
        const float ShadowExtra = 2f;
        const float MinArm = 20f;
        const float MaxArm = 57.5f;
        const float GlowFeather = 7f;
        const float GlowAlpha = 0.25f;
        const float LockFlareFeather = 5f;

        // Main colour; the halo is this lerped toward white.
        public Color Tint = Cyan;
        RectTransform _target;
        Vector2 _padding;
        float _clock;
        Vector2 _halfSize;

        public bool IsShowing => _target != null;
        public float Clock => _clock;

        public void Show(RectTransform target, Vector2 padding)
        {
            _target = target;
            _padding = padding;
            _clock = 0f;
            raycastTarget = false;
            gameObject.SetActive(true);
            Follow();
            SetVerticesDirty();
        }

        public void Hide()
        {
            _target = null;
            gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (_target == null)
            {
                gameObject.SetActive(false);
                return;
            }
            if (!_target.gameObject.activeInHierarchy)
            {
                // Target hidden (panel closed): keep the lock state, draw nothing until it returns.
                canvasRenderer.SetAlpha(0f);
                return;
            }
            if (canvasRenderer.GetAlpha() < 1f) canvasRenderer.SetAlpha(1f);
            _clock += Time.unscaledDeltaTime;
            Follow();
            SetVerticesDirty();
        }

        void Follow()
        {
            var parent = rectTransform.parent as RectTransform;
            if (_target == null || parent == null) return;
            var corners = new Vector3[4];
            _target.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.localPosition = (min + max) * 0.5f;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
            _halfSize = (max - min) * 0.5f + _padding;
            rectTransform.sizeDelta = _halfSize * 2f;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_target == null) return;
            TutorialSoftLockPose pose = TutorialSoftLockTimeline.Evaluate(_clock);
            if (pose.Alpha <= 0.01f) return;

            float arm = Mathf.Clamp(Mathf.Min(_halfSize.x, _halfSize.y) * 0.7f, MinArm, MaxArm);
            Vector2 half = _halfSize + new Vector2(pose.Spread, pose.Spread);

            if (pose.PulseK >= 0f)
            {
                float k = pose.PulseK;
                Color ring = Tint;
                ring.a = (1f - k) * 0.6f;
                float grow = Mathf.Lerp(4f, 26f, 1f - (1f - k) * (1f - k));
                Brackets(vh, _halfSize + new Vector2(grow, grow), arm, Width * (1f - k * 0.5f), ring);
            }

            // Bloom: a feathered halo under the brackets, breathing with the spread and flaring
            // wide and white at the lock.
            float breath = Mathf.Clamp01(pose.Spread / TutorialSoftLockTimeline.BreathAmplitude);
            bool settled = _clock >= TutorialSoftLockTimeline.SettledAt;
            float flare = Mathf.Clamp01(1f - (_clock - TutorialSoftLockTimeline.LockAt) / 0.35f);
            if (_clock < TutorialSoftLockTimeline.LockAt) flare = 0f;
            float feather = GlowFeather + flare * LockFlareFeather + (settled ? breath * 2f : 0f);
            Color glow = Color.Lerp(Color.Lerp(Tint, Color.white, 0.45f), Color.white, flare);
            glow.a = pose.Alpha * Mathf.Clamp01(GlowAlpha + flare * 0.15f + (settled ? breath * 0.06f : 0f));
            Brackets(vh, half, arm, Width, glow, feather);

            Color shadow = Shadow;
            shadow.a *= pose.Alpha;
            Brackets(vh, half, arm + ShadowExtra, Width + ShadowExtra * 2f, shadow);
            Color main = pose.White ? Color.white : Tint;
            main.a *= pose.Alpha;
            Brackets(vh, half, arm, Width, main);
        }

        static void Brackets(VertexHelper vh, Vector2 half, float arm, float width, Color c, float feather = 0f)
        {
            for (int i = 0; i < 4; i++)
            {
                float sx = (i == 1 || i == 2) ? 1f : -1f;
                float sy = (i >= 2) ? 1f : -1f;
                // Outer corner point; arms run inward along each axis. Width grows outward so the
                // bracket never covers the target.
                var corner = new Vector2(sx * half.x, sy * half.y);
                Rect(vh, corner, corner + new Vector2(-sx * arm, sy * width), c, feather);
                Rect(vh, corner + new Vector2(sx * width, sy * width), corner + new Vector2(0f, -sy * arm), c, feather);
            }
        }

        static void Rect(VertexHelper vh, Vector2 a, Vector2 b, Color c, float feather)
        {
            if (feather > 0f)
            {
                FeatherRect(vh, Vector2.Min(a, b), Vector2.Max(a, b), c, feather);
                return;
            }
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y)), c, Vector2.zero);
            vh.AddVert(new Vector3(Mathf.Min(a.x, b.x), Mathf.Max(a.y, b.y)), c, Vector2.zero);
            vh.AddVert(new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)), c, Vector2.zero);
            vh.AddVert(new Vector3(Mathf.Max(a.x, b.x), Mathf.Min(a.y, b.y)), c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        // Solid core with a feather ring fading to zero alpha: 4x4 vertex grid, outer ring transparent.
        static void FeatherRect(VertexHelper vh, Vector2 min, Vector2 max, Color c, float f)
        {
            Color clear = c;
            clear.a = 0f;
            float[] xs = { min.x - f, min.x, max.x, max.x + f };
            float[] ys = { min.y - f, min.y, max.y, max.y + f };
            int start = vh.currentVertCount;
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    bool inner = x is 1 or 2 && y is 1 or 2;
                    vh.AddVert(new Vector3(xs[x], ys[y]), inner ? c : clear, Vector2.zero);
                }
            }
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    int i = start + y * 4 + x;
                    vh.AddTriangle(i, i + 4, i + 5);
                    vh.AddTriangle(i + 5, i + 1, i);
                }
            }
        }
    }
}
