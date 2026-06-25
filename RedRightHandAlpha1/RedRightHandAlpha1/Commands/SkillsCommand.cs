using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace RedRightHandAlpha1.Commands
{
    /// <summary>
    /// A1 成员使用角色技能的命令。
    /// </summary>
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class SkillsCommand : ICommand
    {
        public string Command { get { return "a1_skill"; } }
        public string[] Aliases { get { return new[] { "a1s", "a1skill" }; } }
        public string Description { get { return "激活你的 Alpha-1 角色技能。"; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Alpha1Plugin plugin = Alpha1Plugin.Instance;
            if (plugin == null)
            {
                response = "RedRightHandAlpha1 未启用。";
                return false;
            }

            Player player = Player.Get(sender);
            if (player == null)
            {
                response = "无效的玩家。";
                return false;
            }

            return plugin.TryActivateSkill(player, out response);
        }
    }
}