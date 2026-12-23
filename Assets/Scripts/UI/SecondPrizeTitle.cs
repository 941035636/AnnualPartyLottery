using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Title and live type for the five open doors. Only the reveal times are staggered.
    // The existing grid, saved order, duplicate identifiers and host button stay intact.
    internal sealed class SecondPrizeTitle
    {
        private static readonly float[] Entry = { .18f, .74f, 1.36f, .99f, .44f };
        private readonly RectTransform panel, leftRule, rightRule;
        private readonly RectTransform[] cards;
        private readonly TMP_Text[] names, identities;
        private readonly TMP_Text theme, award, prize, caption;
        private readonly CanvasGroup titleFade, detailFade;
        private readonly RawImage picture;
        private readonly Button next;
        private readonly ColorBlock originalColors;
        private readonly Color originalCaption;
        private readonly TMP_FontAsset originalFont;
        private readonly FontStyles originalStyle;

        internal SecondPrizeTitle(Transform parent, RectTransform[] slots, TMP_Text[] winners,
            TMP_Text[] identifiers, Button button)
        {
            cards = slots;
            names = winners;
            identities = identifiers;
            next = button;
            originalFont = winners[0].font;
            originalStyle = winners[0].fontStyle;
            originalColors = next.colors;
            caption = next.GetComponentInChildren<TMP_Text>(true);
            originalCaption = caption.color;

            var ui = new UiKit(originalFont);
            panel = Place(parent, "Five Gates Inscription", ScreenRect);
            theme = ui.Label(panel, "Annual Title", Area(240, 15, 1440, 60), "", 39, Ivory);
            var title = Place(panel, "Award Inscription", ScreenRect);
            titleFade = title.gameObject.AddComponent<CanvasGroup>();
            award = Gild(ui.Label(title, "Award", Area(790, 73, 340, 124), "", 84, Ivory), 15);
            leftRule = Rule(title, 788, 1);
            rightRule = Rule(title, 1132, 0);
            var details = Place(panel, "Gift", ScreenRect);
            detailFade = details.gameObject.AddComponent<CanvasGroup>();
            prize = ui.Label(details, "Prize", Area(675, 859, 570, 64), "", 34, Ivory);
            picture = ui.Picture(Place(details, "Image Frame", ScreenRect), "Artwork", ScreenRect);
        }

        private static RectTransform Rule(Transform parent, float x, float pivot)
        {
            var line = Fill(parent, "Gold Rule", ScreenRect, new Color32(255, 219, 147, 219)).rectTransform;
            line.pivot = new Vector2(pivot, .5f);
            Fit(line, Area(x - pivot * 145, 134, 145, 2));
            var bead = Fill(line, "Finial", Area(0, 0, 0, 0), Ivory).rectTransform;
            bead.anchorMin = bead.anchorMax = line.pivot;
            bead.sizeDelta = new Vector2(6, 6);
            bead.localRotation = Quaternion.Euler(0, 0, 45);
            return line;
        }

        private void Style(TMP_Text label, TMP_FontAsset display, float spacing)
        {
            bool supported = display != null && display.HasCharacters(label.text, out uint[] _, false, true);
            label.font = supported ? display : originalFont;
            label.fontStyle = supported ? FontStyles.Normal : originalStyle;
            label.characterSpacing = spacing;
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
        }

        internal void SetName(int i, TMP_FontAsset display)
        {
            // Match the sill heights in the 1920 × 1080 shot. Every doorway has the same type area.
            float x = 210 + i * 375;
            float y = 568 + 39 * Mathf.Abs(i - 2);
            Fit(cards[i], Area(x - 114, y - 84, 228, 216));
            var label = names[i];
            int length = label.text.Length;
            Style(label, display, length <= 2 ? 23 : length == 3 ? 3 : 0);
            label.fontSizeMax = length > 5 ? 51 : 74;
            label.enableWordWrapping = length > 5;
            if (label.enableWordWrapping) label.alignment = TextAlignmentOptions.Center;
            label.enableVertexGradient = true;
            label.color = Color.white;
            Fit(label.rectTransform, Part(0, 0, 1, 168f / 216));
            Fit(identities[i].rectTransform, Part(0, 168f / 216, 1, 48f / 216));
            identities[i].fontSizeMax = 23;
            identities[i].enableWordWrapping = true;
        }

        internal void Show(string annualTitle, TMP_FontAsset display, string level, string gift, Texture art)
        {
            panel.gameObject.SetActive(true);
            theme.text = annualTitle ?? "";
            award.text = level;
            Style(theme, display, 63);
            Style(award, display, 15);
            bool withCaption = art != null && !string.IsNullOrEmpty(gift);
            prize.text = gift;
            prize.alignment = withCaption ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            Fit(prize.rectTransform, Area(withCaption ? 721 : 675, 859, 570, 64));
            Fit((RectTransform)picture.transform.parent, Area(withCaption ? 629 : 923, 854, 74, 74));
            Display(picture, art, 1);
            detailFade.gameObject.SetActive(art != null || !string.IsNullOrEmpty(gift));

            Fit((RectTransform)next.transform, Area(816, 950, 288, 72));
            var colors = originalColors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = new Color32(85, 15, 17, 255);
            colors.highlightedColor = new Color32(141, 38, 29, 255);
            colors.pressedColor = new Color32(64, 10, 12, 255);
            next.colors = colors;
            caption.color = Ivory;
            caption.fontSizeMax = 31;
        }

        internal void Sample(float progress, CanvasGroup[] cardFade, CanvasGroup buttonFade)
        {
            float seconds = 3 * progress;
            theme.alpha = Mathf.SmoothStep(0, 1, seconds / .42f);
            titleFade.alpha = Mathf.SmoothStep(0, 1, (seconds - .055f) / .53f);
            float span = Mathf.SmoothStep(0, 1, (seconds - .12f) / .64f);
            leftRule.localScale = rightRule.localScale = new Vector3(span, 1, 1);

            for (int i = 0; i < Entry.Length; i++)
            {
                float t = seconds - Entry[i];
                float lift = 1 - Mathf.Clamp01(t / .85f);
                float ease = lift * lift * lift;
                cardFade[i].alpha = Mathf.SmoothStep(0, 1, t / .43f);
                cards[i].anchoredPosition = Vector2.down * (16 * ease);
                cards[i].localScale = Vector3.one * (1 - .061f * ease);
                identities[i].alpha = Mathf.SmoothStep(0, 1, (t - .26f) / .42f);
                // One warm glint follows each chime, with no persistent animation over the names.
                float glint = Mathf.SmoothStep(1, 0, Mathf.Abs(t - .49f) / .46f);
                float tail = Mathf.SmoothStep(1, 0, Mathf.Abs(t - .74f) / .43f);
                names[i].colorGradient = new VertexGradient(
                    Color.Lerp(new Color32(255, 249, 202, 255), Color.white, glint),
                    Color.Lerp(new Color32(255, 233, 156, 255), Color.white, tail),
                    Color.Lerp(new Color32(251, 184, 81, 255), Ivory, glint),
                    Color.Lerp(new Color32(255, 218, 125, 255), Ivory, tail));
            }
            detailFade.alpha = Mathf.SmoothStep(0, 1, (seconds - 1.84f) / .49f);
            buttonFade.alpha = Mathf.SmoothStep(0, .87f, (seconds - 2.64f) / .36f);
        }

        internal void Hide()
        {
            panel.gameObject.SetActive(false);
            for (int i = 0; i < Entry.Length; i++)
            {
                names[i].font = originalFont;
                names[i].fontStyle = originalStyle;
                names[i].alignment = TextAlignmentOptions.Center;
                names[i].enableWordWrapping = false;
                cards[i].anchoredPosition = Vector2.zero;
                cards[i].localScale = Vector3.one;
                identities[i].alpha = 1;
                identities[i].enableWordWrapping = false;
                identities[i].fontSizeMax = 25;
                Fit(identities[i].rectTransform, Part(.06f, .64f, .88f, .24f));
            }
            Fit((RectTransform)next.transform, Area(782, 913, 356, 90));
            next.colors = originalColors;
            caption.color = originalCaption;
            caption.fontSizeMax = 39;
        }
    }
}
