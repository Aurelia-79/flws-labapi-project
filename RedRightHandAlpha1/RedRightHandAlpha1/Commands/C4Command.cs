using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace RedRightHandAlpha1.Commands
{
    /// <summary>
    /// A1 成员在广播室内使用的 C4 部署命令。
    /// </summary>
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class C4Command : ICommand
    {
        public string Command { get { return "a1_c4"; } }
        public string[] Aliases { get { return new[] { "a1c4", "c4" }; } }
        public string Description { get { return "在广播室部署 C4 炸弹。"; } }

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

            if (plugin.Controller == null)
            {
                response = "Alpha-1 控制器未初始化。";
                return false;
            }

            return plugin.Controller.TryPlantC4(player, out response);
        }
    }
}