using System;
using System.Reflection;
using LabApi.Features.Wrappers;

namespace RedRightHandAlpha1
{
    internal static class TextChatBridge
    {
        private const string SenderTypeName = "TextChatMeow.API.SystemMessageSender";

        public static void SendToAll(string message)
        {
            Invoke("TrySendMessageToAll", new[] { typeof(string) }, new object[] { message });
        }

        public static void SendToPlayer(Player player, string message)
        {
            if (player == null)
            {
                return;
            }

            Invoke("TrySendMessage", new[] { typeof(string), typeof(Player) }, new object[] { message, player });
        }

        private static void Invoke(string methodName, Type[] parameterTypes, object[] parameters)
        {
            if (string.IsNullOrWhiteSpace(parameters[0] as string))
            {
                return;
            }

            try
            {
                Type type = Type.GetType(SenderTypeName, false);
                if (type == null)
                {
                    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        type = assembly.GetType(SenderTypeName, false);
                        if (type != null)
                        {
                            break;
                        }
                    }
                }

                MethodInfo method = type != null ? type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static, null, parameterTypes, null) : null;
                method?.Invoke(null, parameters);
            }
            catch
            {
            }
        }
    }
}
