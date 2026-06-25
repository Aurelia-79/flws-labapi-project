using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using LabApi.Events.Arguments.ServerEvents;
using LabLogger = LabApi.Features.Console.Logger;
using LabApi.Features.Wrappers;
using Respawning;
using PlayerRoles;
using UnityEngine;

namespace HammerDawnSec
{
    public sealed class HammerDownController : MonoBehaviour
    {
        private HammerDownPlugin plugin;
        private AudioPlayerBridge audio;

        public void Initialize(HammerDownPlugin owner)
        {
            plugin = owner;
            audio = new AudioPlayerBridge();
            LoadAudioClips();
        }

        private void LoadAudioClips()
        {
            Config config = plugin != null ? plugin.Config : new Config();
            audio.LoadClip(
                ResolvePluginRelativePath(config.EntryMusicPath),
                config.EntryMusicAlias);
        }

        // ========== Forced wave spawn ==========

        public string GetStatus()
        {
            string status = "--- 落锤特遣队 ---\n";
            int total = CustomRole.TrackedPlayers.Count;
            int alive = 0;
            foreach (Player p in Player.List)
            {
                if (p != null && p.IsAlive && CustomRole.TrackedPlayers.ContainsKey(p.NetworkId))
                    alive++;
            }
            status += "当前队员: " + total + " 人\n";
            status += "活着的队员: " + alive + " 人\n";
            return status;
        }

        public void ForceSpawnWave()
        {
            StartCoroutine(SpawnWaveDelayed());
        }

        private IEnumerator SpawnWaveDelayed()
        {
            List<Player> candidates = Player.ReadyList
                .Where(p => p != null && (!p.IsAlive || p.Role == RoleTypeId.Spectator))
                .Concat(Player.DummyList.Where(p => p != null))
                .Distinct()
                .ToList();

            if (candidates.Count == 0)
            {
                LabLogger.Warn("HammerDown: no candidates available for wave spawn.");
                yield break;
            }

            // Entry effects first: CASSIE, music, broadcast
            Config config = plugin != null ? plugin.Config : new Config();
            PlayCassie(config.CassieEnabled, config.CassieMessage, config.CassieSubtitle);
            audio.PlayGlobal(config.EntryMusicAlias, config.EntryMusicVolume);

            // 3-second entry animation delay
            yield return new WaitForSeconds(3f);

            // Spawn all candidates
            SpawnPlayers(candidates);
        }

        // ========== Single role spawn ==========

        public bool ForceSpawnSingle(Player player, string roleName)
        {
            if (player == null)
                return false;

            string norm = roleName.Trim().ToLowerInvariant();
            CustomRole role = null;

            if (norm == "commander" || norm == "指挥官")
                role = new Roles.Commander();
            else if (norm == "sergeant" || norm == "中士")
                role = new Roles.Sergeant();
            else if (norm == "private" || norm == "列兵" || norm == "soldier" || norm == "士兵")
                role = new Roles.Private();

            if (role == null)
                return false;

            role.AddRole(player);
            return true;
        }

        // ========== CASSIE interception ==========

        public void HandleCassieAnnouncing(CassieAnnouncingEventArgs ev)
        {
            // Intercept all in-game CASSIE when HammerDown plugin is active
            if (ev != null)
            {
                ev.IsAllowed = false;
            }
        }

        // ========== Spawn helpers ==========

        private void SpawnPlayers(List<Player> candidates)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                Player player = candidates[i];
                CustomRole role;

                if (i == 0)
                    role = new Roles.Commander();
                else if (i == 1)
                    role = new Roles.Sergeant();
                else
                    role = new Roles.Private();

                role.AddRole(player);
            }
        }

        private void PlayCassie(bool enabled, string words, string subtitle)
        {
            if (!enabled || string.IsNullOrWhiteSpace(words))
                return;

            try
            {
                LabApi.Features.Wrappers.Cassie.Message(words, false, false, !string.IsNullOrEmpty(subtitle), subtitle ?? "");
            }
            catch (Exception ex)
            {
                LabLogger.Error("HammerDown: CASSIE play failed: " + ex.Message);
            }
        }

        private string ResolvePluginRelativePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
                return relativePath;

            // Try plugin DLL directory first
            try
            {
                string location = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location))
                {
                    string dllDir = Path.GetDirectoryName(location);
                    string combined = Path.Combine(dllDir, relativePath);
                    if (File.Exists(combined))
                        return Path.GetFullPath(combined);
                }
            }
            catch
            {
                // fall through
            }

            // Fallback: resolve relative to current directory
            string fallback = Path.Combine(Directory.GetCurrentDirectory(), relativePath);
            return Path.GetFullPath(fallback);
        }
    }
}
