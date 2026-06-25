using System;
using System.Reflection;
using LabApi.Features.Console;

namespace RedRightHandAlpha1
{
    /// <summary>
    /// 桥接 LevelPlugin，用于向 A1 成员发放经验值。
    /// </summary>
    internal static class LevelPluginBridge
    {
        /// <summary>
        /// 向指定 UserId 的玩家发放经验值。
        /// </summary>
        public static void GrantExperience(string userId, int amount)
        {
            if (string.IsNullOrEmpty(userId) || amount <= 0)
            {
                return;
            }

            try
            {
                object pluginInstance = GetLevelPluginInstance();
                if (pluginInstance == null)
                {
                    Logger.Warn("LevelPluginBridge: LevelPlugin instance not found.");
                    return;
                }

                object statsService = GetPlayerStatsService(pluginInstance);
                if (statsService == null)
                {
                    Logger.Warn("LevelPluginBridge: PlayerStatsService not found.");
                    return;
                }

                // 获取或创建该玩家的 PersistentPlayerStats
                object persistentStats = GetOrLoadPersistentStats(statsService, userId);
                if (persistentStats == null)
                {
                    Logger.Warn("LevelPluginBridge: Could not get/create persistent stats for " + userId);
                    return;
                }

                // 调用 ExperienceService.AddExperience
                Type experienceServiceType = GetExperienceServiceType();
                MethodInfo addExperienceMethod = experienceServiceType != null
                    ? experienceServiceType.GetMethod("AddExperience", BindingFlags.Public | BindingFlags.Static)
                    : null;

                if (addExperienceMethod == null)
                {
                    Logger.Warn("LevelPluginBridge: ExperienceService.AddExperience not found.");
                    return;
                }

                addExperienceMethod.Invoke(null, new object[] { persistentStats, amount });

                // 保存到存储
                object store = GetStatsStore(pluginInstance);
                if (store != null)
                {
                    MethodInfo saveMethod = store.GetType().GetMethod("Save", BindingFlags.Public | BindingFlags.Instance);
                    saveMethod?.Invoke(store, new object[] { persistentStats });
                }

                Logger.Info(string.Format("LevelPluginBridge: Granted {0} XP to {1}.", amount, userId));
            }
            catch (Exception ex)
            {
                Logger.Warn("LevelPluginBridge: GrantExperience failed: " + ex.Message);
            }
        }

        private static object GetLevelPluginInstance()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("SeeNoEvilLevelPlugin.Plugin", false);
                if (type == null) continue;
                PropertyInfo instanceProp = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                if (instanceProp == null) continue;
                object instance = instanceProp.GetValue(null, null);
                if (instance != null) return instance;
            }

            return null;
        }

        private static object GetPlayerStatsService(object pluginInstance)
        {
            if (pluginInstance == null) return null;
            PropertyInfo prop = pluginInstance.GetType().GetProperty("PlayerStatsService", BindingFlags.Public | BindingFlags.Instance);
            return prop != null ? prop.GetValue(pluginInstance, null) : null;
        }

        private static object GetStatsStore(object pluginInstance)
        {
            if (pluginInstance == null) return null;
            PropertyInfo prop = pluginInstance.GetType().GetProperty("StatsStore", BindingFlags.Public | BindingFlags.Instance);
            return prop != null ? prop.GetValue(pluginInstance, null) : null;
        }

        private static object GetOrLoadPersistentStats(object statsService, string userId)
        {
            if (statsService == null) return null;

            try
            {
                // 通过反射调用 GetOrLoadPersistent 私有方法并传 userId 参数
                MethodInfo method = statsService.GetType().GetMethod("GetOrLoadPersistent",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (method != null)
                {
                    object result = method.Invoke(statsService, new object[] { userId, "Alpha-1 Operator" });
                    if (result != null) return result;
                }
            }
            catch
            {
            }

            return null;
        }

        private static Type GetExperienceServiceType()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("SeeNoEvilLevelPlugin.Services.ExperienceService", false);
                if (type != null) return type;
            }

            return null;
        }
    }
}