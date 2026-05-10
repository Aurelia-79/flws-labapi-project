using HintServiceMeow.Core.Enum;

namespace PlayerKillNumbers
{
    /// <summary>
    /// 插件配置类，所有字段均可在 config.yml 中修改
    /// </summary>
    public class PluginConfig
    {
        // ── 榜单标题（第一行）──────────────────────────────
        /// <summary>榜单标题文字</summary>
        public string TitleText { get; set; } = "本局玩家击杀榜";

        /// <summary>标题字体大小</summary>
        public int TitleFontSize { get; set; } = 22;

        // ── 第 2-4 名条目格式 ─────────────────────────────
        /// <summary>
        /// 第 2、3、4 行的显示格式，支持占位符：
        ///   {rank}     → 名次数字（1/2/3）
        ///   {username} → 玩家昵称
        ///   {kills}    → 击杀数
        /// </summary>
        public string EntryFormat { get; set; } = "{username} {kills}";

        /// <summary>条目字体大小</summary>
        public int EntryFontSize { get; set; } = 18;

        /// <summary>当某名次无玩家时显示的占位文字</summary>
        public string EmptyEntryText { get; set; } = "---";

        // ── Hint 位置 ─────────────────────────────────────
        /// <summary>榜单第一行的 X 坐标（水平位置，0 = 中心）</summary>
        public float XCoordinate { get; set; } = 0f;

        /// <summary>榜单第一行的 Y 坐标（垂直位置，像素，屏幕顶部为 0）</summary>
        public float YCoordinate { get; set; } = 200f;

        /// <summary>每行之间的额外行距（像素）</summary>
        public float LineSpacing { get; set; } = 30f;

        /// <summary>水平对齐方式：Center / Left / Right</summary>
        public HintAlignment Alignment { get; set; } = HintAlignment.Right;

        // ── 功能开关 ──────────────────────────────────────
        /// <summary>插件是否启用</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>榜单显示的最大条目数（第 2-4 行，最多 3 条）</summary>
        public int MaxEntries { get; set; } = 3;

        /// <summary>自动刷新间隔（秒），0 = 仅在击杀时刷新</summary>
        public float RefreshInterval { get; set; } = 5f;
    }
}
