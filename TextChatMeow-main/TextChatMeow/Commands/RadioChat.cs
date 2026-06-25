using System;
using System.Linq;
using CommandSystem;
using LabApi.Features.Wrappers;
using TextChatMeow.Model;

namespace TextChatMeow.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class RadioChat : ICommand
    {
        public string Command => "RadioChat";

        public string[] Aliases => new[] { "r" };

        public string Description => Plugin.Instance != null
            ? Plugin.Instance.Translation.RadioChatDescription
            : "Send a chat message through radio";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = sender != null ? Player.Get(sender) : null;
            DebugLogger.Info("RadioChat Execute called. Sender=" + DescribePlayer(player) + ", ArgsCount=" + arguments.Count + ".");

            if (!CheckPermission(player, out response))
            {
                DebugLogger.Info("RadioChat permission denied. Sender=" + DescribePlayer(player) + ", Response='" + response + "'.");
                return false;
            }

            string message = string.Join(" ", arguments);
            if (string.IsNullOrWhiteSpace(message))
            {
                response = "Message cannot be empty.";
                DebugLogger.Info("RadioChat rejected empty message. Sender=" + DescribePlayer(player) + ".");
                return false;
            }

            SendMessage(message, player);
            response = Plugin.Instance.Translation.ResponseWhenSend.Replace("{Message}", message);
            DebugLogger.Info("RadioChat accepted. Sender=" + DescribePlayer(player) + ", Message='" + message + "'.");
            return true;
        }

        public bool CheckPermission(Player player, out string response)
        {
            if (player == null)
            {
                response = "This command can only be used by an in-game player.";
                return false;
            }

            if (!Plugin.Instance.Config.AllowRadioChat)
            {
                response = Plugin.Instance.Translation.DisabledChatChannel;
                return false;
            }

            if (player.IsMuted)
            {
                response = Plugin.Instance.Translation.Muted;
                return false;
            }

            RadioItem radio = player.Items.OfType<RadioItem>().FirstOrDefault();
            if (radio == null)
            {
                response = Plugin.Instance.Translation.NoRadio;
                DebugLogger.Info("RadioChat denied because sender has no radio. Sender=" + DescribePlayer(player) + ".");
                return false;
            }

            if (radio.BatteryPercent <= 0f)
            {
                response = Plugin.Instance.Translation.RadioDied;
                DebugLogger.Info("RadioChat denied because radio battery is empty. Sender=" + DescribePlayer(player) + ".");
                return false;
            }

            DebugLogger.Info("RadioChat permission granted. Sender=" + DescribePlayer(player) + ", Battery=" + radio.BatteryPercent + ".");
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

            MessagesList.AddMessage(new RadioChatMessage(text, player));
            DebugLogger.Info("RadioChat message queued. Sender=" + DescribePlayer(player) + ", SanitizedText='" + text + "'.");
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
