using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hung.Tutorial.Defaults.Unity
{
    public sealed class TutorialInputShield : MonoBehaviour
    {
        [SerializeField] CanvasGroup shieldGroup;

        public bool RestrictMode { get; set; }
        public List<RectTransform> AllowedTargets { get; } = new List<RectTransform>();

        public void SetShieldActive(bool active)
        {
            if (shieldGroup == null) return;
            shieldGroup.blocksRaycasts = active;
            shieldGroup.alpha = active ? shieldGroup.alpha : 0f;
        }

        public bool IsRaycastLocationValid(Vector2 screenPosition, Camera eventCamera)
        {
            if (!RestrictMode) return false;

            for (int i = 0; i < AllowedTargets.Count; i++)
            {
                RectTransform rect = AllowedTargets[i];
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, eventCamera))
                    return true;
            }

            return false;
        }
    }
}
