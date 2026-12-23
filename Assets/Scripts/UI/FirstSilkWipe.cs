using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    // A flexible curtain edge. UVs stay in stage coordinates, including at the
    // feathered boundary, so neither film ever stretches to fill a moving rectangle.
    internal sealed class FirstSilkWipe : RawImage
    {
        private const int Segments = 84;
        private SilkRim rim;
        private float progress;

        internal void SetProgress(float value)
        {
            progress = value;
            if (value < 1 && rim == null)
            {
                rim = UiKit.Place(transform, "Woven Edge", UiKit.ScreenRect).gameObject.AddComponent<SilkRim>();
                rim.raycastTarget = false;
            }
            if (rim != null)
            {
                rim.enabled = value < 1;
                rim.progress = value;
                rim.SetVerticesDirty();
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (progress >= 1)
            {
                base.OnPopulateMesh(vh);
                return;
            }
            vh.Clear();
            Draw(vh, rectTransform.rect, progress, -1);
        }

        private sealed class SilkRim : MaskableGraphic
        {
            internal float progress;
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                for (int i = 0; i <= 8; i++)
                    Draw(vh, rectTransform.rect, progress, i);
            }
        }

        private static void Draw(VertexHelper vh, Rect rect, float t, int band)
        {
            float x = 1.48f - 1.96f * (.62f * t + .38f * Mathf.SmoothStep(0, 1, t));
            bool plate = band < 0;
            Color tint = plate ? Color.white : band == 0 ?
                (Color)new Color32(247, 141, 47, 116) : (Color)new Color32(255, 221, 159, 182);
            Color edge = tint;
            edge.a = 0;
            for (int i = 0; i <= Segments; i++)
            {
                float v = i / (float)Segments;
                float wave = 5.6f * v - 4 * t;
                float center = x + .25f * (.5f - v) + .082f * Mathf.Sin(wave) + .033f * Mathf.Cos(2 * wave + t);
                if (plate)
                {
                    Add(vh, rect, v, center - .104f, edge);
                    Add(vh, rect, v, center, new Color(1, 1, 1, .5f));
                    Add(vh, rect, v, center + .104f, tint);
                    Add(vh, rect, v, 1, tint);
                }
                else
                {
                    float flutter = Mathf.Sin(wave + band * .56f + 5 * t);
                    float line = center + .008f * band * flutter + .003f * band;
                    float width = band == 0 ? .083f : .00078f + .00048f * flutter;
                    Add(vh, rect, v, line - width, edge);
                    Add(vh, rect, v, line, tint);
                    Add(vh, rect, v, line + width, edge);
                }
                if (i == 0) continue;
                int stride = plate ? 4 : 3;
                for (int k = 1; k < stride; k++)
                {
                    int r = vh.currentVertCount - stride + k;
                    vh.AddTriangle(r - stride - 1, r - 1, r);
                    vh.AddTriangle(r, r - stride, r - stride - 1);
                }
            }
        }

        private static void Add(VertexHelper vh, Rect rect, float v, float x, Color tint)
        {
            var uv = new Vector2(Mathf.Clamp01(x), v);
            vh.AddVert(rect.min + Vector2.Scale(uv, rect.size), tint, uv);
        }
    }
}
