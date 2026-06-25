using LabApi.Features.Console;

namespace TextChatMeow
{
    internal static class DebugLogger
    {
        public static bool Enabled
        {
            get
            {
                return Plugin.Instance != null &&
                       Plugin.Instance.Config != null &&
                       Plugin.Instance.Config.DebugInfoOutput;
            }
        }

        public static void Info(string message)
        {
            if (!Enabled)
            {
                return;
            }

            Logger.Info("[TextChatMeow Debug] " + message);
        }

        public static void Verbose(string message)
        {
            if (!Enabled ||
                Plugin.Instance.Config == null ||
                !Plugin.Instance.Config.DebugVerboseInfoOutput)
            {
                return;
            }

            Logger.Info("[TextChatMeow Verbose] " + message);
        }
    }
}
