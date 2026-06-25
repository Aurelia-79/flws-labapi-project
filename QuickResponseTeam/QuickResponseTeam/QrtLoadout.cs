using System.Collections.Generic;
using InventorySystem.Items;
using PlayerRoles;

namespace QuickResponseTeam
{
    public sealed class QrtLoadout
    {
        public string DisplayName { get; set; }
        public RoleTypeId Role { get; set; }
        public float Health { get; set; }
        public List<ItemType> Items { get; set; }
        public Dictionary<ItemType, ushort> Ammo { get; set; }
        public string HintText { get; set; }

        public QrtLoadout()
        {
            DisplayName = "QRT";
            Role = RoleTypeId.FacilityGuard;
            Health = 100f;
            Items = new List<ItemType>();
            Ammo = new Dictionary<ItemType, ushort>();
            HintText = string.Empty;
        }
    }
}
