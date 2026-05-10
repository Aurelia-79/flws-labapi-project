using LabApi.Features.Wrappers;
using PlayerRoles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HammerDawnSec
    {
    public abstract class CustomRole
        {
        public abstract string Name { get; set; }
        public abstract float MaxHealth { get; set; }
        public abstract RoleTypeId Role { get; set; }
        public static Dictionary<uint, CustomRole> TrackedPlayers = new();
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
        }
    }
