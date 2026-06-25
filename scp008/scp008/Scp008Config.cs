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

        public bool Beta7AutoSpawnEnabled { get; set; } = true;

        public int Beta7AutoSpawnRequiredScp0492Count { get; set; } = 7;

        public int Beta7MaxSpawnCount { get; set; } = 5;

        public float Beta7HintDurationSeconds { get; set; } = 8f;

        public float Beta7HintYCoordinate { get; set; } = 640f;

        public string Beta7HintTextTemplate { get; set; } = "你是Beta-7 疯帽商 {rank}\n优先重收容SCP-008-2，协助控制设施收容失效事件";

        public string Beta7CassieMessage { get; set; } = "Mobile task force unit Beta 7 designated Mad Hatter has entered the facility . All remaining personnel are advised to support containment efforts against SCP 0 0 8 2";

        public string Beta7CassieSubtitle { get; set; } = "Beta-7 疯帽商已抵达设施，优先重收容 SCP-008-2。";

        public bool Beta7EntryMusicEnabled { get; set; } = false;

        public string Beta7EntryMusicFilePath { get; set; } = "";

        public float Beta7EntryMusicVolume { get; set; } = 50f;

        public bool Beta7EntryMusicLoop { get; set; } = false;

        public int Beta7EntryMusicDummyId { get; set; } = 8007;

        public string Beta7EntryMusicDummyName { get; set; } = "Beta-7 疯帽商";
    }
}
