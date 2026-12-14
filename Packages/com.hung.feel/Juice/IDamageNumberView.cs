using System;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>One floating damage number, as <see cref="DamageNumberMerge"/> drives it. The game owns the visuals.</summary>
    public interface IDamageNumberView
    {
        /// <summary>False once the number's object is gone (destroyed or returned to a pool).</summary>
        bool IsAlive { get; }
        /// <summary>Show a merged total in the style of <paramref name="key"/> (e.g. an element).</summary>
        void Refresh(int key, bool isCrit, float total);
        void PunchOnMerge();
        void ShowAtAnchor();
        void PlayFloatAnim();
        void PlayAppearPunch();
        void CancelAnimations();
        void TweenToPosition(Vector3 worldPos, float duration, Action onComplete);
        void PlaySplitEmergence(float duration, Action onComplete);
    }
}
