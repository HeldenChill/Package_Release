using UnityEngine;

namespace Hung.UI
{
    /// <summary>
    /// Timing of the wind transition, as pure functions. <c>time</c> runs from the start of the intro and keeps
    /// running while loading; <c>outTime</c> is 0 when the panel starts to leave and negative before that.
    /// </summary>
    public static class WindPose
    {
        public const float InStart = .18f, InTime = .6f, OutTime = .58f;
        /// <summary>Largest delay a part of a panel may have and still cover in time.</summary>
        public const float MaxLag = .2f;
        /// <summary>The second gust blows this long before the panel moves.</summary>
        public const float OutLead = .16f;
        /// <summary>Time for the last leaves to fly off.</summary>
        public const float OutTail = .5f;
        public const float IntroTime = InStart + InTime + MaxLag;
        public const float OutroTime = OutLead + OutTime + OutTail;

        /// <summary>-1 is off screen on the left, 0 covers the screen, 1 is off screen on the right.</summary>
        public static float Position(float time, float outTime, float lag) =>
            outTime < 0f ? BackOut(Mathf.Clamp01((time - InStart - lag) / InTime)) - 1f
                : BackIn(Mathf.Clamp01((outTime - lag) / OutTime));

        /// <summary>How hard the wind blows, 0 to about 1.</summary>
        public static float Gust(float time, float outTime) => Bell((time - .45f) / .32f) + Bell((outTime - .2f) / .34f);

        internal static float Bell(float x) => Mathf.Exp(-x * x);

        private static float BackOut(float p)
        {
            const float s = .7f;
            p -= 1f;
            return 1f + p * p * ((s + 1f) * p + s);
        }

        private static float BackIn(float p)
        {
            const float s = .9f;
            return p * p * ((s + 1f) * p - s);
        }
    }

    /// <summary>One moment of the transition.</summary>
    public readonly struct WindFrame
    {
        public readonly float Time, Out, Gust, Strength, Progress;

        public WindFrame(float time, float outTime, float strength, float progress)
        {
            Time = time;
            Out = outTime;
            Strength = strength;
            Progress = progress;
            Gust = WindPose.Gust(time, outTime);
        }

        public float Position(float lag) => WindPose.Position(Time, Out, lag);
    }

    /// <summary>Anything under a <see cref="WindTransition"/> that moves with it.</summary>
    public interface IWindPart
    {
        void Sample(in WindFrame frame);
    }
}
