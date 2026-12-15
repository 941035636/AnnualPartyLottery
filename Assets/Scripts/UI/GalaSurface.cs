using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    public sealed class GalaSurface : Image
    {
        [SerializeField] private float radius = 12;
        [SerializeField] private Color shade = new Color(1, .80f, .68f);

        public void Style(float cornerRadius, Color bottomTint)
        {
            radius = cornerRadius;
            shade = bottomTint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            if (bounds.width <= 0 || bounds.height <= 0) return;
            var r = Mathf.Min(radius, Mathf.Min(bounds.width, bounds.height) * .49f);
            const int steps = 5;
            mesh.AddVert(bounds.center, Color.Lerp(shade * color, color, .5f), Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner == 0 || corner == 3 ? bounds.xMax - r : bounds.xMin + r,
                    corner < 2 ? bounds.yMax - r : bounds.yMin + r);
                for (int step = 0; step <= steps; step++)
                {
                    float angle = (corner + step / (float)steps) * Mathf.PI / 2;
                    var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                    var tint = Color.Lerp(shade * color, color, Mathf.InverseLerp(bounds.yMin, bounds.yMax, point.y));
                    mesh.AddVert(point, tint, Vector2.zero);
                }
            }
            int vertices = 4 * (steps + 1);
            for (int i = 0; i < vertices; i++)
                mesh.AddTriangle(0, 1 + (i + 1) % vertices, i + 1);
        }
    }
}
