using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>
    /// A blanket that ripples as the wind drags it. The texture spans the panel's full width, edges and soft
    /// shadow included, and repeats down the screen (wrap mode Repeat on V).
    /// </summary>
    public sealed class ClothPanel : WindGraphic
    {
        private const int Columns = 32, Rows = 28;
        private const int Folds = 7;

        [SerializeField] private Texture texture;
        [Tooltip("Height of one texture repeat, in canvas units.")]
        [SerializeField] private float repeatHeight = 283f;
        [Tooltip("Delay of the top and the bottom edge, at most 0.2 s.")]
        [SerializeField, Range(0f, WindPose.MaxLag)] private float topLag = 0f, bottomLag = .2f;
        [SerializeField] private float ripple = 52f, rippleFrequency = 7f;
        [SerializeField, Range(0f, 1f)] private float foldShade = .26f;

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        internal void Configure(Texture cloth) => texture = cloth;

        protected override void Draw(VertexHelper mesh, in WindFrame frame, Rect rect)
        {
            float first = frame.Position(topLag), last = frame.Position(bottomLag);
            if (Mathf.Max(first, last) <= -1f || Mathf.Min(first, last) >= 1f) return;

            float width = rect.width + 2f * Margin, t = frame.Time;
            float gust = Mathf.Min(1f, frame.Gust);
            float amplitude = ripple * frame.Strength * (.18f + .95f * frame.Gust);
            float shade = foldShade * (.45f + .55f * gust);
            Color tint = color;

            // Folds are a sine along the row. Turning a vector by a fixed step gives it without a sine per vertex.
            const float foldStep = Folds * 2f * Mathf.PI / Columns;
            float turnCos = Mathf.Cos(foldStep), turnSin = Mathf.Sin(foldStep);

            for (int j = 0; j <= Rows; j++)
            {
                float v = (float)j / Rows;
                float wave = Mathf.Sin(v * rippleFrequency - t * 13f) + .45f * Mathf.Sin(v * rippleFrequency * 2.3f - t * 19f + 1f);
                float left = rect.xMin - Margin + frame.Position(Mathf.Lerp(topLag, bottomLag, v)) * width
                    + Mathf.Clamp(amplitude * wave, 50f - Margin, Margin - 50f);
                float y = rect.yMax - v * rect.height;
                float phase = (.12f * Mathf.Sin(v * 4f + t) - t * 1.5f) * 2f * Mathf.PI;
                float foldCos = Mathf.Cos(phase), foldSin = Mathf.Sin(phase);
                for (int i = 0; i <= Columns; i++)
                {
                    float u = (float)i / Columns;
                    float light = 1f - shade * Mathf.Max(0f, foldSin);
                    float next = foldSin * turnCos + foldCos * turnSin;
                    foldCos = foldCos * turnCos - foldSin * turnSin;
                    foldSin = next;
                    var c = new Color(tint.r * light, tint.g * light, tint.b * light, tint.a);
                    mesh.AddVert(new Vector3(left + u * width, y), c, new Vector2(u, -v * rect.height / repeatHeight));
                }
            }
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Columns; i++)
                {
                    int a = j * (Columns + 1) + i, b = a + Columns + 1;
                    mesh.AddTriangle(a, a + 1, b + 1);
                    mesh.AddTriangle(a, b + 1, b);
                }
        }
    }
}
