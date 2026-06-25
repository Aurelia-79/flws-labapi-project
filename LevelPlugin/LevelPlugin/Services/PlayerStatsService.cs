using System;
using System.Collections.Generic;
using System.Globalization;
using LabApi.Events.Arguments.ObjectiveEvents;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using SeeNoEvilLevelPlugin.Configs;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class PlayerStatsService
    {
        private readonly object syncRoot = new object();
        private readonly IPlayerStatsStore store;
        private readonly SeeNoEvilLevelPluginConfig config;

        private readonly Dictionary<string, PersistentPlayerStats> persistentStats = new Dictionary<string, PersistentPlayerStats>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RoundPlayerStats> roundStats = new Dictionary<string, RoundPlayerStats>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PlayerSessionState> sessionStates = new Dictionary<string, PlayerSessionState>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> lastRoundExperience = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, RecentDeathInfo> recentDeaths = new Dictionary<int, RecentDeathInfo>();
        private readonly HashSet<string> processedKillKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private bool roundFinalized;

        public PlayerStatsService(IPlayerStatsStore store, SeeNoEvilLevelPluginConfig config)
        {
            this.store = store;
            this.config = config;
        }

        public bool RoundActive { get; private set; }

        public void Initialize(IEnumerable<Player> players, bool roundActive, DateTime now)
        {
            lock (syncRoot)
            {
                RoundActive = roundActive;

                foreach (Player player in players)
                {
                    if (!IsTrackableAttacker(player))
                    {
                        continue;
                    }

                    PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                    persistent.LastKnownName = player.DisplayName;

                    PlayerSessionState session = GetOrCreateSession(player.UserId);
                    session.IsOnline = true;
                    session.LastDisplayName = player.DisplayName;
                    session.ConnectedSinceUtc = now;

                    if (!RoundActive)
                    {
                        continue;
                    }

                    RoundPlayerStats roundState = GetOrCreateRoundStats(player.UserId);
                    roundState.IsAlive = player.IsAlive;
                    roundState.AliveSinceUtc = player.IsAlive ? (DateTime?)now : null;
                }

                roundFinalized = false;
                lastRoundExperience.Clear();
                recentDeaths.Clear();
                processedKillKeys.Clear();
            }
        }

        public void HandlePlayerJoined(Player player, DateTime now)
        {
            if (!IsTrackableAttacker(player))
            {
                return;
            }

            lock (syncRoot)
            {
                PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                persistent.LastKnownName = player.DisplayName;

                PlayerSessionState session = GetOrCreateSession(player.UserId);
                session.IsOnline = true;
                session.LastDisplayName = player.DisplayName;
                session.ConnectedSinceUtc = now;

                if (!RoundActive)
                {
                    return;
                }

                RoundPlayerStats roundState = GetOrCreateRoundStats(player.UserId);
                if (player.IsAlive && !roundState.IsAlive)
                {
                    roundState.IsAlive = true;
                    roundState.AliveSinceUtc = now;
                }

                SettleSurvivalExperience(player.UserId, now, persist: false);
            }
        }

        public void HandlePlayerLeft(Player player, DateTime now)
        {
            if (!IsTrackableAttacker(player))
            {
                return;
            }

            lock (syncRoot)
            {
                PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                persistent.LastKnownName = player.DisplayName;

                FlushSessionPlayTime(player.UserId, now);
                SettleSurvivalExperience(player.UserId, now, persist: true);
                persistent.UpdatedAtUtc = now;
                store.Save(persistent);

                sessionStates.Remove(player.UserId);

                RoundPlayerStats? roundState = GetRoundStatsOrNull(player.UserId);
                if (roundState != null)
                {
                    StopAliveTracking(roundState, now);
                    roundState.IsAlive = false;
                    roundState.AliveSinceUtc = null;
                }

                recentDeaths.Remove(player.PlayerId);
            }
        }

        public void HandlePlayerSpawned(Player player, DateTime now)
        {
            if (!IsTrackableAttacker(player) || !RoundActive)
            {
                return;
            }

            lock (syncRoot)
            {
                PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                persistent.LastKnownName = player.DisplayName;

                RoundPlayerStats roundState = GetOrCreateRoundStats(player.UserId);
                if (!roundState.IsAlive)
                {
                    roundState.IsAlive = true;
                    roundState.AliveSinceUtc = now;
                }

                SettleSurvivalExperience(player.UserId, now, persist: false);
            }
        }

        public bool HandlePlayerCheckedHitmarker(PlayerCheckedHitmarkerEventArgs ev, DateTime now)
        {
            if (!RoundActive || !ev.Result || !IsTrackableAttacker(ev.Player) || !IsTrackableTarget(ev.Victim))
            {
                return false;
            }

            if (IsSameEntity(ev.Player, ev.Victim))
            {
                return false;
            }

            lock (syncRoot)
            {
                double damage = ev.DamageHandler.Damage;
                if (damage <= 0d)
                {
                    return false;
                }

                SettleSurvivalExperience(ev.Player.UserId, now, persist: false);
                AddDamage(ev.Player.UserId, ev.Player.DisplayName, damage, now);
                return true;
            }
        }

        public Player? HandlePlayerDeath(PlayerDeathEventArgs ev, DateTime now)
        {
            if (!RoundActive || !IsTrackableTarget(ev.Player))
            {
                return null;
            }

            lock (syncRoot)
            {
                if (IsTrackableAttacker(ev.Player))
                {
                    RoundPlayerStats victimRound = GetOrCreateRoundStats(ev.Player.UserId);
                    SettleSurvivalExperience(ev.Player.UserId, now, persist: true);
                    StopAliveTracking(victimRound, now);
                    victimRound.IsAlive = false;
                    victimRound.AliveSinceUtc = null;
                }

                string deathKey = GetDeathKey(ev.Player);
                recentDeaths[ev.Player.PlayerId] = new RecentDeathInfo
                {
                    DeathKey = deathKey,
                    OldRole = ev.OldRole,
                };

                Player? attacker = ev.Attacker;
                if (attacker == null || !IsTrackableAttacker(attacker) || IsSameEntity(attacker, ev.Player))
                {
                    return null;
                }

                if (TryRegisterKill(attacker.UserId, attacker.DisplayName, deathKey, ev.OldRole, now))
                {
                    return attacker;
                }

                return null;
            }
        }

        public Player? HandleObjectiveEnemyKilled(EnemyKilledObjectiveEventArgs ev, DateTime now)
        {
            if (!RoundActive || !IsTrackableAttacker(ev.Player) || !IsTrackableTarget(ev.Target))
            {
                return null;
            }

            lock (syncRoot)
            {
                if (!recentDeaths.TryGetValue(ev.Target.PlayerId, out RecentDeathInfo recentDeath))
                {
                    return null;
                }

                if (TryRegisterKill(ev.Player.UserId, ev.Player.DisplayName, recentDeath.DeathKey, recentDeath.OldRole, now))
                {
                    return ev.Player;
                }

                return null;
            }
        }

        public bool HandlePlayerEscaped(PlayerEscapedEventArgs ev, DateTime now)
        {
            if (!RoundActive || !IsTrackableAttacker(ev.Player))
            {
                return false;
            }

            lock (syncRoot)
            {
                PersistentPlayerStats persistent = GetOrLoadPersistent(ev.Player.UserId, ev.Player.DisplayName);
                persistent.LastKnownName = ev.Player.DisplayName;

                SettleSurvivalExperience(ev.Player.UserId, now, persist: true);
                AddImmediateExperience(ev.Player.UserId, ev.Player.DisplayName, config.EscapeXp, now, persist: true);

                RoundPlayerStats roundState = GetOrCreateRoundStats(ev.Player.UserId);
                if (!roundState.IsAlive)
                {
                    roundState.IsAlive = true;
                    roundState.AliveSinceUtc = now;
                }

                return true;
            }
        }

        public void HandleWaitingForPlayers(DateTime now)
        {
            lock (syncRoot)
            {
                foreach (KeyValuePair<string, RoundPlayerStats> pair in roundStats)
                {
                    SettleSurvivalExperience(pair.Key, now, persist: true);
                }

                RoundActive = false;
                roundFinalized = false;
                roundStats.Clear();
                lastRoundExperience.Clear();
                recentDeaths.Clear();
                processedKillKeys.Clear();
            }
        }

        public void HandleRoundStarted(IEnumerable<Player> players, DateTime now)
        {
            lock (syncRoot)
            {
                RoundActive = true;
                roundFinalized = false;
                roundStats.Clear();
                lastRoundExperience.Clear();
                recentDeaths.Clear();
                processedKillKeys.Clear();

                foreach (Player player in players)
                {
                    if (!IsTrackableAttacker(player))
                    {
                        continue;
                    }

                    PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                    persistent.LastKnownName = player.DisplayName;

                    RoundPlayerStats roundState = GetOrCreateRoundStats(player.UserId);
                    roundState.IsAlive = player.IsAlive;
                    roundState.AliveSinceUtc = player.IsAlive ? (DateTime?)now : null;
                    roundState.GrantedSurvivalXp = 0;
                }
            }
        }

        public IReadOnlyDictionary<string, int> HandleRoundEnded(DateTime now)
        {
            lock (syncRoot)
            {
                if (roundFinalized)
                {
                    return new Dictionary<string, int>(lastRoundExperience, StringComparer.OrdinalIgnoreCase);
                }

                lastRoundExperience.Clear();

                foreach (KeyValuePair<string, RoundPlayerStats> pair in roundStats)
                {
                    string userId = pair.Key;
                    RoundPlayerStats roundState = pair.Value;

                    if (!persistentStats.TryGetValue(userId, out PersistentPlayerStats? persistent))
                    {
                        lastRoundExperience[userId] = roundState.ExpGettedInThisRound;
                        continue;
                    }

                    SettleSurvivalExperience(userId, now, persist: true);
                    StopAliveTracking(roundState, now);
                    FlushSessionPlayTime(userId, now);

                    if (sessionStates.TryGetValue(userId, out PlayerSessionState session))
                    {
                        persistent.LastKnownName = session.LastDisplayName;
                    }

                    persistent.UpdatedAtUtc = now;
                    store.Save(persistent);

                    lastRoundExperience[userId] = roundState.ExpGettedInThisRound;
                }

                RoundActive = false;
                roundFinalized = true;
                recentDeaths.Clear();
                processedKillKeys.Clear();
                return new Dictionary<string, int>(lastRoundExperience, StringComparer.OrdinalIgnoreCase);
            }
        }

        public void FlushAllPersistentStats(DateTime now)
        {
            lock (syncRoot)
            {
                foreach (string userId in new List<string>(sessionStates.Keys))
                {
                    FlushSessionPlayTime(userId, now);
                }

                foreach (PersistentPlayerStats stats in persistentStats.Values)
                {
                    stats.UpdatedAtUtc = now;
                    store.Save(stats);
                }
            }
        }

        public PlayerHudSnapshot GetHudSnapshot(Player player, DateTime now)
        {
            lock (syncRoot)
            {
                SettleSurvivalExperience(player.UserId, now, persist: false);

                PersistentPlayerStats persistent = GetOrLoadPersistent(player.UserId, player.DisplayName);
                persistent.LastKnownName = player.DisplayName;

                if (sessionStates.TryGetValue(player.UserId, out PlayerSessionState session))
                {
                    session.LastDisplayName = player.DisplayName;
                }

                RoundPlayerStats? roundState = GetRoundStatsOrNull(player.UserId);
                return new PlayerHudSnapshot
                {
                    DisplayName = player.DisplayName,
                    Level = persistent.Level,
                    CurrentLevelXp = persistent.CurrentLevelXp,
                    RequiredLevelXp = ExperienceService.GetDisplayRequiredXp(persistent.Level),
                    ProgressPercent = ExperienceService.GetProgressPercent(persistent.Level, persistent.CurrentLevelXp),
                    TotalDamageCaused = persistent.TotalDamageCaused,
                    TotalPlayTimeSeconds = GetDisplayPlayTimeSeconds(player.UserId, now),
                    RoundDamageCaused = roundState != null ? roundState.DamageCausedInThisRound : 0d,
                    RoundKills = roundState != null ? roundState.KilledPlayersInThisRound : 0,
                };
            }
        }

        private static string GetDeathKey(Player player)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1}", player.PlayerId, player.LifeId);
        }

        private static bool IsTrackableAttacker(Player? player)
        {
            return player != null &&
                   player.IsPlayer &&
                   !player.IsDummy &&
                   player.IsReady &&
                   !player.IsHost &&
                   !string.IsNullOrWhiteSpace(player.UserId);
        }

        private static bool IsTrackableTarget(Player? player)
        {
            if (player == null || player.IsHost || player.IsDestroyed)
            {
                return false;
            }

            return player.IsDummy || (player.IsPlayer && player.IsReady);
        }

        private static bool IsSameEntity(Player attacker, Player target)
        {
            if (attacker.PlayerId == target.PlayerId)
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(attacker.UserId) &&
                !string.IsNullOrWhiteSpace(target.UserId) &&
                string.Equals(attacker.UserId, target.UserId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private PersistentPlayerStats GetOrLoadPersistent(string userId, string displayName)
        {
            if (persistentStats.TryGetValue(userId, out PersistentPlayerStats stats))
            {
                return stats;
            }

            PersistentPlayerStats loaded = store.LoadOrCreate(userId, displayName);
            persistentStats[userId] = loaded;
            return loaded;
        }

        private PlayerSessionState GetOrCreateSession(string userId)
        {
            if (sessionStates.TryGetValue(userId, out PlayerSessionState session))
            {
                return session;
            }

            session = new PlayerSessionState();
            sessionStates[userId] = session;
            return session;
        }

        private RoundPlayerStats GetOrCreateRoundStats(string userId)
        {
            if (roundStats.TryGetValue(userId, out RoundPlayerStats stats))
            {
                return stats;
            }

            stats = new RoundPlayerStats();
            roundStats[userId] = stats;
            return stats;
        }

        private RoundPlayerStats? GetRoundStatsOrNull(string userId)
        {
            return roundStats.TryGetValue(userId, out RoundPlayerStats stats) ? stats : null;
        }

        private void StopAliveTracking(RoundPlayerStats roundState, DateTime now)
        {
            if (!roundState.IsAlive || !roundState.AliveSinceUtc.HasValue)
            {
                return;
            }

            TimeSpan elapsed = now - roundState.AliveSinceUtc.Value;
            if (elapsed.TotalSeconds > 0d)
            {
                roundState.AccumulatedAliveSeconds += elapsed.TotalSeconds;
            }

            roundState.AliveSinceUtc = null;
            roundState.IsAlive = false;
        }

        private long GetDisplayPlayTimeSeconds(string userId, DateTime now)
        {
            if (!persistentStats.TryGetValue(userId, out PersistentPlayerStats persistent))
            {
                return 0L;
            }

            long totalSeconds = persistent.TotalPlayTimeSeconds;

            if (sessionStates.TryGetValue(userId, out PlayerSessionState session) &&
                session.IsOnline &&
                session.ConnectedSinceUtc.HasValue)
            {
                TimeSpan elapsed = now - session.ConnectedSinceUtc.Value;
                if (elapsed.TotalSeconds > 0d)
                {
                    totalSeconds += (long)elapsed.TotalSeconds;
                }
            }

            return totalSeconds;
        }

        private void FlushSessionPlayTime(string userId, DateTime now)
        {
            if (!persistentStats.TryGetValue(userId, out PersistentPlayerStats persistent))
            {
                return;
            }

            if (!sessionStates.TryGetValue(userId, out PlayerSessionState session) ||
                !session.IsOnline ||
                !session.ConnectedSinceUtc.HasValue)
            {
                return;
            }

            TimeSpan elapsed = now - session.ConnectedSinceUtc.Value;
            if (elapsed.TotalSeconds > 0d)
            {
                persistent.TotalPlayTimeSeconds += (long)elapsed.TotalSeconds;
            }

            session.ConnectedSinceUtc = session.IsOnline ? (DateTime?)now : null;
        }

        private void AddDamage(string attackerUserId, string attackerDisplayName, double damage, DateTime now)
        {
            if (damage <= 0d)
            {
                return;
            }

            PersistentPlayerStats attackerPersistent = GetOrLoadPersistent(attackerUserId, attackerDisplayName);
            if (!string.IsNullOrWhiteSpace(attackerDisplayName))
            {
                attackerPersistent.LastKnownName = attackerDisplayName;
            }

            attackerPersistent.TotalDamageCaused += damage;
            attackerPersistent.UpdatedAtUtc = now;

            RoundPlayerStats attackerRound = GetOrCreateRoundStats(attackerUserId);
            attackerRound.DamageCausedInThisRound += damage;
        }

        private bool TryRegisterKill(string attackerUserId, string attackerDisplayName, string deathKey, PlayerRoles.RoleTypeId victimOldRole, DateTime now)
        {
            if (!processedKillKeys.Add(deathKey))
            {
                return false;
            }

            PersistentPlayerStats attackerPersistent = GetOrLoadPersistent(attackerUserId, attackerDisplayName);
            if (!string.IsNullOrWhiteSpace(attackerDisplayName))
            {
                attackerPersistent.LastKnownName = attackerDisplayName;
            }

            RoundPlayerStats attackerRound = GetOrCreateRoundStats(attackerUserId);
            attackerRound.KilledPlayersInThisRound++;
            int reward = victimOldRole.IsScp() ? config.ScpKillXp : config.HumanKillXp;
            AddImmediateExperience(attackerUserId, attackerDisplayName, reward, now, persist: true);

            return true;
        }

        private void AddImmediateExperience(string userId, string displayName, int amount, DateTime now, bool persist)
        {
            if (amount <= 0)
            {
                return;
            }

            PersistentPlayerStats persistent = GetOrLoadPersistent(userId, displayName);
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                persistent.LastKnownName = displayName;
            }

            int levelBefore = persistent.Level;
            ExperienceService.AddExperience(persistent, amount);
            persistent.UpdatedAtUtc = now;
            if (persistent.Level > levelBefore)
            {
                Player? onlinePlayer = TryGetOnlinePlayer(userId);
                if (onlinePlayer != null)
                {
                    TextChatBridge.SendToPlayer(onlinePlayer, $"恭喜您，您升级了，升至:<color=red>{persistent.Level}</color>");
                }
            }

            RoundPlayerStats roundState = GetOrCreateRoundStats(userId);
            roundState.ExpGettedInThisRound += amount;

            if (persist)
            {
                store.Save(persistent);
            }
        }

        private void SettleSurvivalExperience(string userId, DateTime now, bool persist)
        {
            if (!RoundActive || !roundStats.TryGetValue(userId, out RoundPlayerStats roundState))
            {
                return;
            }

            AdvanceAliveTime(roundState, now);

            if (config.SurvivalXpPerSecond <= 0d)
            {
                return;
            }

            int totalSurvivalXp = (int)Math.Floor(roundState.AccumulatedAliveSeconds * config.SurvivalXpPerSecond);
            int xpToGrant = totalSurvivalXp - roundState.GrantedSurvivalXp;
            if (xpToGrant <= 0)
            {
                return;
            }

            string displayName = sessionStates.TryGetValue(userId, out PlayerSessionState session)
                ? session.LastDisplayName
                : GetOrLoadPersistent(userId, string.Empty).LastKnownName;

            roundState.GrantedSurvivalXp += xpToGrant;
            AddImmediateExperience(userId, displayName, xpToGrant, now, persist);
        }

        private static void AdvanceAliveTime(RoundPlayerStats roundState, DateTime now)
        {
            if (!roundState.IsAlive || !roundState.AliveSinceUtc.HasValue)
            {
                return;
            }

            TimeSpan elapsed = now - roundState.AliveSinceUtc.Value;
            if (elapsed.TotalSeconds > 0d)
            {
                roundState.AccumulatedAliveSeconds += elapsed.TotalSeconds;
                roundState.AliveSinceUtc = now;
            }
        }

        private static Player? TryGetOnlinePlayer(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return Player.Get(userId);
        }

        private sealed class RecentDeathInfo
        {
            public string DeathKey { get; set; } = string.Empty;

            public PlayerRoles.RoleTypeId OldRole { get; set; }
        }
    }
}
