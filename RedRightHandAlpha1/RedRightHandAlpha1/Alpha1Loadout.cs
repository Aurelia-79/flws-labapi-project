using System.Collections.Generic;
using PlayerRoles;

namespace RedRightHandAlpha1
{
    /// <summary>
    /// 技能定义，用于描述一个角色技能的名称、冷却、持续时间和效果。
    /// </summary>
    public sealed class SkillDefinition
    {
        /// <summary>
        /// 技能名称（用于 HSM 提示显示）。
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 技能冷却时间（秒）。
        /// </summary>
        public float CooldownSeconds { get; set; }

        /// <summary>
        /// 技能效果持续时长（秒，0 表示瞬时）。
        /// </summary>
        public float DurationSeconds { get; set; }

        /// <summary>
        /// 每局最大使用次数（0 表示无限制）。
        /// </summary>
        public int MaxUsesPerRound { get; set; }

        /// <summary>
        /// 技能激活时对技能使用者的 HSM 提示文本。
        /// </summary>
        public string ActivationHintSelf { get; set; } = string.Empty;

        /// <summary>
        /// 技能冷却中的 HSM 提示文本模板（{0}=剩余秒数）。
        /// </summary>
        public string CooldownHintText { get; set; } = string.Empty;

        /// <summary>
        /// SSS 热键绑定 ID（供 SSS HudSettings 识别）。
        /// </summary>
        public string SssHotkeyId { get; set; } = string.Empty;

        public SkillDefinition()
        {
        }
    }

    public sealed class Alpha1Loadout
    {
        /// <summary>
        /// 角色显示名称。
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// 使用的混沌分裂者伪装角色类型。
        /// </summary>
        public RoleTypeId Role { get; set; }

        /// <summary>
        /// 最大生命值。
        /// </summary>
        public float Health { get; set; }

        /// <summary>
        /// 伤害抗性倍率（1.0=无抗性，0.7=减免30%伤害）。
        /// </summary>
        public float DamageResistance { get; set; } = 1.0f;

        /// <summary>
        /// 生成时装备的物品列表。
        /// </summary>
        public List<ItemType> Items { get; set; }

        /// <summary>
        /// 弹药配给（弹药类型 → 数量）。
        /// </summary>
        public Dictionary<ItemType, ushort> Ammo { get; set; }

        /// <summary>
        /// 角色生成时显示的 HSM 角色提示文本。
        /// </summary>
        public string HintText { get; set; }

        /// <summary>
        /// 手持特制武器时显示的 HSM 提示文本（空字符串表示无特殊提示）。
        /// </summary>
        public string HeldWeaponHintText { get; set; } = string.Empty;

        /// <summary>
        /// 角色专属技能（可为 null 表示无技能）。
        /// </summary>
        public SkillDefinition Skill { get; set; }

        /// <summary>
        /// 是否拥有特制武器（需要追踪 serial 来修改伤害）。
        /// </summary>
        public bool HasCustomWeapon { get; set; }

        /// <summary>
        /// 特制武器的伤害值（0 表示使用默认伤害）。
        /// </summary>
        public float CustomWeaponDamage { get; set; }

        public Alpha1Loadout()
        {
            DisplayName = "Alpha-1";
            Role = RoleTypeId.ChaosRifleman;
            Health = 100f;
            DamageResistance = 1.0f;
            Items = new List<ItemType>();
            Ammo = new Dictionary<ItemType, ushort>();
            HintText = string.Empty;
            HeldWeaponHintText = string.Empty;
            Skill = null;
            HasCustomWeapon = false;
            CustomWeaponDamage = 0f;
        }
    }
}