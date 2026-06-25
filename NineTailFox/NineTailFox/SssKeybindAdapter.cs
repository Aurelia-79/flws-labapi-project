using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UserSettings.ServerSpecific;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace NineTailFox
{
    internal sealed class SssKeybindAdapter
    {
        private const int Slot1SettingId = 8501;
        private const int Slot2SettingId = 8502;
        private const byte CollectionId = 251;

        private readonly NtfPlugin plugin;
        private ServerSpecificSettingBase[] previousSettings;
        private SSGroupHeader groupHeader;
        private SSKeybindSetting slot1Setting;
        private SSKeybindSetting slot2Setting;
        private Action<ReferenceHub, ServerSpecificSettingBase> valueReceivedHandler;
        private readonly HashSet<ushort> slot1Pressed = new HashSet<ushort>();
        private readonly HashSet<ushort> slot2Pressed = new HashSet<ushort>();

        public SssKeybindAdapter(NtfPlugin plugin)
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

            slot1Pressed.Clear();
            slot2Pressed.Clear();
            previousSettings = null;
            groupHeader = null;
            slot1Setting = null;
            slot2Setting = null;
        }

        private void TryCreateAndRegister()
        {
            previousSettings = ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>();

            groupHeader = new SSGroupHeader(plugin.Config.SettingsHeader, reducedPadding: false, hint: null);
            slot1Setting = new SSKeybindSetting(
                Slot1SettingId,
                "技能1 - 设施扫描（指挥官）",
                KeyCode.Z,
                preventInteractionOnGui: true,
                allowSpectatorTrigger: false,
                hint: null,
                collectionId: CollectionId);
            slot2Setting = new SSKeybindSetting(
                Slot2SettingId,
                "技能2 - 扫描未知/捆绑（指挥官/战斗专家）",
                KeyCode.X,
                preventInteractionOnGui: true,
                allowSpectatorTrigger: false,
                hint: null,
                collectionId: CollectionId);

            // Append mode: preserve existing settings from other plugins
            List<ServerSpecificSettingBase> settings = new List<ServerSpecificSettingBase>(previousSettings.Length + 3);
            settings.AddRange(previousSettings);
            settings.Add(groupHeader);
            settings.Add(slot1Setting);
            settings.Add(slot2Setting);

            ServerSpecificSettingsSync.DefinedSettings = settings.ToArray();
            ServerSpecificSettingsSync.SendToAll();

            valueReceivedHandler = OnServerSettingValueReceived;
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += valueReceivedHandler;
        }

        private void OnServerSettingValueReceived(ReferenceHub hub, ServerSpecificSettingBase settingBase)
        {
            if (hub == null || settingBase == null)
                return;

            SSKeybindSetting setting = settingBase as SSKeybindSetting;
            if (setting == null || setting.SettingId != Slot1SettingId && setting.SettingId != Slot2SettingId)
                return;

            ushort playerId = (ushort)hub.PlayerId;
            bool isSlot1 = setting.SettingId == Slot1SettingId;
            HashSet<ushort> tracker = isSlot1 ? slot1Pressed : slot2Pressed;

            if (setting.SyncIsPressed)
            {
                if (tracker.Contains(playerId))
                    return;
                tracker.Add(playerId);

                Player player = Player.Get(hub);
                if (player == null) return;

                if (isSlot1)
                    plugin.Controller?.HandleSkillSlot1(player);
                else
                    plugin.Controller?.HandleSkillSlot2(player);
            }
            else
            {
                tracker.Remove(playerId);
            }
        }
    }
}
