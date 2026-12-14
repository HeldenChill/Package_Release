using Hung.Feel.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Hung.Feel.Tests
{
    public sealed class FeelTextLayersTests
    {
        GameObject go;
        TextMeshProUGUI text;
        Material made;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Text", typeof(RectTransform));
            text = go.AddComponent<TextMeshProUGUI>();
        }

        [TearDown]
        public void TearDown()
        {
            if (made != null) Object.DestroyImmediate(made);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GlowAlphaFor_Grey_Is35Percent()
        {
            Assert.AreEqual(0.35f, FeelTextLayers.GlowAlphaFor(Color.grey, 1f), 1e-3f);
        }

        [Test]
        public void GlowAlphaFor_Saturated_IsFull()
        {
            Assert.AreEqual(0.8f, FeelTextLayers.GlowAlphaFor(Color.red, 0.8f), 1e-3f);
        }

        [Test]
        public void Style_Face_SetsGradient_NoDilate()
        {
            made = FeelTextLayers.Style(text, FeelTextLayers.Kind.Face, Color.red, new FeelTextLayers.Settings());
            Assert.IsTrue(text.enableVertexGradient);
            Assert.AreEqual(0f, made.GetFloat("_FaceDilate"), 1e-5f);
            Assert.AreEqual(0f, made.GetFloat("_OutlineWidth"), 1e-5f);
        }

        [Test]
        public void Style_Stroke_DilatesDark()
        {
            made = FeelTextLayers.Style(text, FeelTextLayers.Kind.Stroke, Color.red, new FeelTextLayers.Settings { Stroke = 0.3f });
            Assert.AreEqual(0.3f, made.GetFloat("_FaceDilate"), 1e-5f);
            Assert.AreEqual(FeelTextLayers.Dark.linear, text.color);
        }

        [Test]
        public void Style_Glow_SetsOutlineWidthAndSoftness()
        {
            made = FeelTextLayers.Style(text, FeelTextLayers.Kind.Glow, Color.red,
                new FeelTextLayers.Settings { GlowWidth = 0.2f, GlowSoftness = 0.4f, GlowAlpha = 1f });
            Assert.AreEqual(0.2f, made.GetFloat("_OutlineWidth"), 1e-5f);
            Assert.AreEqual(0.4f, made.GetFloat("_OutlineSoftness"), 1e-5f);
        }
    }
}
