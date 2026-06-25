using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using LabLogger = LabApi.Features.Console.Logger;

namespace FinalEmergencyEscapePlugin
{
    internal static class TextChatBridge
    {
        private const string SenderTypeName = "TextChatMeow.API.SystemMessageSender";
        private const string SendMessageMethodName = "TrySendMessage";
        private const string SendToAllMethodName = "TrySendMessageToAll";
        private static Type senderType;

        public static void SendToAll(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                MethodInfo method = FindMethod(SendToAllMethodName, new[] { typeof(string) });
                if (method == null)
                {
                    LabLogger.Warn("TextChatMeow system message API was not found. Emergency escape text chat message was skipped.");
                    return;
                }

                method.Invoke(null, new object[] { message });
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

        public static void SendToPlayers(IEnumerable<Player> players, string message)
        {
            if (players == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            List<Player> validPlayers = players.Where(player => player != null).Distinct().ToList();
            if (validPlayers.Count == 0)
            {
                return;
            }

            try
            {
                MethodInfo method = FindMethod(SendMessageMethodName, new[] { typeof(string), typeof(IEnumerable<Player>) });
                method?.Invoke(null, new object[] { message, validPlayers });
            }
            catch
            {
            }
        }

        private static MethodInfo FindMethod(string methodName, Type[] parameters)
        {
            Type type = ResolveSenderType();
            return type?.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static, null, parameters, null);
        }

        private static Type ResolveSenderType()
        {
            if (senderType != null)
            {
                return senderType;
            }

            senderType = Type.GetType(SenderTypeName, throwOnError: false);
            if (senderType != null)
            {
                return senderType;
            }

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                senderType = assembly.GetType(SenderTypeName, throwOnError: false);
                if (senderType != null)
                {
                    return senderType;
                }
            }

            return null;
        }
    }
}
