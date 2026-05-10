using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace Omaga1.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class SubmitEvidenceCommand : ICommand
    {
        public string Command
        {
            get { return "llh_submit"; }
        }

        public string[] Aliases
        {
            get { return new[] { "submitevidence", "evidence" }; }
        }

        public string Description
        {
            get { return "嫌疑科研提交已经发现的证据。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Player player = Player.Get(sender);
            if (LawLeftHandPlugin.Instance == null)
            {
                response = "律法左手插件未启用。";
                return false;
            }

            return LawLeftHandPlugin.Instance.TrySubmitEvidence(player, out response);
        }
    }
}
