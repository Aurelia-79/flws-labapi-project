namespace SeeNoEvilLevelPlugin.Models
{
    public sealed class DamageSnapshot
    {
        public string AttackerUserId { get; set; } = string.Empty;

        public string AttackerDisplayName { get; set; } = string.Empty;

        public int VictimLifeId { get; set; }

        public double CombinedHealthBefore { get; set; }
    }
}
