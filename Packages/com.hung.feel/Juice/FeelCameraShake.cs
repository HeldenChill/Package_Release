using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>The game's camera: performs a shake request (e.g. a Cinemachine impulse).</summary>
    public interface IFeelCameraShakeSink
    {
        void Shake(float amplitude, float frequency, float duration);
    }

    /// <summary>
    /// Camera shake requests. The kit owns no camera: the game registers a sink, the last registered
    /// sink wins, and a request with no sink is a silent no-op.
    /// </summary>
    public static class FeelCameraShake
    {
        static IFeelCameraShakeSink sink;

        public static void Register(IFeelCameraShakeSink shakeSink) => sink = shakeSink;

        public static void Unregister(IFeelCameraShakeSink shakeSink)
        {
            if (ReferenceEquals(sink, shakeSink)) sink = null;
        }

        public static void Play(float amplitude, float duration, float frequency = 100f)
        {
            sink?.Shake(amplitude, frequency, duration);
        }

        internal static void ResetForTests() => sink = null;

        // Domain reload is off in some projects: nothing may survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() => sink = null;
    }
}
