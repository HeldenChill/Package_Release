using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>
    /// Boards that arrive and leave one by one. The sprites must share one texture; their ends keep their shape
    /// on wide screens, only the middle stretches.
    /// </summary>
    public sealed class BoardsPanel : WindGraphic
    {
        // Out of order on purpose, so the boards look blown rather than dealt.
        private static readonly float[] Lags = { .1f, .02f, .14f, .06f, 0f, .12f, .04f, .16f, .08f };

        [SerializeField] private Sprite[] boards = System.Array.Empty<Sprite>();
        [SerializeField] private float rowHeight = 216f, boardHeight = 270f;
        [Tooltip("Width the sprites were drawn for, and the part at each end that must not stretch.")]
        [SerializeField] private float artWidth = 1420f, endWidth = 160f;
        [SerializeField] private float tilt = .07f, rattle = 3f;

        public override Texture mainTexture =>
            boards.Length > 0 && boards[0] != null ? boards[0].texture : s_WhiteTexture;

        internal void Configure(Sprite[] sprites) => boards = sprites;

        protected override void Draw(VertexHelper mesh, in WindFrame frame, Rect rect)
        {
            if (boards.Length == 0) return;
            float width = rect.width + 2f * Margin;
            int count = Mathf.CeilToInt((rect.height + 16f) / rowHeight);
            float shake = rattle * frame.Strength * WindPose.Bell((frame.Out + .08f) / .12f);

            for (int i = 0; i < count; i++)
            {
                float p = frame.Position(Lags[i % Lags.Length]);
                if (p <= -1f || p >= 1f) continue;
                float angle = p * tilt * (i % 2 == 0 ? 1f : -1f);
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var up = new Vector2(-along.y, along.x) * (boardHeight / 2f);
                var centre = new Vector2(rect.center.x + p * width,
                    rect.yMax + 16f - i * rowHeight - boardHeight / 2f - shake * Mathf.Sin(frame.Time * 38f + i * 2f));

                Vector4 uv = Uv(boards[i % boards.Length]);
                float end = endWidth / artWidth * (uv.z - uv.x), middle = width - 2f * endWidth;
                Vector2 offset = along * ((width - endWidth) / 2f), half = along * (endWidth / 2f);
                Quad(mesh, centre - offset, half, up, new Vector4(uv.x, uv.y, uv.x + end, uv.w), color);
                Quad(mesh, centre, along * (middle / 2f), up, new Vector4(uv.x + end, uv.y, uv.z - end, uv.w), color);
                Quad(mesh, centre + offset, half, up, new Vector4(uv.z - end, uv.y, uv.z, uv.w), color);
            }
        }
    }
}
