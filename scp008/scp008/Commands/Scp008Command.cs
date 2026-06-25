using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace Scp008.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class Scp008Command : ICommand
    {
        public string Command
        {
            get { return "scp008"; }
        }

        public string[] Aliases
        {
            get { return new[] { "give008" }; }
        }

        public string Description
        {
            get { return "Give SCP008, directly infect a target player, or force spawn Beta-7."; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Scp008Plugin plugin = Scp008Plugin.Instance;
            if (plugin == null)
            {
                response = "SCP008 plugin is not loaded.";
                return false;
            }

            string[] args = arguments.ToArray();
            if (args.Length < 1)
            {
                response = "Usage: scp008 <give|infect> <playerId|nickname|userId> | scp008 <beta7|spawnbeta7|forcebeta7>";
                return false;
            }

            string action = (args[0] ?? string.Empty).Trim().ToLowerInvariant();
            if (action == "beta7" || action == "spawnbeta7" || action == "forcebeta7")
            {
                return plugin.TryForceSpawnBeta7(out response);
            }

            if (action != "give" && action != "infect")
            {
                response = "Usage: scp008 <give|infect> <playerId|nickname|userId> | scp008 <beta7|spawnbeta7|forcebeta7>";
                return false;
            }

            if (args.Length < 2)
            {
                response = "Usage: scp008 <give|infect> <playerId|nickname|userId>";
                return false;
            }

            Player target = ResolveTarget(args[1]);
            if (target == null)
            {
                response = "Target player not found.";
                return false;
            }

            if (action == "give")
            {
                if (!plugin.TryGiveScp008ToPlayer(target, out response))
                {
                    return false;
                }

                response = $"Gave SCP008 to {target.Nickname}.";
                return true;
            }

            if (!plugin.TryForceInfectPlayer(target, out response))
            {
                return false;
            }

            response = $"Infected {target.Nickname} as SCP008 SCP-049-2.";
            return true;
        }

        private static Player ResolveTarget(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            uint playerId;
            if (uint.TryParse(input, out playerId))
            {
                Player byId = Player.Get(playerId);
                if (byId != null)
                {
                    return byId;
                }
            }

            Player byUserId = Player.Get(input);
            if (byUserId != null)
            {
                return byUserId;
            }

            List<Player> byName;
            if (Player.TryGetPlayersByName(input, out byName))
            {
                return byName.FirstOrDefault();
            }

            return null;
        }
    }
}
