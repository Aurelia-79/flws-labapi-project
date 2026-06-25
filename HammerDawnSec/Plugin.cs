using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabLogger = LabApi.Features.Console.Logger;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using System;
using UnityEngine;

namespace HammerDawnSec
{
    public class HammerDownPlugin : Plugin<Config>
    {
        public static HammerDownPlugin Instance;
        private HammerDownController controller;

        public HammerDownController Controller => controller;

        public override string Author => "安诺";
        public override string Name => "Nu-7Bot";
        public override string Description => "MTF HammerDown - 落锤特遣队";
        public override Version Version => new(1, 0, 0, 0);
        public override Version RequiredApiVersion => new(1, 1, 4, 0);

        public override void Enable()
        {
            Instance = this;

            GameObject obj = new GameObject("HammerDownController");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.hideFlags = HideFlags.HideAndDontSave;
            controller = obj.AddComponent<HammerDownController>();
            controller.Initialize(this);

            ServerEvents.CassieAnnouncing += OnCassieAnnouncing;

            LabLogger.Info("HammerDown plugin enabled.");
        }

        public override void Disable()
        {
            ServerEvents.CassieAnnouncing -= OnCassieAnnouncing;

            if (controller != null)
            {
                UnityEngine.Object.Destroy(controller.gameObject);
                controller = null;
            }

            Instance = null;
        }

        // ========== Static entry points for Omaga1 reflection ==========

        /// <summary>
        /// 触发全局落锤波次刷新（供 Omaga1 反射调用）
        /// </summary>
        public static void TriggerWaveSpawn()
        {
            if (Instance?.Controller != null)
            {
                Instance.Controller.ForceSpawnWave();
            }
        }

        /// <summary>
        /// 刷新单个落锤角色（供 Omaga1 反射调用）
        /// </summary>
        public static bool TrySpawnSingle(Player player, string roleName)
        {
            return Instance?.Controller?.ForceSpawnSingle(player, roleName) ?? false;
        }

        // ========== Event handlers ==========

        private void OnCassieAnnouncing(CassieAnnouncingEventArgs ev)
        {
            controller?.HandleCassieAnnouncing(ev);
        }
    }
}
