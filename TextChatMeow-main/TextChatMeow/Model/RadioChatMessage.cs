using System.Linq;
using LabApi.Features.Wrappers;
using TextChatMeow.Enum;

namespace TextChatMeow.Model
{
    internal sealed class RadioChatMessage : AbstractChatMessage
    {
        public override ChatMessageType Type => ChatMessageType.RadioChat;

        public override string Text { get; set; } = string.Empty;

        public RadioChatMessage(string message, Player sender)
        {
            if (sender == null)
            {
                return;
            }

            SenderNickname = sender.Nickname ?? string.Empty;
            SenderRoleType = sender.Role;
            SenderRoleColor = PlayerVisuals.ResolveRoleColor(sender);
            Text = message ?? string.Empty;
        }

        public override bool IsVisible(Player receiver)
        {
            if (receiver == null)
            {
                return false;
            }

            return receiver.Items
                .OfType<RadioItem>()
                .Any(radio => radio != null && radio.BatteryPercent > 0f);
        }
    }
}
