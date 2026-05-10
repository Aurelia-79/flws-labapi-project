using System;
using System.Collections.Generic;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace Omaga1.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class ForceCommand : ICommand
    {
        public string Command
        {
            get { return "llh_force"; }
        }

        public string[] Aliases
        {
            get { return new[] { "llhf" }; }
        }

        public string Description
        {
            get { return "管理员强制刷新落锤、律法左手或证据。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (LawLeftHandPlugin.Instance == null)
            {
                response = "律法左手插件未启用。";
                return false;
            }

            if (arguments.Count < 1)
            {
                response = "用法：llh_force o4 <玩家>，llh_force suspect|hammer|law|evidence，或 llh_force hammer|law commander|sergeant|private [玩家]";
                return false;
            }

            List<string> values = new List<string>();
            for (int index = 0; index < arguments.Count; index++)
            {
                values.Add(arguments.Array[arguments.Offset + index]);
            }

            return LawLeftHandPlugin.Instance.TryForceAction(values, Player.Get(sender), out response);
        }
    }
}
