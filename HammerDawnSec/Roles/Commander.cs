using InventorySystem.Items.MicroHID.Modules;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using System;
using System.Linq;

namespace HammerDawnSec.Roles
    {
    public class Commander : CustomRole
        {
        public override string Name { get; set; } = "Nu-7 落锤 指挥官";
        public override float MaxHealth { get; set; } = 120f;
        public override RoleTypeId Role { get; set; } = RoleTypeId.NtfCaptain;
        public bool AbilityUsed { get; set; }
        public ushort RadioItemId { get; set; } = 0;
        public override void ShowMessage(Player player)
            {
            player.SendHint($"<size=15>你是</size>\n<size=35>{this.Name}</size>\n<size=20>任务：保护O4指挥官</size>\n丢弃对讲机获得电炮和100AHP。", 10f);
            }
        protected override void RoleAdded(Player player)
            {
            base.RoleAdded(player);
            AbilityUsed = false;
            Item radio = player.Items.FirstOrDefault(r => r.Type == ItemType.Radio);
            RadioItemId = radio != null ? radio.Serial : (ushort)0;
            }
        protected override void RoleRemoved(Player player)
            {
            base.RoleRemoved(player);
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
            if (Check(ev.Player) && ev.Item.Type == ItemType.Radio && ev.Item.Serial == RadioItemId)
                {
                ev.IsAllowed = false;
                if (AbilityUsed)
                    {
                    ev.Player.SendBroadcast("<color=#F09B59>落锤指挥官技能已经使用过。</color>", 1);
                    return;
                    }
                AbilityUsed = true;
                Ability(ev.Player, ev.Item);
                }
            }
        private void Ability(Player player, Item radio)
            {
            player.RemoveItem(radio);
            player.AddItem(ItemType.ParticleDisruptor);
            float ahp = HammerDownPlugin.Instance != null
                ? HammerDownPlugin.Instance.Config.HammerCommanderArtificialHealth
                : 100f;
            player.MaxArtificialHealth = Math.Max(player.MaxArtificialHealth, ahp);
            player.ArtificialHealth = ahp;
            player.SendHint($"已授权电炮\nAHP已稳定至 {ahp:0}", 6f);
            }
        }
    }
