using System;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using UserSettings.ServerSpecific;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Fakesquat
{
    internal sealed class SssKeybindAdapter
    {
        private const int KeybindSettingId = 0;
        private const byte CollectionId = byte.MaxValue;

        private readonly FakeSquatPlugin plugin;
        private ServerSpecificSettingBase[] previousSettings;
        private SSGroupHeader groupHeader;
        private SSKeybindSetting keybindSetting;
        private Action<ReferenceHub, ServerSpecificSettingBase> valueReceivedHandler;

        public SssKeybindAdapter(FakeSquatPlugin plugin)
        {
            this.plugin = plugin;
        }

        public void Enable()
        {
            TryCreateAndRegister();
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
            keybindSetting = null;
        }

        private void TryCreateAndRegister()
        {
            previousSettings = ServerSpecificSettingsSync.DefinedSettings;
            groupHeader = new SSGroupHeader(plugin.Config.SettingsHeader, reducedPadding: false, hint: null);
            keybindSetting = new SSKeybindSetting(
                KeybindSettingId,
                plugin.Config.TriggerKeyLabel,
                plugin.Config.DefaultTriggerKey,
                preventInteractionOnGui: true,
                allowSpectatorTrigger: true,
                hint: null,
                collectionId: CollectionId);

            ServerSpecificSettingsSync.DefinedSettings = new ServerSpecificSettingBase[]
            {
                groupHeader,
                keybindSetting,
            };
            ServerSpecificSettingsSync.SendToAll();

            valueReceivedHandler = OnServerSettingValueReceived;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += valueReceivedHandler;
        }

        private void OnServerSettingValueReceived(ReferenceHub hub, ServerSpecificSettingBase settingBase)
        {
            if (hub == null || settingBase == null || settingBase.SettingId != KeybindSettingId)
            {
                return;
            }

            Player player = Player.Get(hub);
            SSKeybindSetting setting = settingBase as SSKeybindSetting;
            if (player == null || setting == null)
            {
                return;
            }

            plugin.UpdateSelectedKey(player, setting.AssignedKeyCode);

            if (setting.SyncIsPressed)
            {
                plugin.HandleKeybindTriggered(player);
            }
        }

    }
}
