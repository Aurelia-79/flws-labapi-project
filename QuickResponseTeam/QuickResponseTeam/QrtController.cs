using System;
using System.Collections.Generic;
using System.Linq;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using UnityEngine;

namespace QuickResponseTeam
{
    public sealed class QrtController : MonoBehaviour
    {
        private readonly HsmHintService hints = new HsmHintService();
        private readonly AudioService audio = new AudioService();
        private readonly Dictionary<string, QrtLoadout> qrtPlayers = new Dictionary<string, QrtLoadout>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> directorUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<ushort> directorCallRadioSerials = new HashSet<ushort>();

        private QrtPlugin plugin;
        private int qrtCallCount;
        private float nextDirectorReminderAt;
        private Coroutine cassieDisplayCoroutine;

        private QrtConfig Config { get { return plugin != null && plugin.Config != null ? plugin.Config : new QrtConfig(); } }

        public void Initialize(QrtPlugin owner)
        {
            plugin = owner;
        }

        public void ResetRoundState()
        {
            qrtPlayers.Clear();
            directorUserIds.Clear();
            directorCallRadioSerials.Clear();
            qrtCallCount = 0;
            nextDirectorReminderAt = 0f;
            cassieDisplayCoroutine = null;
            audio.Stop(Config);
            StopAllCoroutines();
        }

        public bool TryForceRole(string rank, Player target, out string response)
        {
            QrtLoadout loadout;
            if (!TryGetLoadout(rank, out loadout))
            {
                response = "Invalid QRT rank. Use soldier|medic|commander|gunner.";
                return false;
            }

            if (target == null)
            {
                response = "Target player is invalid.";
                return false;
            }

            SpawnQrt(target, loadout, GetQrtSpawnPosition(target.Position, qrtPlayers.Count));
            audio.PlayEntry(plugin);
            ShowCassieDisplay();
            Broadcast("QRT已进入设施。");
            response = "Spawned " + target.Nickname + " as " + loadout.DisplayName + ".";
            return true;
        }

        public bool TryForceDirector(Player target, out string response)
        {
            if (target == null)
            {
                response = "Target player is invalid.";
                return false;
            }

            SpawnDirector(target);
            response = "Assigned " + target.Nickname + " as facility director.";
            return true;
        }

        public bool TryCallQrt(Player caller, out string response)
        {
            int spawned = SpawnDefaultQrtWave();
            if (spawned <= 0)
            {
                response = "QRT call failed: no spectator/dead players are available.";
                return false;
            }

            qrtCallCount++;
            Broadcast(Config.DirectorQrtCalledText);
            ShowCassieDisplay();
            response = "QRT called. Spawned " + spawned + " member(s). Call count this round: " + qrtCallCount + ".";
            return true;
        }

        public bool IsDirector(Player player)
        {
            return player != null && directorUserIds.Contains(NormalizeUserId(player));
        }

        public string GetStatus()
        {
            return string.Format("directors={0}, qrt_members={1}, qrt_call_count={2}", directorUserIds.Count, qrtPlayers.Count, qrtCallCount);
        }

        public void HandlePlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev != null && ev.Player != null)
            {
                ClearPlayer(ev.Player);
            }
        }

        public void HandlePlayerDeath(PlayerDeathEventArgs ev)
        {
            if (ev != null && ev.Player != null)
            {
                ClearPlayer(ev.Player);
            }
        }

        public void HandlePlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev != null && ev.Player != null && (ev.NewRole == RoleTypeId.Spectator || ev.NewRole == RoleTypeId.None))
            {
                ClearPlayer(ev.Player);
            }
        }

        public void HandleDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Item == null || ev.Item.Type != ItemType.Radio)
            {
                return;
            }

            if (!IsDirector(ev.Player) || !directorCallRadioSerials.Contains(ev.Item.Serial))
            {
                return;
            }

            ev.IsAllowed = false;
            string response;
            TryCallQrt(ev.Player, out response);
            hints.Show(ev.Player, response, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
        }

        private void Update()
        {
            if (plugin == null || qrtCallCount > 0 || directorUserIds.Count == 0 || Time.unscaledTime < nextDirectorReminderAt)
            {
                return;
            }

            nextDirectorReminderAt = Time.unscaledTime + Math.Max(1f, Config.DirectorReminderIntervalSeconds);
            foreach (string userId in directorUserIds.ToList())
            {
                Player player = FindPlayerByUserId(userId);
                if (player != null)
                {
                    hints.Show(player, Config.DirectorMustCallQrtText, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
                    TextChatBridge.SendToPlayer(player, Config.DirectorMustCallQrtText);
                }
            }
        }

        private int SpawnDefaultQrtWave()
        {
            List<Player> candidates = Player.ReadyList
                .Where(player => player != null && (!player.IsAlive || player.Role == RoleTypeId.Spectator))
                .Concat(Player.DummyList.Where(p => p != null))
                .Distinct()
                .ToList();

            QrtLoadout[] loadouts = { Config.Commander, Config.Gunner, Config.Medic, Config.Soldier, Config.Soldier };
            int count = Math.Min(candidates.Count, loadouts.Length);
            for (int i = 0; i < count; i++)
            {
                SpawnQrt(candidates[i], loadouts[i], GetQrtSpawnPosition(candidates[i].Position, i));
            }

            if (count > 0)
            {
                audio.PlayEntry(plugin);
            }

            return count;
        }

        private void SpawnDirector(Player player)
        {
            string userId = NormalizeUserId(player);
            directorUserIds.Add(userId);
            Vector3 position = player.Position;
            player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            StartCoroutine(FinalizeDirector(player.ReferenceHub, position));
        }

        private System.Collections.IEnumerator FinalizeDirector(ReferenceHub hub, Vector3 position)
        {
            yield return null;
            yield return null;

            Player player = Player.Get(hub);
            if (player == null)
            {
                yield break;
            }

            player.Position = position;
            player.CustomInfo = Config.DirectorCustomInfo;
            player.ClearInventory(true, true);
            player.MaxHealth = 110f;
            player.Health = 110f;
            player.AddItem(ItemType.GunCOM18);
            GiveDirectorKeycard(player);
            Item radio = player.AddItem(ItemType.Radio);
            if (radio != null)
            {
                directorCallRadioSerials.Add(radio.Serial);
            }

            hints.Show(player, Config.DirectorHintText, Config.RoleHintDurationSeconds, Config.RoleHintFontSize, Config.RoleHintYCoordinate);
            TextChatBridge.SendToPlayer(player, Config.DirectorHintText);
        }

        private void GiveDirectorKeycard(Player player)
        {
            if (player == null)
            {
                return;
            }

            if (!Config.DirectorCustomKeycardEnabled)
            {
                player.AddItem(ItemType.KeycardFacilityManager);
                return;
            }

            Color keycardColor;
            Color permissionColor;
            Color labelColor;
            if (!ColorUtility.TryParseHtmlString(Config.DirectorKeycardPrimaryColor, out keycardColor))
            {
                keycardColor = Color.black;
            }

            if (!ColorUtility.TryParseHtmlString(Config.DirectorKeycardPermissionColor, out permissionColor))
            {
                permissionColor = new Color32(0xfa, 0xeb, 0xd7, 0xff);
            }

            if (!ColorUtility.TryParseHtmlString(Config.DirectorKeycardLabelColor, out labelColor))
            {
                labelColor = new Color32(0xfa, 0xeb, 0xd7, 0xff);
            }

            KeycardLevels levels = new KeycardLevels(
                Math.Max(0, Config.DirectorKeycardContainmentLevel),
                Math.Max(0, Config.DirectorKeycardArmoryLevel),
                Math.Max(0, Config.DirectorKeycardAdminLevel),
                false);

            LabApi.Features.Wrappers.KeycardItem keycard = LabApi.Features.Wrappers.KeycardItem.CreateCustomKeycardSite02(
                player,
                Config.DirectorKeycardItemName,
                Config.DirectorKeycardHolderName,
                Config.DirectorKeycardLabel,
                levels,
                keycardColor,
                permissionColor,
                labelColor,
                Config.DirectorKeycardWearLevel);

            if (keycard == null)
            {
                player.AddItem(ItemType.KeycardFacilityManager);
            }
        }

        private void SpawnQrt(Player player, QrtLoadout loadout, Vector3 spawnPosition)
        {
            string userId = NormalizeUserId(player);
            qrtPlayers[userId] = loadout;
            player.SetRole(loadout.Role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            StartCoroutine(FinalizeQrtSpawn(player.ReferenceHub, spawnPosition, loadout));
        }

        private System.Collections.IEnumerator FinalizeQrtSpawn(ReferenceHub hub, Vector3 position, QrtLoadout loadout)
        {
            yield return null;
            yield return null;

            Player player = Player.Get(hub);
            if (player == null)
            {
                yield break;
            }

            player.Position = position;
            player.CustomInfo = loadout.DisplayName;
            player.ClearInventory(true, true);

            foreach (ItemType itemType in loadout.Items)
            {
                player.AddItem(itemType);
            }

            foreach (KeyValuePair<ItemType, ushort> ammo in loadout.Ammo)
            {
                player.SetAmmo(ammo.Key, ammo.Value);
            }

            player.MaxHealth = loadout.Health;
            player.Health = loadout.Health;
            hints.Show(player, loadout.HintText, Config.RoleHintDurationSeconds, Config.RoleHintFontSize, Config.RoleHintYCoordinate);
            TextChatBridge.SendToPlayer(player, loadout.HintText);
        }

        private void ClearPlayer(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = NormalizeUserId(player);
            qrtPlayers.Remove(userId);
            directorUserIds.Remove(userId);
            player.CustomInfo = string.Empty;
        }

        private Vector3 GetQrtSpawnPosition(Vector3 fallbackPosition, int index)
        {
            Vector3 basePosition;
            if (TryGetConfiguredRoomPosition(out basePosition))
            {
                return basePosition + BuildSpawnOffset(index);
            }

            float rotation;
            if (RoleTypeId.FacilityGuard.TryGetRandomSpawnPoint(out basePosition, out rotation))
            {
                return basePosition + BuildSpawnOffset(index);
            }

            return fallbackPosition + BuildSpawnOffset(index);
        }

        private bool TryGetConfiguredRoomPosition(out Vector3 position)
        {
            RoomName roomName;
            if (!Enum.TryParse(Config.QrtSpawnRoomName, true, out roomName))
            {
                position = default(Vector3);
                return false;
            }

            Room room = Room.List.FirstOrDefault(current => current != null && current.Name == roomName);
            if (room == null || room.IsDestroyed)
            {
                position = default(Vector3);
                return false;
            }

            position = room.Position + Vector3.up * Config.QrtSpawnHeightOffset;
            return true;
        }

        private Vector3 BuildSpawnOffset(int index)
        {
            float spacing = Math.Max(0f, Config.QrtSpawnSpacing);
            int column = index % 3;
            int row = index / 3;
            return new Vector3((column - 1) * spacing, 0f, row * spacing);
        }

        private bool TryGetLoadout(string rank, out QrtLoadout loadout)
        {
            switch ((rank ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "soldier":
                case "士兵":
                    loadout = Config.Soldier;
                    return true;
                case "medic":
                case "medical":
                case "医疗兵":
                    loadout = Config.Medic;
                    return true;
                case "commander":
                case "cmd":
                case "指挥官":
                    loadout = Config.Commander;
                    return true;
                case "gunner":
                case "机枪手":
                    loadout = Config.Gunner;
                    return true;
                default:
                    loadout = null;
                    return false;
            }
        }

        private void Broadcast(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            Server.SendBroadcast(message, Config.BroadcastDurationSeconds, shouldClearPrevious: false);
            TextChatBridge.SendToAll(message);
        }

        private void ShowCassieDisplay()
        {
            if (!Config.CassieDisplayEnabled || string.IsNullOrWhiteSpace(Config.CassieSubtitle))
            {
                return;
            }

            if (cassieDisplayCoroutine != null)
            {
                StopCoroutine(cassieDisplayCoroutine);
                cassieDisplayCoroutine = null;
            }

            cassieDisplayCoroutine = StartCoroutine(ShowCassieDisplayForDuration());
        }

        private System.Collections.IEnumerator ShowCassieDisplayForDuration()
        {
            float endAt = Time.unscaledTime + Math.Max(1f, Config.CassieDisplayDurationSeconds);
            while (Time.unscaledTime < endAt)
            {
                try
                {
                    Announcer.Message(Config.CassieTtsMessage ?? string.Empty, Config.CassieSubtitle, false, 10f, 0f);
                }
                catch (Exception exception)
                {
                    LabApi.Features.Console.Logger.Warn("QRT CASSIE subtitle failed: " + exception.Message);
                    yield break;
                }

                yield return new WaitForSeconds(1f);
            }

            cassieDisplayCoroutine = null;
        }

        private static string NormalizeUserId(Player player)
        {
            return player != null && !string.IsNullOrEmpty(player.UserId)
                ? player.UserId
                : (player != null ? player.PlayerId.ToString() : string.Empty);
        }

        private static Player FindPlayerByUserId(string userId)
        {
            foreach (Player player in Player.ReadyList)
            {
                if (player != null && string.Equals(NormalizeUserId(player), userId, StringComparison.OrdinalIgnoreCase))
                {
                    return player;
                }
            }

            return null;
        }
    }
}