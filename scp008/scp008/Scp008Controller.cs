using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AudioApi.Dummies;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Scp008
{
    public class Scp008Controller : MonoBehaviour
    {
        private const ItemType Scp008ItemType = ItemType.SCP1853;
        private static readonly Beta7Loadout[] Beta7Loadouts =
        {
            new Beta7Loadout(
                "指挥官",
                RoleTypeId.NtfCaptain,
                150f,
                new[] { ItemType.ArmorHeavy, ItemType.KeycardMTFCaptain, ItemType.GunE11SR, ItemType.Jailbird, ItemType.Medkit, ItemType.Adrenaline, ItemType.Painkillers },
                new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 120 } }),
            new Beta7Loadout(
                "中士",
                RoleTypeId.NtfSergeant,
                125f,
                new[] { ItemType.ArmorHeavy, ItemType.KeycardMTFCaptain, ItemType.GunCrossvec, ItemType.Medkit, ItemType.Adrenaline },
                new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } }),
            new Beta7Loadout(
                "列兵",
                RoleTypeId.NtfPrivate,
                100f,
                new[] { ItemType.ArmorHeavy, ItemType.KeycardMTFOperative, ItemType.GunE11SR, ItemType.Medkit, ItemType.Painkillers },
                new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 100 } }),
            new Beta7Loadout(
                "医疗兵",
                RoleTypeId.NtfSpecialist,
                100f,
                new[] { ItemType.ArmorHeavy, ItemType.KeycardMTFOperative, ItemType.GunE11SR, ItemType.Medkit, ItemType.Medkit, ItemType.Painkillers, ItemType.Painkillers, ItemType.Adrenaline },
                new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 100 } }),
            new Beta7Loadout(
                "收容专家",
                RoleTypeId.NtfSpecialist,
                100f,
                new[] { ItemType.ArmorHeavy, ItemType.KeycardMTFOperative, ItemType.GunCrossvec, ItemType.Medkit, ItemType.SCP207 },
                new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 100 } }),
        };

        private readonly HashSet<int> _specialZombieLifeIds = new HashSet<int>();
        private readonly HashSet<int> _beta7LifeIds = new HashSet<int>();

        private Scp008Plugin _plugin;
        private ushort _scp008Serial;
        private bool _hasSpawnedThisRound;
        private bool _hasSpawnedBeta7ThisRound;

        public void Initialize(Scp008Plugin plugin)
        {
            _plugin = plugin;
        }

        public void ResetRoundState()
        {
            CleanupTrackedScp008();
            StopBeta7EntryMusic();

            _specialZombieLifeIds.Clear();
            _beta7LifeIds.Clear();
            _scp008Serial = 0;
            _hasSpawnedThisRound = false;
            _hasSpawnedBeta7ThisRound = false;

            StopAllCoroutines();
        }

        public void SpawnScp008ForRound()
        {
            if (_plugin == null || _hasSpawnedThisRound)
            {
                return;
            }

            Vector3 spawnPosition;
            float horizontalRotation;
            if (!RoleTypeId.Scp173.TryGetRandomSpawnPoint(out spawnPosition, out horizontalRotation))
            {
                LabLogger.Warn("SCP008 failed to spawn because the SCP-173 spawn point could not be resolved.");
                return;
            }

            spawnPosition += Vector3.up * _plugin.Config.SpawnHeightOffset;

            Pickup pickup = Pickup.Create(
                Scp008ItemType,
                spawnPosition,
                Quaternion.Euler(0f, horizontalRotation, 0f));

            if (pickup == null)
            {
                LabLogger.Error("SCP008 failed to spawn because Pickup.Create returned null.");
                return;
            }

            pickup.Spawn();

            _scp008Serial = pickup.Serial;
            _hasSpawnedThisRound = true;

            LabLogger.Info(string.Format(
                "Spawned SCP008 as SCP-1853 at SCP-173 spawn. Serial={0}, Position={1}",
                _scp008Serial,
                pickup.Position));
        }

        public bool TryGiveScp008ToPlayer(Player player, out string response)
        {
            if (player == null)
            {
                response = "Target player is invalid.";
                return false;
            }

            if (!player.IsAlive)
            {
                response = "Target player must be alive.";
                return false;
            }

            Item item = player.AddItem(Scp008ItemType);
            if (item == null)
            {
                response = "SCP008 item could not be added.";
                return false;
            }

            _scp008Serial = item.Serial;
            _hasSpawnedThisRound = true;
            response = "SCP008 granted.";
            return true;
        }

        public bool TryForceInfectPlayer(Player player, out string response)
        {
            if (player == null)
            {
                response = "Target player is invalid.";
                return false;
            }

            if (!CanBeInfected(player))
            {
                response = "Target player cannot be infected.";
                return false;
            }

            InfectLivingPlayer(player, true);
            response = "Player infected as special SCP008 zombie.";
            return true;
        }

        public bool TryForceSpawnBeta7(out string response)
        {
            return TrySpawnBeta7(true, out response);
        }

        public void HandlePickedUpItem(PlayerPickedUpItemEventArgs ev)
        {
            if (ev == null || ev.Item == null)
            {
                return;
            }

            if (!IsScp008Serial(ev.Item.Serial))
            {
                return;
            }

            ShowCenteredHint(
                ev.Player,
                _plugin.Config.PickupHintText,
                _plugin.Config.PickupHintDurationSeconds);
        }

        public void HandleUsingItem(PlayerUsingItemEventArgs ev)
        {
            if (ev == null || ev.UsableItem == null)
            {
                return;
            }

            if (!IsScp008Serial(ev.UsableItem.Serial))
            {
                return;
            }

            ev.IsAllowed = false;

            ShowCenteredHint(
                ev.Player,
                _plugin.Config.UseBlockedHintText,
                _plugin.Config.UseBlockedHintDurationSeconds);
        }

        public void HandleThrewItem(PlayerThrewItemEventArgs ev)
        {
            if (ev == null || ev.Pickup == null)
            {
                return;
            }

            if (!IsScp008Serial(ev.Pickup.Serial))
            {
                return;
            }

            Vector3 infectionCenter = ev.Pickup.Position;
            float radius = _plugin.Config.InfectionRadius;
            float sqrRadius = radius * radius;
            int infectionCount = 0;

            foreach (Player player in Player.List.ToList())
            {
                if (!CanBeInfected(player))
                {
                    continue;
                }

                if ((player.Position - infectionCenter).sqrMagnitude > sqrRadius)
                {
                    continue;
                }

                InfectLivingPlayer(player, true);
                infectionCount++;
            }

            LabLogger.Info(string.Format(
                "SCP008 was thrown by {0}. Infection center={1}, radius={2}, infected_players={3}",
                ev.Player != null ? ev.Player.Nickname : "<unknown>",
                infectionCenter,
                radius,
                infectionCount));

            _scp008Serial = 0;

            if (!ev.Pickup.IsDestroyed)
            {
                ev.Pickup.Destroy();
            }
        }

        public void HandlePlayerDeath(PlayerDeathEventArgs ev)
        {
            if (ev == null || ev.Attacker == null || ev.Player == null)
            {
                return;
            }

            if (!_specialZombieLifeIds.Contains(ev.Attacker.LifeId))
            {
                return;
            }

            if (IsBeta7(ev.Player))
            {
                return;
            }

            if (!CanBeInfected(ev.OldRole))
            {
                return;
            }

            StartCoroutine(ConvertCorpseToZombie(ev.Player.ReferenceHub, ev.OldPosition));
        }

        public void HandleChangedRole(PlayerChangedRoleEventArgs ev)
        {
            TrySpawnBeta7Automatically();
        }

        private void CleanupTrackedScp008()
        {
            if (_scp008Serial == 0)
            {
                return;
            }

            Pickup pickup = Pickup.Get(_scp008Serial);
            if (pickup != null && !pickup.IsDestroyed)
            {
                pickup.Destroy();
            }

            foreach (Player player in Player.List.ToList())
            {
                Item item = player.Items.FirstOrDefault(currentItem => currentItem.Serial == _scp008Serial);
                if (item != null)
                {
                    player.RemoveItem(item);
                }
            }
        }

        private void InfectLivingPlayer(Player player, bool isSpecialZombie)
        {
            if (player == null || !CanBeInfected(player))
            {
                return;
            }

            Vector3 previousPosition = player.Position;

            player.SetRole(RoleTypeId.Scp0492, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            StartCoroutine(FinalizeLivingConversion(player.ReferenceHub, previousPosition, isSpecialZombie));
        }

        private IEnumerator FinalizeLivingConversion(ReferenceHub referenceHub, Vector3 targetPosition, bool isSpecialZombie)
        {
            yield return null;

            Player player = Player.Get(referenceHub);
            if (player == null || player.Role != RoleTypeId.Scp0492)
            {
                yield break;
            }

            player.Position = targetPosition;

            if (isSpecialZombie)
            {
                _specialZombieLifeIds.Add(player.LifeId);
            }

            TrySpawnBeta7Automatically();

            yield return new WaitForSeconds(_plugin.Config.PostConversionTeleportDelaySeconds);

            if (player.ReferenceHub != null && player.Role == RoleTypeId.Scp0492)
            {
                player.Position = targetPosition;
            }
        }

        private IEnumerator ConvertCorpseToZombie(ReferenceHub referenceHub, Vector3 targetPosition)
        {
            yield return null;

            Player player = Player.Get(referenceHub);
            if (player == null || IsBeta7(player))
            {
                yield break;
            }

            player.SetRole(RoleTypeId.Scp0492, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);

            yield return null;

            if (player.Role != RoleTypeId.Scp0492)
            {
                yield break;
            }

            player.Position = targetPosition;
            TrySpawnBeta7Automatically();

            yield return new WaitForSeconds(_plugin.Config.PostConversionTeleportDelaySeconds);

            if (player.ReferenceHub != null && player.Role == RoleTypeId.Scp0492)
            {
                player.Position = targetPosition;
            }
        }

        private bool TrySpawnBeta7(bool forced, out string response)
        {
            if (_plugin == null)
            {
                response = "SCP008 controller is not initialized.";
                return false;
            }

            if (!forced && !_plugin.Config.Beta7AutoSpawnEnabled)
            {
                response = "Beta-7 automatic spawn is disabled.";
                return false;
            }

            if (_hasSpawnedBeta7ThisRound)
            {
                response = "Beta-7 already spawned this round.";
                return false;
            }

            int scp0492Count = CountScp0492Instances();
            if (!forced && scp0492Count < _plugin.Config.Beta7AutoSpawnRequiredScp0492Count)
            {
                response = string.Format("SCP-049-2 instances {0}/{1}.", scp0492Count, _plugin.Config.Beta7AutoSpawnRequiredScp0492Count);
                return false;
            }

            List<Player> candidates = Player.ReadyList
                .Where(player => player != null && player.IsPlayer && player.Role == RoleTypeId.Spectator)
                .ToList();

            if (candidates.Count == 0)
            {
                response = "No spectator players are available for Beta-7.";
                return false;
            }

            int count = Math.Min(candidates.Count, Math.Max(1, _plugin.Config.Beta7MaxSpawnCount));
            _hasSpawnedBeta7ThisRound = true;

            for (int i = 0; i < count; i++)
            {
                SpawnBeta7Player(candidates[i], GetBeta7Loadout(i));
            }

            AnnounceBeta7Spawn();
            PlayBeta7EntryMusic();

            response = string.Format("Spawned {0} Beta-7 Mad Hatter member(s). SCP-049-2 instances={1}.", count, scp0492Count);
            LabLogger.Info(response);
            return true;
        }

        private void TrySpawnBeta7Automatically()
        {
            if (_plugin == null || _hasSpawnedBeta7ThisRound || !_plugin.Config.Beta7AutoSpawnEnabled)
            {
                return;
            }

            if (CountScp0492Instances() < _plugin.Config.Beta7AutoSpawnRequiredScp0492Count)
            {
                return;
            }

            string response;
            TrySpawnBeta7(false, out response);
        }

        private void SpawnBeta7Player(Player player, Beta7Loadout loadout)
        {
            if (player == null)
            {
                return;
            }

            player.SetRole(loadout.Role, RoleChangeReason.Respawn, RoleSpawnFlags.All);
            StartCoroutine(FinalizeBeta7Spawn(player.ReferenceHub, loadout));
        }

        private IEnumerator FinalizeBeta7Spawn(ReferenceHub referenceHub, Beta7Loadout loadout)
        {
            yield return null;
            yield return null;

            Player player = Player.Get(referenceHub);
            if (player == null)
            {
                yield break;
            }

            _beta7LifeIds.Add(player.LifeId);
            player.ClearInventory(true, true);

            foreach (ItemType item in loadout.Items)
            {
                player.AddItem(item);
            }

            foreach (KeyValuePair<ItemType, ushort> ammo in loadout.Ammo)
            {
                player.SetAmmo(ammo.Key, ammo.Value);
            }

            player.MaxHealth = loadout.Health;
            player.Health = loadout.Health;

            ShowBeta7Hint(player, loadout.RankName);
        }

        private Beta7Loadout GetBeta7Loadout(int index)
        {
            if (index >= 0 && index < Beta7Loadouts.Length)
            {
                return Beta7Loadouts[index];
            }

            return Beta7Loadouts[2];
        }

        private int CountScp0492Instances()
        {
            return Player.List.Count(player => player != null && player.Role == RoleTypeId.Scp0492);
        }

        private void AnnounceBeta7Spawn()
        {
            if (string.IsNullOrWhiteSpace(_plugin.Config.Beta7CassieMessage))
            {
                return;
            }

            Announcer.Message(_plugin.Config.Beta7CassieMessage, _plugin.Config.Beta7CassieSubtitle, true, 0f, 0f);
        }

        private void PlayBeta7EntryMusic()
        {
            if (!_plugin.Config.Beta7EntryMusicEnabled || string.IsNullOrWhiteSpace(_plugin.Config.Beta7EntryMusicFilePath))
            {
                return;
            }

            string audioPath = ResolveAudioPath(_plugin.Config.Beta7EntryMusicFilePath);
            if (!File.Exists(audioPath))
            {
                LabLogger.Warn("Beta-7 entry music file does not exist: " + audioPath);
                return;
            }

            try
            {
                if (!VoiceDummy.List.ContainsKey(_plugin.Config.Beta7EntryMusicDummyId))
                {
                    VoiceDummy.Add(_plugin.Config.Beta7EntryMusicDummyId, _plugin.Config.Beta7EntryMusicDummyName);
                }

                VoiceDummy.StopAudio(_plugin.Config.Beta7EntryMusicDummyId);
                VoiceDummy.Play(
                    _plugin.Config.Beta7EntryMusicDummyId,
                    audioPath,
                    _plugin.Config.Beta7EntryMusicVolume,
                    _plugin.Config.Beta7EntryMusicLoop);
            }
            catch (Exception exception)
            {
                LabLogger.Error("Failed to play Beta-7 entry music: " + exception);
            }
        }

        private void StopBeta7EntryMusic()
        {
            if (_plugin == null)
            {
                return;
            }

            try
            {
                VoiceDummy.StopAudio(_plugin.Config.Beta7EntryMusicDummyId);
            }
            catch (Exception exception)
            {
                LabLogger.Warn("Failed to stop Beta-7 entry music: " + exception.Message);
            }
        }

        private string ResolveAudioPath(string configuredPath)
        {
            if (Path.IsPathRooted(configuredPath))
            {
                return configuredPath;
            }

            string pluginDirectory = Path.GetDirectoryName(_plugin.FilePath);
            if (string.IsNullOrEmpty(pluginDirectory))
            {
                pluginDirectory = AppDomain.CurrentDomain.BaseDirectory;
            }

            return Path.Combine(pluginDirectory, configuredPath);
        }

        private void ShowCenteredHint(Player player, string text, float duration)
        {
            ShowHint(player, text, duration, 540f);
        }

        private void ShowBeta7Hint(Player player, string rankName)
        {
            string text = (_plugin.Config.Beta7HintTextTemplate ?? string.Empty)
                .Replace("{rank}", rankName ?? string.Empty);

            ShowHint(player, text, _plugin.Config.Beta7HintDurationSeconds, _plugin.Config.Beta7HintYCoordinate);
        }

        private void ShowHint(Player player, string text, float duration, float yCoordinate)
        {
            if (player == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            Hint hint = new Hint
            {
                Text = text,
                FontSize = 32,
                Alignment = HintAlignment.Center,
                XCoordinate = 0f,
                YCoordinate = yCoordinate,
                YCoordinateAlign = HintVerticalAlign.Middle,
                SyncSpeed = HintSyncSpeed.Fast,
            };

            PlayerDisplay display = PlayerDisplay.Get(player);
            display.AddHint(hint);
            display.RemoveAfter(hint, duration);
            display.ForceUpdate(true);
        }

        private bool IsScp008Serial(ushort serial)
        {
            return serial != 0 && serial == _scp008Serial;
        }

        private bool CanBeInfected(Player player)
        {
            return player != null && player.IsAlive && !player.IsSCP && !IsBeta7(player) && player.Role != RoleTypeId.None && player.Role != RoleTypeId.Overwatch && player.Role != RoleTypeId.Filmmaker;
        }

        private bool IsBeta7(Player player)
        {
            return player != null && _beta7LifeIds.Contains(player.LifeId);
        }

        private static bool CanBeInfected(RoleTypeId role)
        {
            return !role.IsDead() && !role.IsScp() && role != RoleTypeId.None && role != RoleTypeId.Overwatch && role != RoleTypeId.Filmmaker;
        }

        private sealed class Beta7Loadout
        {
            public Beta7Loadout(string rankName, RoleTypeId role, float health, ItemType[] items, Dictionary<ItemType, ushort> ammo)
            {
                RankName = rankName;
                Role = role;
                Health = health;
                Items = items;
                Ammo = ammo;
            }

            public string RankName { get; private set; }

            public RoleTypeId Role { get; private set; }

            public float Health { get; private set; }

            public ItemType[] Items { get; private set; }

            public Dictionary<ItemType, ushort> Ammo { get; private set; }
        }
    }
}
