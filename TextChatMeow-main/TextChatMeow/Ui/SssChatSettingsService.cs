using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using TextChatMeow.MessageHandler;
using UserSettings.ServerSpecific;

namespace TextChatMeow.Ui
{
    internal sealed class SssChatSettingsService
    {
        private const int VisibilitySettingId = 8411;
        private const int XPositionSettingId = 8412;
        private const int YPositionSettingId = 8413;
        private const byte CollectionId = 242;

        private readonly Config config;
        private ServerSpecificSettingBase[] previousSettings;
        private Action<ReferenceHub, ServerSpecificSettingBase> valueReceivedHandler;

        public SssChatSettingsService(Config config)
        {
            this.config = config;
        }

        public void Enable()
        {
            if (!config.EnableSssChatSettings)
            {
                DebugLogger.Info("SSS chat settings are disabled by config.");
                return;
            }

            previousSettings = ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>();

            List<ServerSpecificSettingBase> settings = new List<ServerSpecificSettingBase>(previousSettings.Length + 4);
            settings.AddRange(previousSettings);
            settings.Add(new SSGroupHeader(config.SssSettingsHeader, reducedPadding: false, hint: null));
            settings.Add(new SSTwoButtonsSetting(
                VisibilitySettingId,
                config.SssVisibilityLabel,
                config.SssShowButtonText,
                config.SssHideButtonText,
                defaultIsB: false,
                hint: null,
                collectionId: CollectionId));
            settings.Add(new SSSliderSetting(
                XPositionSettingId,
                config.SssXPositionLabel,
                config.SssMinXCoordinate,
                config.SssMaxXCoordinate,
                config.MessageXCoordinate,
                integer: false,
                valueToStringFormat: "0",
                finalDisplayFormat: "{0}",
                hint: null,
                collectionId: CollectionId,
                isServerOnly: false));
            settings.Add(new SSSliderSetting(
                YPositionSettingId,
                config.SssYPositionLabel,
                config.SssMinYCoordinate,
                config.SssMaxYCoordinate,
                config.MessageYCoordinate,
                integer: false,
                valueToStringFormat: "0",
                finalDisplayFormat: "{0}",
                hint: null,
                collectionId: CollectionId,
                isServerOnly: false));

            ServerSpecificSettingsSync.DefinedSettings = settings.ToArray();
            ServerSpecificSettingsSync.SendToAll();

            valueReceivedHandler = OnServerSettingValueReceived;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += valueReceivedHandler;
            DebugLogger.Info("SSS chat settings registered.");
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
            DebugLogger.Info("SSS chat settings unregistered.");
        }

        public void SendToPlayer(Player player)
        {
            if (!config.EnableSssChatSettings || player == null || player.ReferenceHub == null)
            {
                return;
            }

            ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub);
            DebugLogger.Info("SSS chat settings sent to " + DescribePlayer(player) + ".");
        }

        private void OnServerSettingValueReceived(ReferenceHub hub, ServerSpecificSettingBase settingBase)
        {
            if (hub == null || settingBase == null)
            {
                return;
            }

            Player player = Player.Get(hub);
            if (player == null)
            {
                return;
            }

            switch (settingBase.SettingId)
            {
                case VisibilitySettingId:
                    SSTwoButtonsSetting visibility = settingBase as SSTwoButtonsSetting;
                    if (visibility == null)
                    {
                        return;
                    }

                    ChatDisplaySettingsStore.SetVisible(player, !visibility.SyncIsB, config);
                    DebugLogger.Info("SSS chat visibility changed for " + DescribePlayer(player) + ". Visible=" + (!visibility.SyncIsB) + ".");
                    break;

                case XPositionSettingId:
                    SSSliderSetting xSlider = settingBase as SSSliderSetting;
                    if (xSlider == null)
                    {
                        return;
                    }

                    ChatDisplaySettingsStore.SetX(player, xSlider.SyncFloatValue, config);
                    DebugLogger.Info("SSS chat X changed for " + DescribePlayer(player) + ". X=" + xSlider.SyncFloatValue + ".");
                    break;

                case YPositionSettingId:
                    SSSliderSetting ySlider = settingBase as SSSliderSetting;
                    if (ySlider == null)
                    {
                        return;
                    }

                    ChatDisplaySettingsStore.SetY(player, ySlider.SyncFloatValue, config);
                    DebugLogger.Info("SSS chat Y changed for " + DescribePlayer(player) + ". Y=" + ySlider.SyncFloatValue + ".");
                    break;

                default:
                    return;
            }

            DisplayManager.RefreshPlayerLayout(player);
        }

        private static string DescribePlayer(Player player)
        {
            if (player == null)
            {
                return "null";
            }

            return player.Nickname + " [" + player.PlayerId + ", " + player.Role + ", " + player.Team + "]";
        }
    }
}
