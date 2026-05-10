using System;
using System.Text;
using CommandSystem;
using LabApi.Features.Wrappers;
using WarnPlugin.Data;

namespace WarnPlugin.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class WarnCommand : ICommand
    {
        public string Command
        {
            get { return "warn"; }
        }

        public string[] Aliases
        {
            get { return new[] { "warnings", "discipline", "警告", "处罚" }; }
        }

        public string Description
        {
            get { return "管理玩家警告记录和低信誉次数。"; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            WarnPluginMain plugin = WarnPluginMain.Instance;
            if (plugin == null)
            {
                response = "WarnPlugin 未加载。";
                return false;
            }

            string[] args = ToArray(arguments);
            if (args.Length == 0)
            {
                response = GetUsage();
                return false;
            }

            string action = args[0].ToLowerInvariant();
            if (action == "view")
            {
                return ExecuteView(plugin, args, out response);
            }

            if (action == "add")
            {
                return ExecuteAdd(plugin, args, sender, out response);
            }

            if (action == "remove" || action == "delete" || action == "revoke")
            {
                return ExecuteRemoveWarnings(plugin, args, out response);
            }

            if (action == "lowcred")
            {
                return ExecuteLowCred(plugin, args, out response);
            }

            response = GetUsage();
            return false;
        }

        private static bool ExecuteView(WarnPluginMain plugin, string[] args, out string response)
        {
            if (args.Length < 2)
            {
                response = "用法：warn view <playerId|nickname|userId>";
                return false;
            }

            PlayerDisciplineRecord record;
            string userId;
            string error;
            if (!plugin.TryResolveTarget(args[1], false, out userId, out record, out error))
            {
                response = error;
                return false;
            }

            response = plugin.FormatRecordSummary(userId, record);
            return true;
        }

        private static bool ExecuteAdd(WarnPluginMain plugin, string[] args, ICommandSender sender, out string response)
        {
            if (args.Length < 3)
            {
                response = "用法：warn add <playerId|nickname|userId> <reason>";
                return false;
            }

            string reason = JoinArguments(args, 2);
            if (string.IsNullOrWhiteSpace(reason))
            {
                response = "警告理由不能为空。";
                return false;
            }

            PlayerDisciplineRecord record;
            string userId;
            string error;
            if (!plugin.TryResolveTarget(args[1], true, out userId, out record, out error))
            {
                response = error;
                return false;
            }

            Player issuingPlayer = sender != null ? Player.Get(sender) : null;
            plugin.AddWarning(userId, reason, issuingPlayer != null ? issuingPlayer.UserId : "SERVER");
            response = "已为 " + userId + " 添加警告。";
            return true;
        }

        private static bool ExecuteLowCred(WarnPluginMain plugin, string[] args, out string response)
        {
            if (args.Length < 4)
            {
                response = "用法：warn lowcred <add|set|remove|revoke|clear> <playerId|nickname|userId> <count>";
                return false;
            }

            string operation = args[1].ToLowerInvariant();
            string target = args[2];
            int amount;
            if (operation == "clear")
            {
                amount = 0;
            }
            else if (!int.TryParse(args[3], out amount) || amount < 0)
            {
                response = "低信誉次数必须是非负整数。";
                return false;
            }

            PlayerDisciplineRecord record;
            string userId;
            string error;
            if (!plugin.TryResolveTarget(target, true, out userId, out record, out error))
            {
                response = error;
                return false;
            }

            int remaining;
            switch (operation)
            {
                case "add":
                    remaining = plugin.AddLowCred(userId, amount);
                    break;
                case "set":
                    remaining = plugin.SetLowCred(userId, amount);
                    break;
                case "remove":
                case "revoke":
                    remaining = plugin.RemoveLowCred(userId, amount);
                    break;
                case "clear":
                    remaining = plugin.SetLowCred(userId, 0);
                    break;
                default:
                    response = "用法：warn lowcred <add|set|remove|revoke|clear> <playerId|nickname|userId> <count>";
                    return false;
            }

            response = userId + " 的低信誉次数已更新为 " + remaining + "。";
            return true;
        }

        private static bool ExecuteRemoveWarnings(WarnPluginMain plugin, string[] args, out string response)
        {
            if (args.Length < 3)
            {
                response = "用法：warn remove <playerId|nickname|userId> <count>";
                return false;
            }

            int amount;
            if (!int.TryParse(args[2], out amount) || amount <= 0)
            {
                response = "警告移除数量必须是正整数。";
                return false;
            }

            PlayerDisciplineRecord record;
            string userId;
            string error;
            if (!plugin.TryResolveTarget(args[1], false, out userId, out record, out error))
            {
                response = error;
                return false;
            }

            int removed = plugin.RemoveWarnings(userId, amount);
            PlayerDisciplineRecord refreshedRecord;
            plugin.TryResolveTarget(userId, false, out userId, out refreshedRecord, out error);

            response = string.Format(
                "已从 {1} 移除 {0} 条警告。剩余警告：{2}。",
                removed,
                userId,
                refreshedRecord != null ? refreshedRecord.Warnings.Count : 0);
            return true;
        }

        private static string[] ToArray(ArraySegment<string> arguments)
        {
            string[] values = new string[arguments.Count];
            for (int index = 0; index < arguments.Count; index++)
            {
                values[index] = arguments.Array[arguments.Offset + index];
            }

            return values;
        }

        private static string JoinArguments(string[] values, int startIndex)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = startIndex; index < values.Length; index++)
            {
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(values[index]);
            }

            return builder.ToString();
        }

        private static string GetUsage()
        {
            return string.Join(Environment.NewLine, new[]
            {
                "warn view <playerId|nickname|userId>",
                "warn add <playerId|nickname|userId> <reason>",
                "warn remove <playerId|nickname|userId> <count>",
                "warn lowcred add <playerId|nickname|userId> <count>",
                "warn lowcred set <playerId|nickname|userId> <count>",
                "warn lowcred remove <playerId|nickname|userId> <count>",
                "warn lowcred revoke <playerId|nickname|userId> <count>",
                "warn lowcred clear <playerId|nickname|userId> 0"
            });
        }
    }
}
