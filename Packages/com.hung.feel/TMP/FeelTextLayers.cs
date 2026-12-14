using TMPro;
using UnityEngine;

namespace Hung.Feel.Text
{
    /// <summary>
    /// Shared look of the choose skill feel texts (pick buff text and rarity banner): a soft rarity glow, a hard
    /// dark drop shadow, a dark stroke and a gradient face, as in the Feel Lab demo (.tx).
    /// A TMP outline is centred on the glyph edge and covers the inner half of the face, so a thick outline
    /// makes the letters hollow. The stroke is therefore its own dilated dark text under an untouched face,
    /// and one line is four stacked texts: glow, shadow, stroke, face (back to front).
    /// </summary>
    public static class FeelTextLayers
    {
        public enum Kind { Glow, Shadow, Stroke, Face }

        public static readonly Color Dark = new Color32(0x14, 0x09, 0x0d, 255);

        public struct Settings
        {
            public float Stroke;
            public float GlowWidth;
            public float GlowSoftness;
            public float GlowAlpha;
            public float GradTopWhite;
            public float GradBottomBlack;
        }

        /// <summary>
        /// Glow strength for a colour. A pale or grey colour has the same brightness as its glow, so the halo
        /// turns into a fog around the letters; fade the glow with the saturation.
        /// </summary>
        public static float GlowAlphaFor(Color col, float baseAlpha)
        {
            Color.RGBToHSV(col, out _, out float s, out _);
            return baseAlpha * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(s * 1.5f));
        }

        /// <summary>
        /// Styles one layer on its own material instance and returns that instance (the caller destroys it).
        /// TMP vertex and material colours are not gamma converted in this Linear project: they go through .linear.
        /// </summary>
        public static Material Style(TMP_Text t, Kind kind, Color col, in Settings s)
        {
            Material m = t.fontMaterial;
            // The shared banner material bakes UNDERLAY_ON; the layers do not use it.
            if (m.HasProperty("_UnderlayColor")) m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0f));
            switch (kind)
            {
                case Kind.Face:
                {
                    t.color = Color.white;
                    Color top = Color.Lerp(col, Color.white, s.GradTopWhite).linear;
                    Color bottom = Color.Lerp(col, Color.black, s.GradBottomBlack).linear;
                    t.enableVertexGradient = true;
                    t.colorGradient = new VertexGradient(top, top, bottom, bottom);
                    SetOutline(m, Dark.linear, 0f, 0f);
                    m.SetFloat("_FaceDilate", 0f);
                    break;
                }
                case Kind.Shadow:
                case Kind.Stroke:
                {
                    t.enableVertexGradient = false;
                    t.color = Dark.linear;
                    SetOutline(m, Dark.linear, 0f, 0f);
                    m.SetFloat("_FaceDilate", s.Stroke);
                    break;
                }
                default:
                {
                    Color g = col.linear;
                    float a = GlowAlphaFor(col, s.GlowAlpha);
                    t.enableVertexGradient = false;
                    t.color = new Color(g.r, g.g, g.b, a);
                    SetOutline(m, new Color(g.r, g.g, g.b, a), s.GlowWidth, s.GlowSoftness);
                    break;
                }
            }
            t.UpdateMeshPadding();
            return m;
        }

        static void SetOutline(Material m, Color colour, float width, float softness)
        {
            m.SetColor("_OutlineColor", colour);
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_OutlineSoftness", softness);
        }
    }
}
