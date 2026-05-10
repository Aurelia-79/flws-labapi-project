using JetBrains.Annotations;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HammerDawnSec
    {
    public class Config
        {
        [Description("刷新时的Cassie文本")]
        public string CassieText { get; set; } = "机动特遣队<color=#2F6CFF>nu-7</color>,代号<color=#2F6CFF>落锤</color已进入设施<split>基于此设施目前出现的<color=red>大规模收容失效</color><split><color=#2F6CFF>落锤</color>已取代<color=#0009FF>九尾狐</color>部署<split>请所有人员前往避难所，直到队员到达你的位置";
        [Description("刷新音频文件位置")]
        public string AudioFilePath { get; set; } = "D:/nu7_hammerdown.ogg";
        [Description("在第几波九尾狐常规波次增援中刷新")]
        public int NtfWavesBeforeRespawn { get; set; } = 3;
        [Description("自动替换常规九尾狐波次所需的最少局内玩家数。默认6表示必须超过5人；RA刷新不受限制。")]
        public int MinimumPlayersForAutomaticWave { get; set; } = 6;
        [Description("落锤指挥官丢弃对讲机后获得的AHP。")]
        public float HammerCommanderArtificialHealth { get; set; } = 100f;
        [Description("落锤中士丢弃对讲机技能冷却时间。")]
        public float HammerSergeantSkillCooldownSeconds { get; set; } = 30f;
        [Description("落锤中士丢弃对讲机技能半径。")]
        public float HammerSergeantSkillRadius { get; set; } = 3f;
        [Description("落锤中士致盲持续时间。")]
        public float HammerSergeantBlindDurationSeconds { get; set; } = 3f;
        [Description("落锤列兵最大生命值。")]
        public float HammerSoldierMaxHealth { get; set; } = 110f;
        [Description("物品生成坐标")]
        public float[] Position = { 132f, 295.7f, -35f };
        }
    }
