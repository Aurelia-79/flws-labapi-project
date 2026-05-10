using CommandSystem;
using LabApi.Features.Wrappers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HammerDawnSec
    {
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class SpawnCommand : ICommand, IUsageProvider
        {
        public string Command => "nu7";
        public string[] Aliases => new string[] { "hammerdawn", "hd" };
        public string Description => "Spawn Nu7 Roles";
        public string[] Usage { get; set; } = { "<role/wave>", "<player>" };
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
            {
            if (arguments.Count < 1)
                {
                response = "Usage: nu7 <role/wave> <player>";
                return false;
                }
            string role = arguments.At(0).ToLower();
            Player targetPlayer = null;
            if (arguments.At(0).ToLower() == "wave")
                {
                return EventHandler.TrySpawnWave(out response);
                }
            if (arguments.Count >= 2)
                {
                string playerName = arguments.At(1);
                if (uint.TryParse(playerName, out uint Id))
                    {
                    targetPlayer = Player.ReadyList.Where(p => p.PlayerId == Id).FirstOrDefault();
                    }
                else
                    { 
                    LabApi.Features.Wrappers.Player.TryGetPlayersByName(playerName, out List<Player> players);
                    targetPlayer = players.FirstOrDefault();
                    }
                if (targetPlayer == null)
                    {
                    response = $"Player '{playerName}' not found.";
                    return false;
                    }
                }
            else
                {
                targetPlayer = LabApi.Features.Wrappers.Player.Get(sender);
                if (targetPlayer == null)
                    {
                    response = "You must specify a player when using this command from the console.";
                    return false;
                    }
                }
            switch (role)
                {
                case "commander":
                    {
                    HammerDawnSec.Roles.Commander commanderRole = new HammerDawnSec.Roles.Commander();
                    commanderRole.AddRole(targetPlayer);
                    response = $"Spawned Commander role for player '{targetPlayer.Nickname}'.";
                    return true;
                    }
                case "sergeant":
                    {
                    HammerDawnSec.Roles.Sergeant sergeantRole = new HammerDawnSec.Roles.Sergeant();
                    sergeantRole.AddRole(targetPlayer);
                    response = $"Spawned Sergeant role for player '{targetPlayer.Nickname}'.";
                    return true;
                    }
                case "private":
                    {
                    HammerDawnSec.Roles.Private privateRole = new HammerDawnSec.Roles.Private();
                    privateRole.AddRole(targetPlayer);
                    response = $"Spawned Private role for player '{targetPlayer.Nickname}'.";
                    return true;
                    }
                default:
                    {
                    response = $"Role '{role}' is not recognized.";
                    return false;
                    }
                }
            }
        }

    }
