using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    public sealed class GalaScreens : MonoBehaviour
    {
        private const float FadeSeconds = .17f;
        private const float MinimumRollingSeconds = .45f;
        private static readonly KeyCode[] HostKeys = { KeyCode.F11, KeyCode.Escape, KeyCode.Space,
            KeyCode.Return, KeyCode.KeypadEnter, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.F8, KeyCode.F9 };

        [SerializeField] private AppManager app;
        private EntryPrompt entry;
        [SerializeField] private LotteryScreen lottery;
        [SerializeField] private WinnerScreen winners;
        [SerializeField] private CanvasGroup lotteryPanel, winnerPanel;
        [SerializeField] private GameObject badge = null, exitDialog;
        [SerializeField] private Button exit, cancelExit;
        [SerializeField] private RawImage background;
        [SerializeField] private Texture2D defaultBackground, defaultPrize;
        private Texture2D stageBackground;
        [SerializeField] private NameSphere sphere;
        [SerializeField] private GalaAudio audioService;

        private readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private LotteryController controller;
        private CanvasGroup activePanel;
        private Coroutine transition;
        private HashSet<string> duplicateNames;
        private string prizeKey;
        private Texture2D prize;
        private float allowStopAt = float.PositiveInfinity;
        private bool stopEnabled;
        private bool quitting;
        private int lastCommandFrame = -1;
        private string revealRoundId;
        private float revealDeadline;
        private Coroutine revealAnimation;
        private bool automatic;
        private CeremonyPhase ceremonyPhase;
        private IAwardCeremony ceremony;
        private float ceremonyStarted;
        private WinnerLeaderboard leaderboard;
        private GalaGlow centerLight;
        private FirstPrizeFilm firstFilm, gatesFilm, riverFilm, plaqueFilm;
        private FirstPrizeFilm AwardFilm => prizeKey == "first" ? firstFilm : prizeKey == "second" ? gatesFilm :
            prizeKey == "third" ? riverFilm : prizeKey == "fourth" ? plaqueFilm : null;
        private string ScoreKey => ceremony == AwardCeremonies.ClassicFourth ? "fourth-classic" : prizeKey;
        private bool weaving, inkPrelude, journeyPending;
        private RiverStars riverStars;
        private float liftTime, inkStarted;
        private bool lifting, signing, hiddenForLake;
        private int liftFrame;
        private InkTheme inkTheme;
        private float inkLead;

        public void BindShowEffects(NameSphere nameSphere, GalaAudio audio)
        {
            sphere = nameSphere;
            audioService = audio;
        }

        public void Build(AppManager manager, TMP_FontAsset font, Texture2D backdrop, Texture2D prizePlaceholder)
        {
            app = manager;
            defaultBackground = backdrop;
            defaultPrize = prizePlaceholder;
            var ui = new UiKit(font);
            Fill(transform, "Backdrop Color", ScreenRect, new Color32(47, 8, 15, 255));
            background = ui.Picture(transform, "Backdrop Artwork", ScreenRect);
            Display(background, backdrop, 16f / 9f, true);
            Glow(transform, "Quiet Center Light", Area(180, 30, 1560, 940), new Color(.72f, .19f, .12f, .34f));
            var glints = Place(transform, "Floating Gold Dust", ScreenRect).gameObject.AddComponent<GalaAtmosphere>();
            glints.color = new Color(1, .70f, .35f, .58f);
            glints.raycastTarget = false;

            lotteryPanel = MakePanel("LotteryPanel");
            lottery = lotteryPanel.gameObject.AddComponent<LotteryScreen>();
            lottery.Build(ui);
            winnerPanel = MakePanel("WinnerPanel");
            winnerPanel.gameObject.SetActive(false);
            winners = winnerPanel.gameObject.AddComponent<WinnerScreen>();
            winners.Build(ui);

            var shade = Fill(transform, "Confirm Exit", ScreenRect, new Color(0, 0, 0, .72f));
            shade.raycastTarget = true;
            exitDialog = shade.gameObject;
            var dialog = Card(shade.transform, "Dialog", Area(568, 331, 784, 418), Surface);
            ui.Label(dialog, "Question", Part(.1f, .12f, .8f, .22f), "退出抽奖系统？", 55, Ivory);
            ui.Label(dialog, "Consequence", Part(.10f, .36f, .80f, .18f), "退出后将结束本场抽奖。", 31, Muted);
            cancelExit = ui.Button(dialog, "Cancel Exit", Part(.10f, .67f, .37f, .20f), "留在这里");
            exit = ui.Button(dialog, "Confirm Exit Button", Part(.53f, .67f, .37f, .20f), "确认退出", true);
            exitDialog.SetActive(false);
            lotteryPanel.gameObject.SetActive(false);
        }

        private CanvasGroup MakePanel(string name) =>
            Place(transform, name, ScreenRect).gameObject.AddComponent<CanvasGroup>();

        private void Start()
        {
            // Older serialized scenes still have the corner marker.
            if (badge != null) badge.SetActive(false);
            centerLight = transform.Find("Quiet Center Light")?.GetComponent<GalaGlow>();
            var config = app.Configuration;
            var settings = config?.Settings;
            var logo = ReadPicture("Logo.png");
            stageBackground = ReadPicture("Background.png") ?? defaultBackground;
            if (config != null)
            {
                var store = (ILotteryRoundStore)app.Production ?? new RehearsalRounds(app.ResultsRoot);
                controller = new LotteryController(config, store);
                automatic = app.Production != null || settings.automaticCeremony;
                TMP_FontAsset displayFont = null;
                if (automatic)
                {
                    lottery.EnableCeremony();
                    leaderboard = winners.CreateLeaderboard(transform);
                    leaderboard.Configure(exitDialog.transform, settings);
                    var heading = settings.annualTitle.Trim();
                    var company = (settings.companyName ?? "").Trim();
                    if (company.Length > 0 && !heading.Contains(company))
                    {
                        int afterYear = heading.Length >= 4 && int.TryParse(heading.Substring(0, 4), out _) ? 4 : 0;
                        heading = heading.Insert(afterYear, company);
                    }
                    winners.ConfigureFirst(heading);
                    PlayCeremonyCue(() =>
                    {
                        var stage = Place(transform, "First Prize Film", ScreenRect);
                        stage.SetSiblingIndex(lotteryPanel.transform.GetSiblingIndex());
                        firstFilm = stage.gameObject.AddComponent<FirstPrizeFilm>();
                        var gates = Place(transform, "Five Blessings", ScreenRect);
                        gates.SetSiblingIndex(lotteryPanel.transform.GetSiblingIndex());
                        gatesFilm = gates.gameObject.AddComponent<FirstPrizeFilm>();
                        gatesFilm.Gates = true;
                        var river = Place(transform, "Star River", ScreenRect);
                        river.SetSiblingIndex(lotteryPanel.transform.GetSiblingIndex());
                        riverFilm = river.gameObject.AddComponent<FirstPrizeFilm>();
                        riverFilm.River = true;
                        var plaques = Place(transform, "Ten Blessing Plaques", ScreenRect);
                        plaques.SetSiblingIndex(lotteryPanel.transform.GetSiblingIndex());
                        plaqueFilm = plaques.gameObject.AddComponent<FirstPrizeFilm>();
                        plaqueFilm.Plaques = true;
                        displayFont = firstFilm.PrepareTypography(config);
                        winners.ConfigureFirst(heading, displayFont);
                        leaderboard.Typography(displayFont);
                    });
                    // Keep the stars above the lottery panel, below the actual saved names.
                    var sky = Place(transform, "River stars", ScreenRect);
                    sky.SetSiblingIndex(winnerPanel.transform.GetSiblingIndex());
                    riverStars = sky.gameObject.AddComponent<RiverStars>();
                    riverStars.raycastTarget = false;
                    riverStars.enabled = false;
                    // Start preparing the opening act before the first input.
                    if (plaqueFilm != null && controller.Status.Award?.Id == "fourth")
                        PlayCeremonyCue(() => plaqueFilm.Prepare());
                }
                duplicateNames = new HashSet<string>(config.Participants.GroupBy(person => person.Name)
                    .Where(group => group.Count() > 1).Select(group => group.Key));
                lottery.SetHeader(settings, logo);
                if (automatic) PlayCeremonyCue(() => lottery.DressStage(settings, displayFont));
            }
            var consequence = exitDialog.transform.Find("Dialog/Consequence");
            if (consequence != null)
                consequence.GetComponent<TMP_Text>().text = app.Production == null ?
                    "退出后将结束本场抽奖。" : "下次启动可恢复已保存的正式进度。";
            if (config != null && sphere != null && audioService != null)
            {
                sphere.Initialize(settings, lottery.StageArtwork, winners.Celebration, automatic);
                audioService.Initialize(app);
            }
            lottery.Draw.onClick.AddListener(() => Execute(DrawAction));
            lottery.Previous.onClick.AddListener(() => Execute(() => MoveAward(-1)));
            lottery.Next.onClick.AddListener(() => Execute(() => MoveAward(1)));
            winners.Previous.onClick.AddListener(() => Execute(() => winners.Page(-1)));
            winners.Next.onClick.AddListener(() => Execute(() => winners.Page(1)));
            winners.Continue.onClick.AddListener(() => Execute(Continue));
            cancelExit.onClick.AddListener(() => Execute(Back));
            exit.onClick.AddListener(() => Execute(Quit));
            Application.wantsToQuit += WantsToQuit;

            if (settings != null && settings.IsRehearsal)
            {
                RefreshLottery();
                Show(lotteryPanel);
                return;
            }

            // Only failed preflight or an explicit production confirmation needs a prompt.
            activePanel = MakePanel("Entry Prompt");
            activePanel.transform.SetSiblingIndex(exitDialog.transform.GetSiblingIndex());
            ShowBackground(activePanel);
            var ui = new UiKit(cancelExit.GetComponentInChildren<TMP_Text>(true).font);
            entry = new EntryPrompt(activePanel, ui, app.Production?.IsStarted == true);
            if (config == null)
                entry.Error(app.StartupError);
            else
                entry.Confirm.onClick.AddListener(() => Execute(ConfirmEntry));
        }

        private void TickRiver()
        {
            if (signing)
            {
                float ink = Time.unscaledTime - inkStarted;
                riverStars.Sample(RiverStars.EndAt + ink, ink);
                if (ink >= ceremony.RevealSeconds) signing = false;
                return;
            }
            if (!lifting)
            {
                if (prizeKey != "third" || ceremonyPhase < CeremonyPhase.Gathering ||
                    ceremonyPhase > CeremonyPhase.Compressing) return;
                float elapsed = Time.unscaledTime - ceremonyStarted - inkLead;
                if (elapsed < RiverStars.StartAt) return;
                StartLift();
            }
            if (liftFrame == Time.frameCount) return;
            liftFrame = Time.frameCount;
            // A decoder or disk stall must not consume the flight in a single frame.
            liftTime = Mathf.Min(RiverStars.EndAt, liftTime + Mathf.Min(.10f, Time.unscaledDeltaTime));
            riverStars.Sample(liftTime, -1);
            if (!weaving)
            {
                lotteryPanel.alpha = 1 - Mathf.SmoothStep(0, 1, (liftTime - RiverStars.StartAt) / .8f);
                if (lotteryPanel.alpha <= 0 && sphere != null && !hiddenForLake)
                {
                    hiddenForLake = true;
                    sphere.ShowStage(false);
                }
            }
        }

        private void StartLift()
        {
            riverStars.ResetFlight();
            lifting = true;
            hiddenForLake = false;
            liftTime = RiverStars.StartAt;
            liftFrame = Time.frameCount;
            if (riverFilm != null) PlayCeremonyCue(riverFilm.BeginLakeFallback);
            app.Log.Write("info", "river.lift", weaving ? "journey" : "lake fallback");
        }

        private void Update()
        {
            if (riverStars != null && (lifting || signing || prizeKey == "third")) TickRiver();
            leaderboard?.Tick();
            if (sphere != null && sphere.Effects != null)
                audioService?.SetCharge(sphere.Effects.PitchLift, sphere.Effects.AudioGain);
            if (automatic && ceremonyPhase >= CeremonyPhase.Gathering && ceremonyPhase <= CeremonyPhase.Compressing)
                AdvanceCeremony();
            if (revealRoundId != null && Time.unscaledTime >= revealDeadline)
            {
                if (revealAnimation != null)
                    StopCoroutine(revealAnimation);
                app.Log.Write("warn", "reveal.timeout", "使用已保存结果直接展示");
                ShowSavedResult(revealRoundId);
            }
            if (Time.unscaledTime >= allowStopAt)
            {
                allowStopAt = float.PositiveInfinity;
                stopEnabled = true;
                RefreshLottery();
            }
            foreach (var key in HostKeys)
            {
                if (!Input.GetKeyDown(key))
                    continue;
                HandleHostKey(key);
                break;
            }
        }

        public void HandleHostKey(KeyCode key)
        {
            if (exitDialog.activeSelf && key != KeyCode.Escape && key != KeyCode.F11)
                return;
            switch (key)
            {
                case KeyCode.F11: Execute(() => Screen.fullScreen = !Screen.fullScreen); break;
                case KeyCode.Escape: Execute(Back); break;
                case KeyCode.Space:
                    Execute(AtEntry ? (System.Action)ConfirmEntry : DrawAction);
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter: Execute(Continue); break;
                case KeyCode.LeftArrow: Execute(() => PreviousOrNext(-1)); break;
                case KeyCode.RightArrow: Execute(() => PreviousOrNext(1)); break;
                case KeyCode.F8: Execute(ExportResults); break;
                case KeyCode.F9: Execute(RetryCeremony); break;
            }
        }

        private void Execute(System.Action action)
        {
            if (transition != null || lastCommandFrame == Time.frameCount)
                return;
            lastCommandFrame = Time.frameCount;
            action();
        }

        private bool AtEntry => entry != null && activePanel == entry.Panel;

        private void ConfirmEntry()
        {
            if (!AtEntry || controller == null || app.Production == null || exitDialog.activeSelf)
                return;
            try { app.Production.ConfirmEntry(); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException ||
                e is InvalidDataException || e is System.ArgumentException || e is ConfigurationException)
            {
                entry.Error("无法确认正式会话，请检查记录与存储权限后重新启动。");
                controller = null;
                return;
            }
            RefreshLottery();
            if (app.Production != null && controller.Status.State == LotteryState.ShowingResult)
            {
                ShowWinnerPanel();
                return;
            }
            if (automatic && controller.Status.IsComplete)
            {
                ShowLeaderboard();
                return;
            }
            Show(lotteryPanel);
            if (controller.Status.State == LotteryState.AllCompleted)
                ExportResults();
        }

        private void DrawAction()
        {
            if (controller == null || activePanel != lotteryPanel || exitDialog.activeSelf)
                return;
            var current = controller.Status;
            if (current.State == LotteryState.Ready)
            {
                if (controller.Start() == LotteryActionResult.Success)
                {
                    if (automatic)
                    {
                        ceremonyStarted = Time.unscaledTime;
                        ceremonyPhase = CeremonyPhase.Gathering;
                        inkPrelude = inkTheme != InkTheme.None &&
                            sphere != null && sphere.InkReady && AwardFilm != null && AwardFilm.Ready;
                        inkLead = inkPrelude ? GildedInk.LeadFor(inkTheme) : 0;
                        weaving = journeyPending = inkPrelude;
                        if (!inkPrelude && AwardFilm != null)
                            PlayCeremonyCue(() => weaving = AwardFilm.Begin());
                        if (!weaving && prizeKey == "fourth")
                            ceremony = AwardCeremonies.ClassicFourth;
                        if (sphere != null) sphere.FirstWeave = weaving;
                        PlayCeremonyCue(() => sphere?.BeginCeremony(ceremony, inkPrelude));
                        if (!inkPrelude) PlayCeremonyCue(() => audioService?.PlayGather(ScoreKey));
                        else PlayCeremonyCue(() => audioService?.PlayInk(inkTheme));
                        RefreshLottery();
                        return;
                    }
                    stopEnabled = false;
                    allowStopAt = Time.unscaledTime + MinimumRollingSeconds;
                    sphere?.SetRolling(true);
                    audioService?.PlayRolling();
                }
                RefreshLottery();
            }
            else if (!automatic && ((current.State == LotteryState.Rolling && stopEnabled) || current.State == LotteryState.Error))
            {
                CommitAndReveal(current);
            }
        }

        private void AdvanceCeremony()
        {
            float age = Time.unscaledTime - ceremonyStarted;
            // The original silk animation, score and reveal keep their relative cues.
            // This clock advances even if the introductory effect or decoder fails.
            float elapsed = age - inkLead;
            if (journeyPending && elapsed >= 0)
            {
                journeyPending = false;
                PlayCeremonyCue(() => AwardFilm.Begin());
                PlayCeremonyCue(() => audioService?.PlayGather(ScoreKey, afterInk: true));
            }
            if (weaving && ceremonyPhase == CeremonyPhase.Gathering)
            {
                // Let the letter strokes finish their paths after the stage header has retired.
                lottery.FadeWeaveHeader(1 - Mathf.SmoothStep(0, 1, inkPrelude ?
                    Mathf.InverseLerp(.06f, .94f, age) : Mathf.InverseLerp(.38f, 1.86f, elapsed)));
                lotteryPanel.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ceremony.GatherSeconds - .48f, ceremony.GatherSeconds, elapsed));
            }
            if (ceremonyPhase == CeremonyPhase.Gathering && elapsed >= ceremony.GatherSeconds)
            {
                ceremonyPhase = CeremonyPhase.Charging;
                if (weaving) PlayCeremonyCue(() => sphere?.ShowStage(false));
                else PlayCeremonyCue(() => sphere?.SetRolling(true, ceremony.ChargeSeconds));
                PlayCeremonyCue(() => audioService?.PlayCharge(ScoreKey));
            }
            if (ceremonyPhase == CeremonyPhase.Charging && elapsed >= ceremony.GatherSeconds + ceremony.ChargeSeconds)
                ceremonyPhase = CeremonyPhase.Peak;
            float focusAt = ceremony.GatherSeconds + ceremony.ChargeSeconds + ceremony.PeakSeconds;
            if (ceremonyPhase == CeremonyPhase.Peak && elapsed >= focusAt)
            {
                ceremonyPhase = CeremonyPhase.Compressing;
                if (weaving) PlayCeremonyCue(() => AwardFilm.PrerollResult());
            }
            if (ceremonyPhase == CeremonyPhase.Compressing && elapsed >= focusAt + ceremony.FocusSeconds)
                CommitAndReveal(controller.Status);
        }

        private void PlayCeremonyCue(System.Action cue)
        {
            try { cue(); }
            catch (System.Exception e)
            {
                app.Log.Write("warn", "ceremony.visual.unavailable", e.GetType().Name);
            }
        }

        private void RetryCeremony()
        {
            if (automatic && ceremonyPhase == CeremonyPhase.Protected && activePanel == lotteryPanel &&
                controller.Status.State == LotteryState.Error)
                CommitAndReveal(controller.Status);
        }

        private void CommitAndReveal(LotteryStatus current)
        {
            if (automatic)
            {
                ceremonyPhase = CeremonyPhase.Saving;
                RefreshLottery();
            }
            var result = current.State == LotteryState.Error ? controller.Retry(current.Round.Id) : controller.Stop(current.Round.Id);
            if (result == LotteryActionResult.Success)
            {
                ceremonyPhase = CeremonyPhase.Burst;
                RefreshLottery();
                revealRoundId = current.Round.Id;
                revealDeadline = Time.unscaledTime + (automatic ? Mathf.Max(2f, ceremony.BurstSeconds + 1f) : 15f);
                revealAnimation = StartCoroutine(Reveal(current.Round.Id));
            }
            else
            {
                ceremonyPhase = CeremonyPhase.Protected;
                if (lifting)
                {
                    lifting = false;
                    riverStars.enabled = false;
                    lotteryPanel.alpha = 1;
                    riverFilm?.Hide();
                }
                if (weaving)
                {
                    lotteryPanel.alpha = 1;
                    lottery.FadeWeaveHeader(1);
                    PlayCeremonyCue(() => AwardFilm.Hide());
                }
                RefreshLottery();
                if (automatic) PlayCeremonyCue(() => sphere?.PauseCeremony());
                else PlayCeremonyCue(() => sphere?.SetRolling(false));
                PlayCeremonyCue(() => audioService?.PlayAmbient());
            }
        }

        private IEnumerator Reveal(string roundId)
        {
            if (automatic)
            {
                PlayCeremonyCue(() => audioService?.PlayBurst(ScoreKey));
                if (prizeKey == "third" && riverStars != null)
                {
                    // The result is already durable. Only the presentation waits for the last star.
                    if (!lifting) StartLift();
                    revealDeadline = Time.unscaledTime + (RiverStars.EndAt - liftTime) + 4f;
                    while (liftTime < RiverStars.EndAt)
                    {
                        // Allow for slow frames while the river is still advancing.
                        if (liftFrame == Time.frameCount)
                            revealDeadline = Time.unscaledTime + (RiverStars.EndAt - liftTime) + 4f;
                        yield return null;
                    }
                    app.Log.Write("info", "river.landed", $"flight meshes={riverStars.FlightFrames}");
                }
                else if (weaving)
                {
                    lotteryPanel.alpha = 0;
                    PlayCeremonyCue(() => AwardFilm.Unveil(ceremony.BurstSeconds));
                    yield return new WaitForSecondsRealtime(ceremony.BurstSeconds);
                }
                else if (sphere != null)
                    yield return sphere.ReleaseCeremony(ceremony.BurstSeconds);
                else
                    yield return new WaitForSecondsRealtime(ceremony.BurstSeconds);
            }
            else
            {
                audioService?.PlayAmbient();
                lottery.BeginRevealLight(sphere?.Effects != null ? sphere.Effects.ReleaseSeconds :
                    app.Configuration.Settings.decelerationDuration);
                if (sphere != null) yield return sphere.Reveal(controller.CurrentResult);
                else yield return new WaitForSecondsRealtime(.32f);
            }
            ShowSavedResult(roundId);
        }

        private void ShowSavedResult(string roundId)
        {
            revealRoundId = null;
            revealAnimation = null;
            if (controller.FinishReveal(roundId) == LotteryActionResult.Success)
                ShowWinnerPanel();
        }

        private void ShowWinnerPanel()
        {
            if (lifting)
            {
                lifting = false;
                signing = true;
                inkStarted = Time.unscaledTime;
            }
            ceremonyPhase = CeremonyPhase.Results;
            var status = controller.Status;
            var label = !automatic || status.AwardRemaining > 0 ? "继续抽奖" :
                status.AwardIndex + 1 == status.AwardCount ? "查看中奖总榜" : "进入下一奖项";
            winners.SetSaveMessage(label);
            winners.RiverPresentation = automatic && prizeKey == "third" && riverFilm != null && riverFilm.Available;
            winners.GatePresentation = automatic && prizeKey == "second" && gatesFilm != null && gatesFilm.Available;
            winners.PlaquePresentation = automatic && prizeKey == "fourth" &&
                ceremony != AwardCeremonies.ClassicFourth && plaqueFilm != null && plaqueFilm.Available;
            winners.RestoredPlaques = winners.PlaquePresentation && AtEntry;
            winners.Show(controller.CurrentResult, duplicateNames, prize, automatic ? ceremony : null);
            Show(winnerPanel);
        }

        private void ShowLeaderboard()
        {
            bool finale = activePanel == winnerPanel;
            if (app.Production != null)
            {
                var detail = exitDialog.transform.Find("Dialog/Consequence");
                if (detail != null)
                    detail.GetComponent<TMP_Text>().text = "本场结果已保存，重启后可开始新一场。";
            }
            PlayCeremonyCue(leaderboard.Prepare);
            leaderboard.Show(controller.WinningHistory(), duplicateNames, finale);
            PlayCeremonyCue(() => audioService?.PlayFinale(finale));
            sphere?.ShowStage(false);
            Show(leaderboard.Panel);
            ExportResults();
        }

        private void ExportResults()
        {
            if (app.Production == null || controller == null || controller.Status.State != LotteryState.AllCompleted ||
                exitDialog.activeSelf)
                return;
            try
            {
                app.Production.ExportResults();
                lottery.SetHostMessage("中奖汇总已导出 · F8 可重新导出");
                app.Log.Write("info", "results.exported", "已生成中奖汇总");
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                lottery.SetHostMessage("汇总导出失败 · 请检查权限后按 F8 重试");
                app.Log.Write("warn", "results.export.failed", e.GetType().Name);
            }
        }

        private void PreviousOrNext(int direction)
        {
            if (activePanel == winnerPanel)
                winners.Page(direction);
            else
                MoveAward(direction);
        }

        private void MoveAward(int direction)
        {
            if (!automatic && activePanel == lotteryPanel && !exitDialog.activeSelf &&
                controller.MoveAward(direction) == LotteryActionResult.Success)
                RefreshLottery();
        }

        private void Continue()
        {
            if (activePanel != winnerPanel || exitDialog.activeSelf || !winners.Continue.IsInteractable())
                return;
            var result = controller.Continue(controller.Status.Round.Id);
            if (result == LotteryActionResult.Success)
            {
                if (automatic) audioService?.LeaveRound();
                ceremonyPhase = CeremonyPhase.Idle;
                if (automatic && controller.Status.IsComplete)
                {
                    ShowLeaderboard();
                    return;
                }
                if (automatic && controller.Status.State == LotteryState.AwardCompleted)
                    controller.MoveAward(1);
                RefreshLottery();
                sphere?.ShowStage(false);
                Show(lotteryPanel);
                if (controller.Status.State == LotteryState.AllCompleted)
                    ExportResults();
            }
            else if (result == LotteryActionResult.CommitFailed)
                winners.SetSaveMessage("重试保存进度");
        }

        private void RefreshLottery()
        {
            var status = controller.Status;
            if (prizeKey != status.Award.Id)
            {
                ceremony = AwardCeremonies.ForAward(status.Award.Id);
                prizeKey = status.Award.Id;
                inkTheme = GildedInk.ThemeFor(prizeKey);
                if (plaqueFilm != null && prizeKey == "fourth")
                    PlayCeremonyCue(() => plaqueFilm.Prepare());
                if (riverFilm != null && (prizeKey == "fourth" || prizeKey == "third"))
                    PlayCeremonyCue(() => riverFilm.Prepare());
                if (gatesFilm != null && (prizeKey == "third" || prizeKey == "second"))
                    PlayCeremonyCue(() => gatesFilm.Prepare());
                if (firstFilm != null && (prizeKey == "second" || prizeKey == "first"))
                    PlayCeremonyCue(() => firstFilm.Prepare());
                if (leaderboard != null && prizeKey == "first")
                    PlayCeremonyCue(leaderboard.Prepare);
                prize = ReadPicture(status.Award.Image);
                if (!automatic)
                    prize = prize ?? defaultPrize;
                else if (!WinnerScreen.HasPrizeName(status.Award.Prize) ||
                    (!string.IsNullOrWhiteSpace(status.Award.Image) && prize == null))
                    app.Log.Write("warn", "prize.presentation.incomplete", status.Award.Id);
                lottery.SetPrize(prize);
            }
            lottery.Show(status, stopEnabled);
            if (automatic)
                lottery.ShowCeremony(ceremonyPhase, status);
        }

        private bool CanLeave => AtEntry || controller == null || controller.Status.CanExit;

        private void Back()
        {
            if (exitDialog.activeSelf)
            {
                exitDialog.SetActive(false);
                return;
            }
            if (CanLeave)
                exitDialog.SetActive(true);
        }

        private bool WantsToQuit()
        {
            if (quitting)
                return true;
            if (transition == null && CanLeave)
                exitDialog.SetActive(true);
            return false;
        }

        private void Quit()
        {
            if (!CanLeave)
                return;
            quitting = true;
            Application.Quit();
        }

        private void Show(CanvasGroup next) => transition = StartCoroutine(SwitchPanel(next));

        private IEnumerator SwitchPanel(CanvasGroup next)
        {
            bool fromBurst = automatic && next == winnerPanel && activePanel == lotteryPanel;
            if (activePanel != null)
            {
                activePanel.interactable = false;
                activePanel.blocksRaycasts = false;
                if (!fromBurst) yield return Fade(activePanel, 1, 0);
                activePanel.gameObject.SetActive(false);
            }
            activePanel = next;
            ShowBackground(next);
            next.alpha = fromBurst ? 1 : 0;
            next.interactable = false;
            next.blocksRaycasts = false;
            next.gameObject.SetActive(true);
            if (next == lotteryPanel && sphere != null)
            {
                sphere.ShowStage(true);
                sphere.SetCandidates(controller.CandidatesForDisplay());
                if (automatic && inkTheme != InkTheme.None)
                    PlayCeremonyCue(() => sphere.PrepareInk(inkTheme));
            }
            if (next == winnerPanel)
            {
                if (automatic && (prizeKey == "first" || winners.GatePresentation || winners.RiverPresentation || winners.PlaquePresentation))
                {
                    PlayCeremonyCue(() => sphere?.ShowStage(false));
                    // Also covers a previously committed result restored from disk.
                    PlayCeremonyCue(() => AwardFilm?.ShowResult());
                }
                else sphere?.Celebrate(false);
                if (!automatic) audioService?.PlayWinner();
                else if (!winners.RestoredPlaques) PlayCeremonyCue(() => audioService?.PlayReveal(ScoreKey));
            }
            if (fromBurst) yield return null;
            else yield return Fade(next, 0, 1);
            // No welcome-screen dwell now. Give the preloaded film a short, bounded
            // head start while the names drift. Keep the existing decoder fallback.
            if (next == lotteryPanel && automatic && AwardFilm != null)
            {
                float until = Time.realtimeSinceStartup + (prizeKey == "fourth" ? 3f : 1.5f);
                while (AwardFilm.Available && !AwardFilm.Ready && Time.realtimeSinceStartup < until)
                    yield return null;
            }
            next.interactable = true;
            next.blocksRaycasts = true;
            transition = null;
        }

        private void ShowBackground(CanvasGroup panel)
        {
            if (leaderboard != null && panel != leaderboard.Panel) leaderboard.Hide();
            bool firstResult = automatic && panel == winnerPanel && prizeKey == "first";
            if (!firstResult && firstFilm != null) PlayCeremonyCue(() => firstFilm.Hide());
            bool riverResult = automatic && panel == winnerPanel && winners.RiverPresentation;
            if (!riverResult && riverFilm != null) PlayCeremonyCue(() => riverFilm.Hide());
            bool gateResult = automatic && panel == winnerPanel && winners.GatePresentation;
            if (!gateResult && gatesFilm != null) PlayCeremonyCue(() => gatesFilm.Hide());
            bool plaqueResult = automatic && panel == winnerPanel && winners.PlaquePresentation;
            if (!plaqueResult && plaqueFilm != null) PlayCeremonyCue(() => plaqueFilm.Hide());
            if (centerLight != null)
                centerLight.enabled = !firstResult && !gateResult && !riverResult && !plaqueResult && (!automatic || panel != lotteryPanel);
            lottery.Backdrop(background, stageBackground, panel == lotteryPanel && stageBackground == defaultBackground);
        }

        private static IEnumerator Fade(CanvasGroup group, float from, float to)
        {
            var start = Time.unscaledTime;
            var progress = 0f;
            do
            {
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, progress));
                yield return null;
                progress = (Time.unscaledTime - start) / FadeSeconds;
            } while (progress < 1);
            group.alpha = to;
        }

        private Texture2D ReadPicture(string relative)
        {
            if (string.IsNullOrWhiteSpace(relative))
                return null;
            if (pictures.TryGetValue(relative, out var picture))
                return picture;

            try
            {
                var path = app.Paths.Resource(relative);
                if (File.Exists(path))
                {
                    picture = new Texture2D(2, 2);
                    if (!picture.LoadImage(File.ReadAllBytes(path), true))
                    {
                        Destroy(picture);
                        picture = null;
                        app.Log.Write("warn", "picture.invalid", "已使用缺省素材");
                    }
                }
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException ||
                e is ConfigurationException)
            {
                if (picture != null)
                    Destroy(picture);
                picture = null;
                app.Log.Write("warn", "picture.unavailable", "已使用缺省素材");
            }
            pictures.Add(relative, picture);
            return picture;
        }

        private void OnDestroy()
        {
            Application.wantsToQuit -= WantsToQuit;
            leaderboard?.Release();
            foreach (var picture in pictures.Values)
                if (picture != null)
                    Destroy(picture);
        }

        private sealed class RehearsalRounds : ILotteryRoundStore
        {
            [System.Serializable]
            private sealed class RoundFile
            {
                public WinningRecord[] records;
            }

            private readonly string directory;

            public RehearsalRounds(string root) =>
                directory = Path.Combine(root, "Rehearsal", System.Guid.NewGuid().ToString("N"));

            public void Commit(LotteryRoundResult result)
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, result.Round.Id + ".json");
                var json = JsonUtility.ToJson(new RoundFile { records = result.CreateRecords() });
                if (!File.Exists(path))
                    AtomicFile.Write(path, json);
                else if (File.ReadAllText(path) != json)
                    throw new InvalidDataException("Conflicting rehearsal round.");
            }
        }
    }
}
