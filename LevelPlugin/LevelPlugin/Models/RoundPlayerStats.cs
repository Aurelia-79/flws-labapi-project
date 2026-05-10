using System;

namespace SeeNoEvilLevelPlugin.Models
{
    public sealed class RoundPlayerStats
    {
        public double DamageCausedInThisRound { get; set; }

        public int KilledPlayersInThisRound { get; set; }

        public int ExpGettedInThisRound { get; set; }

        public double AccumulatedAliveSeconds { get; set; }

        public int GrantedSurvivalXp { get; set; }

        public DateTime? AliveSinceUtc { get; set; }

        public bool IsAlive { get; set; }
    }
}
