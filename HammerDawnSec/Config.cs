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

        [Description("\u662f\u5426\u64ad\u653e\u5165\u573aCASSIE\u3002")]
        public bool CassieEnabled { get; set; } = true;
        [Description("\u5165\u573aCASSIE\u6587\u672c\uff0c\u4f7f\u7528\u6709\u6548\u7684 CASSIE \u5355\u8bcd\u3002")]
        public string CassieMessage { get; set; } = "MTFUNIT EPSILON 11 DESIGNATED HAMMER DOWN HASENTERED ALLREMAINING";
        [Description("\u5165\u573aCASSIE\u5b57\u5e55\u3002")]
        public string CassieSubtitle { get; set; } = "\u843d\u9524\u7279\u9063\u961f\u5df2\u8fdb\u5165\u8bbe\u65bd\u3002";

        [Description("\u5165\u573a\u97f3\u4e50OGG\u6587\u4ef6\u8def\u5f84\u3002")]
        public string EntryMusicPath { get; set; } = "hammer_down.ogg";
        [Description("AudioPlayerApi \u97f3\u9891\u522b\u540d\u3002")]
        public string EntryMusicAlias { get; set; } = "hammer_entry";
        [Description("\u5165\u573a\u97f3\u4e50\u97f3\u91cf\u3002")]
        public float EntryMusicVolume { get; set; } = 1f;
        [Description("是否给每个落锤队员头顶显示蓝色点光源。")]
        public bool EnableHammerHeadLight { get; set; } = true;
        [Description("落锤队员头顶点光源颜色（HTML HEX）。")]
        public string HammerHeadLightColor { get; set; } = "#2F6CFF";
        [Description("落锤队员头顶点光源距离头顶的高度偏移。")]
        public float HammerHeadLightHeightOffset { get; set; } = 0.35f;
        [Description("落锤队员头顶点光源强度。")]
        public float HammerHeadLightIntensity { get; set; } = 2.2f;
        [Description("落锤队员头顶点光源范围。")]
        public float HammerHeadLightRange { get; set; } = 3.5f;
    }
}
