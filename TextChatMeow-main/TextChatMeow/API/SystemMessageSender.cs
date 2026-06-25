using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using TextChatMeow.Model;

namespace TextChatMeow.API
{
    public static class SystemMessageSender
    {
        public static bool TrySendMessageToAll(string message)
        {
            return TrySendMessage(message, Player.ReadyList);
        }

        public static bool TrySendMessage(string message, Player receiver)
        {
            return receiver != null && TrySendMessage(message, new[] { receiver });
        }

        public static bool TrySendMessage(string message, IEnumerable<Player> receivers)
        {
            if (string.IsNullOrWhiteSpace(message) || receivers == null)
            {
                return false;
            }

            List<Player> validReceivers = receivers
                .Where(player => player != null)
                .Distinct()
                .ToList();
            if (validReceivers.Count == 0)
            {
                return false;
            }

            MessagesList.AddMessage(new SystemChatMessage(message.Trim(), validReceivers));
            return true;
        }

        public static void SendMessage(string message, IEnumerable<Player> receivers)
        {
            TrySendMessage(message, receivers);
        }

        public static void SendMessage(string message, Player receiver)
        {
            TrySendMessage(message, receiver);
        }

        public static void SendMessageToAll(string message)
        {
            TrySendMessageToAll(message);
        }
    }
}
