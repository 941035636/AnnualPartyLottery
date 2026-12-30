using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    public sealed class ProductionLotteryTests
    {
        private static readonly int[] Counts = { 10, 8, 5, 1 };
        private static readonly string[] Awards = { "fourth", "third", "second", "first" };
        private static readonly XNamespace Sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private string root;
        private EventPaths paths;
        private ConfigService config;
        private AppSettings settings;

        [SetUp]
        public void CreateWorkspace()
        {
            root = Path.Combine(Path.GetTempPath(), "lottery-production-" + Guid.NewGuid().ToString("N"));
            paths = new EventPaths(root);
            Directory.CreateDirectory(Path.GetDirectoryName(paths.ProductionAwards));
            File.Copy(new EventPaths(Path.GetDirectoryName(Application.dataPath)).ProductionAwards, paths.ProductionAwards);
            config = new ConfigService(paths);
            settings = new AppSettings { eventId = "formal-test", annualTitle = "正式测试", runMode = "production" };
        }

        [TearDown]
        public void RemoveWorkspace() => Directory.Delete(root, true);

        [TestCase(23)]
        [TestCase(24)]
        [TestCase(25)]
        [TestCase(100)]
        [TestCase(1000)]
        public void ValidatesSizeAndRunsFourAwards(int size)
        {
            Roster(size);
            if (size == 23)
            {
                Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("24"));
                return;
            }
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                session.ConfirmEntry();
                Assert.That(session.Configuration.Participants.Take(2).Select(person => person.Id),
                    Is.EqualTo(new[] { "0001", "0002" }));
                Assert.That(session.Configuration.Participants.Take(2).Select(person => person.Name).Distinct().Count(), Is.EqualTo(1));
                for (var round = 0; round < Counts.Length; round++)
                {
                    Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.InvalidState));
                    var candidates = controller.CandidatesForDisplay();
                    Assert.That(candidates.Count, Is.EqualTo(size - Counts.Take(round).Sum()));
                    var result = Draw(controller);
                    Assert.That(result.Round.Award.Id, Is.EqualTo(Awards[round]));
                    Assert.That(result.Winners.Count, Is.EqualTo(Counts[round]));
                    Assert.That(result.Winners.Select(person => person.Id).Except(candidates.Select(person => person.Id)), Is.Empty);
                    Assert.That(controller.CandidatesForDisplay().Intersect(result.Winners), Is.Empty);
                    session.Commit(result);
                    Advance(controller, result);
                }
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AllCompleted));
                Assert.That(session.QueryRecords().Select(r => r.ParticipantId).Distinct().Count(), Is.EqualTo(24));
            }
        }

        [TestCase("duplicate", "工号重复")]
        [TestCase("empty-name", "缺少工号或姓名")]
        [TestCase("empty-id", "缺少工号或姓名")]
        public void RejectsInvalidRows(string problem, string reason)
        {
            Roster(24, problem);
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains(reason));
        }

        [TestCase("\"drawCount\": 10", "\"drawCount\": 9")]
        [TestCase("\"order\": 1", "\"order\": 5")]
        [TestCase("\"totalCount\": 1,", "\"totalCount\": 2,")]
        public void RejectsChangedOfficialAwards(string oldValue, string newValue)
        {
            Roster(24);
            File.WriteAllText(paths.ProductionAwards, File.ReadAllText(paths.ProductionAwards).Replace(oldValue, newValue));
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("正式奖项"));
        }

        [Test]
        public void RestoresFrozenRosterUntilCompletionAndExportsAllWinners()
        {
            Roster(25);
            string recordId;
            using (var session = Open())
            {
                session.ConfirmEntry();
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
            }
            Roster(23, "duplicate");
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Status.State, Is.EqualTo(LotteryState.Ready));
                Assert.That(controller.CandidatesForDisplay().Count, Is.EqualTo(25));
                recordId = Draw(controller).Round.Id;
            }
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Status.State, Is.EqualTo(LotteryState.ShowingResult));
                Assert.That(controller.CurrentResult.Round.Id, Is.EqualTo(recordId));
                Assert.That(controller.CandidatesForDisplay().Count, Is.EqualTo(15));
                Assert.That(controller.Continue(recordId), Is.EqualTo(LotteryActionResult.Success));
            }
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Status.Award.Id, Is.EqualTo("third"));
                for (var i = 1; i < Counts.Length; i++)
                    Advance(controller, Draw(controller));
                Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AllCompleted));
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                var path = session.ExportResults();
                using (var exported = File.OpenRead(path))
                using (var archive = new ZipArchive(exported, ZipArchiveMode.Read))
                using (var sheet = archive.GetEntry("xl/worksheets/sheet1.xml").Open())
                {
                    var rows = XDocument.Load(sheet).Descendants(Sheet + "row").ToArray();
                    Assert.That(rows.Length, Is.EqualTo(25));
                    Assert.That(rows[0].Elements().Select(cell => cell.Value), Is.EqualTo(
                        new[] { "工号", "姓名", "部门", "奖项", "奖品", "中奖时间（UTC）" }));
                    Assert.That(rows.Skip(1).Select(row => row.Elements().ElementAt(3).Value),
                        Is.EqualTo(session.QueryRecords().Select(record => record.AwardName)));
                }
                Assert.That(ExcelService.ReadParticipants(path).Count, Is.EqualTo(24));
                Directory.CreateDirectory(path + ".tmp");
                Assert.That(() => session.ExportResults(), Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
                Assert.That(session.QueryRecords().Count, Is.EqualTo(24));
            }
        }

        [Test]
        public void PreparedResultSurvivesFailedPublishAndRestartsWithoutRedrawing()
        {
            Roster(24);
            string directory, roundId, prepared;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
                roundId = controller.Status.Round.Id;
                Directory.CreateDirectory(Path.Combine(directory, "session.json.tmp"));
                Assert.That(controller.Stop(roundId), Is.EqualTo(LotteryActionResult.CommitFailed));
                Assert.That(controller.CurrentResult, Is.Null);
                Assert.That(controller.CandidatesForDisplay().Count, Is.EqualTo(24));
                prepared = File.ReadAllText(Path.Combine(directory, "pending.json"));
                Assert.That(controller.Retry(roundId), Is.EqualTo(LotteryActionResult.CommitFailed));
                Assert.That(File.ReadAllText(Path.Combine(directory, "pending.json")), Is.EqualTo(prepared));
            }
            Directory.Delete(Path.Combine(directory, "session.json.tmp"));
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.CurrentResult.Round.Id, Is.EqualTo(roundId));
                Assert.That(File.ReadAllText(Path.Combine(directory, "session.json")), Is.EqualTo(prepared));
                Assert.That(session.QueryRecords().Count, Is.EqualTo(10));
            }
            File.WriteAllText(Path.Combine(directory, "pending.json"), prepared);
            using (var session = Open())
                Assert.That(session.QueryRecords().Count, Is.EqualTo(10));
        }

        [Test]
        public void RetriesBeforePrepareAndAfterFailureToSaveAcknowledgment()
        {
            Roster(24);
            using (var session = Open())
            {
                session.ConfirmEntry();
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
                var id = controller.Status.Round.Id;
                var obstruction = Path.Combine(session.DirectoryPath, "pending.json.tmp");
                Directory.CreateDirectory(obstruction);
                Assert.That(controller.Stop(id), Is.EqualTo(LotteryActionResult.CommitFailed));
                Assert.That(controller.CurrentResult, Is.Null);
                Directory.Delete(obstruction);
                Assert.That(controller.Retry(id), Is.EqualTo(LotteryActionResult.Success));
                Assert.That(controller.CurrentResult.Round.Id, Is.EqualTo(id));
                Assert.That(controller.FinishReveal(id), Is.EqualTo(LotteryActionResult.Success));
                Directory.CreateDirectory(obstruction);
                Assert.That(controller.Continue(id), Is.EqualTo(LotteryActionResult.CommitFailed));
                Assert.That(controller.Status.State, Is.EqualTo(LotteryState.ShowingResult));
                Directory.Delete(obstruction);
                Assert.That(controller.Continue(id), Is.EqualTo(LotteryActionResult.Success));
            }
        }

        [Test]
        public void BlocksCorruptOrMissingAuthorityAndSecondInstance()
        {
            Roster(24);
            string directory;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("其他客户端"));
                Draw(new LotteryController(session.Configuration, session));
            }
            var primary = Path.Combine(directory, "session.json");
            File.WriteAllText(primary, "{}");
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("损坏"));
            File.Delete(primary);
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("损坏"));
        }

        [Test]
        public void BlocksUnavailableStorageAndRejectsRehearsalMode()
        {
            Roster(24);
            File.WriteAllText(Path.Combine(root, "Production"), "obstruction");
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("写入正式"));
            settings.runMode = "rehearsal";
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("正式模式"));
        }

        [Test]
        public void LegacySessionUpgradesWithoutLosingItsLastRound()
        {
            Roster(24);
            string directory, id;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                id = Draw(new LotteryController(session.Configuration, session)).Round.Id;
            }
            var marker = Path.Combine(directory, "initialized");
            File.WriteAllText(marker, File.ReadAllText(marker).Substring(3));
            var head = Path.Combine(root, "production-formal-test.head");
            File.Delete(head);
            using (var session = Open())
            {
                Assert.That(session.WasRecovered, Is.True);
                Assert.That(new LotteryController(session.Configuration, session).CurrentResult.Round.Id, Is.EqualTo(id));
                Assert.That(File.ReadAllText(marker), Does.StartWith("v2:"));
                Assert.That(File.Exists(head), Is.True);
            }
        }

        [TestCase("backup-corrupt")]
        [TestCase("backup-stale")]
        [TestCase("primary-rollback")]
        [TestCase("head-missing")]
        [TestCase("pending-corrupt")]
        [TestCase("intent-corrupt")]
        public void BlocksDamagedJournalWithoutPromotingAnotherVersion(string fault)
        {
            Roster(25);
            string directory, firstRevision;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                firstRevision = File.ReadAllText(Path.Combine(directory, "session.json"));
                var controller = new LotteryController(session.Configuration, session);
                Advance(controller, Draw(controller));
            }
            var primary = Path.Combine(directory, "session.json");
            var backup = Path.Combine(directory, "session.previous.json");
            switch (fault)
            {
                case "backup-corrupt": File.WriteAllText(backup, "{}"); break;
                case "backup-stale": File.WriteAllText(backup, firstRevision); break;
                case "primary-rollback": File.Copy(backup, primary, overwrite: true); break;
                case "head-missing": File.Delete(Path.Combine(root, "production-formal-test.head")); break;
                case "pending-corrupt": File.WriteAllText(Path.Combine(directory, "pending.json"), "{}"); break;
                case "intent-corrupt": File.WriteAllText(Path.Combine(directory, "draw.intent"), "truncated"); break;
            }
            var before = File.ReadAllText(primary);
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("损坏"));
            Assert.That(File.ReadAllText(primary), Is.EqualTo(before));
        }

        [Test]
        public void MissingEventFolderCannotStartOverAfterAnAwardWasSaved()
        {
            Roster(24);
            string directory;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                Draw(new LotteryController(session.Configuration, session));
            }
            Directory.Move(directory, directory + "-held");
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("损坏"));
            Assert.That(File.Exists(Path.Combine(directory, "session.json")), Is.False);
            Assert.That(File.Exists(Path.Combine(directory + "-held", "session.json")), Is.True);
        }

        [Test]
        public void UnresolvedDrawIntentBlocksRestart()
        {
            Roster(24);
            string directory, round;
            using (var session = Open())
            {
                session.ConfirmEntry();
                directory = session.DirectoryPath;
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
                round = controller.Status.Round.Id;
                Directory.CreateDirectory(Path.Combine(directory, "pending.json.tmp"));
                Assert.That(controller.Stop(round), Is.EqualTo(LotteryActionResult.CommitFailed));
                Assert.That(controller.CurrentResult, Is.Null);
            }
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("损坏"));
            Assert.That(File.ReadAllLines(Path.Combine(directory, "draw.intent"))[0], Is.EqualTo(round));
        }

        [Test]
        public void WindowsFileLocksDoNotOverwriteAnEstablishedResult()
        {
            Roster(24);
            string primary;
            using (var session = Open())
            {
                session.ConfirmEntry();
                var controller = new LotteryController(session.Configuration, session);
                primary = Path.Combine(session.DirectoryPath, "session.json");
                Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
                var id = controller.Status.Round.Id;
                using (File.Open(primary, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    Assert.That(controller.Stop(id), Is.EqualTo(LotteryActionResult.CommitFailed));
                    Assert.That(controller.CurrentResult, Is.Null);
                }
                Assert.That(controller.Retry(id), Is.EqualTo(LotteryActionResult.Success));
                var output = session.ExportResults();
                using (File.Open(output, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    Assert.That(() => session.ExportResults(), Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
                    Assert.That(controller.WinningHistory().Count, Is.EqualTo(10));
                }
                Assert.That(ExcelService.ReadParticipants(session.ExportResults()).Count, Is.EqualTo(10));
            }
            using (File.Open(primary, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>());
        }

        [Test]
        public void ValidRosterPreservesTextAndBlankRowsAndRejectsAnInaccessibleWorkbook()
        {
            Roster(24, "special-values");
            using (File.Open(paths.Participants(false), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("有效且可读"));
            using (var session = Open())
            {
                var controller = new LotteryController(session.Configuration, session);
                Assert.That(controller.Participants.Count, Is.EqualTo(24));
                Assert.That(controller.Participants[1].Name, Is.EqualTo("测试 姓名·A & <B>（长名）"));
                Assert.That(controller.Participants[1].Id, Is.EqualTo("0002"));
                Assert.That(controller.IsRehearsal, Is.False);
                Assert.That(controller.Status.CanStart, Is.False);
            }
        }

        [Test]
        public void SimulatesTenThousandFullOfficialSessions()
        {
            const int simulations = 10000, rosterSize = 100;
            Roster(rosterSize);
            var input = config.Load(settings);
            var frequency = new int[Counts.Length, rosterSize];
            for (var trial = 0; trial < simulations; trial++)
            {
                var controller = new LotteryController(input, new SimulationStore());
                var winners = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < Counts.Length; i++)
                {
                    var result = Draw(controller);
                    if (result.Round.Award.Id != Awards[i] || result.Winners.Count != Counts[i] ||
                        result.Winners.Any(person => !winners.Add(person.Id)))
                        Assert.Fail($"Invalid award or duplicate winner in simulation {trial}, round {i}.");
                    foreach (var person in result.Winners)
                        frequency[i, int.Parse(person.Id, CultureInfo.InvariantCulture) - 1]++;
                    Advance(controller, result);
                }
                if (winners.Count != 24 || controller.Status.State != LotteryState.AllCompleted || controller.Start() == LotteryActionResult.Success)
                    Assert.Fail($"Invalid final state in simulation {trial}.");
            }
            TestContext.WriteLine($"simulations={simulations}, totalWinners={simulations * 24}, failures=0");
            for (var i = 0; i < Counts.Length; i++)
            {
                var observed = Enumerable.Range(0, rosterSize).Select(person => frequency[i, person]).ToArray();
                double expected = simulations * Counts[i] / (double)rosterSize;
                double correction = (rosterSize - Counts[i]) / (double)(rosterSize - 1);
                double statistic = observed.Sum(count => (count - expected) * (count - expected) / expected) / correction;
                TestContext.WriteLine($"{Awards[i]} expected={expected}, min={observed.Min()}, max={observed.Max()}, chi2={statistic:F3}, df=99");
                TestContext.WriteLine(string.Join(",", observed));
                Assert.That(statistic, Is.LessThan(170), "Gross deviation screen for each award, corrected for sampling without replacement.");
            }
        }

        [Test]
        public void RelaunchStartsFreshOnlyAfterTheFinalConfirmation()
        {
            Roster(50);
            string firstFolder, finalRound, savedId, nextFolder;
            using (var session = Open())
            {
                session.ConfirmEntry();
                firstFolder = session.DirectoryPath;
                var draw = new LotteryController(session.Configuration, session);
                for (int i = 0; i < 3; i++) Advance(draw, Draw(draw));
                finalRound = Draw(draw).Round.Id;
            }
            Roster(51);
            using (var session = Open())
            {
                var draw = new LotteryController(session.Configuration, session);
                Assert.That(session.WasRecovered, Is.True);
                Assert.That(draw.Status.ParticipantCount, Is.EqualTo(50));
                Assert.That(draw.CurrentResult.Round.Id, Is.EqualTo(finalRound));
                Assert.That(draw.Continue(finalRound), Is.EqualTo(LotteryActionResult.Success));
                session.ConfirmEntry();
                Assert.That(draw.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                Assert.That(session.QueryRecords().Select(r => r.ParticipantId).Distinct().Count(), Is.EqualTo(24));
                // Simulate a shutdown before the leaderboard exported its workbook.
            }
            var original = Path.Combine(firstFolder, "session.json");
            var originalJson = File.ReadAllBytes(original);
            var export = Path.Combine(firstFolder, "中奖汇总.xlsx");
            using (var session = Open())
            {
                Assert.That(session.IsStarted || session.WasRecovered, Is.False);
                Assert.That(ExcelService.ReadParticipants(export).Count, Is.EqualTo(24));
                Assert.Throws<InvalidOperationException>(() => session.ExportResults());
                Assert.Throws<ConfigurationException>(() => Open());
            }
            Assert.That(File.Exists(Path.Combine(firstFolder, "active-session")), Is.False);
            var originalExcel = File.ReadAllBytes(export);
            using (var session = Open())
            {
                var draw = new LotteryController(session.Configuration, session);
                Assert.That(draw.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                session.ConfirmEntry();
                nextFolder = session.DirectoryPath;
                Assert.That(nextFolder, Is.Not.EqualTo(firstFolder));
                Assert.That(session.QueryRecords(), Is.Empty);
                Assert.That(draw.CandidatesForDisplay().Count, Is.EqualTo(51));
                Assert.That(draw.Status.Award.Id, Is.EqualTo("fourth"));
                savedId = Draw(draw).Round.Id;
            }
            File.Delete(paths.Participants(false));
            using (var session = Open())
            {
                Assert.That(session.DirectoryPath, Is.EqualTo(nextFolder));
                var draw = new LotteryController(session.Configuration, session);
                Assert.That(draw.CurrentResult.Round.Id, Is.EqualTo(savedId));
                Assert.That(draw.Continue(savedId), Is.EqualTo(LotteryActionResult.Success));
                for (int i = 1; i < 4; i++) Advance(draw, Draw(draw));
                Assert.That(session.QueryRecords().Select(r => r.ParticipantId).Distinct().Count(), Is.EqualTo(24));
                Assert.That(session.ExportResults(), Is.Not.EqualTo(export));
            }
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("缺少"));
            Roster(50);
            using (var session = Open())
            {
                session.ConfirmEntry();
                Assert.That(session.DirectoryPath, Is.Not.EqualTo(nextFolder));
                Assert.That(session.QueryRecords(), Is.Empty);
                Assert.That(File.ReadAllBytes(original), Is.EqualTo(originalJson));
                Assert.That(File.ReadAllBytes(export), Is.EqualTo(originalExcel));
            }
        }

        [Test]
        public void MissingActiveSessionCannotReopenFourthAward()
        {
            Roster(42);
            string eventFolder;
            using (var session = Open())
            {
                session.ConfirmEntry();
                eventFolder = session.DirectoryPath;
                var draw = new LotteryController(session.Configuration, session);
                for (int i = 0; i < Counts.Length; i++) Advance(draw, Draw(draw));
            }

            string activeFolder;
            string[] winners;
            using (var session = Open())
            {
                session.ConfirmEntry();
                activeFolder = session.DirectoryPath;
                var draw = new LotteryController(session.Configuration, session);
                var fourth = Draw(draw);
                winners = fourth.Winners.Select(person => person.Id).ToArray();
                Advance(draw, fourth);
            }

            var pointer = Path.Combine(eventFolder, "active-session");
            File.Move(pointer, pointer + ".missing");
            Assert.That(() => Open(), Throws.TypeOf<ConfigurationException>().With.Message.Contains("场次索引丢失"));
            Assert.That(File.Exists(pointer), Is.False);

            File.Move(pointer + ".missing", pointer);
            using (var session = Open())
            {
                Assert.That(session.DirectoryPath, Is.EqualTo(activeFolder));
                var draw = new LotteryController(session.Configuration, session);
                Assert.That(draw.Status.Award.Id, Is.EqualTo("third"));
                CollectionAssert.AreEquivalent(winners, session.QueryRecords().Select(r => r.ParticipantId));
                var candidates = draw.CandidatesForDisplay();
                Assert.That(candidates.Count, Is.EqualTo(32));
                Assert.That(candidates.Select(person => person.Id).Intersect(winners), Is.Empty);
            }
        }

        private ProductionSession Open() => new ProductionSession(root, settings, () => config.Load(settings));

        private static LotteryRoundResult Draw(LotteryController controller)
        {
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
            var id = controller.Status.Round.Id;
            Assert.That(controller.Stop(id), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Stop(id), Is.EqualTo(LotteryActionResult.InvalidState));
            return controller.CurrentResult;
        }

        private static void Advance(LotteryController controller, LotteryRoundResult result)
        {
            Assert.That(controller.FinishReveal(result.Round.Id), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Continue(result.Round.Id), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Continue(result.Round.Id), Is.EqualTo(LotteryActionResult.InvalidState));
        }

        private void Roster(int size, string problem = null)
        {
            using (var stream = File.Create(paths.Participants(false)))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                Write(zip, "xl/workbook.xml", "<workbook xmlns='" + Sheet + "' xmlns:r='http://schemas.openxmlformats.org/officeDocument/2006/relationships'><sheets><sheet r:id='rId1'/></sheets></workbook>");
                Write(zip, "xl/_rels/workbook.xml.rels", "<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet' Target='worksheets/sheet1.xml'/></Relationships>");
                var header = Row(1, "工号", "姓名", "部门");
                var rows = Enumerable.Range(1, size).Select(i => Row(i + 1,
                    i == 2 && problem == "duplicate" ? "0001" : i == 2 && problem == "empty-id" ? "" : i.ToString("D4"),
                    i == 2 && problem == "empty-name" ? "" : i == 2 && problem == "special-values" ?
                    "测试 姓名·A & <B>（长名）" : i <= 2 ? "测试同名" : "阿依古丽·模拟长姓名" + i, ""));
                if (problem == "special-values")
                    rows = rows.Concat(new[] { Row(size + 2, "", "", "") });
                Write(zip, "xl/worksheets/sheet1.xml", new XElement(Sheet + "worksheet",
                    new XElement(Sheet + "sheetData", header, rows)).ToString());
            }
        }

        private static XElement Row(int number, params string[] values) => new XElement(Sheet + "row",
            new XAttribute("r", number), values.Select((text, index) => new XElement(Sheet + "c",
                new XAttribute("r", ((char)('A' + index)).ToString() + number), new XAttribute("t", "inlineStr"),
                new XElement(Sheet + "is", new XElement(Sheet + "t", text)))));

        private static void Write(ZipArchive zip, string path, string contents)
        {
            using (var writer = new StreamWriter(zip.CreateEntry(path).Open()))
                writer.Write(contents);
        }

        private sealed class SimulationStore : ILotteryRoundStore
        {
            public void Commit(LotteryRoundResult result) { }
        }
    }
}
