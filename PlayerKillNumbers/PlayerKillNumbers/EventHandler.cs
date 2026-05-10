using System.Threading;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;

namespace PlayerKillNumbers
{
    /// <summary>
    /// 负责订阅 LabAPI 事件，驱动击杀榜数据更新和 Hint 刷新
    /// </summary>
    public class EventHandler : CustomEventsHandler
    {
        private readonly KillLeaderboard _board;
        private Timer _refreshTimer;

        public EventHandler(KillLeaderboard board)
        {
            _board = board;
        }

        /// <summary>启动定时刷新（若 RefreshInterval > 0）</summary>
        public void StartTimer()
        {
            float interval = Plugin.Instance.Config.RefreshInterval;
            if (interval <= 0f) return;

            int ms = (int)(interval * 1000f);
            _refreshTimer = new Timer(_ => _board.RefreshAll(), null, ms, ms);
        }

        /// <summary>停止定时刷新</summary>
        public void StopTimer()
        {
            _refreshTimer?.Dispose();
            _refreshTimer = null;
        }

        // ── 玩家加入 ────────────────────────────────────────────────────
        public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            _board.InitPlayer(ev.Player);
            _board.RefreshAll();
        }

        // ── 玩家离开 ────────────────────────────────────────────────────
        public override void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            _board.CleanupPlayer(ev.Player);
        }

        // ── 玩家死亡（用 After 事件确保死亡已生效）──────────────────────
        public override void OnPlayerDeath(PlayerDeathEventArgs ev)
        {
            Player attacker = ev.Attacker;

            // 自杀 / 环境伤害不计入
            if (attacker == null || attacker == ev.Player) return;

            _board.RegisterKill(attacker);

            // 若没开定时器，每次击杀时立刻刷新
            if (Plugin.Instance.Config.RefreshInterval <= 0f)
                _board.RefreshAll();
        }

        // ── 回合开始：重置榜单 ──────────────────────────────────────────
        public override void OnServerRoundStarted()
        {
            _board.Reset();

            // 给所有已在线玩家初始化 Hint 槽位
            foreach (var player in Player.ReadyList)
                _board.InitPlayer(player);

            _board.RefreshAll();
        }

        // ── 回合等待玩家阶段：重置榜单 ─────────────────────────────────
        public override void OnServerWaitingForPlayers()
        {
            _board.Reset();
        }
    }
}
