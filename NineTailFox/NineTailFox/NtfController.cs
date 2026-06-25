using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace NineTailFox
{
    public sealed class NtfController : MonoBehaviour
    {
        private readonly HashSet<string> ntfPlayers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> skill1CooldownUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> skill2CooldownUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ushort, float> sniperFireCooldownUntil = new Dictionary<ushort, float>();
        private readonly HashSet<ushort> sniperWeaponSerials = new HashSet<ushort>();
        private readonly Dictionary<string, MovementSpeedSnapshot> movementSnapshots = new Dictionary<string, MovementSpeedSnapshot>(StringComparer.OrdinalIgnoreCase);

        private HsmHintService hints;
        private AudioService audio;
        private NtfPlugin plugin;
        private bool spawnedThisRound;
        private string boundScpUserId = string.Empty;
        private float bindEndTime;
        private Coroutine skillCoroutine1;

        private NtfConfig Config => plugin?.Config ?? new NtfConfig();
        private int TempFontSize => Config.TemporaryHintFontSize;
        private float TempYCoord => Config.TemporaryHintYCoordinate;
        private float TempDuration => Config.TemporaryHintDurationSeconds;

        public void Initialize(NtfPlugin owner)
        {
            plugin = owner;
            hints = new HsmHintService();
            audio = new AudioService();
        }

        public void ResetRoundState()
        {
            ReleaseScpBind();
            ntfPlayers.Clear();
            skill1CooldownUntil.Clear();
            skill2CooldownUntil.Clear();
            sniperWeaponSerials.Clear();
            sniperFireCooldownUntil.Clear();
            movementSnapshots.Clear();
            spawnedThisRound = false;
            boundScpUserId = string.Empty;
            StopAllCoroutines();
        }

        // ========== Status ==========

        public string GetStatus()
        {
            string ret = "--- NineTailFox ---\n";
            ret += "Spawned: " + (spawnedThisRound ? "yes" : "no") + "\n";
            int alive = 0;
            foreach (Player p in Player.List)
            {
                if (p != null && p.IsAlive && ntfPlayers.Contains(NormalizeUserId(p)))
                    alive++;
            }
            ret += "Members: " + ntfPlayers.Count + "\n";
            ret += "Alive: " + alive + "\n";
            return ret;
        }

        // ========== Force spawn (called from RA command) ==========

        public void ForceSpawnDefaultWave()
        {
            spawnedThisRound = false;
            StartCoroutine(SpawnDefaultWaveDelayed());
        }

        public bool ForceSpawnSingle(Player player, string roleName)
        {
            if (player == null)
                return false;

            NtfLoadout loadout = null;
            string norm = roleName.Trim().ToLowerInvariant();
            if (norm == "commander")
                loadout = Config.Commander;
            else if (norm == "combatexpert")
                loadout = Config.CombatExpert;
            else if (norm == "sniper")
                loadout = Config.Sniper;
            else if (norm == "soldier")
                loadout = Config.Soldier;

            if (loadout == null)
                return false;

            string userId = NormalizeUserId(player);
            ntfPlayers.Remove(userId);
            sniperWeaponSerials.RemoveWhere(s => s == player.CurrentItem?.Serial);
            SpawnNtf(player, loadout);
            return true;
        }

        // ========== Spawn ==========

        public void OnWaitingForPlayers()
        {
            ResetRoundState();
        }

        public void OnRoundStarted()
        {
            ResetRoundState();
            StartCoroutine(AutoSpawnAfterDelay());
        }

        private IEnumerator AutoSpawnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(Config.SpawnDelaySeconds);
            StartCoroutine(SpawnDefaultWaveDelayed());
        }

        private IEnumerator SpawnDefaultWaveDelayed()
        {
            if (spawnedThisRound)
                yield break;

            List<Player> candidates = Player.ReadyList
                .Where(p => p != null && (!p.IsAlive || p.Role == RoleTypeId.Spectator))
                .Concat(Player.DummyList.Where(p => p != null))
                .Distinct()
                .ToList();

            if (candidates.Count == 0)
                yield break;

            // Entry music and broadcast first
            if (Config.EntryMusicEnabled)
                audio.PlayEntry(plugin);

            if (Config.BroadcastEnabled && !string.IsNullOrWhiteSpace(Config.BroadcastText))
                Server.SendBroadcast(Config.BroadcastText, Config.BroadcastDurationSeconds, shouldClearPrevious: false);

            // 3-second entry animation delay
            yield return new WaitForSecondsRealtime(3f);

            // Now spawn players
            spawnedThisRound = true;

            for (int i = 0; i < candidates.Count; i++)
            {
                NtfLoadout loadout;
                if (i == 0) loadout = Config.Commander;
                else if (i == 1) loadout = Config.CombatExpert;
                else if (i == 2) loadout = Config.Sniper;
                else loadout = Config.Soldier;

                SpawnNtf(candidates[i], loadout);
            }
        }

        private void SpawnNtf(Player player, NtfLoadout loadout)
        {
            string userId = NormalizeUserId(player);
            ntfPlayers.Add(userId);
            player.SetRole(loadout.Role, RoleChangeReason.Respawn, RoleSpawnFlags.None);
            StartCoroutine(FinalizeSpawn(player.ReferenceHub, loadout));
        }

        private IEnumerator FinalizeSpawn(ReferenceHub hub, NtfLoadout loadout)
        {
            yield return null;
            yield return null;

            Player player = Player.Get(hub);
            if (player == null)
                yield break;

            bool isSniper = loadout == Config.Sniper;

            player.CustomInfo = loadout.DisplayName;
            player.ClearInventory(true, false);

            foreach (ItemType itemType in loadout.Items)
            {
                Item item = player.AddItem(itemType);
                if (isSniper && item != null && itemType == ItemType.GunE11SR)
                {
                    sniperWeaponSerials.Add(item.Serial);
                    FirearmItem firearm = item as FirearmItem;
                    if (firearm != null)
                    {
                        firearm.ChamberMax = 5;
                        firearm.ChamberedAmmo = 5;
                    }
                }
            }

            foreach (var kvp in loadout.Ammo)
                player.SetAmmo(kvp.Key, kvp.Value);

            player.MaxHealth = loadout.Health;
            player.Health = loadout.Health;

            Vector3 spawnPos = GetNtfSpawnPosition(0);
            player.Position = spawnPos;

            ShowRoleHint(player, loadout.HintText);
        }

        private void ShowRoleHint(Player player, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            hints.Show(player, text, TempDuration, TempFontSize, TempYCoord);
        }

        private Vector3 GetNtfSpawnPosition(int index)
        {
            if (RoleTypeId.NtfPrivate.TryGetRandomSpawnPoint(out Vector3 pos, out _))
                return pos;

            if (RoleTypeId.FacilityGuard.TryGetRandomSpawnPoint(out pos, out _))
                return pos;

            return pos;
        }

        // ========== Skills ==========

        public void ActivateSkill1(Player player)
        {
            string userId = NormalizeUserId(player);
            if (!ntfPlayers.Contains(userId))
                return;

            if (CooldownRemaining(skill1CooldownUntil, userId, out float remain))
            {
                hints.Show(player, "Skill 1 cooldown: " + remain.ToString("F0") + "s", TempDuration, TempFontSize, TempYCoord);
                return;
            }

            // Commander uses SCP scan, other roles not supported
            if (skillCoroutine1 != null) StopCoroutine(skillCoroutine1);
            skillCoroutine1 = StartCoroutine(ScpScanRoutine(player));
        }

        public void ActivateSkill2(Player player)
        {
            string userId = NormalizeUserId(player);
            if (!ntfPlayers.Contains(userId))
                return;

            if (CooldownRemaining(skill2CooldownUntil, userId, out float remain))
            {
                hints.Show(player, "Skill 2 cooldown: " + remain.ToString("F0") + "s", TempDuration, TempFontSize, TempYCoord);
                return;
            }

            // Try bind SCP first (CombatExpert skill), fallback to threat scan
            StartCoroutine(BindScpRoutine(player));
        }

        private IEnumerator ScpScanRoutine(Player commander)
        {
            string userId = NormalizeUserId(commander);
            skill1CooldownUntil[userId] = Time.unscaledTime + Config.SkillScpScanCooldown;
            float endAt = Time.unscaledTime + Config.SkillScpScanDuration;

            hints.Show(commander, "SCP scan active", TempDuration, TempFontSize, TempYCoord);

            while (Time.unscaledTime < endAt)
            {
                foreach (Player scp in Player.List)
                {
                    if (scp == null || !scp.IsAlive || !scp.IsSCP)
                        continue;

                    string roomName = GetNearestRoomName(scp.Position);
                    hints.Show(commander, scp.Role + " @ " + roomName, TempDuration, TempFontSize, TempYCoord);
                }
                yield return new WaitForSeconds(3f);
            }

            hints.Show(commander, "SCP scan ended", TempDuration, TempFontSize, TempYCoord);
        }

        private IEnumerator ThreatScanRoutine(Player commander)
        {
            string userId = NormalizeUserId(commander);
            skill2CooldownUntil[userId] = Time.unscaledTime + Config.SkillThreatScanCooldown;
            float endAt = Time.unscaledTime + Config.SkillThreatScanDuration;
            float rangeSqr = Config.SkillThreatScanRange * Config.SkillThreatScanRange;

            while (Time.unscaledTime < endAt)
            {
                List<string> threats = new List<string>();
                foreach (Player p in Player.List)
                {
                    if (p == null || !p.IsAlive || p == commander)
                        continue;
                    if (ntfPlayers.Contains(NormalizeUserId(p)))
                        continue;
                    if ((p.Position - commander.Position).sqrMagnitude > rangeSqr)
                        continue;

                    string role = p.IsSCP ? "SCP" : p.Role.ToString();
                    threats.Add(role);
                }

                string msg = threats.Count > 0
                    ? "Threats nearby: " + string.Join(", ", threats)
                    : "No threats detected";
                hints.Show(commander, msg, TempDuration, TempFontSize, TempYCoord);
                yield return new WaitForSeconds(3f);
            }
        }

        private IEnumerator BindScpRoutine(Player combatExpert)
        {
            string userId = NormalizeUserId(combatExpert);
            skill2CooldownUntil[userId] = Time.unscaledTime + Config.SkillBindCooldown;
            float rangeSqr = Config.SkillBindRange * Config.SkillBindRange;

            Player target = null;
            foreach (Player p in Player.List)
            {
                if (p == null || !p.IsAlive || !p.IsSCP)
                    continue;
                if ((p.Position - combatExpert.Position).sqrMagnitude <= rangeSqr)
                {
                    target = p;
                    break;
                }
            }

            if (target == null)
            {
                hints.Show(combatExpert, "No SCP in range", TempDuration, TempFontSize, TempYCoord);
                yield break;
            }

            boundScpUserId = NormalizeUserId(target);
            bindEndTime = Time.unscaledTime + Config.SkillBindDuration;

            hints.Show(combatExpert, "SCP bound: " + target.Role, Config.SkillBindDuration, TempFontSize, TempYCoord);
            hints.Show(target, "Bound by NineTailFox", Config.SkillBindDuration, TempFontSize, TempYCoord);

            // Restore movement after bind ends
            StartCoroutine(RestoreScpAfterBind(target.ReferenceHub));
        }

        private IEnumerator RestoreScpAfterBind(ReferenceHub hub)
        {
            float endAt = bindEndTime;
            while (Time.unscaledTime < endAt)
                yield return new WaitForSeconds(0.5f);

            if (boundScpUserId != string.Empty)
                ReleaseScpBind();
        }

        private void ReleaseScpBind()
        {
            boundScpUserId = string.Empty;
            bindEndTime = 0f;
        }

        // ========== Update ==========

        private void Update()
        {
            if (string.IsNullOrEmpty(boundScpUserId) || Time.unscaledTime >= bindEndTime)
                return;

            Player scp = FindPlayerByUserId(boundScpUserId);
            if (scp == null || !scp.IsAlive)
            {
                ReleaseScpBind();
                return;
            }

            // Freeze the SCP in place
            scp.EnableEffect<CustomPlayerEffects.Ensnared>(1, 0.5f, true);
        }

        // ========== Events ==========

        public void HandlePlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev?.Player == null)
                return;

            string userId = NormalizeUserId(ev.Player);
            ClearPlayer(userId);
        }

        public void HandlePlayerDeath(PlayerDeathEventArgs ev)
        {
            if (ev?.Player != null)
                ClearPlayer(NormalizeUserId(ev.Player));
        }

        public void HandlePlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev?.Player != null && (ev.NewRole == RoleTypeId.Spectator || ev.NewRole == RoleTypeId.None))
                ClearPlayer(NormalizeUserId(ev.Player));
        }

        private void ClearPlayer(string userId)
        {
            ntfPlayers.Remove(userId);
            skill1CooldownUntil.Remove(userId);
            skill2CooldownUntil.Remove(userId);

            if (string.Equals(boundScpUserId, userId, StringComparison.OrdinalIgnoreCase))
                ReleaseScpBind();
        }

        // ========== Skill slot handlers (called from SSS) ==========

        public void HandleSkillSlot1(Player player)
        {
            if (player == null || !player.IsAlive)
                return;
            ActivateSkill1(player);
        }

        public void HandleSkillSlot2(Player player)
        {
            if (player == null || !player.IsAlive)
                return;
            ActivateSkill2(player);
        }

        public void HandleHurting(PlayerHurtingEventArgs ev)
        {
            if (ev?.Attacker == null || ev.Player == null || ev.Attacker.CurrentItem == null)
                return;

            if (!string.IsNullOrEmpty(boundScpUserId) && Time.unscaledTime < bindEndTime)
            {
                if (string.Equals(boundScpUserId, NormalizeUserId(ev.Attacker), StringComparison.OrdinalIgnoreCase))
                {
                    ev.IsAllowed = false;
                    return;
                }
            }

            string attackerId = NormalizeUserId(ev.Attacker);
            if (!ntfPlayers.Contains(attackerId))
                return;

            ItemType weapon = ev.Attacker.CurrentItem.Type;
            bool targetIsScp = ev.Player.IsSCP;

            if (weapon == ItemType.GunCrossvec && targetIsScp)
            {
                TrySetDamage(ev.DamageHandler, 50f);
                return;
            }
            if (weapon == ItemType.GunCrossvec)
                return;

            if (weapon == ItemType.GunE11SR && sniperWeaponSerials.Contains(ev.Attacker.CurrentItem.Serial))
            {
                if (targetIsScp)
                    TrySetDamage(ev.DamageHandler, 300f);
                else
                    ev.IsAllowed = false;
            }
        }

        public void HandleChangingAttachments(PlayerChangingAttachmentsEventArgs ev)
        {
            if (ev?.FirearmItem == null || ev.FirearmItem.Serial == 0)
                return;

            if (sniperWeaponSerials.Contains(ev.FirearmItem.Serial))
                ev.IsAllowed = false;
        }

        public void HandleReloadingWeapon(PlayerReloadingWeaponEventArgs ev)
        {
            if (ev?.FirearmItem == null || ev.FirearmItem.Serial == 0)
                return;

            if (sniperWeaponSerials.Contains(ev.FirearmItem.Serial))
                ev.IsAllowed = false;
        }

        public void HandleShotWeapon(PlayerShotWeaponEventArgs ev)
        {
            if (ev?.Player == null || ev.FirearmItem == null)
                return;

            ushort serial = ev.FirearmItem.Serial;
            if (sniperWeaponSerials.Contains(serial))
                sniperFireCooldownUntil[serial] = Time.unscaledTime + 5f;
        }

        public void HandleShootingWeapon(PlayerShootingWeaponEventArgs ev)
        {
            if (ev?.Player == null || ev.FirearmItem == null)
                return;

            ushort serial = ev.FirearmItem.Serial;
            if (sniperWeaponSerials.Contains(serial))
            {
                float cooldown;
                if (sniperFireCooldownUntil.TryGetValue(serial, out cooldown) && Time.unscaledTime < cooldown)
                    ev.IsAllowed = false;
            }
        }

        // ========== Helpers ==========

        private static bool CooldownRemaining(Dictionary<string, float> cooldowns, string userId, out float remaining)
        {
            if (cooldowns.TryGetValue(userId, out float endAt) && Time.unscaledTime < endAt)
            {
                remaining = endAt - Time.unscaledTime;
                return true;
            }
            remaining = 0f;
            return false;
        }

        private static string NormalizeUserId(Player player)
        {
            if (player == null) return string.Empty;
            string id = player.UserId;
            return string.IsNullOrEmpty(id) ? string.Empty : id;
        }

        private static Player FindPlayerByUserId(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return null;

            return Player.List.FirstOrDefault(p => p != null && string.Equals(NormalizeUserId(p), userId, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetNearestRoomName(Vector3 position)
        {
            Room nearest = null;
            float nearestDist = float.MaxValue;
            foreach (Room room in Room.List)
            {
                if (room == null || room.IsDestroyed)
                    continue;

                float dist = Vector3.Distance(position, room.Position);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = room;
                }
            }
            return nearest?.Name.ToString() ?? "Unknown";
        }

        private static void TrySetDamage(DamageHandlerBase handler, float dmg)
        {
            if (handler == null)
                return;

            try
            {
                var prop = handler.GetType().GetProperty("Damage",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (prop?.CanWrite == true)
                    prop.SetValue(handler, dmg, null);
            }
            catch { }
        }

        private struct MovementSpeedSnapshot
        {
            public MovementSpeedSnapshot(float walk, float sprint, float crouch)
            {
                WalkSpeed = walk;
                SprintSpeed = sprint;
                CrouchSpeed = crouch;
            }
            public float WalkSpeed { get; }
            public float SprintSpeed { get; }
            public float CrouchSpeed { get; }
        }
    }
}
