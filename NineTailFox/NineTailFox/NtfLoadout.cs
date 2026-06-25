using System.Collections.Generic;
using InventorySystem.Items;
using PlayerRoles;

namespace NineTailFox
{
    public sealed class NtfLoadout
    {
        public string DisplayName { get; set; } = "九尾狐士兵";
        public RoleTypeId Role { get; set; } = RoleTypeId.FacilityGuard;
        public float Health { get; set; } = 100f;
        public List<ItemType> Items { get; set; } = new List<ItemType>();
        public Dictionary<ItemType, ushort> Ammo { get; set; } = new Dictionary<ItemType, ushort>();
        public string HintText { get; set; } = string.Empty;
    }
}
