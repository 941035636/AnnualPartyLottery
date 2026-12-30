using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    public sealed class WinnerScreen : MonoBehaviour
    {
        private const int PageSize = 10;

        [SerializeField] private TMP_Text award, prize, pageCaption, prizeMark;
        [SerializeField] private RawImage prizeImage;
        [SerializeField] private RectTransform[] cards;
        [SerializeField] private RectTransform headline;
        [SerializeField] private TMP_Text[] names, identities;
        [field: SerializeField] public Button Previous { get; private set; }
        [field: SerializeField] public Button Next { get; private set; }
        [field: SerializeField] public Button Continue { get; private set; }
        [field: SerializeField] public RawImage Celebration { get; private set; }

        private LotteryRoundResult result;
        private IReadOnlyCollection<string> duplicateNames;
        private int page;
        private int visible;
        private float cardEntrance, titleAt;
        private int forcedColumns;
        private const float ManualEntrance = .54f;
        private float stagger;
        private WinnerLights lights;
        private readonly CanvasGroup[] cardOpacity = new CanvasGroup[PageSize];
        private CanvasGroup headlineOpacity, awardOpacity, buttonOpacity;
        private float revealSeconds;
        private string annualTitle;
        private TMP_FontAsset firstFont;
        private FirstPrizeTitle firstTitle;
        private bool showingFirst;
        private SecondPrizeTitle gateTitle;
        private bool showingGates;
        internal bool GatePresentation { get; set; }
        private ThirdPrizeTitle riverTitle;
        private bool showingRiver;
        internal bool RiverPresentation { get; set; }
        private FourthPrizeTitle plaqueTitle;
        private bool showingPlaques;
        internal bool PlaquePresentation { get; set; }
        internal bool RestoredPlaques { get; set; }

        internal void ConfigureFirst(string theme, TMP_FontAsset font = null)
        {
            annualTitle = theme;
            firstFont = font;
        }

        private Material resultLacquer;
        private bool actionStyled;

        private void StyleResultAction()
        {
            if (actionStyled) return;
            actionStyled = true;
            var caption = Continue.GetComponentInChildren<TMP_Text>(true);
            var tablet = Resources.Load<Texture2D>("Brocade/Tablet");
            if (tablet != null)
            {
                var face = Place(Continue.transform, "Gilt cloud border", ScreenRect).gameObject.AddComponent<RawImage>();
                face.transform.SetAsFirstSibling();
                face.texture = tablet;
                face.raycastTarget = true;
                var shader = Resources.Load<Shader>("Brocade/Brocade");
                if (shader != null && shader.isSupported)
                {
                    resultLacquer = new Material(shader);
                    resultLacquer.EnableKeyword("TABLET");
                    face.material = resultLacquer;
                }
                Continue.GetComponent<GalaSurface>().enabled = false;
                Continue.targetGraphic.enabled = false;
                Continue.targetGraphic = face;
                Fit(caption.rectTransform, Part(.289f, .1f, .422f, .8f));
            }
            var colors = Continue.colors;
            colors.normalColor = colors.disabledColor = tablet != null ? new Color32(235, 224, 215, 255) : new Color32(98, 14, 14, 255);
            colors.highlightedColor = colors.selectedColor = tablet != null ? Color.white : new Color(0.58f, .14f, .10f);
            colors.pressedColor = colors.normalColor * new Color(.78f, .66f, .6f);
            colors.colorMultiplier = 1.1f;
            Continue.colors = colors;
            if (firstFont != null && firstFont.HasCharacters("继续抽奖进入下一奖项查看中奖总榜重试保存进度", out uint[] _, false, true))
            {
                caption.font = firstFont;
                caption.fontStyle = FontStyles.Normal;
            }
            caption.fontSizeMax = caption.fontSize = 35;
            caption.alignment = TextAlignmentOptions.MidlineGeoAligned;
            Gild(caption, 5);
        }

        private void OnDestroy()
        {
            if (resultLacquer != null) Destroy(resultLacquer);
        }

        internal static bool HasPrizeName(string value) =>
            !string.IsNullOrWhiteSpace(value) && value.Trim() != "待配置";

        // Old sessions may have frozen a placeholder. Never change the saved award or records.
        private readonly Dictionary<string, string> legacyTitles = new Dictionary<string, string>();

        internal void LoadLegacyTitles(ConfigService config)
        {
            legacyTitles.Clear();
            foreach (var item in config.ReadProductionTitles())
                if (HasPrizeName(item.prize)) legacyTitles[item.id] = item.prize;
        }

        internal string DisplayPrize(LotteryAward item) =>
            !HasPrizeName(item.Prize) && legacyTitles.TryGetValue(item.Id, out var title) ? title : item.Prize;

        // Use two plain-text labels so configured gift names cannot inject TMP markup.
        // Both labels share the heading's animation, with space reserved for the side rules.
        internal static void LayoutPrizeTitle(TMP_Text award, TMP_Text gift, RectTransform left = null,
            RectTransform right = null, float width = 1920, float center = .5f, float maxWidth = 1240)
        {
            bool visible = !string.IsNullOrEmpty(gift.text);
            gift.gameObject.SetActive(visible);
            var a = award.rectTransform;
            var p = gift.rectTransform;
            // Layout runs before the inactive winner panel has built its TMP meshes.
            // Reserve one em per CJK glyph plus TMP's tracking in hundredths of an em.
            float Width(TMP_Text t) => t.fontSizeMax *
                (t.text.Length + (t.text.Length - 1) * t.characterSpacing * .01f) + 8;
            float aw = Width(award);
            float pw = visible ? Width(gift) : 0;
            float scale = Mathf.Min(1, maxWidth / (aw + pw));
            aw *= scale;
            pw *= scale;
            float start = center - (aw + pw) / (2 * width);
            float y = 1 - a.anchorMax.y;
            float h = a.anchorMax.y - a.anchorMin.y;
            Fit(a, Part(start, y, aw / width, h));
            Fit(p, Part(start + aw / width, y, pw / width, h));
            if (left == null || right == null) return;
            float offset = (aw + pw) * .5f + 26;
            left.anchoredPosition = new Vector2(width * (.5f - left.anchorMax.x) - offset, left.anchoredPosition.y);
            right.anchoredPosition = new Vector2(width * (.5f - right.anchorMin.x) + offset, right.anchoredPosition.y);
        }

        internal static string PrizeCaption(string gift) =>
            HasPrizeName(gift) ? "（" + gift.Trim() + "）" : "";

        public void Build(UiKit ui)
        {
            Glow(transform, "Ceremony Light", Area(185, -50, 1550, 1060), new Color(1, .49f, .18f, .75f));
            var rays = Place(transform, "Golden Rays", Area(300, -185, 1320, 1320)).gameObject.AddComponent<GalaSunburst>();
            rays.color = new Color(1, .56f, .22f, .48f);
            rays.raycastTarget = false;
            Celebration = ui.Picture(transform, "Celebration Particles", Area(130, -20, 1660, 1106));
            Celebration.enabled = false;
            Celebration.raycastTarget = false;
            headline = Place(transform, "Celebration Headline", Area(286, 73, 1348, 175));
            ui.Label(headline, "Title Relief", Part(.002f, .025f, 1, 1), "恭喜中奖", 136,
                new Color(.23f, .047f, .052f)).characterSpacing = 13;
            Gild(ui.Label(headline, "Congratulations", ScreenRect, "恭喜中奖", 136, Ivory), 13);
            Fill(transform, "Title Rule", Area(810, 253, 300, 2), Gold);
            Glow(transform, "Award Glow", Area(494, 253, 932, 204), new Color(1, .65f, .29f, .46f));
            var info = Card(transform, "Award Summary", Area(606, 283, 708, 136), Surface);
            Trim(info, .62f);
            var art = Place(info, "Prize Frame", Part(.045f, .12f, .19f, .76f));
            prizeMark = ui.Label(art, "Placeholder", ScreenRect, "礼", 47, Gold);
            prizeImage = ui.Picture(art, "Prize Picture", ScreenRect);
            prizeImage.gameObject.SetActive(false);
            award = Gild(ui.Label(info, "Award", Part(.27f, .13f, .68f, .38f), "", 48, Ivory, TextAlignmentOptions.Left));
            prize = ui.Label(info, "Prize", Part(.27f, .55f, .68f, .28f), "", 28, Muted, TextAlignmentOptions.Left);
            var grid = Place(transform, "Winner Grid", Area(116, 465, 1688, 334));
            cards = new RectTransform[PageSize];
            names = new TMP_Text[PageSize];
            identities = new TMP_Text[PageSize];
            for (var i = 0; i < PageSize; i++)
            {
                cards[i] = Card(grid, "Winner " + (i + 1), ScreenRect, new Color(.29f, .065f, .091f, .96f));
                Glow(cards[i], "Card Glow", ScreenRect, new Color(1, .43f, .17f, .38f));
                Trim(cards[i], .86f);
                names[i] = ui.Label(cards[i], "Name", Part(.055f, .13f, .89f, .71f), "", 70, Ivory);
                identities[i] = ui.Label(cards[i], "Identity", Part(.06f, .64f, .88f, .24f), "", 25, Muted);
                cards[i].gameObject.SetActive(false);
            }

            Previous = ui.Button(transform, "Previous Page", Area(648, 815, 168, 60), "上一页");
            pageCaption = ui.Label(transform, "Pagination", Area(829, 815, 262, 60), "", 27, Gold);
            Next = ui.Button(transform, "Next Page", Area(1104, 815, 168, 60), "下一页");
            Continue = ui.Button(transform, "Continue Draw", Area(782, 913, 356, 90), "继续抽奖", true);
        }

        private static void Trim(Transform parent, float opacity)
        {
            var trim = Place(parent, "Gold Corners and Sheen", ScreenRect).gameObject.AddComponent<GalaCardTrim>();
            trim.color = new Color(1, .76f, .36f, opacity);
            trim.raycastTarget = false;
        }

        private void OnEnable()
        {
            titleAt = Time.unscaledTime;
            headline.localScale = Vector3.one * .70f;
            Continue.interactable = false;
        }

        public void Show(LotteryRoundResult committed, IReadOnlyCollection<string> duplicates, Texture artwork)
        {
            Show(committed, duplicates, artwork, null);
        }

        internal void Show(LotteryRoundResult committed, IReadOnlyCollection<string> duplicates, Texture artwork,
            IAwardCeremony ceremony)
        {
            result = committed;
            duplicateNames = duplicates;
            forcedColumns = ceremony?.ResultColumns ?? 0;
            stagger = ceremony?.ResultStagger ?? .055f;
            revealSeconds = ceremony?.RevealSeconds ?? 0;
            page = 0;
            award.text = result.Round.Award.Name;
            bool publicCeremony = ceremony != null;
            if (publicCeremony)
            {
                StyleResultAction();
                Fit((RectTransform)Continue.transform, Area(700, 906, 520, 108));
            }
            prize.text = PrizeCaption(DisplayPrize(result.Round.Award));
            prizeMark.enabled = !publicCeremony && artwork == null;
            prizeImage.gameObject.SetActive(artwork != null);
            Display(prizeImage, artwork, 1);
            bool centered = publicCeremony && artwork == null;
            award.alignment = prize.alignment = TextAlignmentOptions.MidlineGeoAligned;
            Fit(award.rectTransform, Part(0, .15f, 1, .70f));
            Gild(prize, 2);
            prize.fontSizeMax = 35;
            LayoutPrizeTitle(award, prize, width: 708, center: centered ? .5f : .61f,
                maxWidth: centered ? 650 : 470);
            if (publicCeremony)
                PrepareCelebration();
            SetPresentation(ceremony?.Shape == PrizeShape.Vortex && result.Winners.Count == 1,
                GatePresentation && publicCeremony && result.Round.Award.Id == "second" && result.Winners.Count == 5,
                RiverPresentation && publicCeremony && result.Round.Award.Id == "third" && result.Winners.Count == 8,
                PlaquePresentation && publicCeremony && result.Round.Award.Id == "fourth" && result.Winners.Count == PageSize);
            ShowPage();
        }

        private void SetPresentation(bool first, bool gates, bool river, bool plaques)
        {
            if (showingFirst == first && showingGates == gates && showingRiver == river && showingPlaques == plaques) return;
            // Reset shared labels and navigation before the next inscription captures its defaults.
            if (showingPlaques) plaqueTitle.Hide();
            if (showingRiver) riverTitle.Hide();
            if (showingGates) gateTitle.Hide();
            if (showingFirst) firstTitle.Hide();
            showingFirst = first;
            showingGates = gates;
            showingRiver = river;
            showingPlaques = plaques;
            if (first && firstTitle == null)
                firstTitle = new FirstPrizeTitle(transform, names[0], identities[0], Continue);
            if (gates && gateTitle == null)
                gateTitle = new SecondPrizeTitle(transform, cards, names, identities, Continue);
            if (river && riverTitle == null)
                riverTitle = new ThirdPrizeTitle(transform, cards, names, identities, Continue);
            if (plaques && plaqueTitle == null)
                plaqueTitle = new FourthPrizeTitle(transform, cards, names, identities, Continue);

            bool active = first || gates || river || plaques;
            foreach (string layer in new[] { "Ceremony Light", "Golden Rays", "Award Glow" })
                transform.Find(layer).gameObject.SetActive(!active);
            headline.gameObject.SetActive(!active);
            award.transform.parent.gameObject.SetActive(!active);
            Celebration.gameObject.SetActive(!active);
            lights.gameObject.SetActive(!active);
        }

        // The operating mode is fixed at startup. Reuse the serialized labels and
        // controls, only replacing the old panel decorations on the automatic stage.
        private void PrepareCelebration()
        {
            if (lights != null) return;
            lights = Place(transform, "Lucky Light Streams", ScreenRect).gameObject.AddComponent<WinnerLights>();
            lights.raycastTarget = false;
            lights.transform.SetSiblingIndex(Celebration.transform.GetSiblingIndex() + 1);
            headlineOpacity = headline.gameObject.AddComponent<CanvasGroup>();
            buttonOpacity = Continue.gameObject.AddComponent<CanvasGroup>();
            var summary = (RectTransform)award.transform.parent;
            awardOpacity = summary.gameObject.AddComponent<CanvasGroup>();
            OpenEdges(summary);
            Fit(summary, Area(606, 266, 708, 136));
            Fit((RectTransform)cards[0].parent, ScreenRect);
            transform.Find("Title Rule").gameObject.SetActive(false);
            var rays = transform.Find("Golden Rays").GetComponent<GalaSunburst>();
            Fit(rays.rectTransform, Area(100, -238, 1720, 1720));
            rays.color = new Color(1, .58f, .18f, .24f);
            for (int i = 0; i < cards.Length; i++)
            {
                OpenEdges(cards[i]);
                cards[i].Find("Card Glow").gameObject.SetActive(false);
                cardOpacity[i] = cards[i].gameObject.AddComponent<CanvasGroup>();
                names[i].fontSizeMin = 14;
            }
        }

        private static void OpenEdges(RectTransform frame)
        {
            frame.GetComponent<GalaSurface>().enabled = false;
            frame.Find("Surface").gameObject.SetActive(false);
            frame.Find("Gold Corners and Sheen").gameObject.SetActive(false);
        }

        public void Page(int direction)
        {
            if (result == null)
                return;
            var next = page + direction;
            if (next < 0 || next >= (result.Winners.Count + PageSize - 1) / PageSize)
                return;
            page = next;
            ShowPage();
        }

        public void SetSaveMessage(string message)
        {
            Continue.GetComponentInChildren<TMP_Text>(true).text = message;
        }

        private void ShowPage()
        {
            var pages = (result.Winners.Count + PageSize - 1) / PageSize;
            var start = page * PageSize;
            var count = Math.Min(PageSize, result.Winners.Count - start);
            visible = count;
            cardEntrance = -1;
            var columns = forcedColumns > 0 ? Math.Min(forcedColumns, count) :
                count <= 3 ? count : count == 4 ? 2 : count <= 6 ? 3 : 5;
            if (lights != null && !showingFirst && !showingGates && !showingRiver && !showingPlaques)
                lights.Configure(count, columns, stagger, revealSeconds);
            var twoRows = count > columns;
            float width = columns == 1 ? .48f : columns == 2 ? .34f : columns == 3 ? .273f : .181f;
            float height = twoRows ? .467f : .73f;
            const float gap = .018f;
            for (var i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;

                int row = i / columns;
                int inRow = Math.Min(columns, count - row * columns);
                float rowWidth = inRow * width + (inRow - 1) * gap;
                Fit(cards[i], Part((1 - rowWidth) / 2 + (i % columns) * (width + gap),
                    twoRows ? .01f + row * (.98f - height) : (1 - height) / 2, width, height));

                var person = result.Winners[start + i];
                var needsId = System.Linq.Enumerable.Contains(duplicateNames, person.Name);
                names[i].text = person.Name;
                names[i].fontSizeMax = count == 1 ? 150 : columns == 5 ? 50 : 74;
                Fit(names[i].rectTransform, Part(.055f, .13f, .89f, needsId ? .49f : .73f));
                identities[i].text = !needsId ? "" : string.IsNullOrWhiteSpace(person.Department) ?
                    $"工号 {person.Id}" : $"{person.Department} · {person.Id}";
                identities[i].gameObject.SetActive(needsId);
                if (showingFirst)
                {
                    Fit(cards[i], ScreenRect);
                    firstTitle.Show(annualTitle, firstFont, award.text, prize.text, prizeImage.texture);
                }
                else if (showingGates)
                {
                    gateTitle.SetName(i, firstFont);
                }
                else if (showingRiver)
                {
                    riverTitle.SetName(i, firstFont);
                }
                else if (showingPlaques)
                {
                    plaqueTitle.SetName(i, firstFont);
                }
                else if (lights != null)
                {
                    Fit(cards[i], lights.Slot(i));
                    // Let TMP size the actual name, including compound surnames, within its existing slot.
                    names[i].fontSizeMax = count == 1 ? 213 : count == 5 ? 77 : columns == 4 ? 71 : 63;
                    Gild(names[i], count == 1 ? 8 : 2);
                    names[i].colorGradient = count == 1
                        ? new VertexGradient(Color.white, new Color32(255,248,205,255),
                            new Color32(255,179,45,255), new Color32(255,216,102,255))
                        : new VertexGradient(Color.white, Ivory, new Color32(255, 213, 140, 255), Ivory);
                }
            }

            Previous.gameObject.SetActive(pages > 1);
            Next.gameObject.SetActive(pages > 1);
            pageCaption.gameObject.SetActive(pages > 1);
            Previous.interactable = page > 0;
            Next.interactable = page + 1 < pages;
            pageCaption.text = $"{page + 1} / {pages}";
            if (showingGates)
            {
                gateTitle.Show(annualTitle, firstFont, award.text, prize.text, prizeImage.texture);
                AnimateGates(0);
            }
            else if (showingRiver)
            {
                riverTitle.Show(annualTitle, firstFont, award.text, prize.text, prizeImage.texture);
                AnimateRiver(0);
            }
            else if (showingPlaques)
            {
                plaqueTitle.Show(annualTitle, firstFont, award.text, prize.text, prizeImage.texture);
                AnimatePlaques(RestoredPlaques ? revealSeconds : 0);
            }
            else if (showingFirst) AnimateFirst(0);
            else if (lights != null) AnimateCelebration(0);
            else ResizeEntrance(0);
        }

        private void LateUpdate()
        {
            if (showingPlaques)
            {
                if (cardEntrance < 0) cardEntrance = Time.unscaledTime;
                if (!Continue.interactable)
                    AnimatePlaques(RestoredPlaques ? revealSeconds : Time.unscaledTime - cardEntrance);
                return;
            }
            if (showingRiver)
            {
                if (cardEntrance < 0) cardEntrance = Time.unscaledTime;
                if (!Continue.interactable) AnimateRiver(Time.unscaledTime - cardEntrance);
                return;
            }
            if (showingGates)
            {
                if (cardEntrance < 0) cardEntrance = Time.unscaledTime;
                if (!Continue.interactable) AnimateGates(Time.unscaledTime - cardEntrance);
                return;
            }
            if (showingFirst)
            {
                if (cardEntrance < 0) cardEntrance = Time.unscaledTime;
                if (!Continue.interactable) AnimateFirst(Time.unscaledTime - cardEntrance);
                return;
            }
            float title = Mathf.Clamp01((Time.unscaledTime - titleAt) / .57f);
            if (title < 1 || headline.localScale != Vector3.one)
            {
                var offset = title - 1;
                float spring = 1 + 2.62f * offset * offset * offset + 1.62f * offset * offset;
                headline.localScale = Vector3.one * Mathf.LerpUnclamped(.70f, 1, spring);
            }
            if (visible == 0) return;
            if (cardEntrance < 0) cardEntrance = Time.unscaledTime;
            float elapsed = Time.unscaledTime - cardEntrance;
            if (lights != null)
            {
                if (!Continue.interactable)
                    AnimateCelebration(elapsed);
                else if (visible == 1)
                    lights.HoldFinale(elapsed);
                return;
            }
            float finishAt = ManualEntrance + (visible - 1) * stagger;
            if (!Continue.interactable && elapsed >= finishAt)
                Continue.interactable = true;
            if (elapsed > finishAt && cards[visible - 1].localScale == Vector3.one) return;
            ResizeEntrance(elapsed);
        }

        private void AnimatePlaques(float elapsed)
        {
            plaqueTitle.Sample(elapsed, stagger, cardOpacity, buttonOpacity);
            Continue.interactable = elapsed >= revealSeconds;
        }

        private void AnimateRiver(float elapsed)
        {
            riverTitle.Sample(Mathf.Clamp01(elapsed / revealSeconds), cardOpacity, buttonOpacity);
            Continue.interactable = elapsed >= revealSeconds;
        }

        private void AnimateGates(float elapsed)
        {
            gateTitle.Sample(Mathf.Clamp01(elapsed / revealSeconds), cardOpacity, buttonOpacity);
            Continue.interactable = elapsed >= revealSeconds;
        }

        private void AnimateFirst(float elapsed)
        {
            float progress = Mathf.Clamp01(elapsed / revealSeconds);
            firstTitle.Sample(progress, cardOpacity[0], buttonOpacity);
            Continue.interactable = elapsed >= revealSeconds;
        }

        private void AnimateCelebration(float elapsed)
        {
            lights.Sample(elapsed);
            headlineOpacity.alpha = Mathf.SmoothStep(0, 1, elapsed / .32f);
            awardOpacity.alpha = Mathf.SmoothStep(0, 1, (elapsed - .1f) / .34f);
            for (int i = 0; i < visible; i++)
            {
                float t = lights.Appearance(i);
                cardOpacity[i].alpha = Mathf.SmoothStep(0, 1, t * 1.45f);
                float rise = 1 - (1 - t) * (1 - t) * (1 - t);
                cards[i].localScale = Vector3.one * (.66f + .34f * rise + .045f * Mathf.Sin(t * Mathf.PI));
            }
            buttonOpacity.alpha = Mathf.SmoothStep(0, 1, 1 - (revealSeconds - elapsed) / .24f);
            Continue.interactable = elapsed >= revealSeconds;
        }

        private void ResizeEntrance(float elapsed)
        {
            for (int i = 0; i < visible; i++)
            {
                float progress = Mathf.Clamp01((elapsed - i * stagger) / ManualEntrance);
                cards[i].localScale = Vector3.one * Mathf.Lerp(.64f, 1, 1 - Mathf.Pow(1 - progress, 3));
            }
        }

        internal WinnerLeaderboard CreateLeaderboard(Transform parent) => new WinnerLeaderboard(parent, names[0].font);
    }
}
