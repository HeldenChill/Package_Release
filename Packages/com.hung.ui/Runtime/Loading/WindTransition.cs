using System;
using UnityEngine;

namespace Hung.UI
{
    /// <summary>
    /// A gust blows a panel in from the left; a second gust blows it out to the right. Put panels,
    /// <see cref="WindFx"/> and any other <see cref="IWindPart"/> below it. Uses unscaled time.
    /// </summary>
    public sealed class WindTransition : UITransition
    {
        private const float MaxStep = 1f / 30f;

        [SerializeField, Range(.3f, 1.6f)] private float strength = 1f;

        private IWindPart[] parts;
        private LoadingScreen screen;
        private Action done;
        private float time, outTime;
        private bool running;

        public override void PlayIntro(Action onComplete)
        {
            done = onComplete;
            running = true;
            Sample(0f, -1f);
        }

        public override void PlayOutro(Action onComplete)
        {
            done = onComplete;
            running = true;
            Sample(time, -WindPose.OutLead);
        }

        public override void Interrupt()
        {
            // Parts stay as they are: this also runs while the screen is being destroyed. PlayIntro resets them.
            done = null;
            running = false;
            time = 0f;
            outTime = -1f;
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        internal void Advance(float dt)
        {
            if (!running) return;
            dt = Mathf.Min(dt, MaxStep);   // a stalled frame must not skip the motion
            bool leaving = outTime > -1f;
            Sample(time + dt, leaving ? outTime + dt : outTime);

            if (leaving ? outTime < WindPose.OutTime + WindPose.OutTail : time < WindPose.IntroTime) return;
            if (leaving) running = false;
            Action callback = done;
            done = null;
            callback?.Invoke();
        }

        /// <summary>Shows one moment; see <see cref="WindPose"/> for the two clocks.</summary>
        public void Sample(float atTime, float atOutTime)
        {
            time = atTime;
            outTime = atOutTime;
            if (parts == null)
            {
                parts = GetComponentsInChildren<IWindPart>(true);
                screen = GetComponent<LoadingScreen>();
            }
            var frame = new WindFrame(time, outTime, strength, screen != null ? screen.Progress : 0f);
            foreach (IWindPart part in parts) part.Sample(frame);
        }
    }
}
