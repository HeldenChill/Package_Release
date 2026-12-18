using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Hung.UI
{
    /// <summary>A mesh drawn again for every <see cref="WindFrame"/>. Never takes raycasts.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class WindGraphic : MaskableGraphic, IWindPart
    {
        /// <summary>Extra width on each side, so overshoot and ripple never open a gap.</summary>
        protected const float Margin = 170f;

        private WindFrame frame;
        private bool sampled;

        protected WindGraphic() => useLegacyMeshGeneration = false;

        public override bool Raycast(Vector2 sp, Camera eventCamera) => false;

        public void Sample(in WindFrame next)
        {
            frame = next;
            sampled = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => Fill(mesh);

        internal void Fill(VertexHelper mesh)
        {
            mesh.Clear();
            if (sampled) Draw(mesh, frame, rectTransform.rect);
        }

        protected abstract void Draw(VertexHelper mesh, in WindFrame frame, Rect rect);

        protected static Vector4 Uv(Sprite sprite) => sprite != null ? DataUtility.GetOuterUV(sprite) : new Vector4(0, 0, 1, 1);

        /// <summary>A quad with half sides <paramref name="right"/> and <paramref name="up"/>.</summary>
        protected static void Quad(VertexHelper mesh, Vector2 centre, Vector2 right, Vector2 up, Vector4 uv, Color32 tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(centre - right - up, tint, new Vector2(uv.x, uv.y));
            mesh.AddVert(centre - right + up, tint, new Vector2(uv.x, uv.w));
            mesh.AddVert(centre + right + up, tint, new Vector2(uv.z, uv.w));
            mesh.AddVert(centre + right - up, tint, new Vector2(uv.z, uv.y));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
