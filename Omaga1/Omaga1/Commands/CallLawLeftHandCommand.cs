using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace Omaga1.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class CallLawLeftHandCommand : ICommand
    {
        public string Command
        {
            get { return "llh_law"; }
        }

        public string[] Aliases
        {
            get { return new[] { "calllaw", "lawleft" }; }
        }

        public string Description
        {
            get { return "嫌疑科研提交满证据后呼叫律法左手特遣队。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            if (LawLeftHandPlugin.Instance == null)
            {
                response = "律法左手插件未启用。";
                return false;
            }

            return LawLeftHandPlugin.Instance.TryCallLawLeftHand(player, out response);
        }
    }
}
