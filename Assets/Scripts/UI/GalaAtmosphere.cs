using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaAtmosphere : MaskableGraphic
    {
        private float refreshedAt;

        private void Update()
        {
            if (Time.unscaledTime < refreshedAt) return;
            refreshedAt = Time.unscaledTime + .05f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            float time = Time.unscaledTime;
            for (int i = 0; i < 28; i++)
            {
                float progress = Mathf.Repeat(i * .618f + time * (.012f + i % 5 * .002f), 1);
                var horizontal = Mathf.Repeat(i * .381966f, 1) + .023f * Mathf.Sin(time * .45f + i);
                var center = bounds.min + Vector2.Scale(bounds.size, new Vector2(horizontal, progress));
                var tint = color;
                tint.a *= Mathf.Sin(progress * Mathf.PI) * (.28f + .66f * Mathf.Pow(.5f + .5f * Mathf.Sin(i + time), 2));
                var faded = new Color(tint.r, tint.g, tint.b, 0);
                var radius = 1.7f + i % 5 * .65f;
                int vertex = mesh.currentVertCount;
                mesh.AddVert(center, tint, Vector2.zero);
                for (int p = 0; p < 8; p++)
                {
                    var angle = p * Mathf.PI / 4;
                    mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, faded, Vector2.zero);
                    mesh.AddTriangle(vertex, vertex + 1 + (p + 1) % 8, vertex + 1 + p);
                }
            }
        }
    }
}
