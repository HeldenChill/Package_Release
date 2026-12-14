using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>Geometry and timing for <see cref="DamageNumberMerge"/>.</summary>
    public class DamageNumberMergeConfig
    {
        public Vector3 AnchorOffset = new Vector3(0f, 0.6f, -2f);
        public float SplitDuration = 0.15f;
        public float SplitHorizontalOffset = 0.35f;
        public float SplitVerticalBump = 0.05f;
        public float FanMoveDuration = 0.12f;
        public float EmergenceDuration = 0.12f;
        public Vector3 FanSlot3Offset = new Vector3(0f, 0.25f, 0f);
        public Vector3 FanSlot4Offset = new Vector3(0.55f, 0.1f, 0f);
    }
}
