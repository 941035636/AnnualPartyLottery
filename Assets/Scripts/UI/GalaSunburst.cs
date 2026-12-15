using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaSunburst : MaskableGraphic
    {
        private float openedAt;

        protected override void OnEnable()
        {
            base.OnEnable();
            openedAt = Time.unscaledTime;
        }

        private void Update()
        {
            float elapsed = Time.unscaledTime - openedAt;
            canvasRenderer.SetAlpha(Mathf.Lerp(.24f, 1, Mathf.SmoothStep(0, 1, elapsed / .7f)));
            rectTransform.localRotation = Quaternion.Euler(0, 0, elapsed * 2.1f);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            var origin = bounds.center;
            var edge = new Color(color.r, color.g, color.b, 0);
            for (int i = 0; i < 22; i++)
            {
                var angle = 2 * Mathf.PI * i / 22;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var tangent = new Vector2(-direction.y, direction.x);
                var length = bounds.width * (.24f + .022f * (i % 9));
                var width = (12 + i % 4 * 6) * bounds.width / 1300;
                var tint = color;
                tint.a *= .53f + .07f * (i % 6);
                int vertex = mesh.currentVertCount;
                mesh.AddVert(origin, tint, Vector2.zero);
                mesh.AddVert(origin + direction * length - tangent * width, edge, Vector2.zero);
                mesh.AddVert(origin + direction * length, edge, Vector2.zero);
                mesh.AddVert(origin + direction * length + tangent * width, edge, Vector2.zero);
                mesh.AddTriangle(vertex, vertex + 2, vertex + 1);
                mesh.AddTriangle(vertex, vertex + 3, vertex + 2);
            }
        }
    }
}
