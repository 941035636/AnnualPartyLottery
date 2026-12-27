using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Idle presentation only. The ceremony keeps its own clocks, font and players.
    internal sealed class BrocadeStage
    {
        private readonly Texture2D valley;
        private readonly Material landscape, lacquer;
        private readonly TMP_Text title;
        private readonly RawImage curls;
        private readonly CanvasGroup finials;
        private float launchedAt = -1;
        private bool polishing, alignCurls;

        internal BrocadeStage(TMP_FontAsset display, TMP_Text year, TMP_Text title, TMP_Text chapter,
            TMP_Text message, Button draw, TMP_Text caption)
        {
            this.title = title;
            var panel = title.transform.parent;
            valley = Art("Valley");
            var shader = Resources.Load<Shader>("Brocade/Brocade");
            if (shader != null && shader.isSupported)
            {
                landscape = new Material(shader);
                landscape.SetTexture("_Skein", Art("Skein"));
                lacquer = new Material(shader);
                lacquer.EnableKeyword("TABLET");
            }
            foreach (string item in new[] { "Header rule", "Title Rule Accent", "Title Wash" })
                panel.Find(item)?.gameObject.SetActive(false);

            var die = Ornament(panel, "Inscription rule", Area(0, 0, 1920, 244), "Finials");
            finials = die.gameObject.AddComponent<CanvasGroup>();
            die.transform.SetSiblingIndex(year.transform.GetSiblingIndex());
            Typeset(year, display, Area(820, 7, 280, 64), 43, 14);
            Typeset(title, display, Area(586, 56, 748, 122), 84, 9);
            Typeset(chapter, display, Area(792, 174, 336, 68), 40, 5);
            Fit(message.rectTransform, Area(550, 233, 820, 37));

            // Keep the live text readable and attach the two curls to the real
            // bounds of the glyph, including when TMP has to fit a longer title.
            curls = Ornament(title.transform, "Gilt horns", ScreenRect, "Curls");
            curls.rectTransform.anchorMin = curls.rectTransform.anchorMax = new Vector2(.5f,.5f);
            curls.enabled = false;
            title.OnPreRenderText += TypesetComplete;

            var tablet = Art("Tablet");
            if (tablet == null) return;
            Fit(draw.GetComponent<RectTransform>(), Area(704, 876, 512, 136));
            draw.GetComponent<GalaSurface>().enabled = false;
            draw.targetGraphic.enabled = false;
            var face = Place(draw.transform, "Carved lacquer", ScreenRect).gameObject.AddComponent<RawImage>();
            face.transform.SetAsFirstSibling();
            face.texture = tablet;
            face.material = lacquer;
            face.raycastTarget = true;
            draw.targetGraphic = face;
            var colors = draw.colors;
            colors.normalColor = new Color(.91f,.91f,.94f);
            colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.76f,.61f,.56f);
            colors.disabledColor = new Color(.82f,.75f,.68f);
            colors.colorMultiplier = 1.14f;
            draw.colors = colors;
            Typeset(caption, display, Part(.289f,.1f,.422f,.8f), 43, 11);
            var halo = panel.Find("Action Halo")?.GetComponent<GalaGlow>();
            if (halo != null) halo.color = new Color(.27f,.005f,.01f,.91f);
        }

        private static Texture2D Art(string name) => Resources.Load<Texture2D>("Brocade/" + name);

        private static RawImage Ornament(Transform parent, string name, Rect area, string plate)
        {
            var image = Place(parent, name, area).gameObject.AddComponent<RawImage>();
            image.texture = Art(plate);
            image.enabled = image.texture != null;
            image.raycastTarget = false;
            return image;
        }

        private static void Typeset(TMP_Text label, TMP_FontAsset font, Rect box, int size, float tracking)
        {
            Fit(label.rectTransform, box);
            if (font != null)
            {
                label.font = font;
                label.fontStyle = FontStyles.Normal;
            }
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.fontSizeMax = label.fontSize = size;
            label.fontSizeMin = 18;
            Gild(label, tracking);
        }

        internal void Inscribe(AppSettings settings, TMP_Text year)
        {
            string text = settings.annualTitle.Trim();
            string company = (settings.companyName ?? "").Trim();
            bool dated = text.Length > 4 && int.TryParse(text.Substring(0, 4), out _);
            year.text = dated ? text.Substring(0, 4) : company;
            string subject = dated ? text.Substring(4).Trim() : text;
            title.text = dated && !subject.Contains(company) ? company + subject : subject;
        }

        // TMP raises this inside Canvas rebuild. Defer changing the child image
        // until outside the rebuild, including after a resolution change.
        private void TypesetComplete(TMP_TextInfo info) => alignCurls = true;

        private void PlaceCurls(TMP_TextInfo info)
        {
            if (curls.texture == null) return;
            for (int i = 0; i < info.characterCount; i++)
            {
                var glyph = info.characterInfo[i];
                if (glyph.character != '美' || !glyph.isVisible) continue;
                float em = glyph.pointSize;
                float center = .5f * (glyph.origin + glyph.xAdvance) - em*.045f;
                curls.rectTransform.sizeDelta = new Vector2(em*.89f,em*.32f);
                curls.rectTransform.anchoredPosition = new Vector2(center,glyph.baseLine + em*.915f);
                curls.enabled = true;
                return;
            }
            curls.enabled = false;
        }

        internal void Backdrop(RawImage image, Texture fallback, bool visible)
        {
            bool useSilk = visible && valley != null;
            image.material = useSilk ? landscape : null;
            Display(image, useSilk ? valley : fallback, 16f/9f, true);
        }

        internal void Fade(float opacity) => finials.alpha = opacity;

        internal void Cue(CeremonyPhase phase, int chapter)
        {
            if (phase == CeremonyPhase.Idle || phase == CeremonyPhase.Protected)
            {
                launchedAt = -1;
                landscape?.SetFloat("_Release", -1);
                landscape?.SetFloat("_Chapter", chapter);
            }
            else if (phase == CeremonyPhase.Gathering && launchedAt < 0)
                launchedAt = Time.unscaledTime;
        }

        internal void Tick()
        {
            if (alignCurls)
            {
                alignCurls = false;
                PlaceCurls(title.textInfo);
            }
            if (launchedAt >= 0)
            {
                float t = Time.unscaledTime - launchedAt;
                if (t < 1.75f) landscape?.SetFloat("_Release", t);
                else
                {
                    landscape?.SetFloat("_Release", 2);
                    launchedAt = -1;
                }
            }
            // One brief foil glint per fourteen seconds. Only recolour the
            // inscription's existing vertices, without rebuilding the layout.
            float phase = Mathf.Repeat(Time.unscaledTime, 14);
            if (phase > 2.4f && !polishing) return;
            polishing = phase <= 2.4f;
            var info = title.textInfo;
            if (info == null || info.characterCount == 0 || finials.alpha <= 0) return;
            var gradient = title.colorGradient;
            for (int i = 0; i < info.characterCount; ++i)
            {
                var glyph = info.characterInfo[i];
                if (!glyph.isVisible) continue;
                var mesh = info.meshInfo[glyph.materialReferenceIndex];
                for (int j = 0; j < 4; ++j)
                {
                    int v = glyph.vertexIndex + j;
                    float distance = (mesh.vertices[v].x + 600 - phase*500)/116;
                    Color baseTone = j == 0 ? gradient.bottomLeft : j == 1 ? gradient.topLeft :
                        j == 2 ? gradient.topRight : gradient.bottomRight;
                    mesh.colors32[v] = Color.Lerp(baseTone,Color.white,.82f*Mathf.Exp(-distance*distance));
                }
            }
            title.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        internal void Release()
        {
            title.OnPreRenderText -= TypesetComplete;
            if (landscape != null) Object.Destroy(landscape);
            if (lacquer != null) Object.Destroy(lacquer);
        }
    }
}
