using AudioApi.Dummies;
using HammerDawnSec.Roles;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using Respawning.Waves;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;


namespace HammerDawnSec
    {
    public static class EventHandler
        {
        private static Config Config => HammerDawn.__Instance != null ? HammerDawn.__Instance.Config : new Config();
        public static int WaveCount { get; set; } = 0;
        public static bool Respawned { get; set; } = false;
        public static void Register()
            {
            LabApi.Events.Handlers.ServerEvents.RoundStarted += OnRoundStarted;
            LabApi.Events.Handlers.ServerEvents.WaveRespawning += OnWaveRespawning;
            }
        public static void Unregister()
            {
            LabApi.Events.Handlers.ServerEvents.RoundStarted -= OnRoundStarted;
            LabApi.Events.Handlers.ServerEvents.WaveRespawning -= OnWaveRespawning;
            }
        private static void OnRoundStarted()
            {
            try
                {
                VoiceDummy.Remove(1001);
                }
            catch (NullReferenceException ex)
                {
                Logger.Error($"VoiceDummy.Remove 失败: {ex.Message}");
                if (VoiceDummy.List.ContainsKey(1001))
                    {
                    VoiceDummy.List.Remove(1001);
                    }
                }
            VoiceDummy.Add(1001, "Nu-7 落锤");
            WaveCount = 0;
            Respawned = false;
            }
        private static void OnWaveRespawning(WaveRespawningEventArgs ev)
            {
            if (!Respawned && ev.Wave.Base is NtfSpawnWave)
                {
                if (!HasEnoughPlayersForAutomaticWave())
                    {
                    return;
                    }

                if (WaveCount < Config.NtfWavesBeforeRespawn - 1)
                    {
                    WaveCount++;
                    return;
                    }
                ev.IsAllowed = false;
                SpawnHammerDawnFromWave(ev);
                Respawned = true;
                }
            }
        private static bool HasEnoughPlayersForAutomaticWave()
            {
            int requiredPlayers = Math.Max(0, Config.MinimumPlayersForAutomaticWave);
            return requiredPlayers <= 0 || Player.ReadyList.Count(player => player != null) >= requiredPlayers;
            }
        public static bool TrySpawnWave(out string response)
            {
            if (RespawnWaves.PrimaryMtfWave == null)
                {
                response = "当前无法取得主要 MTF 波次。";
                return false;
                }

            int oldWaveCount = WaveCount;
            bool oldRespawned = Respawned;
            try
                {
                WaveCount = Math.Max(0, Config.NtfWavesBeforeRespawn - 1);
                Respawned = false;
                RespawnWaves.PrimaryMtfWave.PlayRespawnEffect();
                RespawnWaves.PrimaryMtfWave.InstantRespawn();
                response = "已刷新 Nu-7 落锤。";
                return true;
                }
            finally
                {
                WaveCount = oldWaveCount;
                Respawned = oldRespawned;
                }
            }
        private static void SpawnHammerDawnFromWave(WaveRespawningEventArgs ev)
            {
            Config config = Config;
            Cassie.Message(config.CassieText);
            VoiceDummy.Play(1001, config.AudioFilePath);
                foreach (var dict in ev.Roles)
                    {
                    switch (dict.Value)
                        {
                        case PlayerRoles.RoleTypeId.NtfCaptain:
                            Commander commanderRole = new Commander();
                            commanderRole.AddRole(dict.Key);
                            break;
                        case PlayerRoles.RoleTypeId.NtfSergeant:
                            Sergeant sergeantRole = new Sergeant();
                            sergeantRole.AddRole(dict.Key);
                            break;
                        case PlayerRoles.RoleTypeId.NtfPrivate:
                            Private privateRole = new Private();
                            privateRole.AddRole(dict.Key);
                            break;
                        }
                    }
                Vector3 position = new(config.Position[0], config.Position[1], config.Position[2]);
                for (int i = 0; i < 6; i++)
                    Pickup.Create(ItemType.GunLogicer, position).Spawn();
                for (int i = 0; i < 10; i++)
                    Pickup.Create(ItemType.GunE11SR, position).Spawn();
                for (int i = 0; i < 5; i++)
                    Pickup.Create(ItemType.GrenadeHE, position).Spawn();
            }
        }
    }
