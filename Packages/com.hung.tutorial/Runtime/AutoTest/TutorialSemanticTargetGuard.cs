using Hung.AutoTest;
using Hung.Tutorial.Kit;

namespace Hung.Tutorial.AutoTest
{
    /// <summary>
    /// Resolves a semantic target through the tutorial's own TutorialTargetResolver only —
    /// never GameObject.Find, hierarchy text, sibling index, or button label. A disallowed or
    /// currently-unresolvable target key yields false and dispatches nothing; the caller (an
    /// action executor) treats that as a retry/defer signal, not an error.
    /// </summary>
    public static class TutorialSemanticTargetGuard
    {
        public static bool TryResolveGameObject(TutorialTargetResolver resolver, string targetKey, out UnityEngine.GameObject gameObject)
        {
            gameObject = null;
            if (resolver == null || string.IsNullOrWhiteSpace(targetKey))
                return false;

            if (!resolver.TryResolve(targetKey, out object resolved) || resolved == null)
                return false;

            switch (resolved)
            {
                case UnityEngine.GameObject go:
                    gameObject = go;
                    return gameObject != null;
                case UnityEngine.Component component:
                    gameObject = component.gameObject;
                    return gameObject != null;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Same resolution discipline as <see cref="TryResolveGameObject"/>, but for world-drag
        /// destinations that are grid positions rather than interactive objects (an empty/legal
        /// placement cell has no live GameObject). A resolver factory may return a GameObject,
        /// Component (position read from transform), or a boxed UnityEngine.Vector3 (used as-is).
        /// Never GameObject.Find, hierarchy text, sibling index, or button label.
        /// </summary>
        public static bool TryResolveWorldPosition(TutorialTargetResolver resolver, string targetKey, out UnityEngine.Vector3 worldPosition)
        {
            worldPosition = default;
            if (resolver == null || string.IsNullOrWhiteSpace(targetKey))
                return false;

            if (!resolver.TryResolve(targetKey, out object resolved) || resolved == null)
                return false;

            switch (resolved)
            {
                case UnityEngine.Vector3 vector:
                    worldPosition = vector;
                    return true;
                case UnityEngine.GameObject go:
                    if (go == null) return false;
                    worldPosition = go.transform.position;
                    return true;
                case UnityEngine.Component component:
                    if (component == null) return false;
                    worldPosition = component.transform.position;
                    return true;
                case TutorialWorldHighlightTarget highlight:
                    // DisplayCenter, not Center: for an even footprint the anchor cell is offset
                    // from the visual middle (BUG-0195), and the drop must land where the player
                    // sees the highlight.
                    // Anchor cell centre, not DisplayCenter: placement resolves the dropped item's
                    // transform through WorldToCell with no centring, so the anchor cell is the
                    // unambiguous aim point. DisplayCenter sits on a cell seam for even footprints.
                    worldPosition = highlight.Center;
                    return true;
                default:
                    return false;
            }
        }
    }
}
