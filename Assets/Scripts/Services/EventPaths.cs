using System;
using System.IO;

namespace AnnualPartyLottery
{
    public sealed class EventPaths
    {
        public string Root { get; }
        public string Settings => Path.Combine(Root, "Config", "Settings.json");
        public string Awards => Path.Combine(Root, "Config", "Awards.json");
        public string ProductionAwards => Path.Combine(Root, "Config", "Awards.Production.json");

        public EventPaths(string root)
        {
            Root = Path.GetFullPath(root);
        }

        public string Participants(bool rehearsal)
        {
            if (!rehearsal) return Path.Combine(Root, "Config", "Participants.xlsx");
#if UNITY_EDITOR
            // Local preview only. UserSettings is never copied by the Windows build.
            var preview = Path.Combine(Root, "UserSettings", "Rehearsal", "Participants.xlsx");
            if (File.Exists(preview)) return preview;
#endif
            return Path.Combine(Root, "Config", "Rehearsal", "Participants.xlsx");
        }

        public string Logs(bool rehearsal) => rehearsal
            ? Path.Combine(Root, "Logs", "Rehearsal")
            : Path.Combine(Root, "Logs");

        public string Resource(string relativePath)
        {
            var segments = relativePath?.Replace('\\', '/').Split('/');
            if (segments == null || Array.Exists(segments, segment =>
                segment.Length == 0 || segment == "." || segment == ".." ||
                segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || segment.Contains(":") ||
                segment.EndsWith(" ") || segment.EndsWith(".")))
                throw new ConfigurationException("奖品素材必须使用 Resources 下的相对路径。");

            return Path.Combine(Path.Combine(Root, "Resources"), Path.Combine(segments));
        }
    }

    public sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message, Exception cause = null) : base(message, cause) { }
    }
}
