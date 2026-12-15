using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class LogService
    {
        [Serializable]
        private sealed class Entry
        {
            public string time;
            public string level;
            public string action;
            public string detail;
        }

        private readonly string directory;

        public LogService(string directory)
        {
            this.directory = directory;
        }

        public void Write(string level, string action, string detail)
        {
            var now = DateTimeOffset.UtcNow;
            var entry = new Entry { time = now.ToString("O"), level = level, action = action, detail = detail };
            try
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, $"lottery-{now:yyyy-MM-dd}.jsonl"),
                    JsonUtility.ToJson(entry) + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"活动日志无法写入（{e.GetType().Name}）。");
            }
        }
    }
}
