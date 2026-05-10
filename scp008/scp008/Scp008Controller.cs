using System.Collections;
using System.Collections.Generic;
using System.Linq;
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

        private readonly HashSet<int> _specialZombieLifeIds = new HashSet<int>();

        private Scp008Plugin _plugin;
        private ushort _scp008Serial;
        private bool _hasSpawnedThisRound;

        public void Initialize(Scp008Plugin plugin)
        {
            _plugin = plugin;
        }

        public void ResetRoundState()
        {
            CleanupTrackedScp008();

            _specialZombieLifeIds.Clear();
            _scp008Serial = 0;
            _hasSpawnedThisRound = false;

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

            if (!CanBeInfected(ev.OldRole))
            {
                return;
            }

            StartCoroutine(ConvertCorpseToZombie(ev.Player.ReferenceHub, ev.OldPosition));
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
            if (player == null)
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

            yield return new WaitForSeconds(_plugin.Config.PostConversionTeleportDelaySeconds);

            if (player.ReferenceHub != null && player.Role == RoleTypeId.Scp0492)
            {
                player.Position = targetPosition;
            }
        }

        private void ShowCenteredHint(Player player, string text, float duration)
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
                YCoordinate = 540f,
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

        private static bool CanBeInfected(Player player)
        {
            return player != null && player.IsAlive && !player.IsSCP && player.Role != RoleTypeId.None && player.Role != RoleTypeId.Overwatch && player.Role != RoleTypeId.Filmmaker;
        }

        private static bool CanBeInfected(RoleTypeId role)
        {
            return !role.IsDead() && !role.IsScp() && role != RoleTypeId.None && role != RoleTypeId.Overwatch && role != RoleTypeId.Filmmaker;
        }
    }
}
