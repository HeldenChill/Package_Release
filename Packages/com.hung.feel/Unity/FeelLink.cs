using UnityEngine;

namespace Hung.Feel.Unity
{
    /// <summary>Ties a timeline's life to a GameObject (DOTween's SetLink).</summary>
    public static class FeelLink
    {
        /// <summary>
        /// Kills the timeline without completing once <paramref name="go"/> is destroyed, or, with
        /// <paramref name="killOnDisable"/>, once it is inactive in the hierarchy. Before play only.
        /// </summary>
        public static FeelTimeline Link(this FeelTimeline timeline, GameObject go, bool killOnDisable = false)
        {
            if (killOnDisable) return timeline.SetGuard(() => go != null && go.activeInHierarchy);
            return timeline.SetGuard(() => go != null);
        }
    }
}
