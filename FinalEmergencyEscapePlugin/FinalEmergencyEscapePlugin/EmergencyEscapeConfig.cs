using System.ComponentModel;
using System.Collections.Generic;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace FinalEmergencyEscapePlugin
{
    public class EmergencyEscapeConfig
    {
        [Description("Round time in seconds before emergency escape starts automatically.")]
        public int EmergencyTriggerSeconds { get; set; } = 1080;

        [Description("How many seconds after emergency escape starts before all remaining alive players are killed.")]
        public int PurgeDelaySeconds { get; set; } = 180;

        [Description("CASSIE TTS text spoken when emergency escape starts.")]
        public string CassieTtsMessage { get; set; } = "facility emergency evacuation protocol engaged all personnel evacuate immediately";

        [Description("Subtitle text shown with the CASSIE announcement.")]
        public string CassieSubtitles { get; set; } = "Final emergency escape has commenced. Evacuate immediately.";

        [Description("Whether the normal CASSIE background track should play.")]
        public bool PlayCassieBackground { get; set; } = true;

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Facility light color in HTML hex format. Keep quoted, for example '#F0C545'.")]
        public string LightColorHex { get; set; } = "#F0C545";

        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        [Description("Evacuation music candidates. Fill this list with one or more quoted .ogg paths. Use one entry to always play that track, or multiple entries to randomly choose one each time. Supports absolute paths and paths relative to the plugin DLL directory.")]
        public List<string> AudioFilePaths { get; set; } = new List<string>
        {
            "final_emergency_escape.ogg",
        };

        [Description("Kill reason shown when the purge happens.")]
        public string PurgeKillReason { get; set; } = "Failed to evacuate before the final emergency escape purge.";

        [Description("How often, in seconds, custom-role escape checks run during emergency escape.")]
        public float EscapeCheckIntervalSeconds { get; set; } = 0.25f;
    }
}
