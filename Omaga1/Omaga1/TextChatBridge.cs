using System;
using System.Reflection;
using LabApi.Features.Wrappers;

namespace Omaga1
{
    internal static class TextChatBridge
    {
        private const string SenderTypeName = "TextChatMeow.API.SystemMessageSender";
        private const string SendMessageMethodName = "TrySendMessage";
        private const string SendToAllMethodName = "TrySendMessageToAll";

        public static void SendToAll(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                MethodInfo method = FindMethod(SendToAllMethodName, new[] { typeof(string) });
                method?.Invoke(null, new object[] { message });
            }
            catch
            {
            }
        }

        public static void SendToPlayer(Player player, string message)
        {
            if (player == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                MethodInfo method = FindMethod(SendMessageMethodName, new[] { typeof(string), typeof(Player) });
                method?.Invoke(null, new object[] { message, player });
            }
            catch
            {
            }
        }

        private static MethodInfo FindMethod(string methodName, Type[] parameters)
        {
            Type senderType = Type.GetType(SenderTypeName, throwOnError: false);
            if (senderType == null)
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    senderType = assembly.GetType(SenderTypeName, throwOnError: false);
                    if (senderType != null)
                    {
                        break;
                    }
                }
            }

            return senderType?.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static, null, parameters, null);
        }
    }
}
