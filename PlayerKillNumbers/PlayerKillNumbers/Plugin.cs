using System;
using LabApi.Events.CustomHandlers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;

namespace PlayerKillNumbers
{
    /// <summary>
    /// PlayerKillNumbers 插件主类
    /// </summary>
    public class Plugin : Plugin<PluginConfig>
    {
        /// <summary>单例，方便其他类访问配置</summary>
        public static Plugin Instance { get; private set; }

        public override string Name              => "PlayerKillNumbers";
        public override string Description       => "在玩家 HUD 上持续显示本局击杀榜（Top 3）";
        public override string Author            => "xiang";
        public override Version Version          => new Version(1, 0, 0);
        public override Version RequiredApiVersion => new Version(1, 0, 0);
        public override LoadPriority Priority    => LoadPriority.Medium;

        private KillLeaderboard _leaderboard;
        private EventHandler    _eventHandler;

        public override void Enable()
        {
            Instance = this;

            _leaderboard  = new KillLeaderboard();
            _eventHandler = new EventHandler(_leaderboard);

            // 注册所有事件
            CustomHandlersManager.RegisterEventsHandler(_eventHandler);

            // 若配置了定时刷新则启动定时器
            _eventHandler.StartTimer();

            LabApi.Features.Console.Logger.Info("[PlayerKillNumbers] 插件已启用");
        }

        public override void Disable()
        {
            _eventHandler.StopTimer();

            // 取消事件订阅
            CustomHandlersManager.UnregisterEventsHandler(_eventHandler);

            _leaderboard.Reset();

            _leaderboard  = null;
            _eventHandler = null;
            Instance      = null;

            LabApi.Features.Console.Logger.Info("[PlayerKillNumbers] 插件已禁用");
        }
    }
}
