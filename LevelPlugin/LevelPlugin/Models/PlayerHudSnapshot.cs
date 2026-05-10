namespace SeeNoEvilLevelPlugin.Models
{
    public sealed class PlayerHudSnapshot
    {
        public string DisplayName { get; set; } = string.Empty;

        public int Level { get; set; }

        public int CurrentLevelXp { get; set; }

        public int RequiredLevelXp { get; set; }

        public double ProgressPercent { get; set; }

        public double TotalDamageCaused { get; set; }

        public long TotalPlayTimeSeconds { get; set; }

        public double RoundDamageCaused { get; set; }

        public int RoundKills { get; set; }
    }
}
