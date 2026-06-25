using System;
using System.ComponentModel;

namespace SeeNoEvilServerBridge
{
    public sealed class BridgeConfig
    {
        [Description("Whether the HTTP bridge is enabled.")]
        public bool IsEnabled { get; set; } = true;

        [Description("HTTP listen host. Use 0.0.0.0 to allow remote website access.")]
        public string ListenHost { get; set; } = "0.0.0.0";

        [Description("HTTP listen port for the bridge.")]
        public int ListenPort { get; set; } = 17251;

        [Description("Shared secret. Website must send this value in X-Bridge-Token.")]
        public string BridgeToken { get; set; } = "change-this-bridge-token";

        [Description("Optional absolute server log file path. Empty means auto-detect latest log.")]
        public string LogFilePath { get; set; } = string.Empty;

        [Description("Maximum log lines any request may read.")]
        public int MaxLogLines { get; set; } = 1000;

        [Description("Maximum in-memory console output lines captured during this server process.")]
        public int MaxConsoleBufferLines { get; set; } = 3000;

        [Description("Delay in milliseconds before restart/shutdown commands are executed.")]
        public int DangerousActionDelayMilliseconds { get; set; } = 1000;
    }
}
