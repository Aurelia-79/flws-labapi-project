using System.Collections.Generic;
using System.Runtime.Serialization;

namespace WarnPlugin.Data
{
    [DataContract]
    public sealed class PlayerDisciplineStoreModel
    {
        [DataMember]
        public List<PlayerDisciplineRecord> Players { get; set; } = new List<PlayerDisciplineRecord>();
    }

    [DataContract]
    public sealed class PlayerDisciplineRecord
    {
        [DataMember]
        public string UserId { get; set; } = string.Empty;

        [DataMember]
        public string LastKnownNickname { get; set; } = string.Empty;

        [DataMember]
        public int LowCredCount { get; set; }

        [DataMember]
        public List<WarningEntry> Warnings { get; set; } = new List<WarningEntry>();
    }

    [DataContract]
    public sealed class WarningEntry
    {
        [DataMember]
        public string Reason { get; set; } = string.Empty;

        [DataMember]
        public string IssuedBy { get; set; } = string.Empty;

        [DataMember]
        public string IssuedAtUtc { get; set; } = string.Empty;
    }
}
