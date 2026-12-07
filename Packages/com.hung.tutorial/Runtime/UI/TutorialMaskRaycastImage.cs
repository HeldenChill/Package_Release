using System.Collections.Generic;
using UnityEngine;

namespace Hung.UI
{
    /// <summary>Callout background mask: a raycast-blocking image whose pass-through holes
    /// (the highlighted targets) are replaced at runtime by <see cref="CallOutCanvas.SetMasks"/>.</summary>
    public class TutorialMaskRaycastImage : global::Hung.Base.MaskRaycastImage
    {
        public void SetMaskTargets(IReadOnlyList<RectTransform> targets)
        {
            maskRectTfs ??= new List<RectTransform>();
            maskRectTfs.Clear();
            if (targets == null) return;
            for (int i = 0; i < targets.Count; i++)
                if (targets[i] != null) maskRectTfs.Add(targets[i]);
        }
    }
}
