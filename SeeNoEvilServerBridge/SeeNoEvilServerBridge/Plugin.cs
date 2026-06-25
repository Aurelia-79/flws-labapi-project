using System;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;

namespace SeeNoEvilServerBridge
{
    public sealed class Plugin : Plugin<BridgeConfig>
    {
        private BridgeHttpServer _server;

        public override string Name { get; } = "SeeNoEvilServerBridge";
        public override string Description { get; } = "HTTP bridge between SCP:SL server and See No Evil management system.";
        public override string Author { get; } = "OpenAI";
        public override Version Version { get; } = new Version(1, 0, 0);
        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);
        public override LoadPriority Priority { get; } = LoadPriority.Lowest;

        public override void Enable()
        {
            Logger.Info("[SeeNoEvilBridge] Starting SeeNoEvilServerBridge...");
            if (Config == null || !Config.IsEnabled)
            {
                Logger.Warn("[SeeNoEvilBridge] Bridge is disabled by config.");
                return;
            }

            Logger.Info(string.Format(
                "[SeeNoEvilBridge] Startup config: listen_host={0}, listen_port={1}, token_configured={2}, log_file_path={3}",
                string.IsNullOrWhiteSpace(Config.ListenHost) ? "0.0.0.0" : Config.ListenHost,
                Config.ListenPort <= 0 ? 17251 : Config.ListenPort,
                !string.IsNullOrWhiteSpace(Config.BridgeToken) && Config.BridgeToken != "change-this-bridge-token",
                string.IsNullOrWhiteSpace(Config.LogFilePath) ? "<auto>" : Config.LogFilePath));

            ConsoleLogCapture.Start(Config.MaxConsoleBufferLines);
            _server = new BridgeHttpServer(Config);
            string listenUrl = _server.Start();
            Logger.Info(string.Format("[SeeNoEvilBridge] SeeNoEvilServerBridge started successfully. URL={0}", listenUrl));
        }

        public override void Disable()
        {
            Logger.Info("[SeeNoEvilBridge] Stopping SeeNoEvilServerBridge...");
            if (_server != null)
            {
                _server.Stop();
                _server = null;
            }
            ConsoleLogCapture.Stop();

            Logger.Info("[SeeNoEvilBridge] SeeNoEvilServerBridge stopped.");
        }
    }
}
