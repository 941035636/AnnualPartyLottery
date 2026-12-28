using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseOne
    {
        [MenuItem("AnnualPartyLottery/Build Windows x64")]
        public static void BuildWindows() => BuildWindowsTo("Builds/" +
            (new ConfigService(new EventPaths(Directory.GetCurrentDirectory())).ReadSettings().IsRehearsal
                ? "Phase1" : "Production"));

        internal static void BuildWindowsTo(string target)
        {
            var output = Path.GetFullPath(target);
            var service = new ConfigService(new EventPaths(Directory.GetCurrentDirectory()));
            var settings = service.ReadSettings();
            service.Load(settings);
            Directory.CreateDirectory(output);
            var existing = new EventPaths(output);
            if (File.Exists(existing.Settings) &&
                new ConfigService(existing).ReadSettings().IsRehearsal != settings.IsRehearsal)
                throw new System.InvalidOperationException("输出目录已有其他模式的配置，请另选空目录构建。");
            var report = BuildPipeline.BuildPlayer(new[] { PhaseZero.MainScene }, Path.Combine(output, "年会抽奖.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException("Windows build failed.");
            Copy("Assets/Fonts/OFL.txt", "NotoSansSC-OFL.txt", output);
            Copy("Config/Settings.json", "Config/Settings.json", output);
            if (settings.IsRehearsal)
            {
                Copy("Config/Awards.json", "Config/Awards.json", output);
                Copy("Config/Rehearsal/Participants.xlsx", "Config/Rehearsal/Participants.xlsx", output);
            }
            else
            {
                Copy("Config/Awards.Production.json", "Config/Awards.Production.json", output);
                Copy("Config/Participants.xlsx", "Config/Participants.xlsx", output);
            }
            Directory.CreateDirectory(Path.Combine(output, "Resources", "Prizes"));
            Directory.CreateDirectory(Path.Combine(output, "Resources", "Music"));
        }

        public static void VerifyRoster()
        {
            var input = System.Environment.GetEnvironmentVariable("ANNUAL_PARTY_ROSTER");
            if (string.IsNullOrWhiteSpace(input))
                throw new System.InvalidOperationException("Set ANNUAL_PARTY_ROSTER to the workbook path.");
            var people = ExcelService.ReadParticipants(input);
            Debug.Log($"Workbook validation succeeded. Participant count: {people.Count}");
        }

        private static void Copy(string source, string relativePath, string output)
        {
            var destination = Path.Combine(output, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            // Keep host configuration when rebuilding to an existing output directory.
            if (!File.Exists(destination))
                File.Copy(source, destination);
        }

    }
}
