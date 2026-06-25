using System.Collections.Generic;
using System.ComponentModel;
using InventorySystem.Items;
using PlayerRoles;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace NineTailFox
{
    public sealed class NtfConfig
    {
        // --- Spawn ---
        public float SpawnDelaySeconds { get; set; } = 180f;

        // --- Broadcast ---
        public bool BroadcastEnabled { get; set; } = true;
        public ushort BroadcastDurationSeconds { get; set; } = 10;
        public string BroadcastText { get; set; } = "<color=#2F6CFF>九尾狐特遣队已部署</color>";

        // --- Audio ---
        public bool EntryMusicEnabled { get; set; } = true;
        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        public string EntryMusicFilePath { get; set; } = "ntf_entry.ogg";
        public int EntryMusicDummyId { get; set; } = 4301;
        public string EntryMusicDummyName { get; set; } = "Nine Tail Fox";
        public float EntryMusicVolume { get; set; } = 1f;
        public bool EntryMusicLoop { get; set; } = false;

        // --- Hints ---
        public float RoleHintDurationSeconds { get; set; } = 5f;
        public int RoleHintFontSize { get; set; } = 26;
        public float RoleHintYCoordinate { get; set; } = 760f;
        public float TemporaryHintDurationSeconds { get; set; } = 3f;
        public int TemporaryHintFontSize { get; set; } = 24;
        public float TemporaryHintYCoordinate { get; set; } = 610f;

        // --- Skills ---
        public float SkillScpScanDuration { get; set; } = 30f;
        public float SkillScpScanCooldown { get; set; } = 120f;
        public float SkillThreatScanDuration { get; set; } = 20f;
        public float SkillThreatScanCooldown { get; set; } = 80f;
        public float SkillThreatScanRange { get; set; } = 30f;
        public float SkillBindRange { get; set; } = 10f;
        public float SkillBindDuration { get; set; } = 10f;
        public float SkillBindCooldown { get; set; } = 120f;

        // --- SSS ---
        public string SettingsHeader { get; set; } = "九尾狐技能按键";

        // --- Loadouts ---
        public NtfLoadout Commander { get; set; } = new NtfLoadout
        {
            DisplayName = "九尾狐 指挥官",
            Role = RoleTypeId.NtfCaptain,
            Health = 125f,
            Items = new List<ItemType>
            {
                ItemType.ArmorCombat,
                ItemType.KeycardMTFCaptain,
                ItemType.GunCrossvec,
                ItemType.Adrenaline,
                ItemType.Painkillers,
                ItemType.Painkillers,
                ItemType.Medkit
            },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } },
            HintText = "<b>九尾狐指挥官</b>\n[Z] 设施扫描 [X] 扫描未知"
        };

        public NtfLoadout CombatExpert { get; set; } = new NtfLoadout
        {
            DisplayName = "九尾狐 战斗专家",
            Role = RoleTypeId.NtfSergeant,
            Health = 120f,
            Items = new List<ItemType>
            {
                ItemType.ArmorCombat,
                ItemType.KeycardMTFOperative,
                ItemType.GunCrossvec,
                ItemType.Medkit,
                ItemType.Adrenaline
            },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } },
            HintText = "<b>九尾狐战斗专家</b>\n[X] 捆绑SCP（10m内禁锢10秒）"
        };

        public NtfLoadout Sniper { get; set; } = new NtfLoadout
        {
            DisplayName = "九尾狐 狙击手",
            Role = RoleTypeId.NtfPrivate,
            Health = 100f,
            Items = new List<ItemType>
            {
                ItemType.ArmorCombat,
                ItemType.KeycardMTFPrivate,
                ItemType.GunE11SR,
                ItemType.Medkit,
                ItemType.Painkillers
            },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 5 } },
            HintText = "<b>九尾狐狙击手</b>\nM82A1仅对SCP有效（300伤害/发）\n对人类无伤害"
        };

        public NtfLoadout Soldier { get; set; } = new NtfLoadout
        {
            DisplayName = "九尾狐 士兵",
            Role = RoleTypeId.NtfPrivate,
            Health = 100f,
            Items = new List<ItemType>
            {
                ItemType.ArmorCombat,
                ItemType.KeycardMTFPrivate,
                ItemType.GunCrossvec,
                ItemType.Medkit,
                ItemType.Painkillers
            },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } },
            HintText = "<b>九尾狐士兵</b>\n听从指挥官指令"
        };
    }
}
