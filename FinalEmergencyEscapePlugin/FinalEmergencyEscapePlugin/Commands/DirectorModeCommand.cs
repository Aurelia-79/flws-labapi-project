using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace FinalEmergencyEscapePlugin.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class DirectorModeCommand : ICommand
    {
        public string Command
        {
            get { return "director"; }
        }

        public string[] Aliases
        {
            get { return new[] { "filmmaker", "fm" }; }
        }

        public string Description
        {
            get { return "Allows an eligible player to switch between spectator and filmmaker mode after emergency escape has started."; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            EmergencyEscapePlugin plugin = EmergencyEscapePlugin.Instance;
            if (plugin == null)
            {
                response = "Emergency escape plugin is not loaded.";
                return false;
            }

            Player player = Player.Get(sender);
            if (player == null)
            {
                response = "You are not a player.";
                return false;
            }

            return plugin.TryTogglePlayerDirectorMode(player, out response);
        }
    }
}
