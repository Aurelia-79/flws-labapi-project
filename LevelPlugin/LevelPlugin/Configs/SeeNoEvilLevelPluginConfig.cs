using System.Collections.Generic;

namespace SeeNoEvilLevelPlugin.Configs
{
    public sealed class SeeNoEvilLevelPluginConfig
    {
        public string DatabaseFileName { get; set; } = "player_stats.json";

        public string CdkDatabaseFileName { get; set; } = "cdk_store.json";

        public int HumanKillXp { get; set; } = 80;

        public int ScpKillXp { get; set; } = 400;

        public int EscapeXp { get; set; } = 600;

        public double SurvivalXpPerSecond { get; set; } = 0.2d;

        public float HudRefreshIntervalSeconds { get; set; } = 2f;

        public int BottomHintFontSize { get; set; } = 16;

        public float BottomHintYCoordinate { get; set; } = 1060f;

        public int RoundEndSummaryFontSize { get; set; } = 28;

        public float RoundEndSummaryYCoordinate { get; set; } = 540f;

        public float RoundEndSummaryDurationSeconds { get; set; } = 5f;

        public bool BlockSupportWavesDuringEmergencyEscape { get; set; } = true;

        public bool SssHudToggleEnabled { get; set; } = true;

        public string SssHudSettingsHeader { get; set; } = "等级插件设置";

        public string SssHudToggleLabel { get; set; } = "等级插件 HSM UI";

        public string SssHudShowButtonText { get; set; } = "显示";

        public string SssHudHideButtonText { get; set; } = "隐藏";

        public string SssHudToggleHint { get; set; } = "调整等级插件 HSM UI 的显示或隐藏。";

        public bool SssVipCdkEnabled { get; set; } = true;

        public string SssVipCdkInputLabel { get; set; } = "VIP兑换CDK";

        public string SssVipCdkInputPlaceholder { get; set; } = "请输入CDK";

        public string SssVipCdkInputHint { get; set; } = "输入CDK后点击兑换按钮。";

        public string SssVipCdkRedeemButtonLabel { get; set; } = "兑换VIP";

        public string SssVipCdkRedeemButtonText { get; set; } = "兑换";

        public string SssVipCdkRedeemButtonHint { get; set; } = "兑换输入框中的VIP CDK。";

        public int SssVipCdkInputCharacterLimit { get; set; } = 64;

        public int CdkGeneratedCodeLength { get; set; } = 12;

        public List<string> VipGrantCommands { get; set; } = new List<string>();

        public HudTextConfig HudText { get; set; } = new HudTextConfig();

        public List<GreetingTimeRangeConfig> GreetingRanges { get; set; } = new List<GreetingTimeRangeConfig>
        {
            new GreetingTimeRangeConfig
            {
                Greeting = "凌晨好",
                Start = "00:00",
                End = "05:59",
            },
            new GreetingTimeRangeConfig
            {
                Greeting = "早上好",
                Start = "06:00",
                End = "10:59",
            },
            new GreetingTimeRangeConfig
            {
                Greeting = "中午好",
                Start = "11:00",
                End = "13:59",
            },
            new GreetingTimeRangeConfig
            {
                Greeting = "下午好",
                Start = "14:00",
                End = "17:59",
            },
            new GreetingTimeRangeConfig
            {
                Greeting = "晚上好",
                Start = "18:00",
                End = "23:59",
            },
        };
    }
}
