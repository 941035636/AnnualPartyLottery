using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaCardTrim : MaskableGraphic
    {
        private float phase, refreshedAt;

        private void Update()
        {
            if (Time.unscaledTime < refreshedAt) return;
            refreshedAt = Time.unscaledTime + .045f;
            phase = Mathf.Repeat(Time.unscaledTime * .27f + transform.parent.GetSiblingIndex() * .08f, 1);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            if (box.width < 12 || box.height < 12) return;
            var gold = color;
            var vanishing = new Color(gold.r, gold.g, gold.b, 0);
            var inset = Mathf.Max(3, box.height * .053f);
            var width = Mathf.Min(box.width * .15f, box.height * .33f);
            var height = box.height * .22f;
            for (int corner = 0; corner < 4; corner++)
            {
                float xSign = corner % 2 == 0 ? 1 : -1;
                float ySign = corner < 2 ? 1 : -1;
                float thickness = Mathf.Max(1, box.height * .012f);
                var at = new Vector2(xSign > 0 ? box.xMin + inset : box.xMax - inset,
                    ySign > 0 ? box.yMin + inset : box.yMax - inset);
                Strip(mesh, at, at + new Vector2(xSign * width, 0), thickness, gold, vanishing);
                Strip(mesh, at, at + new Vector2(0, ySign * height), thickness, gold, vanishing);
            }

            var y = box.yMax - inset * .53f;
            var x = Mathf.Lerp(box.xMin + inset, box.xMax - inset, phase);
            var sparkle = gold;
            sparkle.a *= Mathf.Sin(phase * Mathf.PI);
            var middle = new Vector2(x, y);
            Strip(mesh, middle, new Vector2(Mathf.Max(box.xMin + inset, x - width), y), 2, sparkle, vanishing);
            Strip(mesh, middle, new Vector2(Mathf.Min(box.xMax - inset, x + width), y), 2, sparkle, vanishing);
        }

        private static void Strip(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color a, Color b)
        {
            var delta = end - start;
            var up = new Vector2(-delta.y, delta.x).normalized * width * .5f;
            int i = mesh.currentVertCount;
            mesh.AddVert(start - up, a, Vector2.zero);
            mesh.AddVert(start + up, a, Vector2.zero);
            mesh.AddVert(end + up, b, Vector2.zero);
            mesh.AddVert(end - up, b, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
