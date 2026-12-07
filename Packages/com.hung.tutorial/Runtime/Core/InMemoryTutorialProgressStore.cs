using System;

namespace Hung.Tutorial.Core
{
    /// <summary>
    /// Non-persistent ITutorialProgressStore. Exists for demos and isolated test harnesses that
    /// need progress semantics without touching any real save.
    ///
    /// Added in P8.3 when the PlayerPrefs default store was deleted (owner decision D4): the
    /// sample and two test harnesses only ever needed an isolated store, never a durable one.
    /// </summary>
    public sealed class InMemoryTutorialProgressStore : ITutorialProgressStore
    {
        private TutorialProgress current = new TutorialProgress();

        public TutorialProgress Load() => current.Clone();

        public void Save(TutorialProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            current = progress.Clone();
        }
    }
}
