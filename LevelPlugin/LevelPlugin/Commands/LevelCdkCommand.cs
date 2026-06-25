using System;
using System.Globalization;
using System.Linq;
using CommandSystem;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Commands
{
    [CommandHandler(typeof(GameConsoleCommandHandler))]
    public sealed class LevelCdkCommand : ICommand
    {
        public string Command { get; } = "levelcdk";

        public string[] Aliases { get; } = { "vipcdk", "snvipcdk" };

        public string Description { get; } = "生成等级插件 VIP 兑换 CDK。";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            Plugin? plugin = Plugin.Instance;
            if (plugin?.CdkService == null)
            {
                response = "等级插件或 CDK 服务未加载。";
                return false;
            }

            string[] args = arguments.ToArray();
            if (args.Length < 2 || !IsCreateAction(args[0]))
            {
                response = "用法：levelcdk create <vip天数> [数量]\n示例：levelcdk create 30 5";
                return false;
            }

            if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int vipDays) || vipDays <= 0)
            {
                response = "VIP 天数必须是大于 0 的整数。";
                return false;
            }

            int count = 1;
            if (args.Length >= 3 && (!int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count <= 0))
            {
                response = "数量必须是大于 0 的整数。";
                return false;
            }

            if (args.Length >= 4)
            {
                response = "CDK 码由插件自动生成，不支持手动指定。";
                return false;
            }

            try
            {
                CdkCode[] created = plugin.CdkService.CreateCodes(vipDays, count).ToArray();
                response = "已生成 VIP CDK：\n" + string.Join(
                    "\n",
                    created.Select(code => string.Format(CultureInfo.InvariantCulture, "{0} -> {1} 天VIP", code.Code, code.VipDays)));
                return true;
            }
            catch (Exception ex)
            {
                response = "生成 CDK 失败：" + ex.Message;
                return false;
            }
        }

        private static bool IsCreateAction(string value)
        {
            string action = (value ?? string.Empty).Trim().ToLowerInvariant();
            return action == "create" || action == "生成" || action == "add";
        }
    }
}
