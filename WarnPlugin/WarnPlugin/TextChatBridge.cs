using System;
using System.Reflection;
using LabApi.Features.Wrappers;

namespace WarnPlugin
{
    internal static class TextChatBridge
    {
        private const string SenderTypeName = "TextChatMeow.API.SystemMessageSender";
        private const string SendMessageMethodName = "TrySendMessage";

        public static void SendToPlayer(Player player, string message)
        {
            if (player == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                Type senderType = Type.GetType(SenderTypeName, throwOnError: false);
                MethodInfo method = senderType?.GetMethod(
                    SendMessageMethodName,
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string), typeof(Player) },
                    null);
                method?.Invoke(null, new object[] { message, player });
            }
            catch
            {
            }
        }
    }
}
