using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AnnualPartyLottery.Tests
{
    public sealed class GalaScreenTests
    {
        private GalaScreens screens;

        [UnitySetUp]
        public IEnumerator OpenMain()
        {
            var paths = new EventPaths(Path.GetDirectoryName(Application.dataPath));
            if (!new ConfigService(paths).ReadSettings().IsRehearsal)
                Assert.Ignore("Manual rehearsal UI tests must not run against production records.");
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            screens = UnityEngine.Object.FindObjectOfType<GalaScreens>();
        }

        [UnityTest]
        public IEnumerator HostCanDrawAllAwardsWithPointerAndKeyboardWithoutDoubleTriggering()
        {
            var app = UnityEngine.Object.FindObjectOfType<AppManager>();
            Assert.That(app.Configuration.Settings.IsRehearsal, Is.True);
            Assert.That(screens.transform.Find("WelcomePanel"), Is.Null);
            var lottery = screens.GetComponentInChildren<LotteryScreen>(true);
            var winner = screens.GetComponentInChildren<WinnerScreen>(true);
            var sphere = UnityEngine.Object.FindObjectOfType<NameSphere>();
            var audio = UnityEngine.Object.FindObjectOfType<GalaAudio>();
            yield return WaitFor(() => lottery.gameObject.activeInHierarchy && lottery.Draw.IsInteractable());
            Assert.That(Label(lottery.Draw.transform, "Caption").text, Is.EqualTo("开始抽奖"));
            Assert.That(lottery.transform.Find("Statistics Panel").gameObject.activeSelf, Is.False);
            Assert.That(sphere.VisibleCardCount, Is.EqualTo(Math.Min(app.Configuration.Settings.maxVisibleCards, NameSphere.MaxStageCards)));
            yield return new WaitForSecondsRealtime(.15f);
            Capture("02-Lottery");
            AssertTouchTargets(lottery.Previous, lottery.Draw, lottery.Next);

            var seen = new HashSet<string>();
            foreach (var award in app.Configuration.Awards)
            {
                Assert.That(audio.GetComponents<AudioSource>().Any(source => source.isPlaying || source.clip != null), Is.False);
                Assert.That(Label(lottery.transform, "Award Name").text, Is.EqualTo(award.name));
                int displayed = 0;
                while (displayed < award.totalCount)
                {
                    screens.HandleHostKey(KeyCode.Space);
                    Click(lottery.Draw);
                    yield return null;
                    screens.HandleHostKey(KeyCode.Escape);
                    Assert.That(Label(lottery.transform, "Draw Status").text, Is.EqualTo("正在抽奖"));
                    Assert.That(lottery.Previous.interactable || lottery.Next.interactable, Is.False);
                    Assert.That(lottery.Draw.interactable, Is.False);
                    yield return WaitFor(() => lottery.Draw.IsInteractable());
                    if (seen.Count == 0)
                    {
                        Assert.That(audio.GetComponents<AudioSource>().Any(source => source.clip?.name == "Rolling"), Is.True);
                        yield return new WaitForSecondsRealtime(.16f);
                        Capture("02b-Rolling");
                    }
                    Click(lottery.Draw);
                    screens.HandleHostKey(KeyCode.Space);
                    Assert.That(Label(lottery.transform, "Draw Status").text, Is.EqualTo("即将揭晓"));
                    if (seen.Count == 0)
                    {
                        yield return WaitFor(() => sphere.RevealedIds.Count == 6);
                        yield return new WaitForSecondsRealtime(.43f);
                        Capture("02c-Reveal");
                        yield return WaitFor(() => winner.gameObject.activeInHierarchy && winner.GetComponent<CanvasGroup>().interactable);
                        Assert.That(winner.Continue.IsInteractable(), Is.False);
                        screens.HandleHostKey(KeyCode.Return);
                        Assert.That(winner.gameObject.activeInHierarchy, Is.True);
                    }
                    yield return WaitFor(() => winner.gameObject.activeInHierarchy && winner.Continue.IsInteractable());
                    var visibleNames = ActiveCards(winner).Select(card =>
                        Label(card, "Name").text + Label(card, "Identity").text).ToArray();
                    Assert.That(visibleNames, Has.Length.EqualTo(Math.Min(award.drawCount, award.totalCount - displayed)));
                    Assert.That(sphere.RevealedIds, Has.Count.EqualTo(Math.Min(6, visibleNames.Length)));
                    Assert.That(sphere.RevealedIds, Is.Unique);
                    foreach (var person in visibleNames)
                        Assert.That(seen.Add(person), Is.True, "The rehearsal returned the same candidate name twice.");
                    displayed += visibleNames.Length;
                    if (seen.Count == 10)
                    {
                        AssertVisibleText(winner.transform);
                        yield return new WaitForSecondsRealtime(.13f);
                        Capture("03-Winners-10");
                        yield return new WaitForSecondsRealtime(.5f);
                        Assert.That(winner.gameObject.activeInHierarchy, Is.True);
                    }
                    if (visibleNames.Length == 1)
                    {
                        AssertVisibleText(winner.transform);
                        yield return new WaitForSecondsRealtime(.13f);
                        Capture("03-Winner-1");
                    }
                    screens.HandleHostKey(KeyCode.Return);
                    yield return WaitFor(() => lottery.gameObject.activeInHierarchy &&
                        lottery.GetComponent<CanvasGroup>().interactable);
                }
                if (award.order != app.Configuration.Awards.Last().order)
                {
                    Assert.That(Label(lottery.transform, "Draw Status").text, Is.EqualTo("当前奖项已完成"));
                    Assert.That(lottery.Draw.IsInteractable(), Is.False);
                    screens.HandleHostKey(KeyCode.RightArrow);
                    yield return null;
                }
            }
            Assert.That(seen.Count, Is.EqualTo(39));
            Assert.That(Label(lottery.transform, "Draw Status").text, Is.EqualTo("本次抽奖圆满结束"));
            Assert.That(lottery.Draw.IsInteractable(), Is.False);
            Assert.That(Label(lottery.transform, "Draw Detail").text, Is.EqualTo("共 39 人中奖"));
            Capture("04-Complete");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EnergyChargeHoldsAtItsLimitThenReleasesOnlyTheConfirmedRound()
        {
            var sphere = UnityEngine.Object.FindObjectOfType<NameSphere>();
            var effect = sphere.Effects;
            Assert.That(effect, Is.Not.Null);
            var lottery = screens.GetComponentInChildren<LotteryScreen>(true);
            var winner = screens.GetComponentInChildren<WinnerScreen>(true);
            yield return WaitFor(() => lottery.gameObject.activeInHierarchy && lottery.Draw.IsInteractable());
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.Idle));
            Capture("E01-Before");
#if UNITY_EDITOR
            var filename = Environment.GetEnvironmentVariable("ANNUAL_PARTY_ORB_VIDEO");
            OrbVideoCapture recorder = null;
            if (!string.IsNullOrEmpty(filename))
            {
                recorder = screens.gameObject.AddComponent<OrbVideoCapture>();
                recorder.Begin(filename);
                yield return new WaitForSecondsRealtime(.65f);
            }
#endif
            var milestones = new List<SphereMotionEvent>();
            sphere.MotionMilestone += (kind, frame) => milestones.Add(kind);
            Click(lottery.Draw);
            float start = Time.unscaledTime;
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.Accelerating));
            Assert.That(sphere.RevealedIds, Is.Empty);
            yield return WaitUntilTime(start + 2.0f);
            Capture("E02-2sec");
            Assert.That(effect.EnergyLevel, Is.LessThan(.035f));
            yield return WaitUntilTime(start + 4.5f);
            Capture("E03-4sec");
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.EnergyCharging));
            var previousSpeed = sphere.Motion.AngularVelocity;
            yield return WaitUntilTime(start + 8);
            Capture("E04-8sec");
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.HighSpeed));
            Assert.That(sphere.Motion.AngularVelocity, Is.GreaterThan(previousSpeed));
            var matrix = new MaterialPropertyBlock();
            effect.transform.Find("HDR Plasma and Shockwave").GetComponent<MeshRenderer>().GetPropertyBlock(matrix);
            var inverse = matrix.GetMatrix(Shader.PropertyToID("_InversePose"));
            Assert.That(Vector3.Distance(inverse.MultiplyVector(sphere.Motion.Orientation * Vector3.right),
                Vector3.right), Is.LessThan(.005f));
            var orbit = effect.transform.Find("Energy Ribbon 1");
            var expected = sphere.Motion.Orientation * Quaternion.Euler(33, 0, -32);
            Assert.That(Quaternion.Angle(orbit.localRotation, expected), Is.LessThan(.15f));
            Assert.That(effect.GetComponentInChildren<ParticleSystem>().main.simulationSpace,
                Is.EqualTo(ParticleSystemSimulationSpace.World));
            yield return WaitUntilTime(start + 12);
            Capture("E04b-12sec");
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.LimitCharging));
            yield return WaitFor(() => effect.State == EnergyVisualState.Overdrive);
            float holdStarted = Time.realtimeSinceStartup;
            float checkAt = holdStarted;
            float peakSurge = 0;
            var probePath = Environment.GetEnvironmentVariable("ANNUAL_PARTY_ORB_BENCHMARK");
            using (var probe = string.IsNullOrEmpty(probePath) ? null : new OrbFrameProbe(probePath))
            {
                while (Time.realtimeSinceStartup - holdStarted < 34)
                {
                    yield return null;
                    var sample = sphere.Motion;
                    peakSurge = Mathf.Max(peakSurge, sample.PulseStrength);
                    if (Time.realtimeSinceStartup - holdStarted < 8)
                        probe?.Sample(effect, sample);
                    if (Time.realtimeSinceStartup >= checkAt)
                    {
                        checkAt += 1;
                        Assert.That(effect.State, Is.EqualTo(EnergyVisualState.Overdrive));
                        Assert.That(effect.EnergyLevel, Is.EqualTo(1));
                        Assert.That(sample.AngularVelocity, Is.EqualTo(effect.Profile.maxRotation).Within(.1f));
                        Assert.That(effect.LiveParticles, Is.GreaterThan(0).And.LessThanOrEqualTo(effect.ParticleLimit));
                        Assert.That(lottery.Draw.IsInteractable(), Is.True);
                        Assert.That(winner.gameObject.activeInHierarchy, Is.False);
                    }
                }
            }
            Assert.That(peakSurge, Is.GreaterThan(.9f));
            Assert.That(milestones.Count(kind => kind == SphereMotionEvent.EnergyPulse), Is.GreaterThanOrEqualTo(7));
            Capture("E05-Overdrive");
            screens.HandleHostKey(KeyCode.Space);
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.EnergyRelease));
            Assert.That(sphere.RevealedIds, Is.Empty);
            yield return WaitFor(() => effect.ShockFired);
            yield return new WaitForSecondsRealtime(.16f);
            Capture("E06-Shockwave");
            yield return WaitFor(() => sphere.RevealedIds.Count == 6);
            yield return new WaitForSecondsRealtime(.73f);
            Capture("E07-Flying-Winners");
            yield return WaitFor(() => winner.gameObject.activeInHierarchy && winner.Continue.IsInteractable());
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.WinnerReveal));
            Assert.That(effect.LiveParticles, Is.Zero);
            var cards = ActiveCards(winner);
            Assert.That(cards.Count, Is.EqualTo(10));
            AssertVisibleText(winner.transform);
            Capture("E08-Winners");
#if UNITY_EDITOR
            if (recorder != null)
            {
                yield return new WaitForSecondsRealtime(1.3f);
                recorder.Finish();
                Assert.That(recorder.Failed, Is.False);
                Assert.That(recorder.CapturedFrames, Is.GreaterThan(200));
                Assert.That(recorder.RecordedSeconds, Is.GreaterThanOrEqualTo(20));
            }
#endif
            CollectionAssert.AreEqual(new[] { SphereMotionEvent.Started, SphereMotionEvent.HighSpeedEntered,
                SphereMotionEvent.OverdriveEntered, SphereMotionEvent.Stopped, SphereMotionEvent.EnergyReleased,
                SphereMotionEvent.WinnerRevealed }, milestones.Where(kind => kind != SphereMotionEvent.EnergyPulse).ToArray());
            screens.HandleHostKey(KeyCode.Return);
            yield return WaitFor(() => lottery.gameObject.activeInHierarchy && lottery.Draw.IsInteractable());
            Assert.That(effect.State, Is.EqualTo(EnergyVisualState.Idle));
            Assert.That(effect.EnergyLevel, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        private static IEnumerator WaitUntilTime(float time)
        {
            while (Time.unscaledTime < time)
                yield return null;
        }

        [UnityTest]
        public IEnumerator WinnerOutsideTheVisiblePoolReceivesAnExactFlightCard()
        {
            var sphere = UnityEngine.Object.FindObjectOfType<NameSphere>();
            sphere.SetCandidates(new[] { new Participant("display-only", "虚构候选人", "") });
            sphere.ShowStage(true);
            var winner = new Participant("0999", "轮次确认中奖人员", "");
            var award = new Award { id = "test", name = "测试奖", prize = "礼品", order = 1, totalCount = 1, drawCount = 1 };
            var round = new LotteryController("animation-test", false, new[] { winner }, new[] { award }, new TestStore());
            Assert.That(round.Start(), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(round.Stop(round.Status.Round.Id), Is.EqualTo(LotteryActionResult.Success));
            yield return sphere.Reveal(round.CurrentResult);
            Assert.That(sphere.RevealedIds, Is.EqualTo(new[] { winner.Id }));
            Assert.That(sphere.GetComponentsInChildren<TextMeshPro>().Any(label => label.text == winner.Name), Is.True);
            Assert.That(sphere.VisibleCardCount, Is.EqualTo(1));
            sphere.Celebrate();
            yield return null;
            Assert.That(sphere.GetComponentsInChildren<ParticleSystem>().Any(system => system.particleCount > 0), Is.True);
        }

        [UnityTest]
        public IEnumerator WinnerCardsFitAtEverySupportedBatchSizeAndPaginateLargeRounds()
        {
            var view = screens.GetComponentInChildren<WinnerScreen>(true);
            view.gameObject.SetActive(true);
            var local = new HashSet<string> { "同名测试人员" };
            foreach (var count in new[] { 1, 2, 3, 4, 6, 7, 10, 11, 24 })
            {
                var people = Enumerable.Range(1, count)
                    .Select(i => new Participant(i.ToString("D3"), "同名测试人员", i % 2 == 0 ? "部门" : "")).ToArray();
                var award = new Award { id = "test", name = "测试奖", prize = "礼品", order = 1, totalCount = count, drawCount = count };
                var controller = new LotteryController("layout-test", false, people, new[] { award }, new TestStore());
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
                Assert.That(controller.Stop(controller.Status.Round.Id), Is.EqualTo(LotteryActionResult.Success));
                view.Show(controller.CurrentResult, local, null);
                var shown = new HashSet<string>();
                while (true)
                {
                    yield return null;
                    var cards = ActiveCards(view);
                    Assert.That(cards.Count, Is.EqualTo(Math.Min(10, count - shown.Count)));
                    for (var i = 0; i < cards.Count; i++)
                    {
                        var box = NormalizedBounds(cards[i]);
                        Assert.That(box.xMin >= 0 && box.xMax <= 1 && box.yMin >= 0 && box.yMax <= 1, Is.True);
                        for (var j = 0; j < i; j++)
                            Assert.That(box.Overlaps(NormalizedBounds(cards[j])), Is.False, "Winner cards overlap.");
                        Assert.That(shown.Add(Label(cards[i], "Identity").text), Is.True);
                    }
                    AssertVisibleText(view.transform);
                    if (!view.Next.interactable)
                        break;
                    view.Page(1);
                }
                Assert.That(shown.Count, Is.EqualTo(count));
            }
        }

        [UnityTest]
        public IEnumerator EscapeAndCancelKeepTheIdleStarfield()
        {
            var lottery = screens.GetComponentInChildren<LotteryScreen>(true);
            yield return WaitFor(() => lottery.gameObject.activeInHierarchy && lottery.Draw.IsInteractable());
            Assert.That(screens.transform.Find("WelcomePanel"), Is.Null);
            Assert.That(screens.transform.Find("Entry Prompt"), Is.Null);
            var sphere = UnityEngine.Object.FindObjectOfType<NameSphere>();
            var displayed = sphere.GetDisplayedParticipantIds().ToArray();
            var popup = screens.transform.Find("Confirm Exit").gameObject;
            screens.HandleHostKey(KeyCode.Escape);
            Assert.That(popup.activeSelf, Is.True);
            yield return null;
            screens.HandleHostKey(KeyCode.Space);
            Assert.That(popup.activeSelf, Is.True);
            yield return null;
            Click(popup.GetComponentsInChildren<Button>().First(button => button.name == "Cancel Exit"));
            Assert.That(popup.activeSelf, Is.False);
            yield return null;
            Assert.That(lottery.Draw.IsInteractable(), Is.True);
            CollectionAssert.AreEqual(displayed, sphere.GetDisplayedParticipantIds());
            screens.HandleHostKey(KeyCode.Escape);
            Assert.That(popup.activeSelf, Is.True);
            yield return null;
            screens.HandleHostKey(KeyCode.Escape);
            Assert.That(popup.activeSelf, Is.False);
            Assert.That(lottery.gameObject.activeInHierarchy && lottery.Draw.IsInteractable(), Is.True);
        }

        [UnityTest]
        public IEnumerator StageFitsNarrowAndWideViewportsWithoutStretching()
        {
            var stage = (RectTransform)screens.transform.parent;
            var originalParent = stage.parent;
            var viewport = new GameObject("Viewport Test", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(viewport, false);
            try
            {
                foreach (var size in new[] { new Vector2(1920, 1080), new Vector2(1440, 1080), new Vector2(2560, 1080) })
                {
                    viewport.sizeDelta = size;
                    yield return null;
                    Assert.That(stage.rect.width / stage.rect.height, Is.EqualTo(16f / 9f).Within(.001f));
                    Assert.That(stage.rect.width, Is.LessThanOrEqualTo(size.x + .01f));
                    Assert.That(stage.rect.height, Is.LessThanOrEqualTo(size.y + .01f));
                    Assert.That(stage.rect.width, Is.EqualTo(Mathf.Min(size.x, size.y * 16 / 9)).Within(.01f));
                }
            }
            finally
            {
                stage.SetParent(originalParent, false);
                UnityEngine.Object.Destroy(viewport.gameObject);
            }
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float timeout = Time.realtimeSinceStartup + 8;
            while (!ready() && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That(ready(), Is.True, "The expected screen or button was not ready.");
        }

        private static void Click(Button button)
        {
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static TMP_Text Label(Transform panel, string name) =>
            panel.GetComponentsInChildren<TMP_Text>(true).First(label => label.name == name);

        private static List<RectTransform> ActiveCards(WinnerScreen view) => view.transform.Find("Winner Grid")
            .Cast<RectTransform>().Where(card => card.gameObject.activeInHierarchy).ToList();

        private static Rect NormalizedBounds(RectTransform card) => Rect.MinMaxRect(
            card.anchorMin.x, card.anchorMin.y, card.anchorMax.x, card.anchorMax.y);

        private static void AssertTouchTargets(params Button[] buttons)
        {
            var canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            var stage = (RectTransform)canvas.transform.Find("Stage");
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                Assert.That(rect.rect.height / stage.rect.height * 1080, Is.GreaterThanOrEqualTo(60));
            }
        }

        private static void AssertVisibleText(Transform panel)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in panel.GetComponentsInChildren<TextMeshProUGUI>().Where(text => text.text.Length > 0))
            {
                text.ForceMeshUpdate();
                Assert.That(text.font.HasCharacters(text.text, out uint[] _, false, true), Is.True, text.text);
                Assert.That(text.isTextOverflowing, Is.False, text.text);
            }
        }

        private static void Capture(string name)
        {
            string output = Environment.GetEnvironmentVariable("ANNUAL_PARTY_SCREENSHOTS");
            if (string.IsNullOrEmpty(output))
                return;
            Directory.CreateDirectory(output);
            var canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            var camera = Camera.main;
            var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var snapshot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                snapshot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                File.WriteAllBytes(Path.Combine(output, name + ".png"), snapshot.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(snapshot);
            }
        }

        private sealed class TestStore : ILotteryRoundStore
        {
            public void Commit(LotteryRoundResult result) { }
        }
    }
}
