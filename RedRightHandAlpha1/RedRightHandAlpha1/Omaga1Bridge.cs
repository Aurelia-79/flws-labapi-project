using System;
using System.Reflection;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace RedRightHandAlpha1
{
    internal static class Omaga1Bridge
    {
        public static bool IsO4(Player player)
        {
            return InvokeBool("IsO4Commander", player);
        }

        public static void MarkO4FileAvailable(string reason)
        {
            InvokeVoid("MarkO4FileAvailable", reason);
        }

        /// <summary>
        /// 调用 Omaga1 插件生成一个携带 O4 证据文本的 Radio 对讲机，返回拾取物 serial。
        /// </summary>
        public static ushort SpawnO4EvidenceRadio(Vector3 position, string evidenceText)
        {
            try
            {
                object plugin = GetPluginInstance();
                if (plugin == null)
                {
                    LabApi.Features.Console.Logger.Warn("Omaga1Bridge: plugin instance not found.");
                    return 0;
                }

                MethodInfo method = plugin.GetType().GetMethod("SpawnO4EvidenceRadio", BindingFlags.Public | BindingFlags.Instance);
                if (method == null)
                {
                    LabApi.Features.Console.Logger.Warn("Omaga1Bridge: SpawnO4EvidenceRadio method not found.");
                    return 0;
                }

                object result = method.Invoke(plugin, new object[] { position, evidenceText });
                if (result is ushort)
                {
                    return (ushort)result;
                }

                return 0;
            }
            catch (Exception ex)
            {
                LabApi.Features.Console.Logger.Warn("Omaga1Bridge: SpawnO4EvidenceRadio failed: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// 获取 O4 指挥官随身携带的证据文件 Radio 的 item serial。
        /// </summary>
        public static ushort GetO4EvidenceRadioSerial()
        {
            try
            {
                object plugin = GetPluginInstance();
                if (plugin == null) return 0;

                MethodInfo method = plugin.GetType().GetMethod("GetO4EvidenceRadioSerial", BindingFlags.Public | BindingFlags.Instance);
                object result = method?.Invoke(plugin, null);
                return result is ushort ? (ushort)result : (ushort)0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 将一个已存在的拾取物（Radio）注册为 Omaga1 证据，捡起时自动显示 HSM 文本。
        /// </summary>
        public static void RegisterEvidencePickup(ushort pickupSerial, string evidenceText)
        {
            try
            {
                object plugin = GetPluginInstance();
                if (plugin == null) return;

                MethodInfo method = plugin.GetType().GetMethod("RegisterEvidencePickup", BindingFlags.Public | BindingFlags.Instance);
                method?.Invoke(plugin, new object[] { pickupSerial, evidenceText });
            }
            catch
            {
            }
        }

        private static bool InvokeBool(string methodName, Player player)
        {
            try
            {
                object plugin = GetPluginInstance();
                MethodInfo method = plugin != null ? plugin.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance) : null;
                object value = method != null ? method.Invoke(plugin, new object[] { player }) : null;
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        private static void InvokeVoid(string methodName, string reason)
        {
            try
            {
                object plugin = GetPluginInstance();
                MethodInfo method = plugin != null ? plugin.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance) : null;
                method?.Invoke(plugin, new object[] { reason });
            }
            catch
            {
            }
        }

        private static object GetPluginInstance()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("Omaga1.LawLeftHandPlugin", false);
                PropertyInfo instanceProperty = type != null ? type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static) : null;
                object instance = instanceProperty != null ? instanceProperty.GetValue(null, null) : null;
                if (instance != null)
                {
                    return instance;
                }
            }

            return null;
        }
    }
}
