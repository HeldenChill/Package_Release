using System;
using System.Collections.Generic;

namespace Hung.Feel
{
    /// <summary>
    /// Beats at absolute times from the timeline start. A tween insert receives eased progress 0..1
    /// (above 1 on overshoot) and always ends with exactly one <c>apply(1f)</c>. Callbacks fire once.
    /// <see cref="OnComplete"/> fires exactly once on finish, skip or <c>Kill(true)</c>, never on
    /// <c>Kill(false)</c>.
    /// </summary>
    public sealed class FeelTimeline
    {
        struct Entry
        {
            public float At;
            public float Duration;
            public Ease Ease;
            public Action<float> Apply;
            public Action Callback;
            public bool Done;
        }

        readonly List<Entry> entries = new List<Entry>();
        bool sorted = true;
        bool completed;
        bool started;
        float delayLeft;
        Func<bool> guard;
        int loops = 1;
        LoopMode loopMode;
        bool reversed;

        internal FeelTimeline(object id) => Id = id;

        public object Id { get; }
        public float Duration { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool Unscaled { get; private set; }
        public int CompletedLoops { get; private set; }

        public event Action OnComplete;

        public FeelTimeline Insert(float at, float duration, Ease ease, Action<float> apply)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            Add(new Entry { At = Math.Max(0f, at), Duration = Math.Max(0f, duration), Ease = ease ?? Eases.Linear, Apply = apply });
            return this;
        }

        /// <summary>Runs on the Unscaled channel: game time scale and hit-stop do not apply. Before play only.</summary>
        public FeelTimeline SetUnscaled(bool unscaled = true)
        {
            ThrowIfStarted();
            Unscaled = unscaled;
            return this;
        }

        /// <summary>Starts the whole timeline <paramref name="seconds"/> later. Before play only.</summary>
        public FeelTimeline SetDelay(float seconds)
        {
            ThrowIfStarted();
            delayLeft = Math.Max(0f, seconds);
            return this;
        }

        /// <summary>Checked by the runner before each tick; returning false kills without completing. Before play only.</summary>
        public FeelTimeline SetGuard(Func<bool> alive)
        {
            ThrowIfStarted();
            guard = alive;
            return this;
        }

        /// <summary>
        /// Total passes (-1 = infinite; other values below 1 mean one pass). With <see cref="LoopMode.Yoyo"/>
        /// every second pass plays time-reversed. A zero-length timeline always plays once. Before play only.
        /// </summary>
        public FeelTimeline SetLoops(int count, LoopMode mode = LoopMode.Restart)
        {
            ThrowIfStarted();
            loops = count == -1 ? -1 : Math.Max(1, count);
            loopMode = mode;
            return this;
        }

        void ThrowIfStarted()
        {
            if (started) throw new InvalidOperationException("FeelTimeline settings must be set before Play.");
        }

        internal bool GuardFailed => guard != null && !guard();

        public FeelTimeline InsertCallback(float at, Action cb)
        {
            if (cb == null) throw new ArgumentNullException(nameof(cb));
            Add(new Entry { At = Math.Max(0f, at), Callback = cb });
            return this;
        }

        void Add(Entry e)
        {
            if (entries.Count > 0 && e.At < entries[entries.Count - 1].At) sorted = false;
            entries.Add(e);
            Duration = Math.Max(Duration, e.At + e.Duration);
        }

        internal void Start()
        {
            if (completed || IsPlaying) return;
            started = true;
            if (!sorted)
            {
                // Stable sort by time: equal times keep insert order.
                var copy = new List<Entry>(entries);
                entries.Clear();
                for (int i = 0; i < copy.Count; i++)
                {
                    int j = entries.Count;
                    while (j > 0 && entries[j - 1].At > copy[i].At) j--;
                    entries.Insert(j, copy[i]);
                }
                sorted = true;
            }
            IsPlaying = true;
        }

        internal void Advance(float dt)
        {
            if (!IsPlaying) return;
            if (delayLeft > 0f)
            {
                delayLeft -= dt;
                if (delayLeft > 0f) return;
                dt = -delayLeft;
                delayLeft = 0f;
            }
            while (true)
            {
                float now = Elapsed + dt;
                bool more = Duration > 0f && (loops == -1 || CompletedLoops + 1 < loops);
                Elapsed = more && now > Duration ? Duration : now;
                if (reversed) StepReversed(Elapsed); else StepForward(Elapsed);
                if (!IsPlaying) return;
                if (now < Duration) return;
                if (!more)
                {
                    CompletedLoops++;
                    Finish();
                    return;
                }
                // Next pass: carry the overflow so long frames keep loop timing exact.
                CompletedLoops++;
                dt = now - Duration;
                // Fold whole passes a huge dt (Skip, long hitch) would cross, keeping the last one
                // to play out; otherwise an infinite loop spins millions of passes in one tick.
                if (dt >= Duration)
                {
                    int whole = (int)Math.Min(dt / Duration, int.MaxValue / 2);
                    if (loops != -1) whole = Math.Min(whole, loops - 1 - CompletedLoops);
                    if (whole > 0)
                    {
                        CompletedLoops += whole;
                        dt -= whole * Duration;
                    }
                }
                Elapsed = 0f;
                reversed = loopMode == LoopMode.Yoyo && (CompletedLoops & 1) == 1;
                for (int i = 0; i < entries.Count; i++)
                {
                    Entry e = entries[i];
                    e.Done = false;
                    entries[i] = e;
                }
            }
        }

        void StepForward(float now)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (e.Done || now < e.At) continue;
                if (e.Callback != null)
                {
                    e.Done = true;
                    entries[i] = e;
                    e.Callback();
                }
                else
                {
                    float p = e.Duration <= 0f ? 1f : (now - e.At) / e.Duration;
                    if (p >= 1f)
                    {
                        e.Done = true;
                        entries[i] = e;
                        e.Apply(1f);
                    }
                    else
                    {
                        e.Apply(e.Ease(p));
                    }
                }
                if (!IsPlaying) return;
            }
        }

        // Time-reversed pass: the timeline is evaluated at Duration - now, so entries run last-to-first.
        void StepReversed(float now)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry e = entries[i];
                if (e.Done) continue;
                float start = Duration - (e.At + e.Duration);
                if (now < start) continue;
                if (e.Callback != null)
                {
                    e.Done = true;
                    entries[i] = e;
                    e.Callback();
                }
                else
                {
                    float q = e.Duration <= 0f ? 1f : (now - start) / e.Duration;
                    if (q >= 1f)
                    {
                        e.Done = true;
                        entries[i] = e;
                        e.Apply(0f);
                    }
                    else
                    {
                        e.Apply(e.Ease(1f - q));
                    }
                }
                if (!IsPlaying) return;
            }
        }

        /// <summary>Stops the timeline. With <paramref name="complete"/> every pending beat lands at its end first.</summary>
        public void Kill(bool complete = false)
        {
            if (!IsPlaying) return;
            if (!complete)
            {
                IsPlaying = false;
                return;
            }
            for (int i = 0; i < entries.Count && IsPlaying; i++)
            {
                Entry e = entries[i];
                if (e.Done) continue;
                e.Done = true;
                entries[i] = e;
                if (e.Callback != null) e.Callback(); else e.Apply(reversed ? 0f : 1f);
            }
            if (IsPlaying) Finish();
        }

        void Finish()
        {
            IsPlaying = false;
            if (completed) return;
            completed = true;
            OnComplete?.Invoke();
        }
    }
}
