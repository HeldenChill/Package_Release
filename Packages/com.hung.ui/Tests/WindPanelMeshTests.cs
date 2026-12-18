using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Hung.UI.Tests
{
    public sealed class WindPanelMeshTests
    {
        private GameObject go;
        private Texture2D texture;
        private Sprite sprite;
        private Mesh mesh;

        [SetUp]
        public void SetUp()
        {
            texture = new Texture2D(8, 8);
            sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * .5f);
            mesh = new Mesh();
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(mesh);
        }

        private T Make<T>(float width, float height) where T : WindGraphic
        {
            if (go != null) Object.DestroyImmediate(go);
            go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(CanvasRenderer));
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
            var graphic = go.AddComponent<T>();
            if (graphic is ClothPanel cloth) cloth.Configure(texture);
            if (graphic is BoardsPanel boards) boards.Configure(new[] { sprite, sprite });
            if (graphic is WindFx wind) wind.Configure(sprite, new[] { sprite }, WindFx.Layer.Front);
            return graphic;
        }

        private int Fill(WindGraphic graphic, float time, float outTime, float strength = 1f)
        {
            graphic.Sample(new WindFrame(time, outTime, strength, 0f));
            using var helper = new VertexHelper();
            graphic.Fill(helper);
            helper.FillMesh(mesh);
            return helper.currentVertCount;
        }

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            const float e = 1e-2f;
            return (d1 >= -e && d2 >= -e && d3 >= -e) || (d1 <= e && d2 <= e && d3 <= e);
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b) =>
            (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        private void AssertCovers(float width, float height, string label)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int i = 0; i < 24; i++)
                for (int j = 0; j < 40; j++)
                {
                    var p = new Vector2((i / 23f - .5f) * width, (j / 39f - .5f) * height);
                    bool hit = false;
                    for (int k = 0; k < t.Length && !hit; k += 3)
                        hit = Inside(p, v[t[k]], v[t[k + 1]], v[t[k + 2]]);
                    Assert.IsTrue(hit, $"gap at {p}: {label}");
                }
        }

        private static IEnumerable<TestCaseData> Screens()
        {
            foreach (var size in new[] { new Vector2(1080, 1920), new Vector2(1080, 2640), new Vector2(1440, 1920) })
                foreach (float strength in new[] { .3f, 1f, 1.6f })
                    yield return new TestCaseData(size.x, size.y, strength);
        }

        [TestCaseSource(nameof(Screens))]
        public void Cloth_covers_the_rect_at_full_cover(float width, float height, float strength) =>
            CoversWhileLoading(Make<ClothPanel>(width, height), width, height, strength);

        [TestCaseSource(nameof(Screens))]
        public void Boards_cover_the_rect_at_full_cover(float width, float height, float strength) =>
            CoversWhileLoading(Make<BoardsPanel>(width, height), width, height, strength);

        private void CoversWhileLoading(WindGraphic graphic, float width, float height, float strength)
        {
            foreach (float time in new[] { WindPose.IntroTime, 1.1f, 1.3f, 4f })
                foreach (float outTime in new[] { -1f, -WindPose.OutLead, -.08f, 0f })
                {
                    Fill(graphic, time, outTime, strength);
                    AssertCovers(width, height, $"time {time} out {outTime}");
                }
        }

        [Test]
        public void Nothing_is_drawn_before_start_and_after_end()
        {
            foreach (WindGraphic graphic in new[] { typeof(ClothPanel), typeof(BoardsPanel), typeof(WindFx) }
                         .SelectGraphic(this))
            {
                Assert.AreEqual(0, Fill(graphic, 0f, -1f), graphic.GetType().Name + " before");
                Assert.AreEqual(0, Fill(graphic, 5f, 2f), graphic.GetType().Name + " after");
            }
        }

        internal WindGraphic Make(System.Type type) =>
            type == typeof(ClothPanel) ? Make<ClothPanel>(1080, 1920)
            : type == typeof(BoardsPanel) ? Make<BoardsPanel>(1080, 1920) : (WindGraphic)Make<WindFx>(1080, 1920);

        [Test]
        public void Vertex_budget()
        {
            int Most(WindGraphic graphic)
            {
                int most = 0;
                for (int i = 0; i < 60; i++) most = Mathf.Max(most, Fill(graphic, i * .05f, i * .05f - 1.5f, 1.6f));
                return most;
            }
            int cloth = Most(Make<ClothPanel>(1080, 2640));
            int boards = Most(Make<BoardsPanel>(1080, 2640));
            int wind = Most(Make<WindFx>(1080, 2640));
            TestContext.WriteLine($"cloth {cloth}, boards {boards}, wind {wind}");
            Assert.Greater(cloth, 0);
            Assert.Greater(boards, 0);
            Assert.Greater(wind, 0);
            Assert.Less(cloth + wind, 2200);
            Assert.Less(boards + wind, 1500);
        }

        [Test]
        public void Filling_allocates_nothing_after_warm_up([Values(typeof(ClothPanel), typeof(BoardsPanel), typeof(WindFx))] System.Type type)
        {
            WindGraphic graphic = Make(type);
            using var helper = new VertexHelper();
            void Frames()
            {
                for (int i = 0; i < 30; i++)
                {
                    helper.Clear();
                    graphic.Sample(new WindFrame(i * .06f, i * .06f - 1f, 1f, 0f));
                    graphic.Fill(helper);
                }
            }
            Frames();
            Assert.That(Frames, Is.Not.AllocatingGCMemory());
        }
    }

    internal static class WindPanelMeshTestsExtensions
    {
        public static IEnumerable<WindGraphic> SelectGraphic(this System.Type[] types, WindPanelMeshTests owner)
        {
            foreach (System.Type type in types) yield return owner.Make(type);
        }
    }
}
