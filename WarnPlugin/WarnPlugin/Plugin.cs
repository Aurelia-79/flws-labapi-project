using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using PlayerRoles;
using UnityEngine;
using WarnPlugin.Controllers;
using WarnPlugin.Data;
using LabLogger = LabApi.Features.Console.Logger;

namespace WarnPlugin
{
    public sealed class WarnPluginMain : Plugin<WarnPluginConfig>
    {
        private readonly Dictionary<string, string> originalCustomInfos =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> lowCredPickupCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private PlayerDisciplineStore store;
        private GameObject controllerObject;
        private LowCredController controller;

        public static WarnPluginMain Instance { get; private set; }

        public override string Name
        {
            get { return "WarnPlugin"; }
        }

        public override string Description
        {
            get { return "为玩家添加警告记录和低信誉限制。"; }
        }

        public override string Author
        {
            get { return "OpenAI"; }
        }

        public override Version Version
        {
            get { return new Version(1, 0, 2); }
        }

        public override Version RequiredApiVersion
        {
            get { return new Version(LabApiProperties.CompiledVersion); }
        }

        public override LoadPriority Priority
        {
            get { return LoadPriority.Low; }
        }

        public override void Enable()
        {
            Instance = this;

            store = new PlayerDisciplineStore(Path.Combine(this.GetConfigDirectory().FullName, "player_records.json"));
            try
            {
                store.Load();
            }
            catch (Exception exception)
            {
                LabLogger.Error("WarnPlugin 数据加载失败，将以空数据启动：" + exception);
            }

            CreateController();
            RegisterEvents();
            RefreshAllOnlineState();

            LabLogger.Info("WarnPlugin 已启用。");
        }

        public override void Disable()
        {
            UnregisterEvents();
            RestoreAllCustomInfos();

            if (store != null)
            {
                store.Save();
            }

            DestroyController();
            Instance = null;

            LabLogger.Info("WarnPlugin 已禁用。");
        }

        public bool TryResolveTarget(string input, bool allowOfflineCreation, out string userId, out PlayerDisciplineRecord record, out string error)
        {
            userId = string.Empty;
            record = null;
            error = "未知错误。";

            if (string.IsNullOrWhiteSpace(input))
            {
                error = "目标不能为空。";
                return false;
            }

            Player onlinePlayer = ResolveOnlinePlayer(input);
            if (onlinePlayer != null)
            {
                userId = onlinePlayer.UserId;
                record = store.GetOrCreate(userId, onlinePlayer.Nickname);
                error = string.Empty;
                return true;
            }

            string normalizedUserId = PlayerDisciplineStore.NormalizeUserId(input);
            if (store.TryGet(normalizedUserId, out record))
            {
                userId = normalizedUserId;
                error = string.Empty;
                return true;
            }

            if (!allowOfflineCreation)
            {
                error = "玩家未找到。请使用在线玩家 ID/昵称或已有 userId。";
                return false;
            }

            if (normalizedUserId.IndexOf("@", StringComparison.Ordinal) < 0)
            {
                error = "离线创建需要完整的 userId，例如 7656119...@steam。";
                return false;
            }

            userId = normalizedUserId;
            record = store.GetOrCreate(userId, string.Empty);
            error = string.Empty;
            return true;
        }

        public string FormatRecordSummary(string userId, PlayerDisciplineRecord record)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("用户 ID：" + userId);

            if (!string.IsNullOrWhiteSpace(record.LastKnownNickname))
            {
                builder.AppendLine("上次昵称：" + record.LastKnownNickname);
            }

            builder.AppendLine("低信誉次数：" + record.LowCredCount.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("警告数量：" + record.Warnings.Count.ToString(CultureInfo.InvariantCulture));

            if (record.Warnings.Count == 0)
            {
                builder.Append("警告原因：无");
                return builder.ToString();
            }

            builder.AppendLine("警告原因：");
            for (int index = 0; index < record.Warnings.Count; index++)
            {
                WarningEntry warning = record.Warnings[index];
                builder.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "#{0} [{1}] {2}: {3}",
                    index + 1,
                    warning.IssuedAtUtc,
                    string.IsNullOrWhiteSpace(warning.IssuedBy) ? "SERVER" : warning.IssuedBy,
                    warning.Reason);
                if (index < record.Warnings.Count - 1)
                {
                    builder.AppendLine();
                }
            }

            return builder.ToString();
        }

        public string FormatOwnRecordSummary(Player player)
        {
            string userId = GetTrackedUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return "无法识别你的用户信息。";
            }

            PlayerDisciplineRecord record;
            if (store == null || !store.TryGet(userId, out record))
            {
                return "你当前没有任何警告记录，低信誉次数为 0。";
            }

            return FormatRecordSummary(userId, record);
        }

        public void AddWarning(string userId, string reason, string issuedBy)
        {
            Player onlinePlayer = Player.Get(userId);
            string nickname = onlinePlayer != null ? onlinePlayer.Nickname : string.Empty;
            store.AddWarning(userId, nickname, reason, issuedBy);
            SaveStore();

            if (onlinePlayer != null)
            {
                string issuerName = ResolveIssuerDisplayName(issuedBy);
                string safeReason = string.IsNullOrWhiteSpace(reason) ? "未提供" : reason.Trim();
                TextChatBridge.SendToPlayer(
                    onlinePlayer,
                    $"你收到了警告 by {issuerName} ，理由: {safeReason}");
            }
        }

        public int RemoveWarnings(string userId, int amount)
        {
            Player onlinePlayer = Player.Get(userId);
            int removed = store.RemoveWarnings(userId, onlinePlayer != null ? onlinePlayer.Nickname : string.Empty, amount);
            SaveStore();
            return removed;
        }

        public int AddLowCred(string userId, int amount)
        {
            Player onlinePlayer = Player.Get(userId);
            int remaining = store.AddLowCred(userId, onlinePlayer != null ? onlinePlayer.Nickname : string.Empty, amount);
            SaveStore();
            ApplyPostLowCredChange(onlinePlayer);
            NotifyLowCredChanged(onlinePlayer, remaining);
            return remaining;
        }

        public int SetLowCred(string userId, int amount)
        {
            Player onlinePlayer = Player.Get(userId);
            int remaining = store.SetLowCred(userId, onlinePlayer != null ? onlinePlayer.Nickname : string.Empty, amount);
            SaveStore();
            ApplyPostLowCredChange(onlinePlayer);
            NotifyLowCredChanged(onlinePlayer, remaining);
            return remaining;
        }

        public int RemoveLowCred(string userId, int amount)
        {
            Player onlinePlayer = Player.Get(userId);
            int remaining = store.RemoveLowCred(userId, onlinePlayer != null ? onlinePlayer.Nickname : string.Empty, amount);
            SaveStore();
            ApplyPostLowCredChange(onlinePlayer);
            return remaining;
        }

        public void EnforceOnlinePlayers()
        {
            foreach (Player player in Player.ReadyList)
            {
                EnforcePlayerState(player);
            }
        }

        private void RegisterEvents()
        {
            PlayerEvents.Joined += OnPlayerJoined;
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.ChangingRole += OnPlayerChangingRole;
            PlayerEvents.ReceivingLoadout += OnPlayerReceivingLoadout;
            PlayerEvents.ReceivedLoadout += OnPlayerReceivedLoadout;
            PlayerEvents.PickingUpItem += OnPlayerPickingUpItem;
            PlayerEvents.PickedUpItem += OnPlayerPickedUpItem;
            PlayerEvents.DroppingItem += OnPlayerDroppingItem;
            PlayerEvents.Escaped += OnPlayerEscaped;

            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            ServerEvents.Shutdown += OnShutdown;
            ServerEvents.WaveRespawning += OnWaveRespawning;
        }

        private void UnregisterEvents()
        {
            PlayerEvents.Joined -= OnPlayerJoined;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.ChangingRole -= OnPlayerChangingRole;
            PlayerEvents.ReceivingLoadout -= OnPlayerReceivingLoadout;
            PlayerEvents.ReceivedLoadout -= OnPlayerReceivedLoadout;
            PlayerEvents.PickingUpItem -= OnPlayerPickingUpItem;
            PlayerEvents.PickedUpItem -= OnPlayerPickedUpItem;
            PlayerEvents.DroppingItem -= OnPlayerDroppingItem;
            PlayerEvents.Escaped -= OnPlayerEscaped;

            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            ServerEvents.Shutdown -= OnShutdown;
            ServerEvents.WaveRespawning -= OnWaveRespawning;
        }

        private void CreateController()
        {
            controllerObject = new GameObject("WarnPluginController");
            controllerObject.hideFlags = HideFlags.HideAndDontSave;
            controller = controllerObject.AddComponent<LowCredController>();
            controller.Initialize(this);
        }

        private void DestroyController()
        {
            controller = null;

            if (controllerObject != null)
            {
                UnityEngine.Object.Destroy(controllerObject);
                controllerObject = null;
            }
        }

        private void RefreshAllOnlineState()
        {
            foreach (Player player in Player.ReadyList)
            {
                if (player == null)
                {
                    continue;
                }

                string userId = GetTrackedUserId(player);
                if (!string.IsNullOrEmpty(userId))
                {
                    store.UpdateNickname(userId, player.Nickname);
                }

                RefreshVisibleIdentity(player);
                EnforcePlayerState(player);
            }

            SaveStore();
        }

        private void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            string userId = GetTrackedUserId(ev.Player);
            if (!string.IsNullOrEmpty(userId))
            {
                store.UpdateNickname(userId, ev.Player.Nickname);
            }

            RefreshVisibleIdentity(ev.Player);
            SaveStore();
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            string userId = GetTrackedUserId(ev.Player);
            if (!string.IsNullOrEmpty(userId))
            {
                originalCustomInfos.Remove(userId);
                lowCredPickupCounts.Remove(userId);
                store.UpdateNickname(userId, ev.Player.Nickname);
            }

            SaveStore();
        }

        private void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev.Player == null || !HasLowCred(GetTrackedUserId(ev.Player)))
            {
                return;
            }

            if (ev.Player.IsOverwatchEnabled)
            {
                return;
            }

            if (ev.ChangeReason == RoleChangeReason.RemoteAdmin || ev.ChangeReason == RoleChangeReason.Escaped)
            {
                return;
            }

            if (ev.NewRole == RoleTypeId.ClassD || ev.NewRole == RoleTypeId.Spectator)
            {
                return;
            }

            ev.NewRole = RoleTypeId.ClassD;
            ev.SpawnFlags = RoleSpawnFlags.All;
        }

        private void OnPlayerReceivingLoadout(PlayerReceivingLoadoutEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || !ShouldApplyLowCredDClassRules(player))
            {
                return;
            }

            int currentCoinCount = 0;
            foreach (ItemType itemType in ev.Items)
            {
                if (itemType == ItemType.Coin)
                {
                    currentCoinCount++;
                }
            }

            int targetCoinCount = Math.Max(0, Config.LowCredDClassCoinCount);
            for (int index = currentCoinCount; index < targetCoinCount; index++)
            {
                ev.AddItem(ItemType.Coin);
            }
        }

        private void OnPlayerReceivedLoadout(PlayerReceivedLoadoutEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || !ShouldApplyLowCredDClassRules(player))
            {
                return;
            }

            ResetLowCredPickupCount(player);
            ApplyLowCredDClassStats(player);
        }

        private void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || !ShouldApplyLowCredDClassRules(player))
            {
                return;
            }

            if (GetLowCredPickupCount(player) < GetLowCredPickupLimit())
            {
                return;
            }

            ev.IsAllowed = false;
            SendStatus(player, "\u4f4e\u4fe1\u8a89D\u7ea7\u4eba\u5458\u6700\u591a\u53ea\u80fd\u62fe\u53d6" + GetLowCredPickupLimit().ToString(CultureInfo.InvariantCulture) + "\u4e2a\u7269\u54c1\u3002");
        }

        private void OnPlayerPickedUpItem(PlayerPickedUpItemEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || !ShouldApplyLowCredDClassRules(player))
            {
                return;
            }

            string userId = GetTrackedUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            int currentCount = GetLowCredPickupCount(player);
            lowCredPickupCounts[userId] = Math.Min(currentCount + 1, GetLowCredPickupLimit());
        }

        private void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            if (ev.Player == null || ev.Item == null)
            {
                return;
            }

            if (!ShouldApplyLowCredDClassRules(ev.Player))
            {
                return;
            }

            if (ev.Item.Type == ItemType.Coin)
            {
                ev.IsAllowed = false;
                SendStatus(ev.Player, "低信誉D级人员不能丢弃硬币。");
            }
        }

        private void OnPlayerEscaped(PlayerEscapedEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            string userId = GetTrackedUserId(ev.Player);
            if (!HasLowCred(userId))
            {
                return;
            }

            int remaining = store.ReduceLowCredOnEscape(userId, ev.Player.Nickname);
            SaveStore();
            RefreshVisibleIdentity(ev.Player);

            if (remaining > 0)
            {
                SendStatus(ev.Player, "撤离成功，低信誉次数剩余 " + remaining.ToString(CultureInfo.InvariantCulture) + "。");

                if (Config.SpectateOnEscapeUntilCleared)
                {
                    ev.Player.SetRole(RoleTypeId.Spectator, RoleChangeReason.Escaped, RoleSpawnFlags.All);
                }

                return;
            }

            SendStatus(ev.Player, "撤离成功，你已解除低信誉状态。");
            ReleasePlayerFromLowCredRules(ev.Player);
        }

        private void OnWaitingForPlayers()
        {
            RefreshAllOnlineState();
        }

        private void OnRoundStarted()
        {
            RefreshAllOnlineState();
        }

        private void OnRoundRestarted()
        {
            RefreshAllOnlineState();
        }

        private void OnShutdown()
        {
            SaveStore();
        }

        private void OnWaveRespawning(WaveRespawningEventArgs ev)
        {
            if (ev.Roles == null || ev.Roles.Count == 0)
            {
                return;
            }

            List<Player> blockedPlayers = new List<Player>();
            foreach (Player player in ev.SpawningPlayers)
            {
                if (player != null && HasLowCred(GetTrackedUserId(player)))
                {
                    blockedPlayers.Add(player);
                }
            }

            foreach (Player player in blockedPlayers)
            {
                ev.Roles.Remove(player);
                SendStatus(player, "低信誉人员无法参与任何支援刷新。");
            }
        }

        private void ApplyPostLowCredChange(Player player)
        {
            if (player == null)
            {
                return;
            }

            RefreshVisibleIdentity(player);

            if (!HasLowCred(GetTrackedUserId(player)))
            {
                ReleasePlayerFromLowCredRules(player);
                return;
            }

            if (!player.IsOverwatchEnabled && player.Role != RoleTypeId.ClassD && player.Role != RoleTypeId.Spectator)
            {
                player.SetRole(RoleTypeId.ClassD, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
                return;
            }

            EnforcePlayerState(player);
        }

        private void EnforcePlayerState(Player player)
        {
            if (player == null)
            {
                return;
            }

            if (HasLowCred(GetTrackedUserId(player)))
            {
                RefreshVisibleIdentity(player);

                if (ShouldApplyLowCredDClassRules(player))
                {
                    ClampLowCredDClassStats(player);
                }

                return;
            }

            ReleasePlayerFromLowCredRules(player);
        }

        private int GetLowCredPickupLimit()
        {
            return Math.Max(0, Config.LowCredDClassPickupLimit);
        }

        private int GetLowCredPickupCount(Player player)
        {
            string userId = GetTrackedUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return 0;
            }

            int count;
            return lowCredPickupCounts.TryGetValue(userId, out count) ? count : 0;
        }

        private void ResetLowCredPickupCount(Player player)
        {
            string userId = GetTrackedUserId(player);
            if (!string.IsNullOrEmpty(userId))
            {
                lowCredPickupCounts[userId] = 0;
            }
        }

        private void ApplyLowCredDClassStats(Player player)
        {
            float maxHealth = Math.Max(1f, Config.LowCredDClassMaxHealth);
            player.MaxHealth = maxHealth;
            player.Health = maxHealth;
            player.StaminaRemaining = Mathf.Min(player.StaminaRemaining, Mathf.Clamp01(Config.LowCredDClassStaminaCap));
        }

        private void ClampLowCredDClassStats(Player player)
        {
            float maxHealth = Math.Max(1f, Config.LowCredDClassMaxHealth);
            if (player.MaxHealth != maxHealth)
            {
                player.MaxHealth = maxHealth;
            }

            if (player.Health > maxHealth)
            {
                player.Health = maxHealth;
            }

            float staminaCap = Mathf.Clamp01(Config.LowCredDClassStaminaCap);
            if (player.StaminaRemaining > staminaCap)
            {
                player.StaminaRemaining = staminaCap;
            }
        }

        private void ReleasePlayerFromLowCredRules(Player player)
        {
            RestoreCustomInfo(player);

            string userId = GetTrackedUserId(player);
            if (!string.IsNullOrEmpty(userId))
            {
                lowCredPickupCounts.Remove(userId);
            }

            if (player != null && player.Role == RoleTypeId.ClassD && player.MaxHealth < 100f)
            {
                player.MaxHealth = 100f;
            }
        }

        private bool HasLowCred(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return false;
            }

            PlayerDisciplineRecord record;
            return store != null && store.TryGet(userId, out record) && record.LowCredCount > 0;
        }

        private bool ShouldApplyLowCredDClassRules(Player player)
        {
            return player != null && HasLowCred(GetTrackedUserId(player)) && player.Role == RoleTypeId.ClassD;
        }

        private void RefreshVisibleIdentity(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = GetTrackedUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            PlayerDisciplineRecord record;
            if (!store.TryGet(userId, out record) || record.LowCredCount <= 0)
            {
                RestoreCustomInfo(player);
                return;
            }

            string originalInfo;
            if (!originalCustomInfos.TryGetValue(userId, out originalInfo))
            {
                originalCustomInfos[userId] = player.CustomInfo ?? string.Empty;
            }

            string desiredInfo = string.Format(
                CultureInfo.InvariantCulture,
                Config.LowCredCustomInfoFormat ?? "低信誉人员 [{0}]",
                record.LowCredCount);

            if (!string.Equals(player.CustomInfo, desiredInfo, StringComparison.Ordinal))
            {
                player.CustomInfo = desiredInfo;
            }
        }

        private void RestoreCustomInfo(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = GetTrackedUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            string originalInfo;
            if (!originalCustomInfos.TryGetValue(userId, out originalInfo))
            {
                return;
            }

            player.CustomInfo = originalInfo;
            originalCustomInfos.Remove(userId);
        }

        private void RestoreAllCustomInfos()
        {
            foreach (Player player in Player.ReadyList)
            {
                RestoreCustomInfo(player);
            }

            originalCustomInfos.Clear();
        }

        private Player ResolveOnlinePlayer(string input)
        {
            int playerId;
            if (int.TryParse(input, out playerId))
            {
                Player byId = Player.Get(playerId);
                if (byId != null)
                {
                    return byId;
                }
            }

            Player byUserId = Player.Get(input);
            if (byUserId != null)
            {
                return byUserId;
            }

            Player byNickname = Player.GetByNickname(input, false);
            if (byNickname != null)
            {
                return byNickname;
            }

            return Player.GetByDisplayName(input, false);
        }

        private void SaveStore()
        {
            if (store == null)
            {
                return;
            }

            try
            {
                store.Save();
            }
            catch (Exception exception)
            {
                LabLogger.Error("WarnPlugin 数据保存失败：" + exception);
            }
        }

        private void SendStatus(Player player, string message)
        {
            if (player == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            player.SendBroadcast(message, Config.StatusBroadcastDurationSeconds, shouldClearPrevious: false);
        }

        private static string GetTrackedUserId(Player player)
        {
            return player == null ? string.Empty : PlayerDisciplineStore.NormalizeUserId(player.UserId);
        }

        private static string ResolveIssuerDisplayName(string issuedBy)
        {
            if (string.IsNullOrWhiteSpace(issuedBy) || string.Equals(issuedBy, "SERVER", StringComparison.OrdinalIgnoreCase))
            {
                return "SERVER";
            }

            Player issuer = Player.Get(issuedBy);
            return issuer != null && !string.IsNullOrWhiteSpace(issuer.Nickname)
                ? issuer.Nickname
                : issuedBy;
        }

        private static void NotifyLowCredChanged(Player player, int remaining)
        {
            if (player == null || remaining <= 0)
            {
                return;
            }

            TextChatBridge.SendToPlayer(
                player,
                $"你收到了{remaining}个低信誉处罚，你需要逃离设施来撤销处罚");
        }
    }
}
