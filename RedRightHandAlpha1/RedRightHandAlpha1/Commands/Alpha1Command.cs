using System;
using System.Collections.Generic;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace RedRightHandAlpha1.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class Alpha1Command : ICommand
    {
        public string Command { get { return "rrha1"; } }
        public string[] Aliases { get { return new[] { "a1" }; } }
        public string Description { get { return "Alpha-1 Red Right Hand controls."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Alpha1Plugin plugin = Alpha1Plugin.Instance;
            if (plugin == null)
            {
                response = "RedRightHandAlpha1 is not enabled.";
                return false;
            }

            if (arguments.Count < 1)
            {
                response = "Usage: rrha1 call | rrha1 force <commander|heavy|specialist|sniper|soldier> [player] | rrha1 objective aa_code|aa_shutdown|broadcast complete|reset | rrha1 status";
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
                return plugin.TryCallAlpha1(out response);
            }

            if (sub == "force")
            {
                if (args.Count < 2)
                {
                    response = "Usage: rrha1 force <commander|heavy|specialist|sniper|soldier> [player]";
                    return false;
                }

                Player target = args.Count >= 3 ? ResolvePlayer(args[2]) : Player.Get(sender);
                if (target == null)
                {
                    response = "Target player was not found.";
                    return false;
                }

                return plugin.TryForceRole(args[1], target, out response);
            }

            if (sub == "objective")
            {
                if (args.Count < 3)
                {
                    response = "Usage: rrha1 objective aa_code|aa_shutdown|broadcast complete|reset";
                    return false;
                }

                return plugin.TrySetObjective(args[1], args[2], out response);
            }

            response = "Unknown rrha1 subcommand.";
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
