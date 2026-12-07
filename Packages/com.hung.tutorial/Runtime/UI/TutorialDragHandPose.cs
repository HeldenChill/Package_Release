using UnityEngine;

namespace Hung.UI
{
    /// <summary>
    /// The tutorial drag hand's loop as a pure function of time: a 1:1 port of the owner-approved
    /// "Juicy" preset of the Tutorial Drag Hand Lab demo (2026-12-04, Artifacts/FeelingGame/pvm-tutorial-drag-hand-demo/tutorial-drag-hand-lab.html).
    /// Phases: appear, press on the source, arced travel, release pop at the target, fade with lift, gap.
    /// Positions are in the hand parent's local space with y up; <see cref="Evaluate"/> knows nothing of Unity objects.
    /// </summary>
    public static class TutorialDragHandPose
    {
        // Approved Juicy values (seconds unless noted).
        public const float Appear = 0.32f;
        public const float Press = 0.2f;
        public const float Travel = 0.85f;
        public const float Hold = 0.3f;
        public const float Fade = 0.25f;
        public const float Gap = 0.4f;
        public const float PressScale = 0.82f;
        public const float ArcHeight = 0.12f;      // fraction of the canvas height
        public const float TiltMaxDegrees = 14f;
        public const float GhostAlpha = 0.55f;
        public const float GhostLag = 0.06f;
        public const float PopScale = 1.18f;
        public const float LiftOnFade = 0.04f;     // fraction of the canvas height
        public const float Loop = Appear + Press + Travel + Hold + Fade + Gap;

        // Demo tilt: degrees per px of travel over 2% of the path, on a 420 px wide stage.
        const float TiltGain = 2.2f;
        const float DemoStageWidth = 420f;

        public struct Pose
        {
            public Vector2 Hand;
            public float HandScale;
            public float HandAlpha;
            public float HandRotation;   // degrees, Unity z (counter-clockwise positive)
            public Vector2 Ghost;
            public float GhostScale;
            public float GhostAlpha;
            public bool PressRing;       // the moment the tap ring fires (once per loop)
            public bool DropRing;        // the moment the drop ring fires (once per loop)
        }

        /// <summary>Pose at <paramref name="time"/> seconds into the looping animation.</summary>
        /// <param name="lastTime">Previous frame's time, so ring moments fire once per loop.</param>
        public static Pose Evaluate(float time, float lastTime, Vector2 start, Vector2 end, float canvasWidth, float canvasHeight)
        {
            float t = Mathf.Repeat(time, Loop);
            float tPrev = Mathf.Repeat(lastTime, Loop);
            bool wrapped = tPrev > t;

            var p = new Pose { Hand = start, HandScale = 1f, HandAlpha = 1f, Ghost = start, GhostScale = 1f };
            float pressRingAt = Appear + Press * 0.3f;
            float dropAt = Appear + Press + Travel;
            p.PressRing = Crossed(tPrev, t, wrapped, pressRingAt);
            p.DropRing = Crossed(tPrev, t, wrapped, dropAt);

            if (t < Appear)
            {
                float k = t / Appear;
                p.HandAlpha = OutCubic(k);
                p.HandScale = 1.25f - 0.25f * OutBack(k);
                return p;
            }
            t -= Appear;
            if (t < Press)
            {
                float k = t / Press;
                p.HandScale = k < 0.6f ? 1f - (1f - PressScale) * OutCubic(k / 0.6f) : PressScale;
                p.GhostAlpha = GhostAlpha * OutCubic(k);
                p.GhostScale = 0.9f + 0.1f * k;
                return p;
            }
            t -= Press;
            if (t < Travel)
            {
                float k = t / Travel;
                p.Hand = PathAt(k, start, end, canvasHeight);
                p.HandScale = PressScale;
                Vector2 ahead = PathAt(k + 0.02f, start, end, canvasHeight);
                float dxDemoPx = (ahead.x - p.Hand.x) / Mathf.Max(1f, canvasWidth) * DemoStageWidth;
                // CSS rotate is clockwise; Unity z is counter-clockwise.
                p.HandRotation = -Mathf.Clamp(dxDemoPx * TiltGain, -TiltMaxDegrees, TiltMaxDegrees);
                p.Ghost = PathAt(k - GhostLag / Travel, start, end, canvasHeight);
                p.GhostAlpha = GhostAlpha;
                return p;
            }
            t -= Travel;
            if (t < Hold)
            {
                float k = t / Hold;
                p.Hand = end;
                p.HandScale = k <= 0.45f
                    ? PressScale + (PopScale - PressScale) * OutBack(Mathf.Min(1f, k * 2.2f))
                    : PopScale - (PopScale - 1f) * OutCubic((k - 0.45f) / 0.55f);
                p.Ghost = end;
                p.GhostAlpha = GhostAlpha * (1f - k);
                p.GhostScale = 1f + 0.25f * OutCubic(k);
                return p;
            }
            t -= Hold;
            if (t < Fade)
            {
                float k = t / Fade;
                p.Hand = end + Vector2.up * (k * canvasHeight * LiftOnFade);
                p.HandAlpha = 1f - k * k * k;
                p.Ghost = end;
                return p;
            }
            p.Hand = end;
            p.Ghost = end;
            p.HandAlpha = 0f;
            return p;
        }

        static Vector2 PathAt(float k, Vector2 a, Vector2 b, float canvasHeight)
        {
            float e = InOutCubic(Mathf.Clamp01(k));
            Vector2 pos = Vector2.LerpUnclamped(a, b, e);
            pos.y += Mathf.Sin(Mathf.PI * e) * ArcHeight * canvasHeight; // y up: the arc rises
            return pos;
        }

        static bool Crossed(float prev, float now, bool wrapped, float at)
            => wrapped ? (prev < at || now >= at) : (prev < at && now >= at);

        static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        static float OutBack(float t)
        {
            const float c = 1.70158f, c3 = c + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f);
        }
    }
}
