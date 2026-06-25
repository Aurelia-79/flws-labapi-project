using System;
using System.Reflection;
using LabApi.Features.Wrappers;

namespace SeeNoEvilLevelPlugin.Services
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
                Type? senderType = FindSenderType();
                if (senderType == null)
                {
                    return;
                }

                MethodInfo? method = senderType.GetMethod(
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

        private static Type? FindSenderType()
        {
            Type? directType = Type.GetType(SenderTypeName, throwOnError: false);
            if (directType != null)
            {
                return directType;
            }

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type? type = assembly.GetType(SenderTypeName, throwOnError: false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }
    }
}
