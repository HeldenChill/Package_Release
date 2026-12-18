using UnityEngine;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>
    /// Wind lines with a few curls, and small things carried along (leaves, petals). All sprites must share one
    /// texture. Use one in front of the panel and, if wanted, one behind it for depth.
    /// </summary>
    public sealed class WindFx : WindGraphic
    {
        /// <summary>Front draws the lines and half of the bits; Back draws the other half.</summary>
        public enum Layer { Front, Back }

        private struct Streak { public float Y, Delay, Length, Width, Sway, Phase, Radius, LoopAt; public bool Loop; }
        private struct Bit { public float Y, Delay, Scale, Arc, Spin, Phase, Time; public int Kind; }

        private const float ArtHeight = 1920f;
        private static readonly Streak[] Streaks = MakeStreaks();
        private static readonly Bit[] Bits = MakeBits();

        [SerializeField] private Layer layer;
        [Tooltip("Cross-section of a wind line, drawn along the V axis. The line itself is the middle 40 percent.")]
        [SerializeField] private Sprite streak;
        [SerializeField] private Sprite[] bits = System.Array.Empty<Sprite>();
        [Tooltip("Canvas units per sprite pixel.")]
        [SerializeField] private float bitScale = 1f;

        public override Texture mainTexture =>
            streak != null ? streak.texture : bits.Length > 0 && bits[0] != null ? bits[0].texture : s_WhiteTexture;

        internal void Configure(Sprite line, Sprite[] carried, Layer drawn)
        {
            streak = line;
            bits = carried;
            layer = drawn;
        }

        protected override void Draw(VertexHelper mesh, in WindFrame frame, Rect rect)
        {
            // The gusts never overlap: the first has passed before the second can start.
            float t = frame.Out >= -WindPose.OutLead ? frame.Out + WindPose.OutLead : frame.Time;
            if (layer == Layer.Front) DrawStreaks(mesh, t, frame.Strength, rect);
            DrawBits(mesh, t, frame.Strength, rect);
        }

        private void DrawStreaks(VertexHelper mesh, float t, float strength, Rect rect)
        {
            Vector4 uv = Uv(streak);
            float u = (uv.x + uv.z) / 2f, stretch = rect.height / ArtHeight;
            foreach (Streak s in Streaks)
            {
                float p = (t - s.Delay) / .62f;
                if (p <= 0f || p >= 1f) continue;
                Color tint = color;
                tint.a *= Mathf.Min(1f, strength + .1f) * Mathf.Min(1f, (1f - p) * 4f);

                int segments = s.Loop ? 60 : 24, first = mesh.currentVertCount;
                float tail = Mathf.Lerp(-60f, rect.width + 60f + s.Length, p) - s.Length;
                Vector2 before = Point(s, tail - 8f, stretch);
                for (int i = 0; i <= segments; i++)
                {
                    float k = (float)i / segments;
                    Vector2 at = Point(s, tail + s.Length * k, stretch);
                    Vector2 way = (at - before).normalized;
                    before = at;
                    float line = Mathf.Sin(Mathf.PI * Mathf.Pow(k, .75f)) * s.Width * (.6f + .5f * strength);
                    Vector2 side = new Vector2(-way.y, way.x) * (line * 1.25f + 1f);
                    var centre = new Vector2(rect.xMin + at.x, rect.yMax + at.y);
                    mesh.AddVert(centre - side, tint, new Vector2(u, uv.y));
                    mesh.AddVert(centre + side, tint, new Vector2(u, uv.w));
                    if (i == 0) continue;
                    int b = first + i * 2;
                    mesh.AddTriangle(b - 2, b - 1, b + 1);
                    mesh.AddTriangle(b - 2, b + 1, b);
                }
            }
        }

        /// <summary>Canvas units from the top left corner, y up.</summary>
        private static Vector2 Point(in Streak s, float x, float stretch)
        {
            float y = s.Y * stretch + Mathf.Sin(x * .0042f + s.Phase) * s.Sway;
            if (s.Loop)
            {
                float turn = Mathf.Clamp01((x - s.LoopAt) / 300f) * 2f * Mathf.PI;
                x += s.Radius * 1.5f * Mathf.Sin(turn);
                y -= s.Radius * (1f - Mathf.Cos(turn));
            }
            return new Vector2(x, -y);
        }

        private void DrawBits(VertexHelper mesh, float t, float strength, Rect rect)
        {
            if (bits.Length == 0) return;
            float stretch = rect.height / ArtHeight;
            for (int i = layer == Layer.Front ? 0 : 1; i < Bits.Length; i += 2)
            {
                if ((float)i / Bits.Length > strength * .75f) break;
                Bit b = Bits[i];
                float p = (t - b.Delay) / b.Time;
                if (p <= 0f || p >= 1f) continue;
                Sprite sprite = bits[b.Kind % bits.Length];
                if (sprite == null) continue;

                float y = b.Y * stretch + b.Arc * Mathf.Sin(p * Mathf.PI * .9f) + Mathf.Sin(p * 9f + b.Phase) * 26f;
                float angle = -(b.Phase + b.Spin * p);
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 half = sprite.rect.size * (bitScale * b.Scale / 2f);
                half.y *= .35f + .65f * Mathf.Abs(Mathf.Cos(p * 7f + b.Phase));   // tumbling
                Quad(mesh, new Vector2(rect.xMin + Mathf.Lerp(-120f, rect.width + 120f, p), rect.yMax - y),
                    way * half.x, new Vector2(-way.y, way.x) * half.y, Uv(sprite), color);
            }
        }

        // ---------- fixed random layout ----------

        private struct Dice
        {
            private uint state;
            public Dice(uint seed) => state = seed;
            public float Next()
            {
                state = unchecked(state * 1664525u + 1013904223u);
                return state / 4294967296f;
            }
        }

        private static Streak[] MakeStreaks()
        {
            var dice = new Dice(12);
            var made = new Streak[13];
            for (int i = 0; i < made.Length; i++)
                made[i] = new Streak
                {
                    Y = 90f + i / 13f * 1800f + (dice.Next() - .5f) * 90f, Delay = dice.Next() * .3f,
                    Length = 520f + dice.Next() * 620f, Width = 7f + dice.Next() * 9f, Sway = 22f + dice.Next() * 46f,
                    Phase = dice.Next() * 2f * Mathf.PI, Loop = i % 3 == 1,
                    Radius = 70f + dice.Next() * 55f, LoopAt = 250f + dice.Next() * 500f,
                };
            return made;
        }

        private static Bit[] MakeBits()
        {
            var dice = new Dice(55);
            var made = new Bit[46];
            for (int i = 0; i < made.Length; i++)
                made[i] = new Bit
                {
                    Y = dice.Next() * ArtHeight, Delay = dice.Next() * .5f, Kind = i % 6, Scale = .6f + dice.Next() * .9f,
                    Arc = (dice.Next() - .5f) * 420f, Spin = (dice.Next() - .5f) * 16f,
                    Phase = dice.Next() * 2f * Mathf.PI, Time = .55f + dice.Next() * .4f,
                };
            return made;
        }
    }
}
