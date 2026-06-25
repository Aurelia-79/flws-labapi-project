using LabApi.Features.Wrappers;
using PlayerRoles;
using System;

namespace HammerDawnSec.Roles
    {
    public class Private : CustomRole
        {
        public override string Name { get; set; } = "Nu-7 落锤 列兵";
        public override float MaxHealth { get; set; } = 110f;
        public override RoleTypeId Role { get; set; } = RoleTypeId.NtfPrivate;

        public override void ShowMessage(Player player)
            {
            player.SendHint($"<size=15>你是</size>\n<size=35>{this.Name}</size>\n<size=20>任务：保护O4指挥官</size>", 10f);
            }

        protected override void RoleAdded(Player player)
            {
            base.RoleAdded(player);
            Config config = HammerDownPlugin.Instance != null ? HammerDownPlugin.Instance.Config : new Config();
            player.MaxHealth = Math.Max(player.MaxHealth, config.HammerSoldierMaxHealth);
            player.Health = player.MaxHealth;
            player.AddItem(ItemType.GrenadeHE);
            }
        }
    }
