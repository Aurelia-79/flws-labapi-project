using System.ComponentModel;

namespace WarnPlugin
{
    public sealed class WarnPluginConfig
    {
        [Description("实时应用低信誉限制的间隔时间（秒）。")]
        public float EnforcementIntervalSeconds { get; set; } = 0.25f;

        [Description("低信誉 D 级人员的初始硬币数量。")]
        public int LowCredDClassCoinCount { get; set; } = 4;

        [Description("低信誉 D 级人员生成后最多允许拾取的物品数量。生成时自带的物品不计入限制。")]
        public int LowCredDClassPickupLimit { get; set; } = 3;

        [Description("低信誉 D 级人员的最大生命值。")]
        public float LowCredDClassMaxHealth { get; set; } = 80f;

        [Description("低信誉 D 级人员的最大体力比例。使用游戏的 0-1 体力刻度。")]
        public float LowCredDClassStaminaCap { get; set; } = 0.7f;

        [Description("低信誉玩家显示的自定义信息。{0} 会替换为剩余次数。")]
        public string LowCredCustomInfoFormat { get; set; } = "低信誉人员 [{0}]";

        [Description("低信誉次数未清零的玩家撤离后是否立即转为观察者。")]
        public bool SpectateOnEscapeUntilCleared { get; set; } = true;

        [Description("低信誉状态提示的广播时长（秒）。")]
        public ushort StatusBroadcastDurationSeconds { get; set; } = 6;
    }
}
