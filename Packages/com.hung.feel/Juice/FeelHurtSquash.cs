using Hung.Feel.Unity;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Squash on a hit, centred on the visible body via <see cref="FeelPivot"/>. A new hit restarts the
    /// squash from the same rest scale. Unscaled time, dt clamped to 0.05 s per frame.
    /// </summary>
    public sealed class FeelHurtSquash : MonoBehaviour
    {
        private Transform _target;
        private Vector3 _restScale;
        private float _amp;
        private float _duration;
        private float _elapsed;
        private bool _running;

        public static void Play(Component host, Transform target, float amp, float duration)
        {
            if (host == null || target == null) return;
            var squash = host.GetComponent<FeelHurtSquash>();
            if (squash == null) squash = host.gameObject.AddComponent<FeelHurtSquash>();
            if (!squash._running)
            {
                squash._target = target;
                squash._restScale = target.localScale;
                FeelPivot.Begin(target);
                squash._running = true;
            }
            squash._amp = amp;
            squash._duration = Mathf.Max(0.001f, duration);
            squash._elapsed = 0f;
        }

        private void LateUpdate()
        {
            if (!_running) return;
            _elapsed += Mathf.Min(FeelTime.UnscaledDelta, 0.05f);
            float k = _elapsed / _duration;
            if (k >= 1f || _target == null)
            {
                Stop();
                return;
            }
            FeelSquash.Squash(k, _amp, out float sx, out float sy);
            _target.localScale = new Vector3(_restScale.x * sx, _restScale.y * sy, _restScale.z);
            FeelPivot.Apply(_target);
        }

        private void OnDisable() => Stop();

        private void Stop()
        {
            if (!_running) return;
            _running = false;
            if (_target == null) return;
            _target.localScale = _restScale;
            FeelPivot.Apply(_target);
            FeelPivot.End(_target);
        }
    }
}
