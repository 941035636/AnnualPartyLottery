using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    public sealed class LotteryScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text annualTitle, lotteryTitle, awardName, prizeName, awardProgress, roundSize;
        [SerializeField] private TMP_Text stateTitle, stateDetail, total, winners, remaining, drawCaption;
        [SerializeField] private TMP_Text mark, prizeMark;
        [SerializeField] private RectTransform progress;
        [SerializeField] private RawImage prizeImage, logo;
        [SerializeField] private GalaGlow revealLight;
        private float statisticPulseAt = -10;
        private float revealAt = -1, revealDuration;
        private static readonly Color RevealTint = new Color(1, .57f, .20f, 0);
        [field: SerializeField] public Button Previous { get; private set; }
        [field: SerializeField] public Button Draw { get; private set; }
        [field: SerializeField] public Button Next { get; private set; }
        [field: SerializeField] public RawImage StageArtwork { get; private set; }

        public void Build(UiKit ui)
        {
            var logoFrame = Card(transform, "Logo", Area(72, 61, 72, 72), Insets);
            mark = ui.Label(logoFrame, "Placeholder", ScreenRect, "礼", 38, Gold);
            logo = ui.Picture(Place(logoFrame, "Logo Margin", Part(.07f, .07f, .86f, .86f)), "Artwork", ScreenRect);
            logo.gameObject.SetActive(false);
            annualTitle = ui.Label(transform, "Annual Title", Area(165, 58, 495, 80), "", 38, Ivory, TextAlignmentOptions.Left);
            Glow(transform, "Title Wash", Area(520, 12, 880, 180), new Color(.9f, .42f, .14f, .24f));
            lotteryTitle = Gild(ui.Label(transform, "Lottery Title", Area(600, 40, 720, 113), "", 80, Ivory), 6);
            Fill(transform, "Header rule", Area(72, 163, 1776, 1.5f), Line);
            Fill(transform, "Title Rule Accent", Area(840, 162, 240, 2.5f), Gold);

            var award = SidePanel("Award Panel", Area(72, 231, 376, 605));
            ui.Label(award, "Section", Part(.06f, .043f, .88f, .07f), "当前奖项", 25, Muted, TextAlignmentOptions.Left);
            awardName = Gild(ui.Label(award, "Award Name", Part(.06f, .115f, .88f, .14f), "", 62, Ivory, TextAlignmentOptions.Left));
            var art = Place(award, "Prize Frame", Part(.025f, .262f, .95f, .407f));
            Glow(art, "Prize Halo", Part(-.08f, -.2f, 1.16f, 1.36f), new Color(.98f, .42f, .12f, .70f));
            var plinth = SurfaceImage(art, "Gold Plinth", Part(.08f, .888f, .84f, .079f), new Color(.89f, .54f, .24f, .94f));
            plinth.Style(9, new Color(.58f, .26f, .15f));
            Fill(art, "Plinth Highlight", Part(.13f, .888f, .74f, .009f), Gold);
            Glow(art, "Plinth Reflection", Part(.13f, .90f, .74f, .16f), new Color(1, .72f, .32f, .39f));
            prizeMark = ui.Label(art, "Prize Placeholder", ScreenRect, "礼", 70, Gold);
            prizeImage = ui.Picture(Place(art, "Prize Margin", Part(.005f, .009f, .99f, .88f)), "Prize Picture", ScreenRect);
            prizeImage.gameObject.SetActive(false);
            prizeName = ui.Label(award, "Prize Name", Part(.06f, .673f, .88f, .092f), "", 36, Ivory, TextAlignmentOptions.Left);
            roundSize = ui.Label(award, "Round Size", Part(.06f, .777f, .88f, .081f), "", 26, Muted, TextAlignmentOptions.Left);
            awardProgress = ui.Label(award, "Award Progress", Part(.06f, .855f, .88f, .07f), "", 26, Muted, TextAlignmentOptions.Left);
            var track = SurfaceImage(award, "Progress Track", Part(.06f, .944f, .88f, .013f), new Color(.62f, .28f, .17f, .37f)).rectTransform;
            progress = SurfaceImage(track, "Progress", ScreenRect, Gold).rectTransform;

            var statistics = SidePanel("Statistics Panel", Area(1480, 231, 368, 605));
            total = Stat(ui, statistics, "参与人数", .08f);
            winners = Stat(ui, statistics, "已中奖人数", .385f);
            remaining = Stat(ui, statistics, "剩余候选人数", .69f);
            Fill(statistics, "Rule 1", Part(.08f, .358f, .84f, .0018f), Line);
            Fill(statistics, "Rule 2", Part(.08f, .663f, .84f, .0018f), Line);
            statistics.gameObject.SetActive(false);

            Glow(transform, "Stage Halo", Area(420, 148, 1080, 700), new Color(.94f, .36f, .12f, .60f));
            revealLight = Place(transform, "Reveal Light", Area(405, 120, 1110, 820)).gameObject.AddComponent<GalaGlow>();
            revealLight.raycastTarget = false;
            revealLight.color = RevealTint;
            StageArtwork = ui.Picture(transform, "3D Name Sphere", Area(459, 155, 1002, 668));
            StageArtwork.enabled = false;
            StageArtwork.raycastTarget = false;
            stateTitle = ui.Label(transform, "Draw Status", Area(484, 781, 952, 70), "", 48, Ivory);
            stateDetail = ui.Label(transform, "Draw Detail", Area(480, 842, 960, 37), "", 25, Muted, wrap: true);

            Previous = ui.Button(transform, "Previous Award", Area(462, 904, 250, 80), "上一奖项");
            Glow(transform, "Action Halo", Area(674, 854, 572, 175), new Color(1, .50f, .15f, .6f));
            Draw = ui.Button(transform, "Draw Action", Area(748, 890, 424, 108), "开始抽奖", true, out drawCaption);
            Next = ui.Button(transform, "Next Award", Area(1208, 904, 250, 80), "下一奖项");
        }

        public void SetHeader(AppSettings settings, Texture artwork)
        {
            annualTitle.text = settings.annualTitle;
            lotteryTitle.text = settings.lotteryTitle;
            mark.enabled = artwork == null;
            logo.gameObject.SetActive(artwork != null);
            Display(logo, artwork, 1);
        }

        public void SetPrize(Texture artwork)
        {
            prizeMark.enabled = artwork == null;
            prizeImage.gameObject.SetActive(artwork != null);
            Display(prizeImage, artwork, 2);
        }

        public void Show(LotteryStatus info, bool canStop)
        {
            if (info.State != LotteryState.Revealing && revealAt >= 0)
            {
                revealAt = -1;
                revealLight.color = RevealTint;
            }
            awardName.text = info.Award.Name;
            prizeName.text = info.Award.Prize;
            roundSize.text = info.NextDrawCount > 0 ? $"本轮抽取  {info.NextDrawCount} 人" : "";
            awardProgress.text = $"奖项进度  {info.AwardDrawnCount} / {info.Award.TotalCount}";
            var fraction = info.AwardDrawnCount / (float)info.Award.TotalCount;
            Fit(progress, Part(0, 0, fraction, 1));
            var totalText = info.ParticipantCount.ToString();
            var winnerText = info.UniqueWinnerCount.ToString();
            var candidateText = info.CandidateCount.ToString();
            if (winners.text.Length > 0 && (winners.text != winnerText || remaining.text != candidateText))
                statisticPulseAt = Time.unscaledTime;
            total.text = totalText;
            winners.text = winnerText;
            remaining.text = candidateText;
            var navigable = !info.FixedOrder && (info.State == LotteryState.Ready || info.State == LotteryState.AwardCompleted);
            Previous.interactable = navigable && info.AwardIndex > 0;
            Next.interactable = navigable && info.AwardIndex < info.AwardCount - 1;
            Draw.interactable = info.CanStart || (info.State == LotteryState.Rolling && canStop) || info.State == LotteryState.Error;
            drawCaption.text = info.State == LotteryState.Rolling ? "停止抽奖" :
                info.State == LotteryState.Error ? "重试" : "开始抽奖";
            stateDetail.text = "";
            switch (info.State)
            {
                case LotteryState.Rolling:
                    stateTitle.text = "正在抽奖";
                    stateDetail.text = "请主持人停止抽奖";
                    break;
                case LotteryState.Committing:
                case LotteryState.Revealing:
                    stateTitle.text = "即将揭晓";
                    stateDetail.text = "";
                    break;
                case LotteryState.AwardCompleted:
                    stateTitle.text = "当前奖项已完成";
                    stateDetail.text = "请选择其他奖项";
                    break;
                case LotteryState.AllCompleted:
                    stateTitle.text = "本次抽奖圆满结束";
                    stateDetail.text = $"共 {info.UniqueWinnerCount} 人中奖";
                    if (info.FixedOrder)
                        stateDetail.text += " · F8 导出";
                    break;
                case LotteryState.Error:
                    stateTitle.text = "暂时无法揭晓";
                    stateDetail.text = info.Failure == LotteryActionResult.CommitFailed ? "请重试保存本轮结果" : "请重试本轮抽奖";
                    break;
                default:
                    stateTitle.text = info.CanStart ? "准备抽奖" : "候选人数不足";
                    break;
            }
        }

        public void SetHostMessage(string message) => stateDetail.text = message;

        private BrocadeStage brocade;
        internal void DressStage(AppSettings settings, TMP_FontAsset font)
        {
            if (font != null) font.TryAddCharacters(settings.companyName + settings.annualTitle +
                "一二三四等奖0123456789名 ·开始抽奖");
            brocade = new BrocadeStage(font, annualTitle, lotteryTitle, stateTitle, stateDetail, Draw, drawCaption);
            brocade.Inscribe(settings, annualTitle);
        }

        internal void Backdrop(RawImage image, Texture fallback, bool visible)
        {
            if (brocade != null) brocade.Backdrop(image, fallback, visible);
            else Display(image, fallback, 16f/9f, true);
        }

        private void OnDestroy() => brocade?.Release();

        private CanvasGroup action, haloOpacity;
        private float fadeStarted;

        internal void EnableCeremony()
        {
            action = Draw.gameObject.AddComponent<CanvasGroup>();
            haloOpacity = transform.Find("Action Halo").gameObject.AddComponent<CanvasGroup>();
            Fit(StageArtwork.rectTransform, ScreenRect);
            StageArtwork.transform.SetAsFirstSibling();
            awardName.transform.parent.gameObject.SetActive(false);
            mark.transform.parent.gameObject.SetActive(false);
            var halo = transform.Find("Stage Halo");
            if (halo != null)
                halo.gameObject.SetActive(false);
            annualTitle.alignment = TextAlignmentOptions.Center;
            Fit(annualTitle.rectTransform, Area(620, 24, 680, 44));
            Fit(lotteryTitle.rectTransform, Area(600, 67, 720, 88));
            Fit(stateTitle.rectTransform, Area(550, 174, 820, 49));
            Fit(stateDetail.rectTransform, Area(550, 224, 820, 36));
        }

        private CanvasGroup[] weaveHeader;

        internal void FadeWeaveHeader(float opacity)
        {
            if (weaveHeader == null)
            {
                Transform[] items = { annualTitle.transform, lotteryTitle.transform, stateTitle.transform,
                    stateDetail.transform, transform.Find("Title Wash"), transform.Find("Header rule"),
                    transform.Find("Title Rule Accent") };
                weaveHeader = new CanvasGroup[items.Length];
                for (int i = 0; i < items.Length; ++i)
                    // In Play Mode a missing Unity component can be a managed placeholder.
                    if (items[i] != null && !items[i].TryGetComponent(out weaveHeader[i]))
                        weaveHeader[i] = items[i].gameObject.AddComponent<CanvasGroup>();
            }
            brocade?.Fade(opacity);
            foreach (var group in weaveHeader)
                if (group != null && group.alpha != opacity) group.alpha = opacity;
        }

        internal void ShowCeremony(CeremonyPhase phase, LotteryStatus info)
        {
            Previous.gameObject.SetActive(false);
            Next.gameObject.SetActive(false);
            bool idle = phase == CeremonyPhase.Idle && info.CanStart;
            if (idle)
            {
                Draw.gameObject.SetActive(true);
                if (weaveHeader != null) FadeWeaveHeader(1);
                action.alpha = haloOpacity.alpha = 1;
            }
            else if (phase == CeremonyPhase.Gathering)
            {
                fadeStarted = Time.unscaledTime;
                drawCaption.text = "开始抽奖";
            }
            else action.alpha = haloOpacity.alpha = 0;
            action.blocksRaycasts = idle;
            Draw.interactable = idle;
            brocade?.Cue(phase, info.AwardIndex);
            stateTitle.text = $"{info.Award.Name} · {info.Award.TotalCount}名";
            stateDetail.text = phase == CeremonyPhase.Protected ? "本轮开奖暂停，请等待工作人员处理" : "";
        }

        public void BeginRevealLight(float duration)
        {
            revealAt = Time.unscaledTime;
            revealDuration = duration;
        }

        private void LateUpdate()
        {
            brocade?.Tick();
            if (action != null && !action.blocksRaycasts && action.alpha > 0)
                action.alpha = haloOpacity.alpha = 1 - Mathf.SmoothStep(0, 1, (Time.unscaledTime - fadeStarted) / .42f);
            if (revealAt >= 0)
            {
                var reveal = RevealTint;
                reveal.a = .91f * Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(revealDuration * .60f, Mathf.Max(.001f, revealDuration), Time.unscaledTime - revealAt));
                if (revealLight.color != reveal) revealLight.color = reveal;
            }
            var amount = Mathf.Clamp01((Time.unscaledTime - statisticPulseAt) / .44f);
            if (amount >= 1 && winners.transform.localScale == Vector3.one) return;
            var scale = Vector3.one * (1 + .068f * Mathf.Sin(Mathf.PI * amount));
            winners.transform.localScale = scale;
            remaining.transform.localScale = scale;
        }

        private RectTransform SidePanel(string name, Rect area)
        {
            var panel = SurfaceImage(transform, name, area, new Color(.207f, .046f, .075f, .53f)).rectTransform;
            Fill(panel, "Gold Accent", Part(.06f, .012f, .40f, .003f), Line);
            return panel;
        }

        private static TMP_Text Stat(UiKit ui, Transform parent, string caption, float top)
        {
            ui.Label(parent, caption + " Label", Part(.09f, top, .82f, .075f), caption, 27, Muted, TextAlignmentOptions.Left);
            return Gild(ui.Label(parent, caption, Part(.09f, top + .076f, .82f, .173f), "", 79, Ivory, TextAlignmentOptions.Left));
        }
    }
}
