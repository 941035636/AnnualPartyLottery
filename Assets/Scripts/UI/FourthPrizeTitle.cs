using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Only the lacquer and embroidery are part of the movie. The existing
    // WinnerScreen labels retain their original order and duplicate-name IDs.
    internal sealed class FourthPrizeTitle
    {
        private readonly RectTransform panel;
        private readonly RectTransform[] cards;
        private readonly TMP_Text[] names, identities;
        private readonly TMP_Text annual, award, verse, prize, caption;
        private readonly RawImage picture;
        private readonly CanvasGroup heading, details;
        private readonly TMP_FontAsset originalFont;
        private readonly FontStyles originalStyle;
        private readonly Button next;
        private readonly ColorBlock originalColors;
        private readonly Color originalCaption;

        internal FourthPrizeTitle(Transform parent, RectTransform[] slots, TMP_Text[] winners,
            TMP_Text[] identifiers, Button button)
        {
            cards = slots;
            names = winners;
            identities = identifiers;
            originalFont = names[0].font;
            originalStyle = names[0].fontStyle;
            next = button;
            originalColors = next.colors;
            caption = next.GetComponentInChildren<TMP_Text>(true);
            originalCaption = caption.color;

            var ui = new UiKit(originalFont);
            panel = Place(parent, "Ten Plaque Inscriptions", ScreenRect);
            panel.SetSiblingIndex(cards[0].parent.GetSiblingIndex());
            var title = Place(panel, "Plaque Heading", Area(0, 0, 1920, 192));
            heading = title.gameObject.AddComponent<CanvasGroup>();
            annual = ui.Label(title, "Annual Title", Part(.12f, .04f, .76f, .23f), "", 31, Ivory);
            award = Gild(ui.Label(title, "Award", Part(.25f, .265f, .50f, .49f), "", 77, Ivory));
            verse = ui.Label(title, "Verse", Part(.38f, .765f, .24f, .22f), "鎏金聚福", 31, Gold);
            for (int side = -1; side <= 1; side += 2)
            {
                Fill(title, "Gold Thread", Part(.46f + side * .109f, .872f, .08f, .008f), Gold);
                var end = Fill(title, "Gold Knot", Part(.498f + side * .062f, .856f, .004f, .04f), Ivory);
                end.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }

            var gift = Place(panel, "Gift", ScreenRect);
            details = gift.gameObject.AddComponent<CanvasGroup>();
            prize = Gild(ui.Label(title, "Prize", ScreenRect, "", 56, Ivory), 3);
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
            // The 286 by 296 px face turns around its vertical centre. Leave the
            // bevel and corner relief clear, even with wrapped or compound names.
            float x = 320 + (i % 5) * 320;
            float y = i < 5 ? 373 : 703;
            Fit(cards[i], Area(x - 122.5f, y - 100, 245, 200));
            var name = names[i];
            var id = identities[i];
            int length = name.text.Length;
            Style(name, display, length <= 2 ? 18 : length == 3 ? 5 : 0);
            name.fontSizeMax = length > 5 ? 49 : 79;
            name.enableWordWrapping = length > 5;
            if (name.enableWordWrapping) name.alignment = TextAlignmentOptions.Center;
            name.color = Color.white;
            name.enableVertexGradient = true;
            name.colorGradient = new VertexGradient(new Color32(255, 254, 230, 255),
                new Color32(255, 247, 198, 255), new Color32(255, 199, 94, 255), new Color32(255, 223, 140, 255));
            Fit(name.rectTransform, id.gameObject.activeSelf ? Part(0, 0, 1, .65f) : Part(0, .05f, 1, .8f));
            Fit(id.rectTransform, Part(0, .66f, 1, .34f));
            id.enableWordWrapping = true;
            id.fontSizeMax = 24;
        }

        internal void Show(string annualTitle, TMP_FontAsset display, string level, string gift, Texture art)
        {
            panel.gameObject.SetActive(true);
            annual.text = annualTitle ?? "";
            award.text = level;
            Style(annual, display, 52);
            Style(award, display, 19);
            Style(verse, display, 43);
            prize.text = gift;
            Style(prize, display, 3);
            WinnerScreen.LayoutPrizeTitle(award, prize);
            Fit((RectTransform)picture.transform.parent, Area(925, 878, 70, 70));
            Display(picture, art, 1);
            details.gameObject.SetActive(art != null);

            Fit((RectTransform)next.transform, Area(816, details.gameObject.activeSelf ? 964 : 933, 288, 72));
            var colors = originalColors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = new Color32(85, 13, 17, 255);
            colors.highlightedColor = new Color32(147, 42, 25, 255);
            colors.pressedColor = new Color32(52, 10, 17, 255);
            next.colors = colors;
            caption.color = Ivory;
            caption.fontSizeMax = 31;
        }

        internal void Sample(float elapsed, float stagger, CanvasGroup[] cardFade, CanvasGroup buttonFade)
        {
            heading.alpha = Mathf.SmoothStep(0, 1, elapsed / .5f);
            heading.transform.localScale = Vector3.one * Mathf.SmoothStep(.968f, 1, elapsed / .7f);
            for (int i = 0; i < cards.Length; i++)
            {
                float age = elapsed - (i < 5 ? 0 : 1.54f) - (i % 5) * stagger;
                // Mirror the rotation baked into PlaqueJourney. Nothing readable
                // on the reverse face, even when its projected width is large.
                float angle = Mathf.PI * Mathf.SmoothStep(0, 1, age / .68f);
                float width = Mathf.Max(.01f, Mathf.Abs(Mathf.Cos(angle)));
                cards[i].localScale = new Vector3(width, 1, 1);
                cardFade[i].alpha = Mathf.SmoothStep(0, 1, (age - .395f) / .205f);
                identities[i].alpha = Mathf.SmoothStep(0, 1, (age - .52f) / .24f);
            }
            details.alpha = Mathf.SmoothStep(0, 1, (elapsed - 3.02f) / .46f);
            buttonFade.alpha = Mathf.SmoothStep(0, 1, (elapsed - 3.52f) / .48f);
        }

        internal void Hide()
        {
            panel.gameObject.SetActive(false);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].localScale = Vector3.one;
                names[i].font = originalFont;
                names[i].fontStyle = originalStyle;
                names[i].enableWordWrapping = false;
                names[i].alignment = TextAlignmentOptions.Center;
                names[i].characterSpacing = 0;
                names[i].enableVertexGradient = false;
                names[i].color = Ivory;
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
