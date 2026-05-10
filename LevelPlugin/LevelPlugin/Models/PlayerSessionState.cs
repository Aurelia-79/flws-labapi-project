using System;

namespace SeeNoEvilLevelPlugin.Models
{
    public sealed class PlayerSessionState
    {
        public bool IsOnline { get; set; }

        public DateTime? ConnectedSinceUtc { get; set; }

        public string LastDisplayName { get; set; } = string.Empty;
    }
}
