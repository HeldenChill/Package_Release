using Hung.AutoTest;
using System.Collections;
using Hung.Tutorial.Kit;
using UnityEngine;

namespace Hung.Tutorial.AutoTest
{
    /// <summary>
    /// Resolves tutorial semantic source/destination targets, then delegates drag gesture
    /// sequencing (initialize/begin/move/drop/end/up) and cancellation to
    /// AutoTestEventSystemPointerDriver — the same event path a real touch/mouse drag drives.
    /// </summary>
    public sealed class EventSystemDragActionExecutor
    {
        readonly TutorialTargetResolver _resolver;
        AutoTestEventSystemPointerDriver _driver;

        public EventSystemDragActionExecutor(TutorialTargetResolver resolver)
        {
            _resolver = resolver;
        }

        public void Cancel() => _driver?.Cancel();

        public IEnumerator Drag(string sourceKey, string destinationKey, int moveFrames)
        {
            if (!TutorialSemanticTargetGuard.TryResolveGameObject(_resolver, sourceKey, out GameObject source) ||
                !TutorialSemanticTargetGuard.TryResolveGameObject(_resolver, destinationKey, out GameObject destination))
                yield break;

            Vector2 startScreen = RectTransformUtility.WorldToScreenPoint(null, source.transform.position);
            Vector2 endScreen = RectTransformUtility.WorldToScreenPoint(null, destination.transform.position);

            _driver = new AutoTestEventSystemPointerDriver();
            IEnumerator driverRoutine = _driver.Drag(source, startScreen, destination, endScreen, moveFrames);
            while (driverRoutine.MoveNext())
            {
                // Cancel() dispatches endDrag/up and clears IsDragging inline; stop pumping so
                // the driver's own completion path never runs a second time after a cancel.
                if (!_driver.IsDragging)
                    break;
                yield return driverRoutine.Current;
            }
            _driver = null;
        }
    }
}
