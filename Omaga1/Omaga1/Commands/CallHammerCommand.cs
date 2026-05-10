using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace Omaga1.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class CallHammerCommand : ICommand
    {
        public string Command
        {
            get { return "llh_hammer"; }
        }

        public string[] Aliases
        {
            get { return new[] { "callhammer", "lhhammer" }; }
        }

        public string Description
        {
            get { return "O4在广播室呼叫落锤特遣队。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            if (LawLeftHandPlugin.Instance == null)
            {
                response = "律法左手插件未启用。";
                return false;
            }

            return LawLeftHandPlugin.Instance.TryCallHammer(player, out response);
        }
    }
}
