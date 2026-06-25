using System;
using CommandSystem;
using LabApi.Features.Wrappers;
using TextChatMeow.Model;

namespace TextChatMeow.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class ProximityChat : ICommand
    {
        public string Command => "ProximityChat";

        public string[] Aliases => new[] { "lc" };

        public string Description => Plugin.Instance != null
            ? Plugin.Instance.Translation.ProximityChatDescription
            : "Send a chat message to proximate players";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = sender != null ? Player.Get(sender) : null;
            DebugLogger.Info("ProximityChat Execute called. Sender=" + DescribePlayer(player) + ", ArgsCount=" + arguments.Count + ".");

            if (!CheckPermission(player, out response))
            {
                DebugLogger.Info("ProximityChat permission denied. Sender=" + DescribePlayer(player) + ", Response='" + response + "'.");
                return false;
            }

            string message = string.Join(" ", arguments);
            if (string.IsNullOrWhiteSpace(message))
            {
                response = "Message cannot be empty.";
                DebugLogger.Info("ProximityChat rejected empty message. Sender=" + DescribePlayer(player) + ".");
                return false;
            }

            SendMessage(message, player);
            response = Plugin.Instance.Translation.ResponseWhenSend.Replace("{Message}", message);
            DebugLogger.Info("ProximityChat accepted. Sender=" + DescribePlayer(player) + ", Message='" + message + "'.");
            return true;
        }

        public bool CheckPermission(Player player, out string response)
        {
            if (player == null)
            {
                response = "This command can only be used by an in-game player.";
                return false;
            }

            if (!Plugin.Instance.Config.AllowProximityChat)
            {
                response = Plugin.Instance.Translation.DisabledChatChannel;
                return false;
            }

            if (player.IsMuted)
            {
                response = Plugin.Instance.Translation.Muted;
                return false;
            }

            response = string.Empty;
            return true;
        }

        public void SendMessage(string str, Player player)
        {
            if (player == null)
            {
                return;
            }

            string text = CommandUtilities.ClearTags(str);
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            MessagesList.AddMessage(new ProximityChatMessage(text, player));
            DebugLogger.Info("ProximityChat message queued. Sender=" + DescribePlayer(player) + ", SanitizedText='" + text + "'.");
        }

        private static string DescribePlayer(Player player)
        {
            if (player == null)
            {
                return "null";
            }

            return player.Nickname + " [" + player.PlayerId + ", " + player.Role + ", " + player.Team + "]";
        }
    }
}
