using System;
using System.Collections.Generic;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace QuickResponseTeam.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class QrtCommand : ICommand
    {
        public string Command { get { return "qrt"; } }
        public string[] Aliases { get { return new[] { "rrhqrt" }; } }
        public string Description { get { return "Quick Response Team controls."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            QrtPlugin plugin = QrtPlugin.Instance;
            if (plugin == null)
            {
                response = "QuickResponseTeam is not enabled.";
                return false;
            }

            if (arguments.Count < 1)
            {
                response = "Usage: qrt force <soldier|medic|commander|gunner|director|主管> [player] | qrt call [player] | qrt status";
                return false;
            }

            List<string> args = ToList(arguments);
            string sub = args[0].ToLowerInvariant();
            if (sub == "status")
            {
                response = plugin.GetStatus();
                return true;
            }

            if (sub == "call")
            {
                Player caller = args.Count >= 2 ? ResolvePlayer(args[1]) : Player.Get(sender);
                return plugin.TryCallQrt(caller, out response);
            }

            if (sub == "force")
            {
                if (args.Count < 2)
                {
                    response = "Usage: qrt force <soldier|medic|commander|gunner|director|主管> [player]";
                    return false;
                }

                Player target = args.Count >= 3 ? ResolvePlayer(args[2]) : Player.Get(sender);
                if (target == null)
                {
                    response = "Target player was not found.";
                    return false;
                }

                if (string.Equals(args[1], "director", StringComparison.OrdinalIgnoreCase) || args[1] == "主管")
                {
                    return plugin.TryForceDirector(target, out response);
                }

                return plugin.TryForceRole(args[1], target, out response);
            }

            response = "Unknown qrt subcommand.";
            return false;
        }

        private static List<string> ToList(ArraySegment<string> arguments)
        {
            List<string> values = new List<string>();
            for (int i = 0; i < arguments.Count; i++)
            {
                values.Add(arguments.Array[arguments.Offset + i]);
            }

            return values;
        }

        private static Player ResolvePlayer(string query)
        {
            Player player = Player.Get(query);
            if (player != null)
            {
                return player;
            }

            int id;
            if (int.TryParse(query, out id))
            {
                player = Player.Get(id);
                if (player != null)
                {
                    return player;
                }
            }

            foreach (Player candidate in Player.List)
            {
                if (candidate != null && candidate.Nickname.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}