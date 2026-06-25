using System;
using System.Linq;
using System.Reflection;
using LabApi.Features.Console;

namespace PlayerJoinLeaveLogger
{
    internal static class TextChatBridge
    {
        private const string SenderTypeName = "TextChatMeow.API.SystemMessageSender";
        private const string SendToAllMethodName = "TrySendMessageToAll";
        private static MethodInfo sendToAllMethod;
        private static bool unavailableLogged;

        public static void SendToAll(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                MethodInfo method = ResolveSendToAllMethod();
                if (method == null)
                {
                    if (!unavailableLogged)
                    {
                        unavailableLogged = true;
                        Logger.Warn("[PlayerJoinLeaveLogger] TextChatMeow API was not found. Join/leave chat messages will only be written to log.");
                    }

                    return;
                }

                object result = method.Invoke(null, new object[] { message });
                if (result is bool sent && !sent)
                {
                    Logger.Warn("[PlayerJoinLeaveLogger] TextChatMeow rejected a join/leave chat message.");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("[PlayerJoinLeaveLogger] Failed to send join/leave message through TextChatMeow: " + ex.Message);
            }
        }

        private static MethodInfo ResolveSendToAllMethod()
        {
            if (sendToAllMethod != null)
            {
                return sendToAllMethod;
            }

            Type senderType = Type.GetType(SenderTypeName + ", TextChatMeow", throwOnError: false);
            if (senderType == null)
            {
                senderType = AppDomain.CurrentDomain
                    .GetAssemblies()
                    .Select(assembly => assembly.GetType(SenderTypeName, throwOnError: false, ignoreCase: false))
                    .FirstOrDefault(type => type != null);
            }

            sendToAllMethod = senderType?.GetMethod(
                SendToAllMethodName,
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string) },
                null);

            return sendToAllMethod;
        }
    }
}
