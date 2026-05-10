using System.Collections.Generic;
using System.ComponentModel;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace Omaga1
{
    public sealed class LawLeftHandConfig
    {
        [Description("Minimum ready players required for automatic gameplay and client commands. Set to 6 to mean more than 5 players. RemoteAdmin force commands ignore this limit.")]
        public int MinimumPlayersForAutomaticFeatures { get; set; } = 6;

        [Description("Delay in seconds between the O4 commander console call and the Hammer Down MTF wave.")]
        public float HammerCallDelaySeconds { get; set; } = 20f;

        [Description("Cooldown in seconds for Hammer Down sergeant radio skill.")]
        public float HammerSergeantSkillCooldownSeconds { get; set; } = 30f;

        [Description("Radius in meters for Hammer Down sergeant radio skill.")]
        public float HammerSergeantSkillRadius { get; set; } = 3f;

        [Description("Blindness duration in seconds for Hammer Down sergeant radio skill.")]
        public float HammerSergeantBlindDurationSeconds { get; set; } = 3f;

        [Description("Hammer Down soldier max health.")]
        public float HammerSoldierMaxHealth { get; set; } = 110f;

        [Description("AHP granted to the Hammer Down commander when dropping a radio. This AHP process does not decay.")]
        public float HammerCommanderArtificialHealth { get; set; } = 100f;

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Ogg file played globally when Hammer Down enters. Leave empty to disable. AudioPlayerApi must be installed on the server.")]
        public string HammerEntryMusicPath { get; set; } = "hammer_down.ogg";

        [Description("AudioPlayerApi clip alias used for Hammer Down entry music.")]
        public string HammerEntryMusicAlias { get; set; } = "law_left_hand_hammer_entry";

        [Description("Global music volume for Hammer Down entry music.")]
        public float HammerEntryMusicVolume { get; set; } = 1f;

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Ogg file played globally when Law Left Hand enters. Leave empty to disable. AudioPlayerApi must be installed on the server.")]
        public string LawLeftHandEntryMusicPath { get; set; } = "law_left_hand.ogg";

        [Description("AudioPlayerApi clip alias used for Law Left Hand entry music.")]
        public string LawLeftHandEntryMusicAlias { get; set; } = "law_left_hand_entry";

        [Description("Global music volume for Law Left Hand entry music.")]
        public float LawLeftHandEntryMusicVolume { get; set; } = 1f;

        [Description("Text fragments used to decide whether O4 is in the intercom/broadcast room. Compared against room name text.")]
        public List<string> BroadcastRoomNameKeywords { get; set; } = new List<string>
        {
            "Intercom",
        };

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Evidence candidate txt path. Relative paths are resolved from this plugin config directory first, then the plugin DLL directory.")]
        public string EvidenceTextFilePath { get; set; } = "evidence.txt";

        [Description("How many evidence radios spawn each round.")]
        public int EvidenceSpawnCount { get; set; } = 5;

        [Description("How many of the spawned evidence radios are randomly marked fake each round.")]
        public int FakeEvidenceCount { get; set; } = 2;

        [Description("How many submitted evidence entries complete the suspect scientist task.")]
        public int RequiredEvidenceSubmissions { get; set; } = 3;

        [Description("Whether evidence radios should avoid Surface rooms when spawning.")]
        public bool EvidenceAvoidSurfaceRooms { get; set; } = true;

        [Description("Evidence only spawns in rooms whose room-name text contains one of these keywords. Default limits evidence to office rooms.")]
        public List<string> EvidenceSpawnRoomNameKeywords { get; set; } = new List<string>
        {
            "Office",
        };

        [Description("Vertical offset applied when spawning evidence radios at room positions.")]
        public float EvidenceSpawnHeightOffset { get; set; } = 1.1f;

        [Description("How long temporary HSM status/evidence hints stay visible.")]
        public float TemporaryHintDurationSeconds { get; set; } = 8f;

        [Description("Font size for persistent role/task HSM hints.")]
        public int RoleHintFontSize { get; set; } = 24;

        [Description("How long role/task HSM hints stay visible after a role is assigned. Set 0 or below to keep them until cleanup.")]
        public float RoleHintDurationSeconds { get; set; } = 10f;

        [Description("Y coordinate for persistent role/task HSM hints.")]
        public float RoleHintYCoordinate { get; set; } = 760f;

        [Description("Font size for temporary HSM hints.")]
        public int TemporaryHintFontSize { get; set; } = 24;

        [Description("Y coordinate for temporary HSM hints.")]
        public float TemporaryHintYCoordinate { get; set; } = 620f;

        [Description("Font size for evidence HSM shown while holding an evidence radio.")]
        public int EvidenceHeldHintFontSize { get; set; } = 20;

        [Description("Y coordinate for evidence HSM shown while holding an evidence radio.")]
        public float EvidenceHeldHintYCoordinate { get; set; } = 560f;

        [Description("Prefix for evidence HSM shown while holding an evidence radio.")]
        public string EvidenceHeldHintPrefix { get; set; } = "当前证据";

        [Description("Broadcast duration in seconds for status messages.")]
        public ushort BroadcastDurationSeconds { get; set; } = 8;

        [Description("Visible custom info shown above the O4 commander.")]
        public string O4CustomInfo { get; set; } = "O4指挥官";

        [Description("Visible custom info shown above the suspect scientist.")]
        public string SuspectCustomInfo { get; set; } = "嫌疑科研";

        [Description("Persistent HSM text for the O4 commander.")]
        public string O4HintText { get; set; } = "你是O4指挥官\n任务：前往广播室呼叫落锤特遣队，保护自己。";

        [Description("Persistent HSM text for the suspect scientist.")]
        public string SuspectHintText { get; set; } = "你是嫌疑科研\n任务：寻找证据并提交，完成后呼叫律法左手。";

        [Description("Persistent HSM text for Hammer Down commander.")]
        public string HammerCommanderHintText { get; set; } = "你是落锤特遣队-指挥官\n技能：丢弃对讲机获得电炮和100AHP。";

        [Description("Persistent HSM text for Hammer Down sergeant.")]
        public string HammerSergeantHintText { get; set; } = "你是落锤特遣队-中士\n技能：丢弃对讲机致盲周围敌对目标。";

        [Description("Persistent HSM text for Hammer Down soldier.")]
        public string HammerSoldierHintText { get; set; } = "你是落锤特遣队-士兵\n任务：保护O4指挥官。";

        [Description("Persistent HSM text for Law Left Hand commander.")]
        public string LawCommanderHintText { get; set; } = "你是律法左手-指挥官\n任务：检查嫌疑科研的证据并抓捕高官。";

        [Description("Persistent HSM text for Law Left Hand sergeant.")]
        public string LawSergeantHintText { get; set; } = "你是律法左手-中士\n任务：检查嫌疑科研的证据并抓捕高官。";

        [Description("Persistent HSM text for Law Left Hand soldier.")]
        public string LawSoldierHintText { get; set; } = "你是律法左手-士兵\n任务：检查嫌疑科研的证据并抓捕高官。";

        [Description("Broadcast sent when Law Left Hand becomes hostile to the whole facility.")]
        public string LawHostileBroadcastText { get; set; } = "律法左手提交的证据全部为假，全设施与律法左手特遣队敌对，双方可以互相伤害！";

        [Description("Broadcast sent when Law Left Hand enters and can fight O4/Hammer Down.")]
        public string LawEngagementBroadcastText { get; set; } = "律法左手已入场，律法左手与O4/落锤双方可以互相伤害！";

        [Description("Whether CASSIE should announce Hammer Down entry.")]
        public bool HammerCassieEnabled { get; set; } = true;

        [Description("CASSIE words for Hammer Down entry. Use valid CASSIE words.")]
        public string HammerCassieMessage { get; set; } = "MTFUNIT EPSILON 11 DESIGNATED HAMMER DOWN HASENTERED ALLREMAINING";

        [Description("CASSIE subtitle for Hammer Down entry.")]
        public string HammerCassieSubtitle { get; set; } = "落锤特遣队已进入设施。";

        [Description("Whether CASSIE should announce Law Left Hand entry.")]
        public bool LawLeftHandCassieEnabled { get; set; } = true;

        [Description("CASSIE words for Law Left Hand entry. Use valid CASSIE words.")]
        public string LawLeftHandCassieMessage { get; set; } = "MTFUNIT EPSILON 11 DESIGNATED LAW LEFT HAND HASENTERED ALLREMAINING";

        [Description("CASSIE subtitle for Law Left Hand entry.")]
        public string LawLeftHandCassieSubtitle { get; set; } = "律法左手特遣队已进入设施。";

        [Description("Broadcast sent only to O4 when the fake-evidence branch triggers.")]
        public string O4FakeEvidenceBroadcastText { get; set; } = "律法左手的证据都是你伪造的，现在将他们灭口！";

        [Description("Broadcast sent when O4 is captured.")]
        public string O4CapturedBroadcastText { get; set; } = "本局O4指挥官已被抓捕，他是 大贪官";

        [Description("Text fragments used to identify valid surface escape/capture rooms. Compared against room name text.")]
        public List<string> CaptureRoomNameKeywords { get; set; } = new List<string>
        {
            "Escape",
        };

        [Description("Whether a cuffed O4 on any Surface-zone room can be captured if no capture keyword matches.")]
        public bool AllowAnySurfaceRoomCapture { get; set; } = true;

        [Description("How often the plugin checks for O4 capture conditions.")]
        public float CaptureCheckIntervalSeconds { get; set; } = 0.5f;
    }
}
