using System;
using Hung.Feel.Unity;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>UI pickup flights on <see cref="FeelArc"/>, as unscaled timelines linked to the target.</summary>
    public static class FeelFlight
    {
        /// <summary>Burst out to <paramref name="burst"/>, then home in on <paramref name="to"/> (anchored positions).</summary>
        public static FeelTimeline Fly(RectTransform target, Vector2 from, Vector2 burst, Vector2 to, float duration, Action onLand = null)
        {
            FeelTimeline tl = Feel.Unity.Feel.Timeline(target)
                .Insert(0f, duration, Eases.Linear, k =>
                {
                    if (target == null) return;
                    FeelArc.BurstThenHome(from.x, from.y, burst.x, burst.y, to.x, to.y, k, out float x, out float y);
                    target.anchoredPosition = new Vector2(x, y);
                })
                .SetUnscaled();
            if (onLand != null) tl.InsertCallback(duration, onLand);
            return tl.Link(target.gameObject);
        }
    }
}
