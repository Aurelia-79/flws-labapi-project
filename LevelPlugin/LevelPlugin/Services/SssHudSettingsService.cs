using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using SeeNoEvilLevelPlugin.Configs;
using UserSettings.ServerSpecific;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class SssHudSettingsService
    {
        private const int HudVisibilitySettingId = 7401;
        private const byte CollectionId = 251;

        private readonly SeeNoEvilLevelPluginConfig config;
        private readonly UiService uiService;

        private ServerSpecificSettingBase[]? previousSettings;
        private Action<ReferenceHub, ServerSpecificSettingBase>? valueReceivedHandler;
        private SSGroupHeader? groupHeader;
        private SSTwoButtonsSetting? hudVisibilitySetting;

        public SssHudSettingsService(SeeNoEvilLevelPluginConfig config, UiService uiService)
        {
            this.config = config;
            this.uiService = uiService;
        }

        public void Enable()
        {
            if (!config.SssHudToggleEnabled)
            {
                return;
            }

            previousSettings = ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>();
            groupHeader = new SSGroupHeader(config.SssHudSettingsHeader, reducedPadding: false, hint: null);
            hudVisibilitySetting = new SSTwoButtonsSetting(
                HudVisibilitySettingId,
                config.SssHudToggleLabel,
                config.SssHudShowButtonText,
                config.SssHudHideButtonText,
                defaultIsB: false,
                hint: config.SssHudToggleHint,
                collectionId: CollectionId);

            List<ServerSpecificSettingBase> settings = new List<ServerSpecificSettingBase>(previousSettings.Length + 2);
            settings.AddRange(previousSettings);
            settings.Add(groupHeader);
            settings.Add(hudVisibilitySetting);

            ServerSpecificSettingsSync.DefinedSettings = settings.ToArray();
            ServerSpecificSettingsSync.SendToAll();

            valueReceivedHandler = OnServerSettingValueReceived;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += valueReceivedHandler;
        }

        public void Disable()
        {
            if (valueReceivedHandler != null)
            {
                ServerSpecificSettingsSync.ServerOnSettingValueReceived -= valueReceivedHandler;
                valueReceivedHandler = null;
            }

            if (previousSettings != null)
            {
                ServerSpecificSettingsSync.DefinedSettings = previousSettings;
                ServerSpecificSettingsSync.SendToAll();
            }

            previousSettings = null;
            groupHeader = null;
            hudVisibilitySetting = null;
        }

        public void SendToPlayer(Player player)
        {
            if (!config.SssHudToggleEnabled || player == null || player.ReferenceHub == null)
            {
                return;
            }

            ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub);
        }

        private void OnServerSettingValueReceived(ReferenceHub hub, ServerSpecificSettingBase settingBase)
        {
            if (hub == null || settingBase == null || settingBase.SettingId != HudVisibilitySettingId)
            {
                return;
            }

            Player player = Player.Get(hub);
            if (player == null)
            {
                return;
            }

            if (!(settingBase is SSTwoButtonsSetting setting))
            {
                return;
            }

            uiService.SetHudVisible(player, !setting.SyncIsB);
        }
    }
}
