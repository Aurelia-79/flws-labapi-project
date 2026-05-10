namespace SeeNoEvilLevelPlugin.Configs
{
    public sealed class HudTextConfig
    {
        public string HeaderTemplate { get; set; } = "SeeNoEvilLevelPlugin 当前版本 {version}";

        public string GreetingLineTemplate { get; set; } = "{greeting}，{username} ! 欢迎来到非礼勿视！ TPS:{tps}";

        public string StatsLineTemplate { get; set; } = "等级:{level} | 经验:{xp}/{requiredXp} | 升级进度:{progress} | 总计造成伤害:{totalDamage} | 总计游玩时长:{totalPlayTime}";

        public string RoundStatsLineTemplate { get; set; } = "本局造成伤害:{roundDamage} | 本局击杀玩家数:{roundKills}";

        public string RoundEndSummaryTemplate { get; set; } = "本局总获得经验：{roundXp}";

        public string HeaderColor { get; set; } = "#F4C95D";

        public string GreetingLineColor { get; set; } = "#8BD3DD";

        public string StatsLineColor { get; set; } = "#CDB4DB";

        public string RoundStatsLineColor { get; set; } = "#A8D5BA";

        public string RoundEndSummaryColor { get; set; } = "#A8D5BA";
    }
}
