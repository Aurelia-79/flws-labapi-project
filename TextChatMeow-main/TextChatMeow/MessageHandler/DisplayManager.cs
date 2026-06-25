using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using MEC;
using TextChatMeow.Enum;
using TextChatMeow.Model;
using TextChatMeow.Ui;

namespace TextChatMeow.MessageHandler
{
    internal sealed class DisplayManager
    {
        private static readonly List<DisplayManager> Managers = new List<DisplayManager>();
        private static CoroutineHandle autoUpdateCoroutine;
        private static bool missingHsmLogged;

        private readonly Player player;
        private object textChatTip;
        private readonly List<object> messageSlots;
        private readonly DateTime timeCreated = DateTime.UtcNow;
        private readonly TimeSpan tipTimeToDisplay;
        private bool uiMounted;
        private float appliedXCoordinate;
        private float appliedYCoordinate;

        private DisplayManager(Player player)
        {
            this.player = player;

            Config config = ResolveConfig();
            tipTimeToDisplay = TimeSpan.FromSeconds(Math.Max(0, config.TipDisappearTime));
            textChatTip = null;
            messageSlots = new List<object>();

            Managers.Add(this);
            DebugLogger.Info("DisplayManager created for " + DescribePlayer(player) + ". Managers=" + Managers.Count + ".");
            TryEnsureUiInitialized();

            if (!autoUpdateCoroutine.IsRunning)
            {
                autoUpdateCoroutine = Timing.RunCoroutine(AutoUpdateMethod());
                DebugLogger.Info("DisplayManager auto-update coroutine started.");
            }
        }

        public static void CreateMessageManager(Player player)
        {
            if (player == null)
            {
                return;
            }

            if (Managers.Any(manager => manager.player == player))
            {
                DebugLogger.Info("DisplayManager already exists for " + DescribePlayer(player) + ". Retrying UI initialization.");
                Managers.First(manager => manager.player == player).TryEnsureUiInitialized();
                return;
            }

            _ = new DisplayManager(player);
        }

        public static void RemoveMessageManager(Player player)
        {
            if (player == null)
            {
                return;
            }

            List<DisplayManager> removed = Managers
                .Where(manager => manager.player == player)
                .ToList();

            foreach (DisplayManager manager in removed)
            {
                manager.Dispose();
                Managers.Remove(manager);
                ChatDisplaySettingsStore.Remove(player);
                DebugLogger.Info("DisplayManager removed for " + DescribePlayer(player) + ". Managers=" + Managers.Count + ".");
            }
        }

        public static void ClearAll()
        {
            foreach (DisplayManager manager in Managers.ToArray())
            {
                manager.Dispose();
            }

            DebugLogger.Info("Clearing all DisplayManagers. Count=" + Managers.Count + ".");
            Managers.Clear();
            ChatDisplaySettingsStore.Clear();

            if (autoUpdateCoroutine.IsRunning)
            {
                Timing.KillCoroutines(autoUpdateCoroutine);
                DebugLogger.Info("DisplayManager auto-update coroutine killed.");
            }

            autoUpdateCoroutine = default;
        }

        public void UpdateMessage()
        {
            if (player == null)
            {
                return;
            }

            try
            {
                if (!TryEnsureUiInitialized())
                {
                    return;
                }

                Config config = ResolveConfig();
                ChatDisplaySettings displaySettings = ChatDisplaySettingsStore.Get(player, config);
                if (!displaySettings.Visible)
                {
                    HideAllHints();
                    HsmBridge.ForceUpdate(player);
                    DebugLogger.Verbose("Chat UI hidden by SSS for " + DescribePlayer(player) + ".");
                    return;
                }

                ApplyDisplaySettings(config, displaySettings);
                IReadOnlyList<AbstractChatMessage> visibleMessages = MessagesList.GetVisibleMessages(
                    player,
                    Math.Max(1, config.VisibleMessageSlots));
                DebugLogger.Verbose("Updating UI for " + DescribePlayer(player) + ". VisibleMessages=" + visibleMessages.Count + ", Slots=" + messageSlots.Count + ".");

                foreach (object slot in messageSlots)
                {
                    HsmBridge.SetHintHidden(slot, true);
                    HsmBridge.SetHintText(slot, string.Empty);
                }

                for (int i = 0; i < messageSlots.Count && i < visibleMessages.Count; i++)
                {
                    AbstractChatMessage message = visibleMessages[i];
                    if (message == null)
                    {
                        continue;
                    }

                    int countDown = Math.Max(
                        0,
                        config.MessagesDisappearTime - (int)(DateTime.UtcNow - message.TimeSent).TotalSeconds);

                    HsmBridge.SetHintText(messageSlots[i], BuildDisplayText(message, countDown, config));
                    HsmBridge.SetHintHidden(messageSlots[i], false);
                    DebugLogger.Verbose("Rendered slot " + i + " for " + DescribePlayer(player) + ". Type=" + message.Type + ", Sender=" + message.SenderNickname + ", Countdown=" + countDown + ".");
                }

                bool hasVisibleMessages = messageSlots
                    .Take(visibleMessages.Count)
                    .Any();
                bool showTip = !config.TipDisappears ||
                               hasVisibleMessages ||
                               timeCreated + tipTimeToDisplay >= DateTime.UtcNow;

                HsmBridge.SetHintHidden(textChatTip, !showTip || string.IsNullOrWhiteSpace(config.ChatTip));
                DebugLogger.Verbose("Tip visibility updated for " + DescribePlayer(player) + ". ShowTip=" + showTip + ", TipEmpty=" + string.IsNullOrWhiteSpace(config.ChatTip) + ".");
                HsmBridge.ForceUpdate(player);
                DebugLogger.Verbose("Forced HSM update after UI refresh for " + DescribePlayer(player) + ".");
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }

        public bool TryEnsureUiInitialized()
        {
            if (player == null)
            {
                DebugLogger.Info("TryEnsureUiInitialized failed because player is null.");
                return false;
            }

            if (!HsmBridge.IsAvailable)
            {
                if (!missingHsmLogged)
                {
                    missingHsmLogged = true;
                    Logger.Warn("TextChatMeow is running without HintServiceMeow. Chat UI is disabled, but chat message logic remains active.");
                }

                DebugLogger.Info("TryEnsureUiInitialized failed for " + DescribePlayer(player) + " because HSM bridge is unavailable.");
                return false;
            }

            if (textChatTip == null || messageSlots.Count == 0)
            {
                Config config = ResolveConfig();
                ChatDisplaySettings displaySettings = ChatDisplaySettingsStore.Get(player, config);
                DebugLogger.Info("Creating HSM hint objects for " + DescribePlayer(player) + ". Slots=" + Math.Max(1, config.VisibleMessageSlots) + ".");
                object createdTip = HsmBridge.CreateHint();
                List<object> createdSlots = BuildMessageSlots(config, displaySettings);

                if (createdTip == null || createdSlots.Count == 0)
                {
                    DebugLogger.Info("Failed to create HSM hint objects for " + DescribePlayer(player) + ". TipNull=" + (createdTip == null) + ", Slots=" + createdSlots.Count + ".");
                    return false;
                }

                HsmBridge.ConfigureHint(createdTip, config.ChatTip ?? string.Empty, config, displaySettings.XCoordinate, CalculateLineY(config, displaySettings, 0));

                ReplaceUi(createdTip, createdSlots);
                appliedXCoordinate = displaySettings.XCoordinate;
                appliedYCoordinate = displaySettings.YCoordinate;
            }

            if (!uiMounted)
            {
                TryMountUi();
            }

            DebugLogger.Info("TryEnsureUiInitialized completed for " + DescribePlayer(player) + ". Mounted=" + uiMounted + ", Slots=" + messageSlots.Count + ".");
            return uiMounted;
        }

        private static IEnumerator<float> AutoUpdateMethod()
        {
            while (true)
            {
                try
                {
                    foreach (DisplayManager manager in Managers.ToArray())
                    {
                        manager.TryEnsureUiInitialized();
                        manager.UpdateMessage();
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex);
                }

                yield return Timing.WaitForSeconds(0.5f);
            }
        }

        private string BuildDisplayText(AbstractChatMessage message, int countDown, Config config)
        {
            if (message.Type == ChatMessageType.SystemsChat)
            {
                string prefix = string.IsNullOrWhiteSpace(config.SystemMessagePrefix)
                    ? "<color=#0BFF15>[SERVER]</color>"
                    : config.SystemMessagePrefix;
                return string.Concat(prefix, " ", message.Text ?? string.Empty);
            }

            Translation translation = Plugin.Instance != null ? Plugin.Instance.Translation : new Translation();
            string channelColor = translation.ChannelsColor.TryGetValue(message.Type, out UnityEngine.Color color)
                ? ColorTools.ToHex(color)
                : ColorTools.ToHex(UnityEngine.Color.white);
            string channelName = translation.ChannelsName.TryGetValue(message.Type, out string translatedChannelName)
                ? translatedChannelName
                : message.Type.ToString();
            string roleName = translation.RoleName.TryGetValue(message.SenderRoleType, out string translatedRoleName)
                ? translatedRoleName
                : message.SenderRoleType.ToString();
            string senderName = string.IsNullOrWhiteSpace(message.SenderNickname) ? "Unknown" : message.SenderNickname;

            return (config.ChatMessageTemplate ?? "{Message}")
                .Replace("{PlayerName}", senderName)
                .Replace("{CountDown}", countDown.ToString())
                .Replace("{ChannelColor}", channelColor)
                .Replace("{ChannelName}", channelName)
                .Replace("{RoleColor}", ColorTools.ToHex(message.SenderRoleColor))
                .Replace("{RoleName}", roleName)
                .Replace("{Message}", message.Text ?? string.Empty);
        }

        public static void RefreshPlayerLayout(Player player)
        {
            if (player == null)
            {
                return;
            }

            DisplayManager manager = Managers.FirstOrDefault(item => item.player == player);
            if (manager == null)
            {
                CreateMessageManager(player);
                return;
            }

            manager.ApplyDisplaySettings(ResolveConfig(), ChatDisplaySettingsStore.Get(player, ResolveConfig()), force: true);
            manager.UpdateMessage();
        }

        private static List<object> BuildMessageSlots(Config config, ChatDisplaySettings displaySettings)
        {
            int slotCount = Math.Max(1, config.VisibleMessageSlots);
            List<object> slots = new List<object>(slotCount);

            for (int index = 0; index < slotCount; index++)
            {
                object hint = HsmBridge.CreateHint();
                float yCoordinate = CalculateLineY(config, displaySettings, index + 1);
                HsmBridge.ConfigureHint(
                    hint,
                    string.Empty,
                    config,
                    displaySettings.XCoordinate,
                    yCoordinate);
                slots.Add(hint);
                DebugLogger.Info("Built message slot " + index + ". HintNull=" + (hint == null) + ", Y=" + yCoordinate + ".");
            }

            return slots;
        }

        private static float CalculateLineY(Config config, ChatDisplaySettings displaySettings, int lineIndex)
        {
            int totalLines = Math.Max(1, config.VisibleMessageSlots) + 1;
            float lineSpacing = Math.Max(1f, config.MessageLineSpacing);
            float firstLineY = displaySettings.YCoordinate - ((totalLines - 1) * lineSpacing / 2f);
            return firstLineY + (lineIndex * lineSpacing);
        }

        private void ApplyDisplaySettings(Config config, ChatDisplaySettings displaySettings, bool force = false)
        {
            if (config == null || displaySettings == null || textChatTip == null || messageSlots.Count == 0)
            {
                return;
            }

            if (!force &&
                Math.Abs(appliedXCoordinate - displaySettings.XCoordinate) < 0.01f &&
                Math.Abs(appliedYCoordinate - displaySettings.YCoordinate) < 0.01f)
            {
                return;
            }

            HsmBridge.ConfigureHint(textChatTip, config.ChatTip ?? string.Empty, config, displaySettings.XCoordinate, CalculateLineY(config, displaySettings, 0));
            for (int index = 0; index < messageSlots.Count; index++)
            {
                HsmBridge.ConfigureHint(messageSlots[index], string.Empty, config, displaySettings.XCoordinate, CalculateLineY(config, displaySettings, index + 1));
            }

            appliedXCoordinate = displaySettings.XCoordinate;
            appliedYCoordinate = displaySettings.YCoordinate;
            HsmBridge.ForceUpdate(player);
            DebugLogger.Info("Applied chat display settings for " + DescribePlayer(player) + ". Visible=" + displaySettings.Visible + ", X=" + displaySettings.XCoordinate + ", Y=" + displaySettings.YCoordinate + ".");
        }

        private void HideAllHints()
        {
            HsmBridge.SetHintHidden(textChatTip, true);
            foreach (object slot in messageSlots)
            {
                HsmBridge.SetHintHidden(slot, true);
            }
        }

        private static Config ResolveConfig()
        {
            return Plugin.Instance != null ? Plugin.Instance.Config : new Config();
        }

        private void Dispose()
        {
            if (player == null)
            {
                return;
            }

            try
            {
                HsmBridge.RemoveHint(player, textChatTip);
                HsmBridge.RemoveHints(player, messageSlots);
                DebugLogger.Info("Disposed HSM UI for " + DescribePlayer(player) + ". Slots=" + messageSlots.Count + ".");
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }

        private void TryMountUi()
        {
            if (player == null || textChatTip == null || messageSlots == null || uiMounted)
            {
                return;
            }

            try
            {
                DebugLogger.Info("Mounting HSM UI for " + DescribePlayer(player) + ". TipNull=" + (textChatTip == null) + ", Slots=" + messageSlots.Count + ".");
                HsmBridge.AddHint(player, textChatTip);
                HsmBridge.AddHints(player, messageSlots);
                uiMounted = true;
                DebugLogger.Info("Mounted HSM UI for " + DescribePlayer(player) + ".");
            }
            catch (Exception ex)
            {
                Logger.Warn("TextChatMeow failed to mount HSM chat UI for player " + player.PlayerId + ": " + ex.Message);
            }
        }

        private void ReplaceUi(object createdTip, List<object> createdSlots)
        {
            if (createdTip == null || createdSlots == null)
            {
                return;
            }

            if (uiMounted)
            {
                try
                {
                    HsmBridge.RemoveHint(player, textChatTip);
                    HsmBridge.RemoveHints(player, messageSlots);
                }
                catch (Exception ex)
                {
                    Logger.Warn("TextChatMeow failed to replace HSM chat UI for player " + player.PlayerId + ": " + ex.Message);
                }

                uiMounted = false;
            }

            textChatTip = createdTip;
            messageSlots.Clear();
            messageSlots.AddRange(createdSlots);
            DebugLogger.Info("Replaced HSM UI objects for " + DescribePlayer(player) + ". Slots=" + messageSlots.Count + ".");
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
