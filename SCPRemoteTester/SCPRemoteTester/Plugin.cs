using System;
using LabApi.Features;
using LabLogger = LabApi.Features.Console.Logger;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;

namespace SCPRemoteTester
{
    public sealed class Plugin : Plugin<Config>
    {
        public static Plugin Instance { get; private set; }
        public DummyManager Dummies { get; } = new();
        public TesterController Controller { get; private set; }

        private HttpServer _server;

        public override string Name => "SCPRemoteTester";
        public override string Description => "远程测试工具 — HTTP API 生成假人、执行 RA 命令、控制回合";
        public override string Author => "Reasonix";
        public override Version Version => new(1, 0, 0);
        public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);
        public override LoadPriority Priority => LoadPriority.Low;

        public override void Enable()
        {
            Instance = this;

            if (!Config.IsEnabled)
            {
                LabLogger.Info("[SCPRemoteTester] 插件已禁用");
                return;
            }

            // 创建主线程 MonoBehaviour 控制器
            var go = new GameObject("SCPRemoteTesterController");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            Controller = go.AddComponent<TesterController>();
            Dummies.SetController(Controller);

            _server = new HttpServer(Config, Dummies);
            _server.Start();
            LabLogger.Info("[SCPRemoteTester] 插件已启用");
        }

        public override void Disable()
        {
            _server?.Stop();
            _server = null;

            Dummies.DespawnAll();

            if (Controller != null)
                UnityEngine.Object.Destroy(Controller.gameObject);

            Instance = null;
            LabLogger.Info("[SCPRemoteTester] 插件已停用");
        }
    }
}
