using System;
using System.Collections;
using System.Collections.Generic;

namespace Hung.Feel
{
    /// <summary>
    /// Manually ticked coroutine scheduler for scripted reveals (ported from PvM GachaClock).
    /// Ticked from a <see cref="FeelClock"/>: tweens follow its Scaled channel (speed, game time scale
    /// and hit-stop apply); sleeps, delays and signal waits follow real time. Units are seconds.
    /// </summary>
    public sealed class FeelRoutines
    {
        sealed class Routine
        {
            public readonly Stack<IEnumerator> Frames = new Stack<IEnumerator>();
            public bool Finished;
        }

        readonly List<Routine> routines = new List<Routine>();
        int signals;
        int wakes;

        const float Epsilon = 1e-5f;

        /// <summary>Skip mode: tweens cap at 0.06 s, sleeps at 0.03 s, signal waits end at once.</summary>
        public bool Fast;
        public float SimDt { get; private set; }
        public float RealDt { get; private set; }
        public int ActiveCount => routines.Count;

        /// <summary>Starts a routine and runs it to its first wait, as an async call does.</summary>
        public void Start(IEnumerator work)
        {
            var routine = new Routine();
            routine.Frames.Push(work);
            routines.Add(routine);
            Step(routine);
            if (routine.Finished) routines.Remove(routine);
        }

        /// <summary>Advances every routine by one frame of <paramref name="clock"/> (tick the clock first).</summary>
        public void Tick(FeelClock clock)
        {
            RealDt = clock.RealDt;
            SimDt = clock.SimDt;
            int count = routines.Count;
            for (int i = 0; i < count && i < routines.Count; i++)
                Step(routines[i]);

            int w = 0;
            for (int i = 0; i < routines.Count; i++)
                if (!routines[i].Finished) routines[w++] = routines[i];
            routines.RemoveRange(w, routines.Count - w);
        }

        static void Step(Routine routine)
        {
            while (!routine.Finished)
            {
                IEnumerator top = routine.Frames.Peek();
                if (!top.MoveNext())
                {
                    routine.Frames.Pop();
                    if (routine.Frames.Count == 0) routine.Finished = true;
                    continue;
                }

                if (top.Current is IEnumerator child)
                {
                    routine.Frames.Push(child);
                    continue;
                }

                return;
            }
        }

        public void Stop()
        {
            foreach (Routine routine in routines) routine.Finished = true;
            routines.Clear();
            Fast = false;
        }

        public void Signal() => signals++;

        public void WakeAll() => wakes++;

        public IEnumerator Tween(float seconds, Action<float> apply, Ease ease = null)
        {
            if (Fast) seconds = Math.Min(seconds, 0.06f);
            float elapsed = 0f;
            while (true)
            {
                yield return null;
                elapsed += SimDt;
                // Epsilon absorbs float drift: summed frame times (6 x 0.01) land just under the target.
                float k = seconds - elapsed <= Epsilon ? 1f : Clamp01(elapsed / seconds);
                apply(ease != null ? ease(k) : k);
                if (k >= 1f) yield break;
            }
        }

        public IEnumerator Sleep(float seconds)
        {
            if (Fast) seconds = Math.Min(seconds, 0.03f);
            int wake = wakes;
            float left = seconds;
            while (left > Epsilon && wake == wakes)
            {
                yield return null;
                left -= RealDt;
            }
        }

        /// <summary>A real-time delay that neither Fast nor WakeAll shortens once started.</summary>
        public IEnumerator Delay(float seconds)
        {
            float left = seconds;
            while (left > Epsilon)
            {
                yield return null;
                left -= RealDt;
            }
        }

        public IEnumerator WaitSignal(float timeoutSeconds)
        {
            if (Fast) yield break;
            int seen = signals;
            float left = timeoutSeconds;
            while (left > Epsilon && seen == signals && !Fast)
            {
                yield return null;
                left -= RealDt;
            }
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
