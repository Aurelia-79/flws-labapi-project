using System;
using CommandSystem;

namespace FinalEmergencyEscapePlugin.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class EmergencyEscapeCommand : ICommand
    {
        public string Command
        {
            get { return "emergencyescape"; }
        }

        public string[] Aliases
        {
            get { return new[] { "ee", "startescape" }; }
        }

        public string Description
        {
            get { return "Starts the final emergency escape sequence and manages round music selection."; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            EmergencyEscapePlugin plugin = EmergencyEscapePlugin.Instance;
            if (plugin == null)
            {
                response = "Emergency escape plugin is not loaded.";
                return false;
            }

            if (arguments.Count == 0)
            {
                return plugin.TryForceStartEmergencyEscape(null, out response);
            }

            string firstArgument = arguments.At(0);
            if (string.Equals(firstArgument, "music", StringComparison.OrdinalIgnoreCase))
            {
                return ExecuteMusicSubcommand(plugin, arguments, out response);
            }

            if (string.Equals(firstArgument, "start", StringComparison.OrdinalIgnoreCase))
            {
                if (arguments.Count == 1)
                {
                    return plugin.TryForceStartEmergencyEscape(null, out response);
                }

                int startIndex;
                if (!int.TryParse(arguments.At(1), out startIndex))
                {
                    response = "Usage: emergencyescape start [musicIndex]";
                    return false;
                }

                return plugin.TryForceStartEmergencyEscape(startIndex, out response);
            }

            int directIndex;
            if (int.TryParse(firstArgument, out directIndex))
            {
                return plugin.TryForceStartEmergencyEscape(directIndex, out response);
            }

            response = "Usage: emergencyescape [musicIndex] | emergencyescape start [musicIndex] | emergencyescape music <list|clear|index>";
            return false;
        }

        private static bool ExecuteMusicSubcommand(EmergencyEscapePlugin plugin, ArraySegment<string> arguments, out string response)
        {
            if (arguments.Count == 1)
            {
                response = plugin.GetRoundAudioCandidateSummary();
                return true;
            }

            string secondArgument = arguments.At(1);
            if (string.Equals(secondArgument, "list", StringComparison.OrdinalIgnoreCase))
            {
                response = plugin.GetRoundAudioCandidateSummary();
                return true;
            }

            if (string.Equals(secondArgument, "clear", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(secondArgument, "random", StringComparison.OrdinalIgnoreCase))
            {
                return plugin.TryClearRoundAudioOverride(out response);
            }

            int musicIndex;
            if (!int.TryParse(secondArgument, out musicIndex))
            {
                response = "Usage: emergencyescape music <list|clear|index>";
                return false;
            }

            return plugin.TrySetRoundAudioOverride(musicIndex, out response);
        }
    }
}
