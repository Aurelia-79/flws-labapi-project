using System.Collections.Generic;
using System.ComponentModel;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using PlayerRoles;

namespace RedRightHandAlpha1
{
    public sealed class Alpha1Config
    {
        // ════════════════════════════════════════════════════════
        // 音乐和入口
        // ════════════════════════════════════════════════════════

        [Description("Alpha-1 入场音乐是否启用。")]
        public bool EntryMusicEnabled { get; set; } = true;

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Alpha-1 入场音乐的 .ogg 文件路径，相对路径从插件 DLL 目录解析。")]
        public string EntryMusicFilePath { get; set; } = "alpha1_entry.ogg";

        [Description("入场音乐播报者的 Dummy ID。")]
        public int EntryMusicDummyId { get; set; } = 4101;

        [Description("入场音乐播报者的 Dummy 名称。")]
        public string EntryMusicDummyName { get; set; } = "Alpha-1 Red Right Hand";

        [Description("入场音乐音量（0-1）。")]
        public float EntryMusicVolume { get; set; } = 1f;

        [Description("入场音乐是否循环播放。")]
        public bool EntryMusicLoop { get; set; } = false;

        // ════════════════════════════════════════════════════════
        // CASSIE 广播（仅对 Alpha-1 成员可见）
        // ════════════════════════════════════════════════════════

        [Description("CASSIE 广播是否启用（仅发送给 A1 成员）。")]
        public bool CassieEnabled { get; set; } = true;

        [Description("CASSIE 广播消息文本。")]
        public string CassieMessage { get; set; } = "ATTENTION ALL PERSONNEL UNAUTHORIZED ALPHA 1 UNIT DETECTED SECURITY PROTOCOL LOCKDOWN";

        [Description("CASSIE 广播副标题文本。")]
        public string CassieSubtitle { get; set; } = "<color=#B00020><b>设施安保警报：未经授权的 Alpha-1 单位已进入 Site-02。</b></color>\n<color=#FFFFFF>该小队身份未获基金会指挥链确认。所有人员立即保护机密文件，避免单独接触。</color>";

        // ════════════════════════════════════════════════════════
        // HSM 提示相关配置
        // ════════════════════════════════════════════════════════

        [Description("角色生成时 HSM 提示持续时间（秒）。")]
        public float RoleHintDurationSeconds { get; set; } = 10f;

        [Description("角色生成时 HSM 提示字体大小。")]
        public int RoleHintFontSize { get; set; } = 26;

        [Description("角色生成时 HSM 提示 Y 坐标。")]
        public float RoleHintYCoordinate { get; set; } = 760f;

        [Description("临时 HSM 提示持续时间（秒）。")]
        public float TemporaryHintDurationSeconds { get; set; } = 7f;

        [Description("临时 HSM 提示字体大小。")]
        public int TemporaryHintFontSize { get; set; } = 24;

        [Description("临时 HSM 提示 Y 坐标。")]
        public float TemporaryHintYCoordinate { get; set; } = 610f;

        [Description("撤离点 HSM 提示字体大小。")]
        public int EvacHintFontSize { get; set; } = 26;

        [Description("撤离点 HSM 提示 Y 坐标。")]
        public float EvacHintYCoordinate { get; set; } = 180f;

        [Description("武器持有提示持续时间（秒）。")]
        public float HeldWeaponHintDurationSeconds { get; set; } = 4f;

        [Description("技能相关 HSM 提示字体大小。")]
        public int SkillHintFontSize { get; set; } = 24;

        [Description("技能相关 HSM 提示 Y 坐标。")]
        public float SkillHintYCoordinate { get; set; } = 550f;

        [Description("技能扫描结果右侧 HSM 提示字体大小。")]
        public int ScanResultFontSize { get; set; } = 22;

        [Description("技能扫描结果右侧 HSM 提示 Y 坐标（顶部起始）。")]
        public float ScanResultYCoordinate { get; set; } = 200f;

        // ════════════════════════════════════════════════════════
        // 广播和核弹相关
        // ════════════════════════════════════════════════════════

        [Description("全服广播消息显示持续时间（秒）。")]
        public ushort BroadcastDurationSeconds { get; set; } = 8;

        [Description("基金会单位在游戏开始多少秒内禁止开启核弹。")]
        public float WarheadFoundationBlockSeconds { get; set; } = 360f;

        [Description("基金会单位在禁止期间尝试开启核弹时的提示文本。")]
        public string WarheadBlockedHintText { get; set; } = "基金会单位禁止在游戏时长6分钟前开启核弹。";

        // ════════════════════════════════════════════════════════
        // 撤离点相关
        // ════════════════════════════════════════════════════════

        [Description("撤离点1分钟前通知消息文本。")]
        public string OneMinuteEvacuationMessage { get; set; } = "CI装甲车已抵达A门撤离点，Alpha-1可前往撤离。持文件者必须撤离。";

        [Description("撤离倒计时显示文本模板（{0}=剩余秒数）。")]
        public string EvacuationCountdownText { get; set; } = "你将在{0}秒后从A门撤离点撤离";

        [Description("玩家撤离时的提示文本。")]
        public string EvacuatedText { get; set; } = "Alpha-1已从A门撤离点撤离。";

        [Description("文件被夺取时的提示文本。")]
        public string FileCapturedText { get; set; } = "叛逃红右手已夺取目标文件，投名状已完成。";

        [Description("持有文件时提醒前往撤离点的文本。")]
        public string FileRequiredText { get; set; } = "你持有目标文件，必须前往A门撤离点撤离。";

        [Description("玩家夺取文件后的提示文本。")]
        public string FilePickupHintText { get; set; } = "你已夺取目标文件\n紧急疏散时必须前往A门撤离点。";

        // 撤离区域坐标和参数
        [Description("A门撤离点检查间隔（秒）。")]
        public float EvacuationCheckIntervalSeconds { get; set; } = 0.25f;

        [Description("A门撤离区域中心 X 坐标。")]
        public float GateAEvacuationCenterX { get; set; } = -40f;

        [Description("A门撤离区域中心 Y 坐标。")]
        public float GateAEvacuationCenterY { get; set; } = 291f;

        [Description("A门撤离区域 Z 坐标下限。")]
        public float GateAEvacuationMinZ { get; set; } = -37f;

        [Description("A门撤离区域 Z 坐标上限。")]
        public float GateAEvacuationMaxZ { get; set; } = 35f;

        [Description("A门撤离区域 X 轴容差。")]
        public float GateAEvacuationXTolerance { get; set; } = 3f;

        [Description("A门撤离区域 Y 轴容差。")]
        public float GateAEvacuationYTolerance { get; set; } = 2f;

        [Description("A门撤离区域内需要停留的时间（秒）。")]
        public float GateAEvacuationRequiredSeconds { get; set; } = 10f;

        [Description("A1 成员生成时的间距。")]
        public float Alpha1SpawnSpacing { get; set; } = 0.8f;

        // ════════════════════════════════════════════════════════
        // 支线任务文本
        // ════════════════════════════════════════════════════════

        [Description("防空代码支线完成文本。")]
        public string AaCodeCompleteText { get; set; } = "Alpha-1已夺取基金会防空系统代码。";

        [Description("防空关闭支线完成文本。")]
        public string AaShutdownCompleteText { get; set; } = "Alpha-1已在A门接待处关闭防空系统。VDV支援本版未启用。";

        [Description("广播室支线完成文本。")]
        public string BroadcastCompleteText { get; set; } = "Alpha-1已炸毁广播室。";

        // ════════════════════════════════════════════════════════
        // 人质 / 经验系统文本
        // ════════════════════════════════════════════════════════

        [Description("O4 / 设施主管文件掉落提示文本。")]
        public string FileDropBroadcastText { get; set; } = "目标文件已掉落，Alpha-1可夺取文件。";

        [Description("人质被捆绑后禁止 CI 击杀的警告文本。")]
        public string HostageProtectedHintText { get; set; } = "该目标是A1的人质，禁止击杀！";

        [Description("人质撤离奖励描述（{0}=经验数值）。")]
        public string HostageEvacuationRewardText { get; set; } = "人质撤离成功，所有A1成员+{0}经验！";

        // ════════════════════════════════════════════════════════
        // C4 炸弹系统
        // ════════════════════════════════════════════════════════

        [Description("C4 炸弹倒计时秒数。")]
        public float C4CountdownSeconds { get; set; } = 60f;

        [Description("C4 部署后对所有基金会成员的提示文本。")]
        public string C4PlantedHintText { get; set; } = "广播室被未知人员部署了炸弹";

        [Description("C4 爆炸后广播室被炸毁的提示文本。")]
        public string C4DetonatedBroadcastText { get; set; } = "广播室被炸毁了！";

        [Description("C4 爆炸后处死广播室内玩家的死亡原因文本。")]
        public string C4KillReason { get; set; } = "死于C4爆炸";

        [Description("C4 爆炸后每个 A1 成员获得的经验值。")]
        public int C4ExperienceReward { get; set; } = 200;

        [Description("C4 倒计时中显示给 A1 成员的提示文本（{0}=剩余秒数）。")]
        public string C4CountdownText { get; set; } = "C4倒计时：{0}秒";

        // ════════════════════════════════════════════════════════
        // 狙击手射击间隔
        // ════════════════════════════════════════════════════════

        [Description("狙击手射击冷却间隔（秒）。")]
        public float SniperFireCooldownSeconds { get; set; } = 5f;

        // ════════════════════════════════════════════════════════
        // O4 指挥官文件 - O1 证据文件格式的对讲机内容
        // ════════════════════════════════════════════════════════

        [Description("O4 指挥官文件（Radio 对讲机中的 O4-O5 通讯内容）。")]
        public string O4FileText { get; set; } = "**【O4指挥官与O5-▇的内部通讯】**\n**内容已加密，检测到未知人员破解加密，内容将在1分钟后自动销毁**\n**权限已验证，欢迎您，O5-▇的Alpha-1小队**\n[**▇▇▇▇▇**：大人，请问您为什么要下放我对落锤的控制权？所有落锤放到我手底下都很--]\n[**O5-▇**：为什么把大部分落锤调走你无需多问，他们比起放在你手底下日渐衰落不如让他们最后一搏]\n[**▇▇▇▇▇**：突袭混沌分裂者？大人！这是自杀式行动！他们肯定会死！]\n[**O5-▇**：他们的死是值得的，基金会会铭记他们。我们必须重创一次混沌分裂者，不然日后不得安宁]\n[**▇▇▇▇▇**：可是...]\n[**O5-▇**：够了，一切都已经决定了，我不希望再听见你有任何反驳的声音。你别以为我不知道你到底是担心什么，你只是怕帮你擦屁股的黑手套消失之后会被委员会逮捕而已。7月13日我们就会正式对混沌分裂者发起突袭，你还在你掌控的临时落锤分队必须听令跟随进攻，我们在混沌分裂者内部安插了间谍，代码-消杀，灭菌。这是O5对混沌分裂者发起突袭之前最后一次与你的通讯]";

        [Description("拾取 O4 文件后显示的提示文本前缀。")]
        public string O4FilePickupPrefix { get; set; } = "你已获取O4指挥官与O5-▇的内部通讯文件";

        // ════════════════════════════════════════════════════════
        // 技能提示文本
        // ════════════════════════════════════════════════════════

        [Description("指挥官鼓舞士气技能的激活提示。")]
        public string CommanderSkillActivationHint { get; set; } = "鼓舞士气已激活！周围CI单位获得35护盾。";

        [Description("指挥官鼓舞士气技能的冷却提示模板（{0}=剩余秒数）。")]
        public string CommanderSkillCooldownHint { get; set; } = "鼓舞士气冷却中：{0}秒";

        [Description("指挥官技能影响到的 CI 单位上方提示文本。")]
        public string CommanderBuffRecipientHint { get; set; } = "你受到了来自A1指挥官的鼓舞";

        [Description("重装能量弹药技能的激活提示。")]
        public string HeavySkillActivationHint { get; set; } = "能量弹药已启用，倒计时5s";

        [Description("重装能量弹药技能的冷却提示模板（{0}=剩余秒数）。")]
        public string HeavySkillCooldownHint { get; set; } = "能量弹药冷却中：{0}秒";

        [Description("重装能量弹药次数用尽的提示文本。")]
        public string HeavySkillExhaustedHint { get; set; } = "能量弹药已用尽（每局3次）";

        [Description("战斗专家扫描技能的激活提示。")]
        public string SpecialistSkillActivationHint { get; set; } = "人员扫描目镜已启用，持续30s";

        [Description("战斗专家扫描技能的冷却提示模板（{0}=剩余秒数）。")]
        public string SpecialistSkillCooldownHint { get; set; } = "扫描目镜冷却中：{0}秒";

        // ════════════════════════════════════════════════════════
        // Alpha-1 角色配置
        // ════════════════════════════════════════════════════════

        [Description("Alpha-1 指挥官配置。")]
        public Alpha1Loadout Commander { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 指挥官",
            Role = RoleTypeId.ChaosRepressor,
            Health = 150f,
            DamageResistance = 0.8f,
            Items = new List<ItemType> { ItemType.ArmorHeavy, ItemType.KeycardChaosInsurgency, ItemType.GunFRMG0, ItemType.Adrenaline, ItemType.Medkit, ItemType.Painkillers, ItemType.Jailbird },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 120 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 指挥官\n你们在O5-▇指派你们执行任务时叛逃了混沌分裂者，为夺取混沌分裂者信任你们的目标是突袭site-02夺取，设施主管与o4指挥官的文件，指挥你的队员完成任务",
            Skill = new SkillDefinition
            {
                Name = "鼓舞士气",
                CooldownSeconds = 75f,
                DurationSeconds = 20f,
                MaxUsesPerRound = 0,
                ActivationHintSelf = "鼓舞士气已激活！周围CI单位获得35护盾。",
                CooldownHintText = "鼓舞士气冷却中：{0}秒",
                SssHotkeyId = "a1_commander_skill"
            }
        };

        [Description("Alpha-1 重装配置。")]
        public Alpha1Loadout Heavy { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 重装",
            Role = RoleTypeId.ChaosMarauder,
            Health = 175f,
            DamageResistance = 0.7f,
            Items = new List<ItemType> { ItemType.ArmorHeavy, ItemType.KeycardChaosInsurgency, ItemType.GunLogicer, ItemType.Adrenaline, ItemType.Medkit, ItemType.SCP1853 },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo762x39, 180 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 重装\n你的机枪可临时更换能量弹药无视所有护甲与抗性减伤。听从指挥官的命令，夺取文件完成任务",
            Skill = new SkillDefinition
            {
                Name = "能量弹药",
                CooldownSeconds = 30f,
                DurationSeconds = 5f,
                MaxUsesPerRound = 3,
                ActivationHintSelf = "能量弹药已启用，倒计时5s",
                CooldownHintText = "能量弹药冷却中：{0}秒",
                SssHotkeyId = "a1_heavy_skill"
            }
        };

        [Description("Alpha-1 战斗专家配置。")]
        public Alpha1Loadout Specialist { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 战斗专家",
            Role = RoleTypeId.ChaosRepressor,
            Health = 120f,
            DamageResistance = 0.75f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardChaosInsurgency, ItemType.GunE11SR, ItemType.Adrenaline, ItemType.Medkit, ItemType.Painkillers, ItemType.SCP207 },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 120 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 战斗专家\n身为Alpha-1的战斗专家，你拥有独一无二的人员扫描目镜，利用好它。听从指挥官的命令，夺取文件完成任务",
            Skill = new SkillDefinition
            {
                Name = "人员扫描目镜",
                CooldownSeconds = 120f,
                DurationSeconds = 30f,
                MaxUsesPerRound = 0,
                ActivationHintSelf = "人员扫描目镜已启用，持续30s",
                CooldownHintText = "扫描目镜冷却中：{0}秒",
                SssHotkeyId = "a1_specialist_skill"
            }
        };

        [Description("Alpha-1 精确射手配置。")]
        public Alpha1Loadout Marksman { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 精确射手",
            Role = RoleTypeId.ChaosRifleman,
            Health = 125f,
            DamageResistance = 0.85f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardChaosInsurgency, ItemType.GunE11SR, ItemType.Medkit, ItemType.Painkillers },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 120 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 精确射手\n你的特制步枪伤害极高，它将发挥巨大作用。听从指挥官的命令，夺取文件完成任务",
            HeldWeaponHintText = "你持有的是Alpha1的特制步枪，伤害更高",
            HasCustomWeapon = true,
            CustomWeaponDamage = 50f
        };

        [Description("Alpha-1 狙击手配置。")]
        public Alpha1Loadout Sniper { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 狙击手",
            Role = RoleTypeId.ChaosConscript,
            Health = 100f,
            DamageResistance = 0.8f,
            Items = new List<ItemType> { ItemType.ArmorHeavy, ItemType.KeycardChaosInsurgency, ItemType.GunE11SR, ItemType.Medkit },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo556x45, 5 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 狙击手\n作为狙击手，你的狙击步枪伤害极高。同时你有奉献精神，你无需指挥官的命令便可以在地表a桥逗留，紧急疏散时你可选择在地表a桥能撤不撤掩护大部队撤离。掩护好你的小队撤离",
            HeldWeaponHintText = "你持有的是Alpha1的狙击枪，开枪后有拉栓延迟才能开第二枪，伤害极高",
            HasCustomWeapon = true,
            CustomWeaponDamage = 150f
        };

        [Description("Alpha-1 士兵配置。")]
        public Alpha1Loadout Soldier { get; set; } = new Alpha1Loadout
        {
            DisplayName = "Alpha-1 士兵",
            Role = RoleTypeId.ChaosRifleman,
            Health = 110f,
            DamageResistance = 0.85f,
            Items = new List<ItemType> { ItemType.ArmorCombat, ItemType.KeycardChaosInsurgency, ItemType.GunAK, ItemType.Medkit, ItemType.Painkillers },
            Ammo = new Dictionary<ItemType, ushort> { { ItemType.Ammo762x39, 120 } },
            HintText = "你是 分裂者Alpha-1\"红右手\" 士兵\n你跟随指挥官叛逃混沌分裂者，听从指挥官的命令，夺取文件完成任务"
        };
    }
}