using System;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.Feel.Unity
{
    /// <summary>
    /// Appliers for <see cref="FeelTimeline.Insert"/>. Each captures its start value the first time it
    /// runs (not when built), lerps unclamped so overshoot shows, and skips a destroyed target.
    /// </summary>
    public static class FeelTargets
    {
        public static Action<float> Scale(RectTransform target, Vector3 to)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.localScale; started = true; }
                target.localScale = Vector3.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> AnchorPos(RectTransform target, Vector2 to)
        {
            bool started = false; Vector2 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.anchoredPosition; started = true; }
                target.anchoredPosition = Vector2.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> Alpha(CanvasGroup target, float to)
        {
            bool started = false; float from = 0f;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.alpha; started = true; }
                target.alpha = Mathf.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> Alpha(Graphic target, float to)
        {
            bool started = false; float from = 0f;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.color.a; started = true; }
                Color c = target.color;
                c.a = Mathf.LerpUnclamped(from, to, p);
                target.color = c;
            };
        }

        public static Action<float> Color(Graphic target, Color to)
        {
            bool started = false; Color from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.color; started = true; }
                target.color = UnityEngine.Color.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> Position(Transform target, Vector3 to)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.position; started = true; }
                target.position = Vector3.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> LocalPosition(Transform target, Vector3 to)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.localPosition; started = true; }
                target.localPosition = Vector3.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> LocalScale(Transform target, Vector3 to)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.localScale; started = true; }
                target.localScale = Vector3.LerpUnclamped(from, to, p);
            };
        }

        /// <summary>Lerps Euler values, not rotations: 0 to 360 spins a full turn.</summary>
        public static Action<float> LocalEuler(Transform target, Vector3 to)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.localEulerAngles; started = true; }
                target.localEulerAngles = Vector3.LerpUnclamped(from, to, p);
            };
        }

        /// <summary>2D rotation of a UI element around Z, in degrees.</summary>
        public static Action<float> RotateZ(RectTransform target, float toDegrees)
        {
            bool started = false; Vector3 from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.localEulerAngles; started = true; }
                target.localEulerAngles = new Vector3(from.x, from.y, Mathf.LerpUnclamped(from.z, toDegrees, p));
            };
        }

        // Shake and punch appliers expect Eases.Linear (p = normalized time). The offset is added to
        // the origin captured on first apply, and the origin is restored exactly at p >= 1.

        public static Action<float> ShakeLocalPosition(Transform target, Vector3 strength, float duration, float frequency = 20f, int seed = 0)
        {
            bool started = false; Vector3 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.localPosition; started = true; }
                target.localPosition = p >= 1f ? origin : origin + new Vector3(
                    strength.x * FeelWave.Shake(p, duration, frequency, seed),
                    strength.y * FeelWave.Shake(p, duration, frequency, seed + 1),
                    strength.z * FeelWave.Shake(p, duration, frequency, seed + 2));
            };
        }

        public static Action<float> ShakeAnchorPos(RectTransform target, Vector2 strength, float duration, float frequency = 20f, int seed = 0)
        {
            bool started = false; Vector2 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.anchoredPosition; started = true; }
                target.anchoredPosition = p >= 1f ? origin : origin + new Vector2(
                    strength.x * FeelWave.Shake(p, duration, frequency, seed),
                    strength.y * FeelWave.Shake(p, duration, frequency, seed + 1));
            };
        }

        public static Action<float> PunchLocalScale(Transform target, Vector3 punch, int vibrato = 10, float elasticity = 1f)
        {
            bool started = false; Vector3 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.localScale; started = true; }
                target.localScale = p >= 1f ? origin : origin + punch * FeelWave.Punch(p, vibrato, elasticity);
            };
        }

        public static Action<float> PunchLocalPosition(Transform target, Vector3 punch, int vibrato = 10, float elasticity = 1f)
        {
            bool started = false; Vector3 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.localPosition; started = true; }
                target.localPosition = p >= 1f ? origin : origin + punch * FeelWave.Punch(p, vibrato, elasticity);
            };
        }

        public static Action<float> PunchLocalEuler(Transform target, Vector3 punch, int vibrato = 10, float elasticity = 1f)
        {
            bool started = false; Vector3 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.localEulerAngles; started = true; }
                target.localEulerAngles = p >= 1f ? origin : origin + punch * FeelWave.Punch(p, vibrato, elasticity);
            };
        }

        public static Action<float> Alpha(SpriteRenderer target, float to)
        {
            bool started = false; float from = 0f;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.color.a; started = true; }
                Color c = target.color;
                c.a = Mathf.LerpUnclamped(from, to, p);
                target.color = c;
            };
        }

        public static Action<float> Color(SpriteRenderer target, Color to)
        {
            bool started = false; Color from = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.color; started = true; }
                target.color = UnityEngine.Color.LerpUnclamped(from, to, p);
            };
        }

        public static Action<float> MaterialFloat(Material target, int propertyId, float to)
        {
            bool started = false; float from = 0f;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.GetFloat(propertyId); started = true; }
                target.SetFloat(propertyId, Mathf.LerpUnclamped(from, to, p));
            };
        }

        /// <summary>Alpha of the material's main colour (<c>_Color</c>), like DOTween's <c>material.DOFade</c>.</summary>
        public static Action<float> MaterialAlpha(Material target, float to)
        {
            bool started = false; float from = 0f;
            return p =>
            {
                if (target == null) return;
                if (!started) { from = target.color.a; started = true; }
                Color c = target.color;
                c.a = Mathf.LerpUnclamped(from, to, p);
                target.color = c;
            };
        }

        public static Action<float> ShakeLocalEuler(Transform target, Vector3 strength, float duration, float frequency = 20f, int seed = 0)
        {
            bool started = false; Vector3 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.localEulerAngles; started = true; }
                target.localEulerAngles = p >= 1f ? origin : origin + new Vector3(
                    strength.x * FeelWave.Shake(p, duration, frequency, seed),
                    strength.y * FeelWave.Shake(p, duration, frequency, seed + 1),
                    strength.z * FeelWave.Shake(p, duration, frequency, seed + 2));
            };
        }

        public static Action<float> PunchAnchorPos(RectTransform target, Vector2 punch, int vibrato = 10, float elasticity = 1f)
        {
            bool started = false; Vector2 origin = default;
            return p =>
            {
                if (target == null) return;
                if (!started) { origin = target.anchoredPosition; started = true; }
                target.anchoredPosition = p >= 1f ? origin : origin + punch * FeelWave.Punch(p, vibrato, elasticity);
            };
        }
    }
}
