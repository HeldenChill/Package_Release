using UnityEngine;

namespace Hung.Feel.Unity
{
    /// <summary>
    /// Unscaled feel time that ignores hit-stop and pause. During a fixed-step capture
    /// (Time.captureDeltaTime > 0) it advances exactly captureDeltaTime per frame, because Unity does
    /// not apply captureDeltaTime to the unscaled clock.
    /// </summary>
    public static class FeelTime
    {
        static FeelCaptureTimeline timeline;

        public static bool Capturing => Time.captureDeltaTime > 0f;
        public static float UnscaledDelta => Capturing ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        public static float UnscaledNow => timeline.Read(Capturing,
            Capturing ? Time.frameCount * Time.captureDeltaTime : Time.unscaledTime);

        // Domain reload is off in some projects: nothing may survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() => timeline = default;
    }
}
