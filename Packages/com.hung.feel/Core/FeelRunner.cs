using System.Collections.Generic;

namespace Hung.Feel
{
    /// <summary>Owns a <see cref="FeelClock"/> and the playing timelines. Tick it once per frame.</summary>
    public sealed class FeelRunner
    {
        readonly List<FeelTimeline> active = new List<FeelTimeline>();

        public FeelClock Clock { get; } = new FeelClock();

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < active.Count; i++) if (active[i].IsPlaying) n++;
                return n;
            }
        }

        /// <summary>New timeline. A playing timeline with the same non-null id is killed without completing.</summary>
        public FeelTimeline Create(object id = null)
        {
            if (id != null) KillById(id);
            return new FeelTimeline(id);
        }

        public void Play(FeelTimeline timeline)
        {
            if (timeline == null) return;
            timeline.Start();
            if (timeline.IsPlaying && !active.Contains(timeline)) active.Add(timeline);
        }

        public void Tick(float realDt, float gameScale = 1f)
        {
            Clock.Tick(realDt, gameScale);
            int count = active.Count;
            for (int i = 0; i < count && i < active.Count; i++)
            {
                FeelTimeline tl = active[i];
                if (tl.GuardFailed) { tl.Kill(); continue; }
                tl.Advance(tl.Unscaled ? Clock.UnscaledDt : Clock.SimDt);
            }
            int w = 0;
            for (int r = 0; r < active.Count; r++)
            {
                if (!active[r].IsPlaying) continue;
                active[w++] = active[r];
            }
            if (w < active.Count) active.RemoveRange(w, active.Count - w);
        }

        public void KillById(object id, bool complete = false)
        {
            if (id == null) return;
            for (int i = 0; i < active.Count; i++)
                if (active[i].IsPlaying && Equals(active[i].Id, id)) active[i].Kill(complete);
        }

        /// <summary>Kills every timeline without completing and forgets them.</summary>
        public void Clear()
        {
            for (int i = 0; i < active.Count; i++) active[i].Kill();
            active.Clear();
        }
    }
}
