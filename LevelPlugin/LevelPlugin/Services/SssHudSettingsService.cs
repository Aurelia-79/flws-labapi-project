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
        private const int VipCdkInputSettingId = 7402;
        private const int VipCdkRedeemButtonSettingId = 7403;
        private const byte CollectionId = 251;

        private readonly SeeNoEvilLevelPluginConfig config;
        private readonly UiService uiService;
        private readonly CdkService cdkService;
        private readonly Dictionary<string, string> pendingCdkInputs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private ServerSpecificSettingBase[]? previousSettings;
        private Action<ReferenceHub, ServerSpecificSettingBase>? valueReceivedHandler;
        private SSGroupHeader? groupHeader;
        private SSTwoButtonsSetting? hudVisibilitySetting;
        private SSPlaintextSetting? vipCdkInputSetting;
        private SSButton? vipCdkRedeemButton;

        public SssHudSettingsService(SeeNoEvilLevelPluginConfig config, UiService uiService, CdkService cdkService)
        {
            this.config = config;
            this.uiService = uiService;
            this.cdkService = cdkService;
        }

        public void Enable()
        {
            if (!config.SssHudToggleEnabled && !config.SssVipCdkEnabled)
            {
                return;
            }

            previousSettings = ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>();
            groupHeader = new SSGroupHeader(config.SssHudSettingsHeader, reducedPadding: false, hint: null);
            List<ServerSpecificSettingBase> settings = new List<ServerSpecificSettingBase>(previousSettings.Length + 5);
            settings.AddRange(previousSettings);
            settings.Add(groupHeader);

            if (config.SssHudToggleEnabled)
            {
                hudVisibilitySetting = new SSTwoButtonsSetting(
                    HudVisibilitySettingId,
                    config.SssHudToggleLabel,
                    config.SssHudShowButtonText,
                    config.SssHudHideButtonText,
                    defaultIsB: false,
                    hint: config.SssHudToggleHint,
                    collectionId: CollectionId);
                settings.Add(hudVisibilitySetting);
            }

            if (config.SssVipCdkEnabled)
            {
                vipCdkInputSetting = new SSPlaintextSetting(
                    VipCdkInputSettingId,
                    config.SssVipCdkInputLabel,
                    placeholder: config.SssVipCdkInputPlaceholder,
                    characterLimit: Math.Max(8, config.SssVipCdkInputCharacterLimit),
                    hint: config.SssVipCdkInputHint,
                    collectionId: CollectionId,
                    isServerOnly: true);
                vipCdkRedeemButton = new SSButton(
                    VipCdkRedeemButtonSettingId,
                    config.SssVipCdkRedeemButtonLabel,
                    config.SssVipCdkRedeemButtonText,
                    holdTimeSeconds: null,
                    hint: config.SssVipCdkRedeemButtonHint);
                settings.Add(vipCdkInputSetting);
                settings.Add(vipCdkRedeemButton);
            }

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
            vipCdkInputSetting = null;
            vipCdkRedeemButton = null;
            pendingCdkInputs.Clear();
        }

        public void SendToPlayer(Player player)
        {
            if ((!config.SssHudToggleEnabled && !config.SssVipCdkEnabled) || player == null || player.ReferenceHub == null)
            {
                return;
            }

            ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub);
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

            if (settingBase.SettingId == HudVisibilitySettingId && settingBase is SSTwoButtonsSetting setting)
            {
                uiService.SetHudVisible(player, !setting.SyncIsB);
                return;
            }

            if (settingBase.SettingId == VipCdkInputSettingId && settingBase is SSPlaintextSetting cdkInput)
            {
                pendingCdkInputs[player.UserId] = cdkInput.SyncInputText ?? string.Empty;
                return;
            }

            if (settingBase.SettingId == VipCdkRedeemButtonSettingId)
            {
                RedeemVipCdk(player);
            }
        }

        private void RedeemVipCdk(Player player)
        {
            if (!pendingCdkInputs.TryGetValue(player.UserId, out string inputCode))
            {
                inputCode = TryGetCurrentCdkInput(player);
            }

            if (cdkService.TryRedeem(player, inputCode, out int vipDays, out string response))
            {
                TextChatBridge.SendToPlayer(player, response);
                pendingCdkInputs[player.UserId] = string.Empty;
                vipCdkInputSetting?.SendValueUpdate(string.Empty, applyOverride: true, receiveFilter: hub => hub == player.ReferenceHub);
                return;
            }

            TextChatBridge.SendToPlayer(player, response);
        }

        private static string TryGetCurrentCdkInput(Player player)
        {
            if (player.ReferenceHub == null)
            {
                return string.Empty;
            }

            return ServerSpecificSettingsSync.TryGetSettingOfUser(player.ReferenceHub, VipCdkInputSettingId, out SSPlaintextSetting setting)
                ? setting.SyncInputText ?? string.Empty
                : string.Empty;
        }
    }
}
