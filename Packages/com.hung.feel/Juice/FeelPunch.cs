using System;
using Hung.Feel.Unity;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Squash-and-stretch punch and horizontal wobble on any RectTransform or Transform, on unscaled
    /// time (<see cref="FeelTime"/>) so hit-stop and pause never freeze it.
    /// </summary>
    public class FeelPunch : MonoBehaviour
    {
        private Vector3 _restScale = Vector3.one;
        private bool _hasRestScale;
        private Vector2 _restAnchoredPos;
        private bool _hasRestPos;
        private float _punchStart = -1f;
        private float _punchAmp;
        private float _punchDur = 0.38f;
        private bool _punchActive;
        private float _wobbleStart = -1f;
        private bool _wobbleActive;
        private RectTransform _rt;
        private Vector3 _pivotDelta;

        /// <summary>Clock seam; tests replace it.</summary>
        internal Func<float> Now = () => FeelTime.UnscaledNow;

        /// <summary>Multiplies every punch amplitude (a game's global "pop" tuning).</summary>
        public float PopScale { get; set; } = 1f;

        /// <summary>Wobble peak offset in local units.</summary>
        public float WobblePx { get; set; } = 18f;

        /// <summary>Local point the punch scales about (default: the transform's pivot).</summary>
        public Vector2 PivotOffset { get; set; }

        /// <summary>Seconds since the last <see cref="Punch"/> call, or -1 if never punched.</summary>
        public float LastPunchAge => _punchStart < 0f ? -1f : Now() - _punchStart;

        protected virtual void Awake()
        {
            _rt = transform as RectTransform;
            CaptureRestScale();
        }

        private void CaptureRestScale()
        {
            if (_hasRestScale) return;
            _restScale = transform.localScale;
            if (_restScale == Vector3.zero) _restScale = Vector3.one;
            _hasRestScale = true;
        }

        public void Punch(float amp = 0.22f, float dur = 0.38f)
        {
            CaptureRestScale();
            _punchStart = Now();
            _punchAmp = amp * PopScale;
            _punchDur = Mathf.Max(0.001f, dur);
            _punchActive = true;
        }

        public void Wobble()
        {
            if (_rt == null) _rt = transform as RectTransform;
            if (_rt != null && !_wobbleActive)
            {
                _restAnchoredPos = _rt.anchoredPosition;
                _hasRestPos = true;
            }
            _wobbleStart = Now();
            _wobbleActive = true;
        }

        private void LateUpdate() => Tick();

        internal void Tick()
        {
            if (_punchActive)
            {
                float k = (Now() - _punchStart) / _punchDur;
                if (k >= 1f)
                {
                    transform.localScale = _restScale;
                    _punchActive = false;
                }
                else
                {
                    FeelSquash.Squash(k, _punchAmp, out float sx, out float sy);
                    transform.localScale = new Vector3(_restScale.x * sx, _restScale.y * sy, _restScale.z);
                }
                ApplyPivotDelta();
            }
            if (_wobbleActive && _rt != null)
            {
                float age = Now() - _wobbleStart;
                if (age >= 0.35f)
                {
                    if (_hasRestPos) _rt.anchoredPosition = _restAnchoredPos;
                    _wobbleActive = false;
                }
                else
                {
                    float dx = FeelSquash.WobbleX(age, 0.35f, 3f, WobblePx);
                    _rt.anchoredPosition = new Vector2(_restAnchoredPos.x + dx, _restAnchoredPos.y);
                }
            }
        }

        // Scale about PivotOffset: shift by offset * (rest - current), replacing last frame's shift.
        private void ApplyPivotDelta()
        {
            Vector3 s = transform.localScale;
            var d = new Vector3(PivotOffset.x * (_restScale.x - s.x), PivotOffset.y * (_restScale.y - s.y), 0f);
            transform.localPosition += d - _pivotDelta;
            _pivotDelta = d;
        }

        public void Cancel(bool restorePose = true)
        {
            if (_punchActive)
            {
                _punchActive = false;
                if (restorePose && _hasRestScale)
                {
                    transform.localScale = _restScale;
                    ApplyPivotDelta();
                }
                _pivotDelta = Vector3.zero;
            }
            if (_wobbleActive)
            {
                _wobbleActive = false;
                if (restorePose && _rt != null && _hasRestPos)
                {
                    _rt.anchoredPosition = _restAnchoredPos;
                }
            }
        }

        private void OnDisable()
        {
            Cancel(restorePose: true);
            // Pooled objects can re-init with a fresh scale or side; clear cached rest state so a
            // previous life never poisons the next reuse.
            _hasRestScale = false;
            _hasRestPos = false;
        }
    }
}
