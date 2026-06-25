using System.ComponentModel;

namespace SCPRemoteTester
{
    public sealed class Config
    {
        [Description("是否启用插件")]
        public bool IsEnabled { get; set; } = true;

        [Description("HTTP 监听地址，0.0.0.0 表示接受所有来源")]
        public string ListenHost { get; set; } = "0.0.0.0";

        [Description("HTTP 监听端口")]
        public int ListenPort { get; set; } = 17252;

        [Description("认证令牌，客户端需在 X-Auth-Token 请求头中携带")]
        public string AuthToken { get; set; } = "change-me";
    }
}

