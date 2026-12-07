using Hung.AutoTest;
using Hung.Tutorial.Kit;
using UnityEngine;

namespace Hung.Tutorial.AutoTest
{
    /// <summary>
    /// Resolves the tutorial semantic target, then delegates gesture sequencing to
    /// AutoTestEventSystemPointerDriver — the same event path a real touch/mouse click drives.
    /// Never calls Button.onClick, a backing UnityEvent, or a domain service directly.
    /// </summary>
    public static class EventSystemClickActionExecutor
    {
        public static bool TryClick(TutorialTargetResolver resolver, string targetKey)
        {
            if (!TutorialSemanticTargetGuard.TryResolveGameObject(resolver, targetKey, out GameObject target))
                return false;

            var driver = new AutoTestEventSystemPointerDriver();

            // Aim at the target's CENTRE, through the canvas's OWN camera.
            //
            // transform.position is the PIVOT's world position, which is the centre only for a
            // (0.5,0.5) pivot — Tut_17's x2 speed button is (1,1), so this aimed at its top-right
            // corner. And passing a null camera is only correct for ScreenSpaceOverlay; these
            // canvases are ScreenSpaceCamera, so the "screen" point came back as an unconverted
            // world coordinate (measured: worldPos == screenPos == (3.55, 8.78), 2026-09-18).
            Vector3 aimPoint = target.transform is RectTransform rect
                ? rect.TransformPoint(rect.rect.center)
                : target.transform.position;

            Canvas canvas = target.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;

            Vector2 position = RectTransformUtility.WorldToScreenPoint(camera, aimPoint);
            return driver.TryClick(target, position);
        }
    }
}
