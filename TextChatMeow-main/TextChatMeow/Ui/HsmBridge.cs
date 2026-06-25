using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace TextChatMeow.Ui
{
    internal static class HsmBridge
    {
        private const string HintTypeName = "HintServiceMeow.Core.Models.Hints.Hint, HintServiceMeow";
        private const string AbstractHintTypeName = "HintServiceMeow.Core.Models.Hints.AbstractHint, HintServiceMeow";
        private const string PlayerDisplayTypeName = "HintServiceMeow.Core.Utilities.PlayerDisplay, HintServiceMeow";
        private const string HintAlignmentTypeName = "HintServiceMeow.Core.Enum.HintAlignment, HintServiceMeow";
        private const string HintSyncSpeedTypeName = "HintServiceMeow.Core.Enum.HintSyncSpeed, HintServiceMeow";

        private static bool available;
        private static Type hintType;
        private static Type abstractHintType;
        private static Type playerDisplayType;
        private static Type hintAlignmentType;
        private static Type hintSyncSpeedType;
        private static PropertyInfo textProperty;
        private static PropertyInfo hideProperty;
        private static PropertyInfo alignmentProperty;
        private static PropertyInfo xCoordinateProperty;
        private static PropertyInfo yCoordinateProperty;
        private static PropertyInfo syncSpeedProperty;
        private static MethodInfo playerDisplayGetMethod;
        private static MethodInfo addHintSingleMethod;
        private static MethodInfo removeHintSingleMethod;
        private static MethodInfo forceUpdateMethod;

        public static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return available;
            }
        }

        public static object CreateHint()
        {
            EnsureInitialized();
            object hint = available && hintType != null ? Activator.CreateInstance(hintType) : null;
            DebugLogger.Info("HSM CreateHint called. Available=" + available + ", HintType=" + FormatType(hintType) + ", CreatedNull=" + (hint == null) + ".");
            return hint;
        }

        public static void ConfigureHint(object hint, string text, Config config, float yCoordinate)
        {
            ConfigureHint(hint, text, config, config.MessageXCoordinate, yCoordinate);
        }

        public static void ConfigureHint(object hint, string text, Config config, float xCoordinate, float yCoordinate)
        {
            if (hint == null || !IsAvailable)
            {
                DebugLogger.Info("HSM ConfigureHint skipped. HintNull=" + (hint == null) + ", Available=" + available + ".");
                return;
            }

            SetProperty(textProperty, hint, text ?? string.Empty);
            SetProperty(alignmentProperty, hint, ParseAlignment(config.MessageAlignment));
            SetProperty(xCoordinateProperty, hint, xCoordinate);
            SetProperty(yCoordinateProperty, hint, yCoordinate);
            SetProperty(syncSpeedProperty, hint, ParseSyncSpeed("Fast"));
            DebugLogger.Info("HSM ConfigureHint completed. TextLength=" + (text == null ? 0 : text.Length) + ", Alignment=" + config.MessageAlignment + ", X=" + xCoordinate + ", Y=" + yCoordinate + ".");
        }

        public static void SetHintText(object hint, string text)
        {
            if (hint == null || !IsAvailable)
            {
                DebugLogger.Verbose("HSM SetHintText skipped. HintNull=" + (hint == null) + ", Available=" + available + ".");
                return;
            }

            SetProperty(textProperty, hint, text ?? string.Empty);
            DebugLogger.Verbose("HSM SetHintText completed. TextLength=" + (text == null ? 0 : text.Length) + ".");
        }

        public static void SetHintHidden(object hint, bool hidden)
        {
            if (hint == null || !IsAvailable)
            {
                DebugLogger.Verbose("HSM SetHintHidden skipped. HintNull=" + (hint == null) + ", Available=" + available + ", Hidden=" + hidden + ".");
                return;
            }

            SetProperty(hideProperty, hint, hidden);
            DebugLogger.Verbose("HSM SetHintHidden completed. Hidden=" + hidden + ".");
        }

        public static void AddHints(Player player, IEnumerable<object> hints)
        {
            if (player == null || hints == null || !IsAvailable)
            {
                DebugLogger.Info("HSM AddHints skipped. Player=" + DescribePlayer(player) + ", HintsNull=" + (hints == null) + ", Available=" + available + ".");
                return;
            }

            object display = GetPlayerDisplay(player);
            if (display == null)
            {
                DebugLogger.Info("HSM AddHints skipped because PlayerDisplay is null for " + DescribePlayer(player) + ".");
                return;
            }

            List<object> validHints = hints.Where(hint => hint != null).ToList();
            if (validHints.Count == 0)
            {
                DebugLogger.Info("HSM AddHints skipped because no valid hints were provided for " + DescribePlayer(player) + ".");
                return;
            }

            try
            {
                foreach (object hint in validHints)
                {
                    addHintSingleMethod?.Invoke(display, new[] { hint });
                }

                ForceUpdate(display);
                DebugLogger.Info("HSM AddHints completed for " + DescribePlayer(player) + ". Count=" + validHints.Count + ".");
            }
            catch (Exception ex)
            {
                LabLogger.Warn("TextChatMeow failed to add HSM hints: " + ex.Message);
            }
        }

        public static void AddHint(Player player, object hint)
        {
            if (player == null || hint == null || !IsAvailable)
            {
                DebugLogger.Info("HSM AddHint skipped. Player=" + DescribePlayer(player) + ", HintNull=" + (hint == null) + ", Available=" + available + ".");
                return;
            }

            object display = GetPlayerDisplay(player);
            if (display == null)
            {
                DebugLogger.Info("HSM AddHint skipped because PlayerDisplay is null for " + DescribePlayer(player) + ".");
                return;
            }

            try
            {
                addHintSingleMethod?.Invoke(display, new[] { hint });
                ForceUpdate(display);
                DebugLogger.Info("HSM AddHint completed for " + DescribePlayer(player) + ".");
            }
            catch (Exception ex)
            {
                LabLogger.Warn("TextChatMeow failed to add HSM hint: " + ex.Message);
            }
        }

        public static void RemoveHints(Player player, IEnumerable<object> hints)
        {
            if (player == null || hints == null || !IsAvailable)
            {
                DebugLogger.Info("HSM RemoveHints skipped. Player=" + DescribePlayer(player) + ", HintsNull=" + (hints == null) + ", Available=" + available + ".");
                return;
            }

            object display = GetPlayerDisplay(player);
            if (display == null)
            {
                DebugLogger.Info("HSM RemoveHints skipped because PlayerDisplay is null for " + DescribePlayer(player) + ".");
                return;
            }

            List<object> validHints = hints.Where(hint => hint != null).ToList();
            if (validHints.Count == 0)
            {
                DebugLogger.Info("HSM RemoveHints skipped because no valid hints were provided for " + DescribePlayer(player) + ".");
                return;
            }

            try
            {
                foreach (object hint in validHints)
                {
                    removeHintSingleMethod?.Invoke(display, new[] { hint });
                }

                ForceUpdate(display);
                DebugLogger.Info("HSM RemoveHints completed for " + DescribePlayer(player) + ". Count=" + validHints.Count + ".");
            }
            catch (Exception ex)
            {
                LabLogger.Warn("TextChatMeow failed to remove HSM hints: " + ex.Message);
            }
        }

        public static void RemoveHint(Player player, object hint)
        {
            if (player == null || hint == null || !IsAvailable)
            {
                DebugLogger.Info("HSM RemoveHint skipped. Player=" + DescribePlayer(player) + ", HintNull=" + (hint == null) + ", Available=" + available + ".");
                return;
            }

            object display = GetPlayerDisplay(player);
            if (display == null)
            {
                DebugLogger.Info("HSM RemoveHint skipped because PlayerDisplay is null for " + DescribePlayer(player) + ".");
                return;
            }

            try
            {
                removeHintSingleMethod?.Invoke(display, new[] { hint });
                ForceUpdate(display);
                DebugLogger.Info("HSM RemoveHint completed for " + DescribePlayer(player) + ".");
            }
            catch (Exception ex)
            {
                LabLogger.Warn("TextChatMeow failed to remove HSM hint: " + ex.Message);
            }
        }

        public static void ForceUpdate(Player player)
        {
            if (player == null || !IsAvailable)
            {
                DebugLogger.Verbose("HSM ForceUpdate(player) skipped. Player=" + DescribePlayer(player) + ", Available=" + available + ".");
                return;
            }

            object display = GetPlayerDisplay(player);
            if (display == null)
            {
                DebugLogger.Verbose("HSM ForceUpdate(player) skipped because PlayerDisplay is null for " + DescribePlayer(player) + ".");
                return;
            }

            ForceUpdate(display);
        }

        private static void EnsureInitialized()
        {
            if (available)
            {
                DebugLogger.Verbose("HSM EnsureInitialized skipped because bridge is already available.");
                return;
            }

            try
            {
                DebugLogger.Info("HSM EnsureInitialized started.");
                hintType = ResolveType(HintTypeName);
                abstractHintType = ResolveType(AbstractHintTypeName);
                playerDisplayType = ResolveType(PlayerDisplayTypeName);
                hintAlignmentType = ResolveType(HintAlignmentTypeName);
                hintSyncSpeedType = ResolveType(HintSyncSpeedTypeName);
                DebugLogger.Info("HSM resolved types. Hint=" + FormatType(hintType) + ", AbstractHint=" + FormatType(abstractHintType) + ", PlayerDisplay=" + FormatType(playerDisplayType) + ", Alignment=" + FormatType(hintAlignmentType) + ", SyncSpeed=" + FormatType(hintSyncSpeedType) + ".");

                if (hintType == null || abstractHintType == null || playerDisplayType == null || hintAlignmentType == null || hintSyncSpeedType == null)
                {
                    available = false;
                    DebugLogger.Info("HSM EnsureInitialized failed because one or more required types are missing.");
                    return;
                }

                textProperty = hintType.GetProperty("Text");
                hideProperty = hintType.GetProperty("Hide");
                alignmentProperty = hintType.GetProperty("Alignment");
                xCoordinateProperty = hintType.GetProperty("XCoordinate");
                yCoordinateProperty = hintType.GetProperty("YCoordinate");
                syncSpeedProperty = hintType.GetProperty("SyncSpeed");

                playerDisplayGetMethod = ResolvePlayerDisplayGetMethod();
                addHintSingleMethod = playerDisplayType.GetMethod("AddHint", BindingFlags.Public | BindingFlags.Instance, null, new[] { abstractHintType }, null);
                removeHintSingleMethod = playerDisplayType.GetMethod("RemoveHint", BindingFlags.Public | BindingFlags.Instance, null, new[] { abstractHintType }, null);
                forceUpdateMethod = playerDisplayType.GetMethod("ForceUpdate", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(bool) }, null);
                DebugLogger.Info("HSM resolved members. Get=" + FormatMethod(playerDisplayGetMethod) + ", AddHint=" + FormatMethod(addHintSingleMethod) + ", RemoveHint=" + FormatMethod(removeHintSingleMethod) + ", ForceUpdate=" + FormatMethod(forceUpdateMethod) + ", TextProp=" + FormatProperty(textProperty) + ", HideProp=" + FormatProperty(hideProperty) + ".");

                available = playerDisplayGetMethod != null &&
                            addHintSingleMethod != null &&
                            removeHintSingleMethod != null &&
                            forceUpdateMethod != null &&
                            textProperty != null &&
                            hideProperty != null &&
                            alignmentProperty != null &&
                            xCoordinateProperty != null &&
                            yCoordinateProperty != null &&
                            syncSpeedProperty != null;

                if (!available)
                {
                    LabLogger.Warn("TextChatMeow detected HintServiceMeow, but the API surface did not match the expected version.");
                    DebugLogger.Info("HSM bridge unavailable after member validation.");
                }
                else
                {
                    DebugLogger.Info("HSM bridge initialized successfully.");
                }
            }
            catch (Exception ex)
            {
                available = false;
                LabLogger.Warn("TextChatMeow failed to initialize the optional HintServiceMeow bridge: " + ex.Message);
            }
        }

        private static Type ResolveType(string typeName)
        {
            Type resolved = Type.GetType(typeName, throwOnError: false);
            if (resolved != null)
            {
                DebugLogger.Info("HSM ResolveType found via Type.GetType: " + typeName + " -> " + FormatType(resolved) + ".");
                return resolved;
            }

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                resolved = assembly.GetType(typeName.Split(',')[0].Trim(), throwOnError: false, ignoreCase: false);
                if (resolved != null)
                {
                    DebugLogger.Info("HSM ResolveType found via loaded assembly: " + typeName + " -> " + FormatType(resolved) + " from " + assembly.FullName + ".");
                    return resolved;
                }
            }

            DebugLogger.Info("HSM ResolveType failed: " + typeName + ".");
            return null;
        }

        private static object GetPlayerDisplay(Player player)
        {
            if (player == null || playerDisplayGetMethod == null)
            {
                return null;
            }

            try
            {
                ParameterInfo[] parameters = playerDisplayGetMethod.GetParameters();
                if (parameters.Length != 1)
                {
                    DebugLogger.Info("HSM GetPlayerDisplay failed because selected Get method parameter count is " + parameters.Length + " for " + DescribePlayer(player) + ".");
                    return null;
                }

                Type parameterType = parameters[0].ParameterType;
                if (string.Equals(parameterType.FullName, typeof(ReferenceHub).FullName, StringComparison.Ordinal))
                {
                    object display = playerDisplayGetMethod.Invoke(null, new object[] { player.ReferenceHub });
                    DebugLogger.Info("HSM GetPlayerDisplay used ReferenceHub for " + DescribePlayer(player) + ". DisplayNull=" + (display == null) + ".");
                    return display;
                }

                object wrapperDisplay = playerDisplayGetMethod.Invoke(null, new object[] { player });
                DebugLogger.Info("HSM GetPlayerDisplay used LabAPI Player wrapper for " + DescribePlayer(player) + ". DisplayNull=" + (wrapperDisplay == null) + ".");
                return wrapperDisplay;
            }
            catch (Exception ex)
            {
                DebugLogger.Info("HSM GetPlayerDisplay threw for " + DescribePlayer(player) + ": " + ex.GetType().Name + " " + ex.Message + ".");
                return null;
            }
        }

        private static object BuildTypedList(IEnumerable<object> hints)
        {
            return hints;
        }

        private static MethodInfo ResolvePlayerDisplayGetMethod()
        {
            MethodInfo[] methods = playerDisplayType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(method => method.Name == "Get")
                .ToArray();

            MethodInfo byReferenceHub = methods.FirstOrDefault(method =>
            {
                ParameterInfo[] parameters = method.GetParameters();
                return parameters.Length == 1 &&
                       string.Equals(parameters[0].ParameterType.FullName, typeof(ReferenceHub).FullName, StringComparison.Ordinal);
            });
            if (byReferenceHub != null)
            {
                DebugLogger.Info("HSM selected PlayerDisplay.Get(ReferenceHub).");
                return byReferenceHub;
            }

            MethodInfo byPlayer = methods.FirstOrDefault(method =>
            {
                ParameterInfo[] parameters = method.GetParameters();
                return parameters.Length == 1 &&
                       string.Equals(parameters[0].ParameterType.FullName, typeof(Player).FullName, StringComparison.Ordinal);
            });
            DebugLogger.Info("HSM selected PlayerDisplay.Get(Player). Found=" + (byPlayer != null) + ".");
            return byPlayer;
        }

        private static object ParseAlignment(string alignment)
        {
            string safeValue = string.IsNullOrWhiteSpace(alignment) ? "Left" : alignment.Trim();
            try
            {
                object parsed = System.Enum.Parse(hintAlignmentType, safeValue, ignoreCase: true);
                DebugLogger.Info("HSM ParseAlignment succeeded. Input=" + alignment + ", Parsed=" + parsed + ".");
                return parsed;
            }
            catch
            {
                object fallback = System.Enum.Parse(hintAlignmentType, "Left", ignoreCase: true);
                DebugLogger.Info("HSM ParseAlignment failed. Input=" + alignment + ", Fallback=" + fallback + ".");
                return fallback;
            }
        }

        private static object ParseSyncSpeed(string speed)
        {
            try
            {
                object parsed = System.Enum.Parse(hintSyncSpeedType, speed, ignoreCase: true);
                DebugLogger.Info("HSM ParseSyncSpeed succeeded. Input=" + speed + ", Parsed=" + parsed + ".");
                return parsed;
            }
            catch
            {
                object fallback = System.Enum.GetValues(hintSyncSpeedType).GetValue(0);
                DebugLogger.Info("HSM ParseSyncSpeed failed. Input=" + speed + ", Fallback=" + fallback + ".");
                return fallback;
            }
        }

        private static void SetProperty(PropertyInfo property, object target, object value)
        {
            if (property == null || target == null)
            {
                return;
            }

            try
            {
                property.SetValue(target, value);
                DebugLogger.Verbose("HSM SetProperty succeeded. Property=" + FormatProperty(property) + ", Value=" + (value ?? "null") + ".");
            }
            catch (Exception ex)
            {
                DebugLogger.Verbose("HSM SetProperty failed. Property=" + FormatProperty(property) + ", Error=" + ex.GetType().Name + " " + ex.Message + ".");
            }
        }

        private static void ForceUpdate(object display)
        {
            try
            {
                forceUpdateMethod?.Invoke(display, new object[] { true });
                DebugLogger.Verbose("HSM ForceUpdate invoked. DisplayNull=" + (display == null) + ".");
            }
            catch (Exception ex)
            {
                DebugLogger.Info("HSM ForceUpdate failed: " + ex.GetType().Name + " " + ex.Message + ".");
            }
        }

        private static string FormatType(Type type)
        {
            return type == null ? "null" : type.FullName;
        }

        private static string FormatMethod(MethodInfo method)
        {
            return method == null ? "null" : method.DeclaringType.FullName + "." + method.Name;
        }

        private static string FormatProperty(PropertyInfo property)
        {
            return property == null ? "null" : property.DeclaringType.FullName + "." + property.Name;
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
