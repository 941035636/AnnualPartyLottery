using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // A live inscription over the river plate. The existing grid still owns all eight
    // saved names, disambiguation labels and the host's continue button.
    internal sealed class ThirdPrizeTitle
    {
        private const int Count = 8;
        private readonly RectTransform panel;
        private readonly RectTransform[] cards;
        private readonly TMP_Text[] names, identities;
        private readonly TMP_Text annual, award, verse, prize;
        private readonly RawImage picture;
        private readonly CanvasGroup heading, details;
        private static readonly IAwardCeremony Cue = AwardCeremonies.ForAward("third");
        private readonly GalaGlow[] inkLights = new GalaGlow[Count];
        private readonly WaterInk[] reflections = new WaterInk[Count];
        private readonly TMP_FontAsset originalFont;
        private readonly FontStyles originalStyle;
        private readonly Button next;
        private readonly RectTransform[] lamps = new RectTransform[Count];
        private readonly SilkLantern[] silks = new SilkLantern[Count];
        private static float X(int i) => 414 + 364 * (i % 4);
        private static float Y(int i) => i < 4 ? 391 : 700;

        internal ThirdPrizeTitle(Transform parent, RectTransform[] slots, TMP_Text[] winners,
            TMP_Text[] identifiers, Button button)
        {
            cards = slots;
            names = winners;
            identities = identifiers;
            originalFont = names[0].font;
            originalStyle = names[0].fontStyle;
            next = button;

            var ui = new UiKit(originalFont);
            panel = Place(parent, "Star River Inscription", ScreenRect);
            panel.SetSiblingIndex(cards[0].parent.GetSiblingIndex());
            var title = Place(panel, "River Heading", ScreenRect);
            heading = title.gameObject.AddComponent<CanvasGroup>();
            annual = Gild(ui.Label(title, "Annual Title", Area(240, 12, 1440, 56), "", 36, Ivory));
            award = Gild(ui.Label(title, "Award", Area(700, 65, 520, 116), "", 86, Ivory));
            verse = ui.Label(title, "Verse", Area(786, 183, 348, 55), Cue.Theme, 33, Gold);
            for (int side = -1; side <= 1; side += 2)
            {
                Fill(title, "Gold Thread", Area(887 + side * 227, 210, 146, 1.5f), Gold);
                var tip = Fill(title, "Starlight", Area(956 + side * 138, 207, 8, 8), Ivory);
                tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            // Frame 475 and the first live frame share the same artwork, scale and
            // centre. The ring and tassels extend unequally above and below it.
            var silk = Resources.Load<Texture2D>("RiverLantern");
            for (int i = 0; i < Count; i++)
            {
                var lamp = lamps[i] = Place(panel, "Prayer Lantern " + (i + 1),
                    Area(X(i) - 128, Y(i) - 120, 256, 320));
                lamp.pivot = new Vector2(.5f, .625f);
                Glow(lamp, "Lamplight", Part(-.25f, -.16f, 1.5f, 1.07f), new Color(1, .30f, .045f, .52f));
                var lantern = silks[i] = Place(lamp, "Red Silk", ScreenRect).gameObject.AddComponent<SilkLantern>();
                lantern.texture = silk;
                lantern.enabled = silk != null;
                lantern.raycastTarget = false;

                var wash = Place(panel, "Warm Ink", Area(X(i) - 172, Y(i) - 82, 344, 164));
                inkLights[i] = wash.gameObject.AddComponent<GalaGlow>();
                inkLights[i].raycastTarget = false;
                var water = Place(names[i].transform, "Reflected Ink", ScreenRect);
                reflections[i] = water.gameObject.AddComponent<WaterInk>();
                reflections[i].raycastTarget = false;
            }

            var gift = Place(panel, "Gift", ScreenRect);
            details = gift.gameObject.AddComponent<CanvasGroup>();
            prize = Gild(ui.Label(title, "Prize", ScreenRect, "", 62, Ivory), 3);
            picture = ui.Picture(Place(gift, "Image Frame", ScreenRect), "Artwork", ScreenRect);
        }

        private void Style(TMP_Text label, TMP_FontAsset display, float tracking)
        {
            bool supported = display != null && display.HasCharacters(label.text, out uint[] _, false, true);
            label.font = supported ? display : originalFont;
            label.fontStyle = supported ? FontStyles.Normal : originalStyle;
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.characterSpacing = tracking;
        }

        internal void SetName(int i, TMP_FontAsset display)
        {
            Fit(cards[i], Area(X(i) - 160, Y(i) - 78, 320, 210));
            var label = names[i];
            int length = label.text.Length;
            Style(label, display, length <= 2 ? 24 : length == 3 ? 8 : 0);
            label.fontSizeMax = length > 5 ? 45 : 80;
            label.enableWordWrapping = length > 9;
            if (label.enableWordWrapping) label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(new Color32(255, 251, 222, 255),
                new Color32(255, 238, 167, 255), new Color32(244, 178, 79, 255), new Color32(255, 214, 121, 255));
            // Keep multi-line inscriptions between the tassel and the waterline.
            float textHeight = label.enableWordWrapping ? 94 : 156;
            Fit(label.rectTransform, Part(0, (156 - textHeight) / 420, 1, textHeight / 210));
            Fit(identities[i].rectTransform, Part(0, 156f / 210, 1, 54f / 210));
            identities[i].enableWordWrapping = true;
            identities[i].fontSizeMax = 24;
            var reflection = reflections[i];
            reflection.enabled = !identities[i].gameObject.activeSelf && !label.enableWordWrapping;
            if (reflection.enabled) reflection.material = label.fontSharedMaterial;
        }

        internal void Show(string annualTitle, TMP_FontAsset display, string level, string gift, Texture art)
        {
            panel.gameObject.SetActive(true);
            annual.text = annualTitle ?? "";
            award.text = level;
            Style(annual, display, 28);
            Style(award, display, 16);
            Style(verse, display, 48);
            prize.text = gift;
            Style(prize, display, 3);
            WinnerScreen.LayoutPrizeTitle(award, prize);
            Fit((RectTransform)picture.transform.parent, Area(923, 853, 74, 74));
            Display(picture, art, 1);
            details.gameObject.SetActive(art != null);

            Fit((RectTransform)next.transform, Area(700, 932, 520, 108));
        }

        internal void Hide()
        {
            panel.gameObject.SetActive(false);
            for (int i = 0; i < Count; i++)
            {
                reflections[i].enabled = false;
                names[i].font = originalFont;
                names[i].fontStyle = originalStyle;
                names[i].alignment = TextAlignmentOptions.Center;
                names[i].enableWordWrapping = false;
                identities[i].alpha = 1;
                identities[i].enableWordWrapping = false;
                identities[i].fontSizeMax = 25;
                Fit(identities[i].rectTransform, Part(.06f, .64f, .88f, .24f));
            }
            Fit((RectTransform)next.transform, Area(700, 906, 520, 108));
        }

        internal void Sample(float progress, CanvasGroup[] cardFade, CanvasGroup buttonFade)
        {
            float seconds = progress * Cue.RevealSeconds;
            float scale = panel.rect.width / 1920f;
            heading.alpha = Mathf.SmoothStep(0, 1, seconds / .54f);
            heading.transform.localScale = Vector3.one * Mathf.SmoothStep(.955f, 1, seconds / .66f);
            for (int i = 0; i < Count; i++)
            {
                float t = seconds - i * Cue.ResultStagger - (i < 4 ? 0 : .09f);
                // Lift the silk first. The knot and fringe follow the changing direction.
                float breeze = Mathf.Sin(i * 2.42f + .9f);
                float rise = Mathf.SmoothStep(0, 1, t / (.68f + .035f * breeze));
                float arc = Mathf.Sin(rise * Mathf.PI);
                float settle = Mathf.SmoothStep(0, 1, (t - .64f) / .39f);
                var lamp = lamps[i];
                lamp.anchoredPosition = new Vector2(10 * breeze * arc, 115 * rise - 5 * settle) * scale;
                lamp.localScale = Vector3.one * Mathf.Lerp(.9f, .345f, rise);
                lamp.localRotation = Quaternion.Euler(0, 0, 3.8f * breeze * arc);
                silks[i].Swing(t, breeze);

                float ink = t - .47f;
                float wash = Mathf.SmoothStep(0, 1, (ink + .25f) / .35f);
                inkLights[i].color = new Color(1, .52f, .12f, wash * Mathf.SmoothStep(.28f, .045f, ink / .72f));
                cardFade[i].alpha = Mathf.SmoothStep(0, 1, ink / .24f);
                identities[i].alpha = Mathf.SmoothStep(0, 1, (ink - .44f) / .32f);
                var label = names[i];
                if (!label.isActiveAndEnabled || label.havePropertiesChanged) continue;
                Trace(label, ink, scale);
                if (reflections[i].enabled) reflections[i].Sample(label.textInfo, ink, i);
            }
            details.alpha = Mathf.SmoothStep(0, 1, (seconds - 2.08f) / .38f);
            buttonFade.alpha = Mathf.SmoothStep(0, .93f, (seconds - 2.29f) / .41f);
        }

        // Lay down the strokes one glyph at a time, reusing TMP's unmodified corner
        // positions every frame. A single warm highlight passes over the ink.
        private static void Trace(TMP_Text label, float t, float scale)
        {
            var info = label.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var glyph = info.characterInfo[i];
                if (!glyph.isVisible) continue;
                var mesh = info.meshInfo[glyph.materialReferenceIndex];
                for (int k = 0; k < 4; k++)
                {
                    var corner = k == 0 ? glyph.vertex_BL : k == 1 ? glyph.vertex_TL :
                        k == 2 ? glyph.vertex_TR : glyph.vertex_BR;
                    float age = t - .08f - .19f * (i + (k < 2 ? 0 : 1)) / info.characterCount;
                    float lift = 1 - Mathf.Clamp01(age / .58f);
                    float gleam = Mathf.SmoothStep(1, 0, Mathf.Abs(age - .35f) / .23f);
                    Color color = Color.Lerp(corner.color, Color.white, gleam);
                    color.a *= Mathf.SmoothStep(0, 1, age / .35f);
                    int index = glyph.vertexIndex + k;
                    mesh.vertices[index] = corner.position + Vector3.up * (9 * scale * lift * lift * lift);
                    mesh.colors32[index] = color;
                }
            }
            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        // Keep the painted lamp rigid. Bend only the fringe below the lower gold rim.
        private sealed class SilkLantern : RawImage
        {
            private float sway;

            internal void Swing(float time, float breeze)
            {
                float u = Mathf.Clamp01(time / 1.28f);
                float next = u >= 1 ? 0 : .064f * breeze * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(8.6f * u);
                if (Mathf.Approximately(sway, next)) return;
                sway = next;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                if (sway == 0) { base.OnPopulateMesh(vh); return; }
                vh.Clear();
                var box = rectTransform.rect;
                // RiverLantern.png has a 600 px shade and 360 px of knots and fringe.
                for (int j = -1; j <= 6; j++)
                {
                    float u = Mathf.Max(0, j / 6f);
                    float v = j < 0 ? 1 : .375f * (1 - u);
                    float y = box.yMin + v * box.height;
                    float x = box.width * sway * u * u;
                    int n = vh.currentVertCount;
                    vh.AddVert(new Vector2(box.xMin + x, y), color, new Vector2(0, v));
                    vh.AddVert(new Vector2(box.xMax + x, y), color, new Vector2(1, v));
                    if (j < 0) continue;
                    vh.AddTriangle(n - 2, n - 1, n);
                    vh.AddTriangle(n, n - 1, n + 1);
                }
            }
        }

        // Project thin strips of the original SDF onto the water. No duplicate text
        // objects or extra identities. Leave this region clear for disambiguation.
        private sealed class WaterInk : MaskableGraphic
        {
            private TMP_TextInfo info;
            private float fade, phase;
            public override Texture mainTexture => material.mainTexture;

            internal void Sample(TMP_TextInfo text, float time, int slot)
            {
                info = text;
                phase = slot * 3.1f + time * 5;
                fade = Mathf.SmoothStep(0, .27f, (time - .61f) / .44f);
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (info == null || fade <= 0 || info.lineCount != 1) return;
                const int strips = 21;
                var atlas = info.meshInfo[0];
                var vertex = UIVertex.simpleVert;
                float scale = rectTransform.rect.width / 320;
                for (int i = 0; i < info.characterCount; i++)
                {
                    var glyph = info.characterInfo[i];
                    if (!glyph.isVisible || glyph.materialReferenceIndex != 0) continue;
                    int first = glyph.vertexIndex;
                    var a = atlas.vertices[first];
                    var b = atlas.vertices[first + 2];
                    for (int row = 0; row <= strips; row++)
                    {
                        float h = (float)row / strips;
                        float wave = Mathf.Sin(phase + row * .77f) + .56f * Mathf.Sin(i + row * 2.48f);
                        float shift = wave * (1 + 5 * h) * scale;
                        float y = -50 * scale - .45f * (b.y - a.y) * h;
                        var tint = Gold;
                        tint.a = fade * (1 - h) * (1 - h) * (.76f + .24f * Mathf.Cos(row * 2.23f));
                        vertex.color = tint;
                        int n = vh.currentVertCount;
                        for (int side = 0; side < 2; side++)
                        {
                            vertex.position = new Vector3((side == 0 ? a.x : b.x) + shift, y);
                            int index = first + side * 3;
                            vertex.uv0 = Vector2.Lerp(atlas.uvs0[index], atlas.uvs0[index + 1 - side * 2], h);
                            vertex.uv1 = atlas.uvs2[index];
                            vh.AddVert(vertex);
                        }
                        if (row == 0) continue;
                        vh.AddTriangle(n - 2, n - 1, n);
                        vh.AddTriangle(n, n - 1, n + 1);
                    }
                }
            }
        }
    }
}
