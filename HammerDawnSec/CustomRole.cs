using LabApi.Features.Wrappers;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace HammerDawnSec
    {
    public abstract class CustomRole
        {
        public abstract string Name { get; set; }
        public abstract float MaxHealth { get; set; }
        public abstract RoleTypeId Role { get; set; }
        public static Dictionary<uint, CustomRole> TrackedPlayers = new();
        private static readonly Dictionary<uint, GameObject> HeadLights = new();
        public virtual void ShowMessage(Player player)
            {
            player.SendHint($"<size=15>你是</size>\n<size=35>{this.Name}</size>\n<size=20>完成您的作战任务</size>", 10f);
            }
        public virtual void AddRole(Player player)
            {
            if (TrackedPlayers.ContainsKey(player.NetworkId))
                {
                TrackedPlayers[player.NetworkId].RemoveRole(player);
                TrackedPlayers.Remove(player.NetworkId);
                }
            TrackedPlayers[player.NetworkId] = this;
            player.SetRole(this.Role, RoleChangeReason.Respawn);
            player.CustomInfo = this.Name;
            player.MaxHealth = this.MaxHealth;
            player.Health = this.MaxHealth;
            ShowMessage(player);
            SubscribeEvents();
            EnsureHeadLight(player);
            RoleAdded(player);
            }
        protected virtual void RoleAdded(Player player)
            {
            }
        protected virtual void SubscribeEvents()
            {
            LabApi.Events.Handlers.PlayerEvents.Death += OnPlayerDeath;
            LabApi.Events.Handlers.PlayerEvents.ChangingRole += (ev) =>
                {
                if (TrackedPlayers.ContainsKey(ev.Player.NetworkId) && ev.ChangeReason != RoleChangeReason.Died && ev.ChangeReason != RoleChangeReason.Respawn)
                    {
                    RemoveRole(ev.Player);
                    }
                };
            }
        public virtual void RemoveRole(Player player)
            {
            if (!TrackedPlayers.ContainsKey(player.NetworkId))
                return;
            RemoveHeadLight(player);
            if (player.IsAlive)
                player.SetRole(RoleTypeId.Spectator, RoleChangeReason.Died);
            TrackedPlayers.Remove(player.NetworkId);
            player.CustomInfo = string.Empty;
            UnsubscribeEvents();
            RoleRemoved(player);
            }
        protected virtual void RoleRemoved(Player player)
            {
            }
        protected virtual void UnsubscribeEvents()
            {
            LabApi.Events.Handlers.PlayerEvents.Death -= OnPlayerDeath;
            }
        private void OnPlayerDeath(LabApi.Events.Arguments.PlayerEvents.PlayerDeathEventArgs ev)
            {
            if (TrackedPlayers.ContainsKey(ev.Player.NetworkId))
                {
                RemoveRole(ev.Player);
                }
            }
        public bool Check(Player player)
            {
            return TrackedPlayers.ContainsKey(player.NetworkId) && TrackedPlayers[player.NetworkId] == this;
            }
        private static void EnsureHeadLight(Player player)
            {
            if (player == null || !player.IsAlive)
                return;

            Config config = HammerDownPlugin.Instance != null ? HammerDownPlugin.Instance.Config : new Config();
            if (!config.EnableHammerHeadLight)
                {
                RemoveHeadLight(player);
                return;
                }

            if (HeadLights.TryGetValue(player.NetworkId, out GameObject existingLight))
                {
                UpdateHeadLightTransform(player, existingLight, config);
                return;
                }

            GameObject lightObject = new GameObject($"HammerHeadLight_{player.NetworkId}");
            Light pointLight = lightObject.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.shadows = LightShadows.None;
            pointLight.intensity = Math.Max(0f, config.HammerHeadLightIntensity);
            pointLight.range = Math.Max(0.1f, config.HammerHeadLightRange);
            pointLight.color = ParseColor(config.HammerHeadLightColor);
            HeadLightFollower follower = lightObject.AddComponent<HeadLightFollower>();
            follower.Initialize(player, config.HammerHeadLightHeightOffset);
            UpdateHeadLightTransform(player, lightObject, config);
            HeadLights[player.NetworkId] = lightObject;
            }
        private static void RemoveHeadLight(Player player)
            {
            if (player == null)
                return;

            if (!HeadLights.TryGetValue(player.NetworkId, out GameObject lightObject))
                return;

            HeadLights.Remove(player.NetworkId);
            if (lightObject != null)
                UnityEngine.Object.Destroy(lightObject);
            }
        private static void UpdateHeadLightTransform(Player player, GameObject lightObject, Config config)
            {
            if (player == null || lightObject == null)
                return;

            Vector3 offset = Vector3.up * Math.Max(0f, config.HammerHeadLightHeightOffset);
            lightObject.transform.position = player.Position + offset;
            }
        private static Color ParseColor(string htmlColor)
            {
            if (!string.IsNullOrWhiteSpace(htmlColor) && ColorUtility.TryParseHtmlString(htmlColor, out Color color))
                return color;

            return new Color32(0x2F, 0x6C, 0xFF, 0xFF);
            }
        private sealed class HeadLightFollower : MonoBehaviour
            {
            private Player trackedPlayer;
            private float heightOffset;
            public void Initialize(Player player, float heightOffset)
                {
                trackedPlayer = player;
                this.heightOffset = Math.Max(0f, heightOffset);
                }
            private void Update()
                {
                if (trackedPlayer == null || !trackedPlayer.IsAlive || !TrackedPlayers.ContainsKey(trackedPlayer.NetworkId))
                    {
                    UnityEngine.Object.Destroy(gameObject);
                    return;
                    }

                transform.position = trackedPlayer.Position + (Vector3.up * heightOffset);
                }
            }
        }
    }
