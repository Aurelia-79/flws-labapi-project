using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using TextChatMeow.Enum;

namespace TextChatMeow.Model
{
    internal sealed class SystemChatMessage : AbstractChatMessage
    {
        private readonly HashSet<Player> receivers;

        public override ChatMessageType Type => ChatMessageType.SystemsChat;

        public override string Text { get; set; } = string.Empty;

        public SystemChatMessage(string message, IEnumerable<Player> receivers)
        {
            Text = message ?? string.Empty;
            SenderNickname = "SERVER";
            this.receivers = receivers?
                .Where(player => player != null)
                .ToHashSet() ?? new HashSet<Player>();
        }

        public override bool IsVisible(Player receiver)
        {
            return receiver != null && receivers.Contains(receiver);
        }
    }
}
