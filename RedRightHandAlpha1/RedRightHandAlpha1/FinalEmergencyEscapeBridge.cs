using System;
using System.Reflection;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace RedRightHandAlpha1
{
    internal static class FinalEmergencyEscapeBridge
    {
        public static bool TryProcessCustomEscape(Player player, Bounds escapeZone, out string message)
        {
            if (player == null)
            {
                message = "Player is invalid.";
                return false;
            }

            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type type = assembly.GetType("FinalEmergencyEscapePlugin.EmergencyEscapePlugin", false);
                    object instance = type != null
                        ? type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null)
                        : null;

                    MethodInfo method = instance != null
                        ? instance.GetType().GetMethod("TryProcessCustomEmergencyEscape", BindingFlags.Public | BindingFlags.Instance)
                        : null;

                    if (method == null)
                    {
                        continue;
                    }

                    object[] args = { player, escapeZone, null };
                    object result = method.Invoke(instance, args);
                    message = args[2] as string ?? string.Empty;
                    return result is bool && (bool)result;
                }
            }
            catch (Exception exception)
            {
                message = "FinalEmergencyEscapePlugin bridge failed: " + exception.Message;
                return false;
            }

            message = "FinalEmergencyEscapePlugin is not loaded or does not expose the custom escape bridge.";
            return false;
        }
    }
}
