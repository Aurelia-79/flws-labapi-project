using System;
using System.IO;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using SeeNoEvilLevelPlugin.Configs;
using SeeNoEvilLevelPlugin.Events;
using SeeNoEvilLevelPlugin.Services;

namespace SeeNoEvilLevelPlugin
{
    public sealed class Plugin : Plugin<SeeNoEvilLevelPluginConfig>
    {
        public static Plugin? Instance { get; private set; }

        private PluginEventHandler? eventHandler;
        public override string Name { get; } = "SeeNoEvilLevelPlugin";

        public override string Description { get; } = "Shows a centered bottom HUD with HintServiceMeow and tracks player progression.";

        public override string Author { get; } = "OpenAI";

        public override Version Version { get; } = new Version(1, 0, 14, 0);

        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);

        public override LoadPriority Priority { get; } = LoadPriority.Low;

        public IPlayerStatsStore? StatsStore { get; private set; }

        public PlayerStatsService? PlayerStatsService { get; private set; }

        public UiService? UiService { get; private set; }

        public CdkService? CdkService { get; private set; }

        public SupportWaveBlockService? SupportWaveBlockService { get; private set; }

        public SssHudSettingsService? SssHudSettingsService { get; private set; }

        public override void Enable()
        {
            Instance = this;

            SeeNoEvilLevelPluginConfig config = Config ?? new SeeNoEvilLevelPluginConfig();

            string databaseFileName = string.IsNullOrWhiteSpace(config.DatabaseFileName)
                ? "player_stats.json"
                : config.DatabaseFileName;
            string databasePath = Path.Combine(this.GetConfigDirectory().FullName, databaseFileName);

            StatsStore = new JsonPlayerStatsStore(databasePath);
            StatsStore.Initialize();

            string cdkDatabaseFileName = string.IsNullOrWhiteSpace(config.CdkDatabaseFileName)
                ? "cdk_store.json"
                : config.CdkDatabaseFileName;
            string cdkDatabasePath = Path.Combine(this.GetConfigDirectory().FullName, cdkDatabaseFileName);
            CdkService = new CdkService(cdkDatabasePath, config);
            CdkService.Initialize();

            PlayerStatsService = new PlayerStatsService(StatsStore, config);
            UiService = new UiService(this, PlayerStatsService, config);
            SupportWaveBlockService = new SupportWaveBlockService(config);
            SssHudSettingsService = new SssHudSettingsService(config, UiService, CdkService);
            SssHudSettingsService.Enable();

            eventHandler = new PluginEventHandler(PlayerStatsService, UiService, SssHudSettingsService, SupportWaveBlockService);
            eventHandler.Register();

            DateTime now = DateTime.UtcNow;
            PlayerStatsService.Initialize(Player.ReadyList, Round.IsRoundInProgress, now);
            UiService.EnsureBottomHints(Player.ReadyList);
            foreach (Player player in Player.ReadyList)
            {
                SssHudSettingsService.SendToPlayer(player);
            }

            Logger.Info($"{Name} enabled. Database: {databasePath}");
        }

        public override void Disable()
        {
            if (eventHandler != null)
            {
                eventHandler.Unregister();
                eventHandler = null;
            }

            try
            {
                if (PlayerStatsService != null)
                {
                    PlayerStatsService.FlushAllPersistentStats(DateTime.UtcNow);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"{Name} failed to flush player stats during disable.");
                Logger.Error(ex);
            }

            UiService?.ClearAll(Player.ReadyList);
            SssHudSettingsService?.Disable();

            StatsStore?.Dispose();
            CdkService?.Dispose();
            StatsStore = null;
            CdkService = null;
            PlayerStatsService = null;
            UiService = null;
            SupportWaveBlockService = null;
            SssHudSettingsService = null;
            Instance = null;

            Logger.Info($"{Name} disabled.");
        }
    }
}
