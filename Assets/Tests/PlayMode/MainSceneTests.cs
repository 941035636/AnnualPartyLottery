using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AnnualPartyLottery.Tests
{
    public sealed class MainSceneTests
    {
        [UnityTest]
        public IEnumerator MainLoadsWithAnAspectFitCanvasAndChineseText()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Main"));
            Assert.That(Camera.main, Is.Not.Null);
            Assert.That(EventSystem.current, Is.Not.Null);
            var app = Object.FindObjectOfType<AppManager>();
            Assert.That(app.StartupError, Is.Null);
            var screens = Object.FindObjectOfType<GalaScreens>();
            Assert.That(screens.transform.Find("Confirm New Session"), Is.Null);
            Assert.That(screens.transform.Find("Winner Leaderboard/New Session"), Is.Null);
            if (!app.Configuration.Settings.IsRehearsal)
            {
                // Never confirm or draw into an operator's real session from a UI test.
                Assert.That(app.Production, Is.Not.Null);
                Assert.That(screens.transform.Find("Entry Prompt/Session/Confirm Session").gameObject.activeInHierarchy, Is.True);
                Assert.That(app.Configuration.Participants.Count, Is.GreaterThanOrEqualTo(24));
                Assert.That(app.Configuration.Awards.Select(x => x.totalCount), Is.EqualTo(new[] { 10, 8, 5, 1 }));
                Assert.That(screens.transform.Find("Winner Leaderboard").GetComponentsInChildren<Button>(true), Is.Empty);
                yield break;
            }
            var expected = ExcelService.ReadParticipants(app.Paths.Participants(true));
            Assert.That(expected.Count, Is.GreaterThanOrEqualTo(24));
            CollectionAssert.AreEqual(expected.Select(x => x.Id),
                Object.FindObjectOfType<NameSphere>().GetDisplayedParticipantIds());
            var scaler = Object.FindObjectOfType<CanvasScaler>();
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight));
            Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));

            var stage = scaler.transform.Find("Stage").GetComponent<RectTransform>();
            var canvas = scaler.GetComponent<RectTransform>();
            Assert.That(stage.rect.width / stage.rect.height, Is.EqualTo(16f / 9f).Within(0.001f));
            Assert.That(stage.rect.width, Is.LessThanOrEqualTo(canvas.rect.width + 0.01f));
            Assert.That(stage.rect.height, Is.LessThanOrEqualTo(canvas.rect.height + 0.01f));

            var labels = stage.GetComponentsInChildren<TextMeshProUGUI>().Where(label => label.text.Length > 0).ToArray();
            var texts = labels.Select(label => label.text).ToArray();
            var settings = app.Configuration.Settings;
            CollectionAssert.IsSubsetOf(new[] { "2027", settings.companyName + "年会盛典",
                "四等奖 · 10名", "开始抽奖" }, texts);
            CollectionAssert.DoesNotContain(texts, "彩排");
            CollectionAssert.DoesNotContain(texts, settings.lotteryTitle);
            var background = stage.Find("Gala Screens/Backdrop Artwork");
            Assert.That(background, Is.Not.Null);
            var silk = background.GetComponent<RawImage>();
            Assert.That(silk.texture.width, Is.EqualTo(3840));
            Assert.That(silk.material.shader.name, Is.EqualTo("AnnualParty/Brocade"));
            Assert.That(silk.material.GetTexture("_Skein"), Is.Not.Null);
            foreach (var label in labels)
            {
                label.ForceMeshUpdate();
                Assert.That(label.font.name, Is.EqualTo("First Prize Inscription"));
                Assert.That(label.font.HasCharacters(label.text, out uint[] missing, false, true), Is.True,
                    $"Font is missing glyphs for {label.text}: {string.Join(", ", missing ?? new uint[0])}");
                Assert.That(label.isTextOverflowing, Is.False, label.text);
                Assert.That(label.textInfo.meshInfo[0].vertexCount, Is.GreaterThan(0), label.text);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RuntimeCanReadAndWriteCompressedXmlWithoutOffice()
        {
            const string worksheet = "xl/worksheets/sheet1.xml";
            XNamespace spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var cell = new XElement(spreadsheet + "c", new XAttribute("t", "inlineStr"),
                new XElement(spreadsheet + "is", new XElement(spreadsheet + "t", "001")));

            using (var file = new MemoryStream())
            {
                using (var zip = new ZipArchive(file, ZipArchiveMode.Create, true))
                using (var entry = zip.CreateEntry(worksheet).Open())
                    cell.Save(entry);

                file.Position = 0;
                using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
                using (var entry = zip.GetEntry(worksheet).Open())
                    Assert.That(XElement.Load(entry).Element(spreadsheet + "is")?.Value, Is.EqualTo("001"));
            }
        }
    }
}
