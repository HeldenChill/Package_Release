using UnityEngine;

namespace Hung.UI
{
    public readonly struct TutorialCalloutSettings
    {
        public static TutorialCalloutSettings Zero => default;

        public Vector2 Offset { get; }
        public Vector2 Padding { get; }

        public TutorialCalloutSettings(Vector2 offset, Vector2 padding)
        {
            Offset = offset;
            Padding = padding;
        }
    }
}
