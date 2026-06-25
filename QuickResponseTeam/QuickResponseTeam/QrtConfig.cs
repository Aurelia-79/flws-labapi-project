using System.Collections.Generic;
using System.ComponentModel;
using InventorySystem.Items;
using PlayerRoles;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace QuickResponseTeam
{
    public sealed class QrtConfig
    {
        public bool EntryMusicEnabled { get; set; } = true;

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        public string EntryMusicFilePath { get; set; } = "qrt_entry.ogg";

        public int EntryMusicDummyId { get; set; } = 4201;
        public string EntryMusicDummyName { get; set; } = "Quick Response Team";
        public float EntryMusicVolume { get; set; } = 1f;
        public bool EntryMusicLoop { get; set; } = false;

        public bool CassieDisplayEnabled { get; set; } = true;
        public ushort CassieDisplayDurationSeconds { get; set; } = 24;
        public string CassieTtsMessage { get; set; } = ". . . . . . .";
        public string CassieSubtitle { get; set; } = "<color=#2F6CFF><b>快速反应小组 QRT 已部署</b></color>\n<color=#FFFFFF>设施主管安保协议已启动，请基金会人员配合护送并封锁交战区域。</color>";

        public float RoleHintDurationSeconds { get; set; } = 10f;
        public int RoleHintFontSize { get; set; } = 26;
        public float RoleHintYCoordinate { get; set; } = 760f;
        public float TemporaryHintDurationSeconds { get; set; } = 7f;
        public int TemporaryHintFontSize { get; set; } = 24;
        public float TemporaryHintYCoordinate { get; set; } = 610f;
        public ushort BroadcastDurationSeconds { get; set; } = 8;

        [Description("Facility director must call QRT before warhead detonation enters its last minute.")]
        public float DirectorReminderIntervalSeconds { get; set; } = 15f;
        public string DirectorCustomInfo { get; set; } = "设施主管";
        public string DirectorHintText { get; set; } = "你是设施主管\n紧急疏散前必须丢弃对讲机呼叫一波QRT。";
        public string DirectorQrtCalledText { get; set; } = "设施主管已呼叫QRT。";
        public string DirectorMustCallQrtText { get; set; } = "紧急疏散前你必须呼叫一波QRT：丢弃对讲机。";
        public bool DirectorCustomKeycardEnabled { get; set; } = true;
        public string DirectorKeycardItemName { get; set; } = "Omini权限卡";
        public string DirectorKeycardHolderName { get; set; } = "设施主管";
        public string DirectorKeycardLabel { get; set; } = "Omini";
        public int DirectorKeycardContainmentLevel { get; set; } = 3;
        public int DirectorKeycardArmoryLevel { get; set; } = 3;
        public int DirectorKeycardAdminLevel { get; set; } = 1;
        public string DirectorKeycardPrimaryColor { get; set; } = "#faebd7";
        public string DirectorKeycardPermissionColor { get; set; } = "#000000";
        public string DirectorKeycardLabelColor { get; set; } = "#000000";
        public byte DirectorKeycardWearLevel { get; set; } = 3;
        public string QrtSpawnRoomName { get; set; } = "EzRedroom";
        public float QrtSpawnHeightOffset { get; set; } = 1f;
        public float QrtSpawnSpacing { get; set; } = 0.8f;

        public QrtLoadout Soldier { get; set; } = new QrtLoadout
        {
            DisplayName = "QRT 士兵",
            Role = RoleTypeId.FacilityGuard,
            Health = 100f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardMTFPrivate, ItemType.GunCrossvec, ItemType.Medkit },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } },
            HintText = "你是QRT士兵\n任务：保护设施主管并反制Alpha-1。"
        };

        public QrtLoadout Medic { get; set; } = new QrtLoadout
        {
            DisplayName = "QRT 医疗兵",
            Role = RoleTypeId.FacilityGuard,
            Health = 120f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardMTFPrivate, ItemType.GunCrossvec, ItemType.Medkit, ItemType.Medkit, ItemType.Painkillers },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo9x19, 120 } },
            HintText = "你是QRT医疗兵\n任务：维持QRT战斗力并保护设施主管。"
        };

        public QrtLoadout Commander { get; set; } = new QrtLoadout
        {
            DisplayName = "QRT 指挥官",
            Role = RoleTypeId.FacilityGuard,
            Health = 125f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardMTFPrivate, ItemType.GunE11SR, ItemType.Medkit, ItemType.Painkillers, ItemType.Adrenaline },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 120 } },
            HintText = "你是QRT指挥官\n任务：指挥QRT保护设施主管。"
        };

        public QrtLoadout Gunner { get; set; } = new QrtLoadout
        {
            DisplayName = "QRT 机枪手",
            Role = RoleTypeId.FacilityGuard,
            Health = 150f,
            Items = new List<ItemType> { ItemType.ArmorHeavy, ItemType.KeycardMTFPrivate, ItemType.GunFRMG0, ItemType.Adrenaline, ItemType.Medkit, ItemType.Painkillers },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 150 } },
            HintText = "你是QRT机枪手\n任务：提供火力压制。"
        };
    }
}