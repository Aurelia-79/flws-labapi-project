using LabApi.Features.Wrappers;
using PlayerRoles;
using TextChatMeow.Enum;

namespace TextChatMeow.Model
{
    internal sealed class TeamChatMessage : AbstractChatMessage
    {
        private readonly Team senderTeam = Team.Dead;

        public override ChatMessageType Type => ChatMessageType.TeamChat;

        public override string Text { get; set; } = string.Empty;

        public TeamChatMessage(string message, Player sender)
        {
            if (sender == null)
            {
                return;
            }

            senderTeam = sender.Team;
            SenderNickname = sender.Nickname ?? string.Empty;
            SenderRoleType = sender.Role;
            SenderRoleColor = PlayerVisuals.ResolveRoleColor(sender);
            Text = message ?? string.Empty;
        }

        public override bool IsVisible(Player receiver)
        {
            return receiver != null && receiver.Team == senderTeam;
        }
    }
}
