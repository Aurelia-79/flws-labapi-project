using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using System;
using System.Linq;
using UnityEngine;

namespace HammerDawnSec.Roles
    {
    public class Sergeant : CustomRole
        {
        public override string Name { get; set; } = "Nu-7 落锤 中士";
        public override float MaxHealth { get; set; } = 110f;
        public override RoleTypeId Role { get; set; } = RoleTypeId.NtfSergeant;
        public ushort RadioItemId { get; set; } = 0;
        private float cooldownUntil;

        public override void ShowMessage(Player player)
            {
            player.SendHint($"<size=15>你是</size>\n<size=35>{this.Name}</size>\n<size=20>任务：保护O4指挥官</size>\n丢弃对讲机致盲周围敌对目标。", 10f);
            }

        protected override void RoleAdded(Player player)
            {
            base.RoleAdded(player);
            Item radio = player.Items.FirstOrDefault(r => r.Type == ItemType.Radio);
            RadioItemId = radio != null ? radio.Serial : (ushort)0;
            cooldownUntil = 0f;
            }

        protected override void SubscribeEvents()
            {
            base.SubscribeEvents();
            LabApi.Events.Handlers.PlayerEvents.DroppingItem += OnDroppingItem;
            }

        protected override void UnsubscribeEvents()
            {
            base.UnsubscribeEvents();
            LabApi.Events.Handlers.PlayerEvents.DroppingItem -= OnDroppingItem;
            }

        private void OnDroppingItem(PlayerDroppingItemEventArgs ev)
            {
            if (ev == null || ev.Player == null || ev.Item == null)
                {
                return;
                }

            if (!Check(ev.Player) || ev.Item.Type != ItemType.Radio || ev.Item.Serial != RadioItemId)
                {
                return;
                }

            ev.IsAllowed = false;
            Config config = HammerDownPlugin.Instance != null ? HammerDownPlugin.Instance.Config : new Config();
            float now = Time.time;
            if (cooldownUntil > now)
                {
                ev.Player.SendBroadcast($"<color=#F09B59>技能冷却中：{Math.Ceiling(cooldownUntil - now)}秒</color>", 1);
                return;
                }

            BlindTargets(ev.Player, ev.Item, config);
            cooldownUntil = now + Math.Max(0f, config.HammerSergeantSkillCooldownSeconds);
            }

        private void BlindTargets(Player player, Item radio, Config config)
            {
            player.RemoveItem(radio);

            int affected = 0;
            float radiusSquared = config.HammerSergeantSkillRadius * config.HammerSergeantSkillRadius;
            foreach (Player target in Player.ReadyList)
                {
                if (target == null || !target.IsAlive || target == player)
                    {
                    continue;
                    }

                if (!target.IsSCP && !target.IsChaos)
                    {
                    continue;
                    }

                if ((target.Position - player.Position).sqrMagnitude > radiusSquared)
                    {
                    continue;
                    }

                target.EnableEffect<Flashed>(1, config.HammerSergeantBlindDurationSeconds, true);
                affected++;
                }

            player.SendHint($"闪光压制已释放\n影响目标：{affected}", 6f);
            }
        }
    }
