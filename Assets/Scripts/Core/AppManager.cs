using System.IO;
using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class AppManager : MonoBehaviour
    {
        public LotteryConfiguration Configuration { get; private set; }
        public EventPaths Paths { get; private set; }
        public LogService Log { get; private set; }
        public string StartupError { get; private set; }
        public ProductionSession Production { get; private set; }
        public string ResultsRoot => Path.Combine(Application.persistentDataPath, "LotteryResults");

        private void Awake()
        {
            Paths = new EventPaths(Path.GetDirectoryName(Application.dataPath));
            var service = new ConfigService(Paths);
            Log = new LogService(Paths.Logs(true));
            try
            {
                var settings = service.ReadSettings();
                Log = new LogService(Paths.Logs(settings.IsRehearsal));
                if (settings.IsRehearsal)
                    Configuration = service.Load(settings);
                else
                {
                    Production = new ProductionSession(ResultsRoot, settings, () => service.Load(settings));
                    Configuration = Production.Configuration;
                }
                if (!Application.isEditor)
                    Screen.SetResolution(settings.resolutionWidth, settings.resolutionHeight,
                        settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
                Log.Write("info", "configuration.loaded",
                    $"mode={settings.runMode}, participants={Configuration.Participants.Count}, awards={Configuration.Awards.Count}");
            }
            catch (ConfigurationException e)
            {
                StartupError = e.Message;
                Log.Write("error", "configuration.invalid", e.Message);
            }
        }

        private void OnDestroy() => Production?.Dispose();
    }
}
