using System;
using System.Runtime.Serialization;

namespace SeeNoEvilLevelPlugin.Models
{
    [DataContract]
    public sealed class PersistentPlayerStats
    {
        [DataMember(Order = 1)]
        public string UserId { get; set; } = string.Empty;

        [DataMember(Order = 2)]
        public string LastKnownName { get; set; } = string.Empty;

        [DataMember(Order = 3)]
        public int Level { get; set; } = 1;

        [DataMember(Order = 4)]
        public int CurrentLevelXp { get; set; }

        [DataMember(Order = 5)]
        public double TotalDamageCaused { get; set; }

        [DataMember(Order = 6)]
        public long TotalPlayTimeSeconds { get; set; }

        [DataMember(Order = 7)]
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [DataMember(Order = 8)]
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
