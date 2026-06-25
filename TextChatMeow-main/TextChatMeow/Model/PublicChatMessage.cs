using LabApi.Features.Wrappers;
using PlayerRoles;
using TextChatMeow.Enum;

namespace TextChatMeow.Model
{
    internal sealed class PublicChatMessage : AbstractChatMessage
    {
        private readonly bool sendFromDead;
        private readonly bool sendFromScp;

        public override ChatMessageType Type => ChatMessageType.PublicChat;

        public override string Text { get; set; } = string.Empty;

        public PublicChatMessage(string message, Player sender)
        {
            if (sender == null)
            {
                return;
            }

            sendFromDead = !sender.IsAlive;
            sendFromScp = sender.Team == Team.SCPs;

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

            if (sendFromDead != !receiver.IsAlive && !ResolveConfig().AllowSpectatorsChat)
            {
                return false;
            }

            if (sendFromScp != (receiver.Team == Team.SCPs) && !ResolveConfig().AllowScpAndHumanChat)
            {
                return false;
            }

            return true;
        }

        private static Config ResolveConfig()
        {
            return Plugin.Instance != null ? Plugin.Instance.Config : new Config();
        }
    }
}
