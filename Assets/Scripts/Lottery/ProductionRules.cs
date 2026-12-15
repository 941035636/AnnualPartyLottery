using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnnualPartyLottery
{
    internal static class ProductionRules
    {
        internal const int MinimumParticipants = 24;
        private static readonly string[] Ids = { "fourth", "third", "second", "first" };
        private static readonly string[] Names = { "四等奖", "三等奖", "二等奖", "一等奖" };
        private static readonly int[] Counts = { 10, 8, 5, 1 };

        internal static void ValidateAwards(IReadOnlyList<Award> awards, bool allowRepeat)
        {
            if (allowRepeat)
                throw new ConfigurationException("正式抽奖禁止重复中奖。");
            if (awards == null || awards.Count != Ids.Length)
                throw new ConfigurationException("正式抽奖必须配置四个奖项。");
            for (int index = 0; index < Ids.Length; index++)
            {
                var award = awards[index];
                if (award == null || award.id != Ids[index] || award.name != Names[index] ||
                    award.order != index + 1 || award.totalCount != Counts[index] ||
                    award.drawCount != Counts[index] || string.IsNullOrWhiteSpace(award.prize))
                    throw new ConfigurationException($"正式奖项第 {index + 1} 项必须为{Names[index]}，一次抽取 {Counts[index]} 人。");
            }
        }

        internal static void ValidateEventId(string eventId)
        {
            if (eventId == null || !Regex.IsMatch(eventId, @"\A[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}\z") ||
                Regex.IsMatch(eventId, @"\A(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\z", RegexOptions.IgnoreCase))
                throw new ConfigurationException("活动标识须为 1–64 位英文字母、数字、连字符或下划线，并以字母或数字开头。");
        }
    }
}
