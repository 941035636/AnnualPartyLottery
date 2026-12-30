using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class ConfigService
    {
        [Serializable]
        private sealed class AwardList
        {
            public Award[] items;
        }

        private readonly EventPaths paths;

        public ConfigService(EventPaths paths)
        {
            this.paths = paths;
        }

        public AppSettings ReadSettings()
        {
            var settings = new AppSettings();
            var json = ReadJson(paths.Settings, "设置");
            var root = ParseJson(json, "设置", "object");
            ValidateFields(root, "设置",
                (typeof(string), "eventId companyName annualTitle lotteryTitle runMode"),
                (typeof(bool), "allowRepeatWinning automaticCeremony fullscreen backgroundMusic soundEffect"),
                (typeof(int), "resolutionWidth resolutionHeight maxVisibleCards"),
                (typeof(float), "musicVolume effectVolume idleRotationSpeed lotteryRotationSpeed decelerationDuration"));

            try { JsonUtility.FromJsonOverwrite(json, settings); }
            catch (ArgumentException e) { throw new ConfigurationException("设置文件不是有效的 JSON。", e); }

            if (string.IsNullOrWhiteSpace(settings.eventId) || string.IsNullOrWhiteSpace(settings.annualTitle) ||
                string.IsNullOrWhiteSpace(settings.lotteryTitle))
                throw new ConfigurationException("设置缺少活动标识或标题。");
            if (settings.runMode != "rehearsal" && settings.runMode != "production")
                throw new ConfigurationException("运行模式应为 rehearsal 或 production。");
            if (!InRange(settings.musicVolume, 0, 1) || !InRange(settings.effectVolume, 0, 1) ||
                !InRange(settings.idleRotationSpeed, 0, float.MaxValue) ||
                !InRange(settings.lotteryRotationSpeed, settings.idleRotationSpeed, float.MaxValue) ||
                !InRange(settings.decelerationDuration, float.Epsilon, float.MaxValue) ||
                settings.resolutionWidth <= 0 || settings.resolutionHeight <= 0 || settings.maxVisibleCards <= 0)
                throw new ConfigurationException("分辨率、音量或动画设置超出有效范围。");
            return settings;
        }

        public LotteryConfiguration Load(AppSettings settings)
        {
            var participants = ExcelService.ReadParticipants(paths.Participants(settings.IsRehearsal), out var digest);
            var awards = ReadAwards(settings.IsRehearsal ? paths.Awards : paths.ProductionAwards);
            if (!settings.IsRehearsal)
            {
                ProductionRules.ValidateAwards(awards, settings.allowRepeatWinning);
                if (participants.Count < ProductionRules.MinimumParticipants)
                    throw new ConfigurationException("正式抽奖至少需要 24 名有效员工。");
            }
            long requestedSlots = settings.allowRepeatWinning
                ? awards.Max(award => Math.Min(award.totalCount, award.drawCount))
                : awards.Sum(award => (long)award.totalCount);
            if (requestedSlots > participants.Count)
                throw new ConfigurationException("参与人数不足以满足当前奖项名额。");
            return new LotteryConfiguration(settings, participants, Array.AsReadOnly(awards), digest);
        }

        internal Award[] ReadProductionTitles()
        {
            var awards = ReadAwards(paths.ProductionAwards);
            ProductionRules.ValidateAwards(awards, false);
            return awards;
        }

        private Award[] ReadAwards(string path)
        {
            string json = ReadJson(path, "奖项");
            var root = ParseJson(json, "奖项", "array");
            var index = 0;
            foreach (var item in root.Elements())
            {
                index++;
                ValidateFields(item, $"第 {index} 个奖项",
                    (typeof(string), "id name prize image"), (typeof(int), "order totalCount drawCount"));
            }

            Award[] awards;
            try { awards = JsonUtility.FromJson<AwardList>("{\"items\":" + json + "}").items; }
            catch (ArgumentException e) { throw new ConfigurationException("奖项文件不是有效的 JSON。", e); }

            if (awards == null || awards.Length == 0)
                throw new ConfigurationException("至少需要配置一个奖项。");
            for (int i = 0; i < awards.Length; i++)
            {
                var award = awards[i];
                if (award == null || string.IsNullOrWhiteSpace(award.id) || string.IsNullOrWhiteSpace(award.name) ||
                    string.IsNullOrWhiteSpace(award.prize) || award.order <= 0 ||
                    award.totalCount <= 0 || award.drawCount <= 0)
                    throw new ConfigurationException($"第 {i + 1} 个奖项的标识、名称、顺序或数量无效。");
                award.id = award.id.Trim();
                if (!string.IsNullOrWhiteSpace(award.image))
                    paths.Resource(award.image);
            }
            if (awards.Select(award => award.id).Distinct(StringComparer.Ordinal).Count() != awards.Length)
                throw new ConfigurationException("奖项标识重复。");
            if (awards.Select(award => award.order).Distinct().Count() != awards.Length)
                throw new ConfigurationException("奖项顺序重复。");
            return awards.OrderBy(award => award.order).ToArray();
        }

        private static string ReadJson(string path, string label)
        {
            try { return File.ReadAllText(path).Trim(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new ConfigurationException($"无法读取{label}文件，请检查文件是否存在及读取权限。", e);
            }
        }

        private static bool InRange(float value, float min, float max) => value >= min && value <= max;

        private static XElement ParseJson(string json, string label, string expectedType)
        {
            try
            {
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json),
                    new XmlDictionaryReaderQuotas()))
                {
                    var root = XDocument.Load(reader).Root;
                    if ((string)root.Attribute("type") == expectedType)
                        return root;
                }
            }
            catch (XmlException e)
            {
                throw new ConfigurationException($"{label}文件不是有效的 JSON。", e);
            }
            throw new ConfigurationException($"{label}文件不是预期的 JSON 结构。");
        }

        private static void ValidateFields(XElement node, string label, params (Type Type, string Fields)[] groups)
        {
            if ((string)node.Attribute("type") != "object")
                throw new ConfigurationException($"{label}必须是 JSON 对象。");
            var fields = node.Elements().ToLookup(field => (string)field.Attribute("item") ?? field.Name.LocalName);
            if (fields.Any(group => group.Count() != 1))
                throw new ConfigurationException($"{label}包含重复字段。");

            foreach (var group in groups)
            foreach (var name in group.Fields.Split(' '))
            {
                var field = fields[name].SingleOrDefault();
                if (field == null)
                    continue;
                var expected = group.Type == typeof(string) ? "string" : group.Type == typeof(bool) ? "boolean" : "number";
                if ((string)field.Attribute("type") != expected ||
                    group.Type == typeof(int) && !int.TryParse(field.Value, System.Globalization.NumberStyles.AllowLeadingSign,
                        System.Globalization.CultureInfo.InvariantCulture, out _))
                    throw new ConfigurationException($"{label}的 {name} 字段类型或数值无效。");
            }
        }
    }
}
