using System;
using System.Collections.Generic;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace HammerDawnSec.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class ForceHammerCommand : ICommand
    {
        public string Command => "hammer_force";

        public string[] Aliases => new[] { "hammer", "hf", "hforce" };

        public string Description => "落锤特遣队控制。用法：hammer force，hammer force commander|sergeant|private|soldier <玩家>，hammer status";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (HammerDownPlugin.Instance == null || HammerDownPlugin.Instance.Controller == null)
            {
                response = "落锤插件未启用。";
                return false;
            }

            var controller = HammerDownPlugin.Instance.Controller;
            List<string> args = ToList(arguments);

            if (args.Count == 0)
            {
                response = "用法：hammer force，hammer force <角色> [玩家]，hammer status";
                return false;
            }

            string sub = args[0].ToLowerInvariant();

            if (sub == "force" || sub == "f")
            {
                if (args.Count < 2)
                {
                    controller.ForceSpawnWave();
                    response = "已强制刷新落锤特遣队。";
                    return true;
                }

                string role = args[1];
                Player target;
                if (args.Count >= 3)
                {
                    string nameOrId = args[2];
                    target = ResolvePlayer(nameOrId);
                    if (target == null)
                    {
                        response = "找不到目标玩家: " + nameOrId;
                        return false;
                    }
                }
                else
                {
                    target = Player.Get(sender);
                    if (target == null)
                    {
                        response = "无法获取发起人玩家。";
                        return false;
                    }
                }

                if (controller.ForceSpawnSingle(target, role))
                {
                    response = "已将 " + target.Nickname + " 刷新为落锤 " + role + "。";
                    return true;
                }

                response = "角色参数错误：commander|sergeant|private|soldier";
                return false;
            }

            if (sub == "status" || sub == "s" || sub == "info")
            {
                response = controller.GetStatus();
                return true;
            }

            response = "未知子命令: " + sub + "。用法：hammer force，hammer force <角色> [玩家]，hammer status";
            return false;
        }

        private static List<string> ToList(ArraySegment<string> arguments)
        {
            List<string> values = new List<string>();
            for (int i = 0; i < arguments.Count; i++)
                values.Add(arguments.Array[arguments.Offset + i]);
            return values;
        }

        private static Player ResolvePlayer(string query)
        {
            Player player = Player.Get(query)
                ?? Player.GetByNickname(query)
                ?? Player.GetByDisplayName(query);
            if (player != null) return player;

            foreach (Player candidate in Player.List)
            {
                if (candidate != null && candidate.Nickname.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    return candidate;
            }

            return null;
        }
    }
}
