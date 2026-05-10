using System;
using System.Collections.Generic;
using LabApi.Events.Arguments.ObjectiveEvents;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using SeeNoEvilLevelPlugin.Services;

namespace SeeNoEvilLevelPlugin.Events
{
    public sealed class PluginEventHandler
    {
        private readonly PlayerStatsService playerStatsService;
        private readonly UiService uiService;
        private readonly SssHudSettingsService sssHudSettingsService;

        public PluginEventHandler(PlayerStatsService playerStatsService, UiService uiService, SssHudSettingsService sssHudSettingsService)
        {
            this.playerStatsService = playerStatsService;
            this.uiService = uiService;
            this.sssHudSettingsService = sssHudSettingsService;
        }

        public void Register()
        {
            PlayerEvents.Joined += OnPlayerJoined;
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.Spawned += OnPlayerSpawned;
            PlayerEvents.CheckedHitmarker += OnPlayerCheckedHitmarker;
            PlayerEvents.Death += OnPlayerDeath;
            PlayerEvents.Escaped += OnPlayerEscaped;

            ObjectiveEvents.KilledEnemyCompleted += OnObjectiveKilledEnemyCompleted;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundEnding += OnRoundEnding;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.Shutdown += OnShutdown;
        }

        public void Unregister()
        {
            PlayerEvents.Joined -= OnPlayerJoined;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Spawned -= OnPlayerSpawned;
            PlayerEvents.CheckedHitmarker -= OnPlayerCheckedHitmarker;
            PlayerEvents.Death -= OnPlayerDeath;
            PlayerEvents.Escaped -= OnPlayerEscaped;

            ObjectiveEvents.KilledEnemyCompleted -= OnObjectiveKilledEnemyCompleted;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnding -= OnRoundEnding;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.Shutdown -= OnShutdown;
        }

        private void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            DateTime now = DateTime.UtcNow;
            playerStatsService.HandlePlayerJoined(ev.Player, now);
            sssHudSettingsService.SendToPlayer(ev.Player);
            uiService.EnsureBottomHint(ev.Player);
            uiService.RefreshPlayer(ev.Player);
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            playerStatsService.HandlePlayerLeft(ev.Player, DateTime.UtcNow);
            uiService.RemovePlayer(ev.Player);
        }

        private void OnPlayerSpawned(PlayerSpawnedEventArgs ev)
        {
            playerStatsService.HandlePlayerSpawned(ev.Player, DateTime.UtcNow);
            uiService.RefreshPlayer(ev.Player);
        }

        private void OnPlayerCheckedHitmarker(PlayerCheckedHitmarkerEventArgs ev)
        {
            if (playerStatsService.HandlePlayerCheckedHitmarker(ev, DateTime.UtcNow))
            {
                uiService.RefreshPlayer(ev.Player);
            }
        }

        private void OnObjectiveKilledEnemyCompleted(EnemyKilledObjectiveEventArgs ev)
        {
            Player? attacker = playerStatsService.HandleObjectiveEnemyKilled(ev, DateTime.UtcNow);
            if (attacker != null)
            {
                uiService.RefreshPlayer(attacker);
            }
        }

        private void OnPlayerDeath(PlayerDeathEventArgs ev)
        {
            Player? attacker = playerStatsService.HandlePlayerDeath(ev, DateTime.UtcNow);
            if (attacker != null)
            {
                uiService.RefreshPlayer(attacker);
            }
        }

        private void OnPlayerEscaped(PlayerEscapedEventArgs ev)
        {
            if (playerStatsService.HandlePlayerEscaped(ev, DateTime.UtcNow))
            {
                uiService.RefreshPlayer(ev.Player);
            }
        }

        private void OnWaitingForPlayers()
        {
            playerStatsService.HandleWaitingForPlayers(DateTime.UtcNow);
            uiService.RefreshPlayers(Player.ReadyList);
        }

        private void OnRoundStarted()
        {
            playerStatsService.HandleRoundStarted(Player.ReadyList, DateTime.UtcNow);
            uiService.RefreshPlayers(Player.ReadyList);
        }

        private void OnRoundEnding(RoundEndingEventArgs ev)
        {
            IReadOnlyDictionary<string, int> summaries = playerStatsService.HandleRoundEnded(DateTime.UtcNow);
            uiService.ShowRoundEndSummaries(Player.ReadyList, summaries);
            uiService.RefreshPlayers(Player.ReadyList);
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            IReadOnlyDictionary<string, int> summaries = playerStatsService.HandleRoundEnded(DateTime.UtcNow);
            uiService.ShowRoundEndSummaries(Player.ReadyList, summaries);
            uiService.RefreshPlayers(Player.ReadyList);
        }

        private void OnShutdown()
        {
            playerStatsService.FlushAllPersistentStats(DateTime.UtcNow);
        }
    }
}
