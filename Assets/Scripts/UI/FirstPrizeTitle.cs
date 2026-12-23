using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Typography over the first-prize landscape. The existing grid owns the actual
    // winner, disambiguation and navigation; this layer only changes their presentation.
    internal sealed class FirstPrizeTitle
    {
        private readonly RectTransform panel, leftRule, rightRule;
        private readonly TMP_Text theme, award, prize, winner, identity, caption;
        private readonly RawImage artwork;
        private readonly Button next;
        private readonly ColorBlock originalColors;
        private readonly Color originalCaption;
        private readonly CanvasGroup titleFade, detailFade;
        private readonly TMP_FontAsset originalFont;
        private readonly FontStyles originalStyle;
        private readonly GoldLeaf leaf;
        private float reveal;

        internal FirstPrizeTitle(Transform parent, TMP_Text name, TMP_Text id, Button button)
        {
            winner = name;
            identity = id;
            originalFont = name.font;
            originalStyle = name.fontStyle;
            leaf = Place(name.transform, "Gold Leaf", ScreenRect).gameObject.AddComponent<GoldLeaf>();
            leaf.raycastTarget = false;
            next = button;
            originalColors = button.colors;
            caption = button.GetComponentInChildren<TMP_Text>(true);
            originalCaption = caption.color;

            var ui = new UiKit(originalFont);
            panel = Place(parent, "First Prize Inscription", ScreenRect);
            theme = ui.Label(panel, "Annual Title", Area(240, 92, 1440, 102), "", 54, Ivory);
            var title = Place(panel, "Award Inscription", ScreenRect);
            titleFade = title.gameObject.AddComponent<CanvasGroup>();
            award = Gild(ui.Label(title, "Award", Area(725, 207, 470, 188), "", 114, Ivory), 19);
            leftRule = Rule(title, "Left", 1, 706);
            rightRule = Rule(title, "Right", 0, 1214);
            var details = Place(panel, "Prize Details", ScreenRect);
            detailFade = details.gameObject.AddComponent<CanvasGroup>();
            prize = ui.Label(details, "Prize", Area(620, 772, 680, 76), "", 40, Ivory);
            artwork = ui.Picture(Place(details, "Frame", ScreenRect), "Prize Picture", ScreenRect);
        }

        private static RectTransform Rule(Transform parent, string name, float pivot, float x)
        {
            var rule = Fill(parent, name, ScreenRect, new Color32(255, 221, 150, 220)).rectTransform;
            rule.pivot = new Vector2(pivot, .5f);
            Fit(rule, Area(x - pivot * 182, 305, 182, 2));
            return rule;
        }

        private void Typeset(TMP_Text label, TMP_FontAsset display, string text, float spacing)
        {
            // Don't mix two different faces within a name if an uncommon glyph is missing.
            bool supported = display != null && display.HasCharacters(text, out uint[] _, false, true);
            label.font = supported ? display : originalFont;
            label.fontStyle = supported ? FontStyles.Normal : originalStyle;
            label.characterSpacing = spacing;
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.text = text;
        }

        internal void Show(string annualTitle, TMP_FontAsset font, string level, string gift, Texture picture)
        {
            panel.gameObject.SetActive(true);
            Typeset(theme, font, annualTitle ?? "", 70);
            Typeset(award, font, level, 19);
            Typeset(winner, font, winner.text, winner.text.Length <= 2 ? 32 : winner.text.Length == 3 ? 16 : 8);
            winner.fontSizeMax = 268;
            winner.enableVertexGradient = true;
            winner.color = Color.white;
            winner.colorGradient = new VertexGradient(
                new Color32(255, 246, 191, 255), new Color32(255, 228, 151, 255),
                new Color32(246, 184, 76, 255), new Color32(255, 213, 110, 255));
            reveal = 0;
            winner.OnPreRenderText -= Stamp;
            winner.OnPreRenderText += Stamp;
            leaf.material = winner.fontSharedMaterial;
            leaf.enabled = true;
            Fit(winner.rectTransform, Area(210, 342, 1500, 402));
            Fit(identity.rectTransform, Area(550, 685, 820, 73));
            identity.fontSizeMax = 35;
            prize.text = gift;
            bool withCaption = picture != null && !string.IsNullOrEmpty(gift);
            Fit((RectTransform)artwork.transform.parent, Area(withCaption ? 620 : 905, 755, 110, 110));
            Fit(prize.rectTransform, withCaption ? Area(755, 772, 545, 76) : Area(620, 772, 680, 76));
            prize.alignment = withCaption ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            Display(artwork, picture, 1);

            Fit((RectTransform)next.transform, Area(816, 940, 288, 72));
            var colors = originalColors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = new Color32(85, 15, 17, 255);
            colors.highlightedColor = new Color32(141, 38, 29, 255);
            colors.pressedColor = new Color32(64, 10, 12, 255);
            next.colors = colors;
            caption.color = Ivory;
            caption.fontSizeMax = 31;
        }

        internal void Hide()
        {
            panel.gameObject.SetActive(false);
            winner.OnPreRenderText -= Stamp;
            leaf.enabled = false;
            identity.alpha = 1;
            winner.font = originalFont;
            winner.fontStyle = originalStyle;
            winner.alignment = TextAlignmentOptions.Center;
            winner.rectTransform.localScale = Vector3.one;
            Fit(identity.rectTransform, Part(.06f, .64f, .88f, .24f));
            identity.fontSizeMax = 25;
            Fit((RectTransform)next.transform, Area(782, 913, 356, 90));
            next.colors = originalColors;
            caption.color = originalCaption;
            caption.fontSizeMax = 39;
        }

        internal void Sample(float t, CanvasGroup cardFade, CanvasGroup buttonFade)
        {
            theme.alpha = Mathf.SmoothStep(0, 1, t / .21f);
            titleFade.alpha = Mathf.SmoothStep(0, 1, (t - .055f) / .24f);
            var spread = Mathf.SmoothStep(0, 1, (t - .11f) / .32f);
            leftRule.localScale = rightRule.localScale = new Vector3(spread, 1, 1);

            cardFade.alpha = Mathf.SmoothStep(0, 1, (t - .135f) / .13f);
            identity.alpha = Mathf.SmoothStep(0, 1, (t - .38f) / .17f);
            reveal = t;
            if (winner.isActiveAndEnabled && !winner.havePropertiesChanged)
            {
                Stamp(winner.textInfo);
                winner.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
                leaf.Sample(winner.textInfo, t);
            }
            detailFade.alpha = Mathf.SmoothStep(0, 1, (t - .48f) / .22f);
            buttonFade.alpha = Mathf.SmoothStep(0, .87f, (t - .87f) / .13f);
        }

        // Work from TMP's original typeset corners each time. Keep the actual text,
        // font fallback, spacing, scaling and employee identity in the existing grid.
        private void Stamp(TMP_TextInfo info)
        {
            float center = (info.characterCount - 1) * .5f;
            float spacing = Mathf.Min(.034f, .12f / Mathf.Max(1, center));
            for (int i = 0; i < info.characterCount; i++)
            {
                var glyph = info.characterInfo[i];
                if (!glyph.isVisible) continue;
                float side = i - center;
                float at = reveal - .135f - Mathf.Abs(side) * spacing - (side > 0 ? .015f : 0);
                float rise = 1 - Mathf.Clamp01(at / .345f);
                var baseline = Vector3.down * (19 * rise * rise * rise);
                var mesh = info.meshInfo[glyph.materialReferenceIndex];
                for (int k = 0; k < 4; k++)
                {
                    var corner = k == 0 ? glyph.vertex_BL : k == 1 ? glyph.vertex_TL :
                        k == 2 ? glyph.vertex_TR : glyph.vertex_BR;
                    int index = glyph.vertexIndex + k;
                    mesh.vertices[index] = corner.position + baseline;
                    float lag = (side < 0 && k < 2 || side > 0 && k >= 2) ? .061f : 0;
                    Color32 color = corner.color;
                    color.a = (byte)(255 * Mathf.SmoothStep(0, 1, (at - lag) / .205f));
                    mesh.colors32[index] = color;
                }
            }
        }

        // Reuse the same signed-distance atlas as the text. A shallow, irregular
        // grid reflects one moving light across the strokes, then stays still.
        private sealed class GoldLeaf : MaskableGraphic
        {
            private TMP_TextInfo info;
            private float progress;
            public override Texture mainTexture => material.mainTexture;

            internal void Sample(TMP_TextInfo text, float t)
            {
                info = text;
                progress = t;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (info == null || info.characterCount == 0 || progress < .18f) return;
                int cells = Mathf.Clamp(44 / info.characterCount + 7, 6, 24);
                float light = Mathf.SmoothStep(-.28f, 1.28f, (progress - .31f) / .49f);
                for (int i = 0; i < info.characterCount; i++)
                {
                    var glyph = info.characterInfo[i];
                    if (!glyph.isVisible || glyph.materialReferenceIndex != 0) continue;
                    var mesh = info.meshInfo[0];
                    int v = glyph.vertexIndex;
                    var a = mesh.vertices[v];
                    var b = mesh.vertices[v + 2];
                    var uv = mesh.uvs0[v];
                    var end = mesh.uvs0[v + 2];
                    float opacity = Mathf.Min(mesh.colors32[v].a, mesh.colors32[v + 2].a) / 255f;
                    if (opacity <= 0) continue;
                    var vertex = UIVertex.simpleVert;
                    vertex.uv1 = mesh.uvs2[v];
                    for (int y = 0; y <= cells; y++)
                    for (int x = 0; x <= cells; x++)
                    {
                        float u = (float)x / cells, h = (float)y / cells;
                        // Fixed local grain. No calls to the application's random source.
                        float grain = Mathf.Repeat((x + 13 * i) * .75488f + y * .56984f, 1);
                        if (x != 0 && x != cells) u += (grain - .5f) * .59f / cells;
                        if (y != 0 && y != cells) h += (Mathf.Repeat(grain * 7, 1) - .5f) * .58f / cells;
                        vertex.position = new Vector3(Mathf.Lerp(a.x, b.x, u), Mathf.Lerp(a.y, b.y, h));
                        vertex.uv0 = new Vector2(Mathf.Lerp(uv.x, end.x, u), Mathf.Lerp(uv.y, end.y, h));
                        float fold = h + .24f * u + .09f * grain;
                        float ray = (i + u) / info.characterCount + .18f * (.5f - h);
                        float shine = Mathf.SmoothStep(1, 0, Mathf.Abs(ray - light) / .125f);
                        float shade = .5f + .24f * Mathf.Cos(12 * fold) + .49f * (grain - .5f);
                        Color c = Color.Lerp(new Color32(201, 116, 32, 255), Ivory, shade);
                        c = Color.Lerp(c, new Color32(255, 252, 221, 255), shine);
                        c.a = opacity * (.47f + .4f * shine);
                        vertex.color = c;
                        int n = vh.currentVertCount;
                        vh.AddVert(vertex);
                        if (x == 0 || y == 0) continue;
                        vh.AddTriangle(n - cells - 2, n - 1, n);
                        vh.AddTriangle(n - cells - 2, n, n - cells - 1);
                    }
                }
            }
        }
    }
}
