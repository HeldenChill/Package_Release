using UnityEngine;

namespace Hung.Feel.Unity
{
    /// <summary>
    /// Entry point for feel. Timelines tick through a hidden <see cref="FeelDriver"/> (Scaled by default; <c>SetUnscaled</c> for UI that runs while paused).
    /// Tests assign <see cref="Runner"/> a fresh runner and tick it by hand.
    /// </summary>
    public static class Feel
    {
        static FeelRunner runner = new FeelRunner();

        public static FeelRunner Runner
        {
            get => runner;
            set => runner = value ?? new FeelRunner();
        }

        /// <summary>New timeline; a playing timeline with the same id is killed without completing.</summary>
        public static FeelTimeline Timeline(object id = null) => runner.Create(id);

        public static void Kill(object id, bool complete = false) => runner.KillById(id, complete);

        public static void Play(this FeelTimeline timeline)
        {
            if (Application.isPlaying) FeelDriver.Ensure();
            runner.Play(timeline);
        }

        // Domain reload is off in some projects: nothing may survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay()
        {
            runner.Clear();
            runner = new FeelRunner();
        }
    }
}
