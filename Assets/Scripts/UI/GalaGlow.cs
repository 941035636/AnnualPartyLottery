using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaGlow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            const int segments = 48;
            const int rings = 6;
            for (int ring = 0; ring <= rings; ring++)
            {
                float radius = ring / (float)rings;
                var tint = color;
                tint.a *= Mathf.Pow(1 - radius, 2.7f);
                for (int i = 0; i <= segments; i++)
                {
                    var angle = i * Mathf.PI * 2 / segments;
                    var point = bounds.center + Vector2.Scale(bounds.size / 2,
                        new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))) * radius;
                    mesh.AddVert(point, tint, Vector2.zero);
                    if (ring == 0 || i == segments) continue;
                    int outer = ring * (segments + 1) + i;
                    int inner = outer - segments - 1;
                    mesh.AddTriangle(inner, inner + 1, outer);
                    mesh.AddTriangle(inner + 1, outer + 1, outer);
                }
            }
        }
    }
}
