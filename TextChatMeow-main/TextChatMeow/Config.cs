using System.ComponentModel;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace TextChatMeow
{
    public sealed class Config
    {
        [Description("Enable detailed TextChatMeow debug information in server logs.")]
        public bool DebugInfoOutput { get; set; } = false;

        [Description("Enable very frequent debug information such as every UI refresh and HSM property update.")]
        public bool DebugVerboseInfoOutput { get; set; } = false;

        [Description("Translation for chat tip")]
        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        public string ChatTip { get; set; } = "输入.help查看聊天指令";

        [Description("Template for non-system chat messages")]
        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        public string ChatMessageTemplate { get; set; } = "{PlayerName}:[{CountDown}]<color={ChannelColor}>[{ChannelName}]</color><color={RoleColor}>[{RoleName}]</color>:{Message}";

        [Description("Prefix automatically inserted before every system message.")]
        [YamlMember(ScalarStyle = ScalarStyle.SingleQuoted)]
        public string SystemMessagePrefix { get; set; } = "<color=#0BFF15>[SERVER]</color>";

        [Description("Horizontal alignment of the chat area. Supported values: Left, Center, Right.")]
        public string MessageAlignment { get; set; } = "Left";

        [Description("Horizontal coordinate of the whole chat box. Higher values move it to the right.")]
        public float MessageXCoordinate { get; set; } = 40f;

        [Description("Vertical center coordinate of the whole chat box. Higher values move it lower on screen.")]
        public float MessageYCoordinate { get; set; } = 900f;

        [Description("Distance between each visible chat line.")]
        public float MessageLineSpacing { get; set; } = 25f;

        [Description("Enable Server Specific Settings controls for chat visibility and position.")]
        public bool EnableSssChatSettings { get; set; } = true;

        [Description("Server Specific Settings group header for TextChatMeow controls.")]
        public string SssSettingsHeader { get; set; } = "文字聊天设置";

        [Description("Server Specific Settings label for the chat visibility toggle.")]
        public string SssVisibilityLabel { get; set; } = "聊天框显示";

        [Description("Server Specific Settings text for showing chat.")]
        public string SssShowButtonText { get; set; } = "显示";

        [Description("Server Specific Settings text for hiding chat.")]
        public string SssHideButtonText { get; set; } = "隐藏";

        [Description("Server Specific Settings label for the chat X position slider.")]
        public string SssXPositionLabel { get; set; } = "聊天框 X 坐标";

        [Description("Server Specific Settings label for the chat Y position slider.")]
        public string SssYPositionLabel { get; set; } = "聊天框 Y 坐标";

        [Description("Minimum value for the chat X position slider.")]
        public float SssMinXCoordinate { get; set; } = -1200f;

        [Description("Maximum value for the chat X position slider.")]
        public float SssMaxXCoordinate { get; set; } = 1200f;

        [Description("Minimum value for the chat Y position slider.")]
        public float SssMinYCoordinate { get; set; } = 0f;

        [Description("Maximum value for the chat Y position slider.")]
        public float SssMaxYCoordinate { get; set; } = 1000f;

        [Description("How many recent messages remain visible in the chat area.")]
        public int VisibleMessageSlots { get; set; } = 5;

        [Description("Should the tip disappear after a while?")]
        public bool TipDisappears { get; set; } = true;

        [Description("Should the messages disappear after a while? Do not disable this when using the CountDown tag in your template.")]
        public bool MessagesDisappears { get; set; } = true;

        [Description("If TipDisappears is enabled, how long the tip should stay visible.")]
        public int TipDisappearTime { get; set; } = 10;

        [Description("If MessagesDisappears is enabled, how long a message should stay visible.")]
        public int MessagesDisappearTime { get; set; } = 10;

        [Description("Allow proximity chat?")]
        public bool AllowProximityChat { get; set; } = true;

        [Description("How far should the message go?")]
        public int ProximityChatDistance { get; set; } = 20;

        [Description("Allow chat between SCP and Human using proximity chat?")]
        public bool ScpAndHumanProximityChat { get; set; } = true;

        [Description("Allow chat through radio?")]
        public bool AllowRadioChat { get; set; } = true;

        [Description("Allow chat with teammate?")]
        public bool AllowTeamChat { get; set; } = true;

        [Description("Allow chat with everyone?")]
        public bool AllowPublicChat { get; set; } = true;

        [Description("Allow spectators to chat with alive players using public chat?")]
        public bool AllowSpectatorsChat { get; set; } = true;

        [Description("Allow chat between SCP and Human using public chat?")]
        public bool AllowScpAndHumanChat { get; set; } = true;
    }
}
