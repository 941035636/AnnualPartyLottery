using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    public sealed class ConfigurationTests
    {
        private const string Header = "<row r='1'><c r='A1' t='inlineStr'><is><t>工号</t></is></c><c r='B1' t='inlineStr'><is><t>姓名</t></is></c></row>";
        private const string ValidRow = "<row r='2'><c r='A2' t='s'><v>0</v></c><c r='B2' t='s'><v>1</v></c></row>";
        private const string ValidAward = @"{""id"":""a"",""order"":1,""name"":""测试奖"",""prize"":""测试礼品"",""totalCount"":2,""drawCount"":1}";
        private const string Settings = @"{""eventId"":""test"",""annualTitle"":""测试"",""lotteryTitle"":""抽奖""";
        private const string SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string DocLinks = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private string root;
        private EventPaths paths;
        private ConfigService config;

        [SetUp]
        public void CreateWorkspace()
        {
            root = Path.Combine(Path.GetTempPath(), "lottery-tests-" + Guid.NewGuid().ToString("N"));
            paths = new EventPaths(root);
            Directory.CreateDirectory(Path.GetDirectoryName(paths.Participants(true)));
            config = new ConfigService(paths);
        }

        [TearDown]
        public void RemoveWorkspace()
        {
            Directory.Delete(root, true);
        }

        [Test]
        public void ReadsThousandFictionalPeopleAndTwoDistinctIdsForSameName()
        {
            var project = new EventPaths(Path.GetDirectoryName(Application.dataPath));
            var settings = new ConfigService(project).ReadSettings();
            var loaded = new ConfigService(project).Load(settings);
            Assert.That(settings.IsRehearsal, Is.True);
            Assert.That(settings.allowRepeatWinning, Is.False);
            Assert.That(loaded.Participants.Count, Is.EqualTo(1000));
            Assert.That(loaded.Participants[0].Id, Is.EqualTo("0001"));
            Assert.That(loaded.Participants[0].Name, Is.EqualTo(loaded.Participants[1].Name));
            Assert.That(loaded.Participants[1].Id, Is.EqualTo("0002"));
            Assert.That(loaded.Awards.Select(award => award.order), Is.Ordered);
        }

        [Test]
        public void ReadsSharedStringsStyledNumericIdsAndSkipsEmptyRows()
        {
            WriteWorkbook(Header + ValidRow + "<row r='3'><c r='B3' t='s'><v>2</v></c></row>" +
                "<row r='4'><c r='A4' s='1'><v>2</v></c><c r='B4' t='s'><v>1</v></c></row>");
            var people = ExcelService.ReadParticipants(paths.Participants(true));
            Assert.That(people.Select(person => person.Id), Is.EqualTo(new[] { "001", "002" }));
            Assert.That(people.Select(person => person.Name), Is.EqualTo(new[] { "测试同名", "测试同名" }));
            Assert.That(people.All(person => person.Department == ""), Is.True);
        }

        [TestCase(Header, "没有有效")]
        [TestCase(ValidRow, "表头")]
        [TestCase(Header + "<row r='2'><c r='A2'><v>7</v></c></row>", "第 2 行缺少")]
        [TestCase(Header + ValidRow + "<row r='3'><c r='A3' s='1'><v>1</v></c><c r='B3' t='s'><v>1</v></c></row>", "工号重复")]
        [TestCase(Header + "<row r='2'><c r='A2'><f>1</f><v>1</v></c><c r='B2' t='s'><v>1</v></c></row>", "含公式")]
        public void InvalidWorkbookReportsReason(string rows, string reason)
        {
            WriteWorkbook(rows);
            Assert.That(() => ExcelService.ReadParticipants(paths.Participants(true)),
                Throws.TypeOf<ConfigurationException>().With.Message.Contains(reason));
        }

        [Test]
        public void MissingWorkbookFailsClearly()
        {
            Assert.That(() => ExcelService.ReadParticipants(paths.Participants(true)),
                Throws.TypeOf<ConfigurationException>().With.Message.Contains("缺少"));
        }

        [TestCase("", "是否存在")]
        [TestCase("[]", "至少")]
        [TestCase("[{}]", "无效")]
        [TestCase("[" + ValidAward + "," + ValidAward + "]", "奖项标识重复")]
        [TestCase("[" + ValidAward + "]", "参与人数不足")]
        public void RejectsMissingInvalidOrInfeasibleAwards(string json, string reason)
        {
            if (json.Length > 0)
                File.WriteAllText(paths.Awards, json);
            WriteWorkbook(Header + ValidRow);
            var settings = ReadSettings("}");
            Assert.That(() => config.Load(settings), Throws.TypeOf<ConfigurationException>().With.Message.Contains(reason));
        }

        [TestCase(", \"runMode\":\"unknown\"}", "运行模式")]
        [TestCase(", \"allowRepeatWinning\":\"true\"}", "字段类型")]
        [TestCase(", \"resolutionWidth\":1920.5}", "字段类型")]
        [TestCase(", \"resolutionWidth\":0}", "超出")]
        [TestCase(", \"runMode\":\"rehearsal\", \"runMode\":\"production\"}", "重复字段")]
        [TestCase(", \"annualTitle\":}", "JSON")]
        public void RejectsInvalidSettings(string suffix, string reason)
        {
            Assert.That(() => ReadSettings(suffix), Throws.TypeOf<ConfigurationException>().With.Message.Contains(reason));
        }

        [Test]
        public void ProductionDoesNotFallBackToRehearsalWorkbook()
        {
            WriteWorkbook(Header + ValidRow);
            File.WriteAllText(paths.Awards, "[" + ValidAward + "]");
            var settings = ReadSettings(", \"runMode\":\"production\", \"allowRepeatWinning\":true}");
            Assert.That(() => config.Load(settings), Throws.TypeOf<ConfigurationException>().With.Message.Contains("缺少"));
            File.Copy(paths.Participants(true), paths.Participants(false));
            var project = new EventPaths(Path.GetDirectoryName(Application.dataPath));
            File.Copy(project.ProductionAwards, paths.ProductionAwards);
            Assert.That(() => config.Load(settings), Throws.TypeOf<ConfigurationException>().With.Message.Contains("禁止重复"));
            settings.allowRepeatWinning = false;
            Assert.That(() => config.Load(settings), Throws.TypeOf<ConfigurationException>().With.Message.Contains("24"));
        }

        [TestCase("../Config/Settings.json")]
        [TestCase("C:/file.png")]
        [TestCase("/file.png")]
        [TestCase("Prizes/../../file.png")]
        public void ResourcePathsStayRelative(string path)
        {
            Assert.That(() => paths.Resource(path), Throws.TypeOf<ConfigurationException>());
            Assert.That(paths.Resource("Prizes/示例.png"), Is.EqualTo(Path.Combine(root, "Resources", "Prizes", "示例.png")));
        }

        private AppSettings ReadSettings(string suffix)
        {
            File.WriteAllText(paths.Settings, Settings + suffix);
            return config.ReadSettings();
        }

        private void WriteWorkbook(string rows)
        {
            using (var file = File.Create(paths.Participants(true)))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                WritePart(zip, "xl/workbook.xml", $"<workbook xmlns='{SheetNs}' xmlns:r='{DocLinks}'><sheets><sheet r:id='r1'/></sheets></workbook>");
                WritePart(zip, "xl/_rels/workbook.xml.rels",
                    $"<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='r1' Type='{DocLinks}/worksheet' Target='worksheets/roster.xml'/><Relationship Id='r2' Type='{DocLinks}/sharedStrings' Target='sharedStrings.xml'/><Relationship Id='r3' Type='{DocLinks}/styles' Target='styles.xml'/></Relationships>");
                WritePart(zip, "xl/worksheets/roster.xml", $"<worksheet xmlns='{SheetNs}'><sheetData>{rows}</sheetData></worksheet>");
                WritePart(zip, "xl/sharedStrings.xml", $"<sst xmlns='{SheetNs}'><si><t>001</t></si><si><r><t>测试</t></r><r><t>同名</t></r></si><si><t> </t></si></sst>");
                WritePart(zip, "xl/styles.xml", $"<styleSheet xmlns='{SheetNs}'><numFmts><numFmt numFmtId='164' formatCode='000'/></numFmts><cellXfs><xf numFmtId='0'/><xf numFmtId='164'/></cellXfs></styleSheet>");
            }
        }

        private static void WritePart(ZipArchive zip, string path, string content)
        {
            using (var writer = new StreamWriter(zip.CreateEntry(path).Open()))
                writer.Write(content);
        }
    }
}
