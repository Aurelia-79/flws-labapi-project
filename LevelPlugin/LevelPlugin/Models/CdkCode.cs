using System;
using System.Runtime.Serialization;

namespace SeeNoEvilLevelPlugin.Models
{
    [DataContract]
    public sealed class CdkCode
    {
        [DataMember(Order = 1)]
        public string Code { get; set; } = string.Empty;

        [DataMember(Order = 2)]
        public int VipDays { get; set; }

        [DataMember(Order = 3)]
        public bool IsRedeemed { get; set; }

        [DataMember(Order = 4)]
        public string RedeemedByUserId { get; set; } = string.Empty;

        [DataMember(Order = 5)]
        public string RedeemedByName { get; set; } = string.Empty;

        [DataMember(Order = 6)]
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [DataMember(Order = 7)]
        public DateTime? RedeemedAtUtc { get; set; }
    }
}
