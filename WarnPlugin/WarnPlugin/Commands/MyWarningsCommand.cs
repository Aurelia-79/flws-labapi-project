using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace WarnPlugin.Commands
{
    [CommandHandler(typeof(GameConsoleCommandHandler))]
    public sealed class MyWarningsCommand : ICommand
    {
        public string Command
        {
            get { return "mywarnings"; }
        }

        public string[] Aliases
        {
            get { return new[] { "mywarn", "warnings", "我的警告" }; }
        }

        public string Description
        {
            get { return "查看自己的警告记录、每条警告理由和低信誉次数。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            WarnPluginMain plugin = WarnPluginMain.Instance;
            if (plugin == null)
            {
                response = "WarnPlugin 未加载。";
                return false;
            }

            Player player = sender != null ? Player.Get(sender) : null;
            if (player == null)
            {
                response = "该指令只能由游戏内玩家在控制台中使用。";
                return false;
            }

            response = plugin.FormatOwnRecordSummary(player);
            return true;
        }
    }
}
