namespace Scp008
{
    public class Scp008Config
    {
        public float InfectionRadius { get; set; } = 3f;

        public float SpawnHeightOffset { get; set; } = 0.15f;

        public float PickupHintDurationSeconds { get; set; } = 3f;

        public string PickupHintText { get; set; } = "你拿起的是 SCP008";

        public float UseBlockedHintDurationSeconds { get; set; } = 2f;

        public string UseBlockedHintText { get; set; } = "SCP008 不能使用，只能投掷";

        public float PostConversionTeleportDelaySeconds { get; set; } = 0.1f;
    }
}
