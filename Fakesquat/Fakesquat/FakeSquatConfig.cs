using System.ComponentModel;
using UnityEngine;

namespace Fakesquat
{
    public sealed class FakeSquatConfig
    {
        [Description("Whether the fake squat plugin is enabled.")]
        public bool IsEnabled { get; set; } = true;

        [Description("The Y scale applied while the player is fake squatting.")]
        public float FakeCrouchYScale { get; set; } = 0.6f;

        [Description("The default trigger key shown to players.")]
        public KeyCode DefaultTriggerKey { get; set; } = KeyCode.LeftControl;

        [Description("Hint text shown when entering fake squat.")]
        public string EnterFakeCrouchHint { get; set; } = "伪下蹲已开启";

        [Description("Hint text shown when returning to normal stance.")]
        public string ExitFakeCrouchHint { get; set; } = "伪下蹲已关闭";

        [Description("How long HSM stance hints stay visible in seconds.")]
        public float HintDurationSeconds { get; set; } = 2.5f;

        [Description("Optional SSS header shown above the trigger key setting.")]
        public string SettingsHeader { get; set; } = "伪下蹲";

        [Description("The label displayed for the trigger key setting in SSS.")]
        public string TriggerKeyLabel { get; set; } = "伪下蹲触发键";
    }
}
