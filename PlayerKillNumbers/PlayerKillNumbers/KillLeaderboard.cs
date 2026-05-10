using System.Collections.Generic;
using System.Linq;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Wrappers;

namespace PlayerKillNumbers
{
    /// <summary>
    /// 管理本局击杀数据，并向所有在线玩家刷新 Hint 榜单
    /// </summary>
    public class KillLeaderboard
    {
        // key = UserId，value = 击杀数
        private readonly Dictionary<string, int> _killCounts = new Dictionary<string, int>();
        // key = UserId，value = 昵称（死亡/离线后仍保留记录）
        private readonly Dictionary<string, string> _nicknames = new Dictionary<string, string>();

        // 每位玩家身上挂的 Hint 槽位，key = UserId
        private readonly Dictionary<string, List<Hint>> _playerHints = new Dictionary<string, List<Hint>>();

        private static PluginConfig Cfg => Plugin.Instance.Config;

        // ── 公开 API ─────────────────────────────────────────────────────────

        /// <summary>记录一次击杀</summary>
        public void RegisterKill(Player killer)
        {
            if (killer == null || killer.IsHost)
                return;

            string uid = killer.UserId;
            if (string.IsNullOrEmpty(uid)) return;

            if (!_killCounts.ContainsKey(uid))
                _killCounts[uid] = 0;

            _killCounts[uid]++;
            _nicknames[uid] = killer.Nickname;
        }

        /// <summary>清空本局所有数据并移除所有 Hint</summary>
        public void Reset()
        {
            foreach (var pair in _playerHints)
            {
                Player p = Player.List.FirstOrDefault(x => x.UserId == pair.Key);
                if (p == null) continue;

                PlayerDisplay pd = NWPlayerExtension.GetPlayerDisplay(p);
                foreach (var hint in pair.Value)
                    pd.RemoveHint(hint);
            }

            _killCounts.Clear();
            _nicknames.Clear();
            _playerHints.Clear();
        }

        /// <summary>向所有在线玩家刷新榜单显示</summary>
        public void RefreshAll()
        {
            if (!Cfg.IsEnabled) return;

            var top = GetTopEntries(Cfg.MaxEntries);

            foreach (Player player in Player.ReadyList)
            {
                if (player.IsHost) continue;
                RefreshForPlayer(player, top);
            }
        }

        /// <summary>新玩家加入时，给他初始化 Hint 槽位</summary>
        public void InitPlayer(Player player)
        {
            if (player == null || player.IsHost) return;
            if (string.IsNullOrEmpty(player.UserId)) return;
            EnsureHints(player);
        }

        /// <summary>玩家离开时，清理其 Hint 槽位</summary>
        public void CleanupPlayer(Player player)
        {
            if (player == null) return;

            // 玩家断开时 UserId 可能已被清空，直接跳过
            string uid = player.UserId;
            if (string.IsNullOrEmpty(uid)) return;

            if (!_playerHints.TryGetValue(uid, out var hints)) return;

            // 玩家已离线，PlayerDisplay 可能已失效，捕获任何异常
            try
            {
                PlayerDisplay pd = NWPlayerExtension.GetPlayerDisplay(player);
                if (pd != null)
                {
                    foreach (var hint in hints)
                        pd.RemoveHint(hint);
                }
            }
            catch { /* 玩家已离线，忽略 Hint 清理失败 */ }

            _playerHints.Remove(uid);
        }

        // ── 私有实现 ──────────────────────────────────────────────────────────

        /// <summary>获取按击杀数排序的前 N 名</summary>
        private List<(string Nickname, int Kills)> GetTopEntries(int count)
        {
            return _killCounts
                .OrderByDescending(kv => kv.Value)
                .Take(count)
                .Select(kv =>
                {
                    string nick = _nicknames.TryGetValue(kv.Key, out var n) ? n : kv.Key;
                    return (nick, kv.Value);
                })
                .ToList();
        }

        /// <summary>确保该玩家已有 Hint 槽位（标题 + 3 条目）并返回</summary>
        private List<Hint> EnsureHints(Player player)
        {
            string uid = player.UserId;
            if (_playerHints.TryGetValue(uid, out var existing))
                return existing;

            var hints   = new List<Hint>();
            PlayerDisplay pd = NWPlayerExtension.GetPlayerDisplay(player);

            // 第 0 条：标题行
            hints.Add(new Hint
            {
                Text         = Cfg.TitleText,
                FontSize     = Cfg.TitleFontSize,
                XCoordinate  = Cfg.XCoordinate,
                YCoordinate  = Cfg.YCoordinate,
                Alignment    = Cfg.Alignment,
            });

            // 第 1-3 条：排名条目
            for (int i = 0; i < 3; i++)
            {
                hints.Add(new Hint
                {
                    Text        = Cfg.EmptyEntryText,
                    FontSize    = Cfg.EntryFontSize,
                    XCoordinate = Cfg.XCoordinate,
                    YCoordinate = Cfg.YCoordinate + Cfg.LineSpacing * (i + 1),
                    Alignment   = Cfg.Alignment,
                });
            }

            foreach (var h in hints)
                pd.AddHint(h);

            _playerHints[uid] = hints;
            return hints;
        }

        /// <summary>给单个玩家刷新榜单文字</summary>
        private void RefreshForPlayer(Player player, List<(string Nickname, int Kills)> top)
        {
            var hints = EnsureHints(player);

            // 标题
            hints[0].Text = Cfg.TitleText;

            // 条目 1-3
            for (int i = 0; i < 3; i++)
            {
                if (i < top.Count)
                {
                    var (nick, kills) = top[i];
                    hints[i + 1].Text = Cfg.EntryFormat
                        .Replace("{rank}",     (i + 1).ToString())
                        .Replace("{username}", nick)
                        .Replace("{kills}",    kills.ToString());
                    hints[i + 1].Hide = false;
                }
                else
                {
                    hints[i + 1].Text = Cfg.EmptyEntryText;
                    hints[i + 1].Hide = false;
                }
            }
        }
    }
}
