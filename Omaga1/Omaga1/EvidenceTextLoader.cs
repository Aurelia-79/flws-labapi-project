using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LabApi.Features.Console;

namespace Omaga1
{
    public static class EvidenceTextLoader
    {
        private static readonly string[] DefaultEvidenceTexts =
        {
            "## 001 - O4 指挥官日记片段\n文件：O4_Personal/journal_encrypted.txt\n摘要：日记记录了 O4 对 Dr. K. Lin 的胁迫、封口威胁、医疗报告篡改，以及将相关人员调离站点。",
            "## 002 - 人事部内部通讯记录\n时间：2024-07-17\n摘要：Marlon 与 Voss 讨论阻止实习生联系伦理委员会，清除草稿并制造交通事故伪装成疲劳驾驶。",
            "## 003 - Site-02 弹药库季度检验备忘录\n编号：AMM-25-0041\n摘要：Alpha 核弹头外壳被劣质材料替换，真实检验报告被 Voss 压下并要求重写为合格。",
            "## 004 - SCP-███ 事故后内部调查原稿\n编号：IR-244-█\n摘要：长期削减维护预算导致过滤系统失效，神经毒气进入走廊；原稿追责 Voss 与 Marlon，后被改写。",
            "## 005 - 重型收容区墙体检测片段\n时间：2024-12-04\n摘要：新墙体标称石墨烯增强混凝土，实测为普通 C30 商用混凝土；施工监理曾上报后被调离。",
            "## 006 - Site-02 电力分配异常日志\n时间：2024-09-15\n摘要：两台备用机组因维护预算取消无法启动，批准人为 Dr. H. Voss，收容温控随后进入异常状态。",
            "## 007 - D 级人员膳食日志\n时间：2024-03 至 2025-01\n摘要：Marlon 将 D 级膳食预算大幅削减并更换为关联供应商，导致多名 D 级营养不良和执勤事故。",
            "## 008 - 安全装备库私下对话记录\n时间：2024-11-05\n摘要：特工发现 IV 级插板被替换成低级软甲，怀疑 Marlon 倒卖真装备并伪造战损说明。",
            "## 009 - D 级人员转移记录\n时间：2025-01-18\n摘要：焚化炉技术员发现所谓处决袋内是混凝土块，押送记录显示 D 级被活体转卖给外部公司。",
            "## 010 - 安全控制室值班日志\n时间：2024-12-09\n摘要：Marlon 修改摄像头刷新率和夜视配置换取节能奖金，导致收容突破前异常未被及时发现。",
        };

        public static List<EvidenceDefinition> Load(string configuredPath, string configDirectory, string pluginDirectory)
        {
            string path = ResolvePath(configuredPath, configDirectory, pluginDirectory);
            EnsureDefaultFile(path);

            try
            {
                string text = File.ReadAllText(path, Encoding.UTF8);
                List<EvidenceDefinition> entries = Parse(text);
                if (entries.Count > 0)
                {
                    return entries;
                }

                Logger.Warn("Evidence file is empty after parsing, using built-in defaults: " + path);
            }
            catch (Exception exception)
            {
                Logger.Error("Failed to load evidence file, using built-in defaults: " + exception);
            }

            return BuildDefaults();
        }

        public static string ResolvePath(string configuredPath, string configDirectory, string pluginDirectory)
        {
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                configuredPath = "evidence.txt";
            }

            if (IsRootedPath(configuredPath))
            {
                return configuredPath;
            }

            string configPath = TryCombinePath(configDirectory, configuredPath);
            if (!string.IsNullOrEmpty(configPath) && File.Exists(configPath))
            {
                return configPath;
            }

            string pluginPath = TryCombinePath(pluginDirectory, configuredPath);
            if (!string.IsNullOrEmpty(pluginPath) && File.Exists(pluginPath))
            {
                return pluginPath;
            }

            return string.IsNullOrEmpty(configPath) ? configuredPath : configPath;
        }

        public static List<EvidenceDefinition> Parse(string text)
        {
            List<EvidenceDefinition> result = new List<EvidenceDefinition>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return result;
            }

            List<string> current = new List<string>();
            using (StringReader reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (trimmed == "---" || trimmed.Length == 0)
                    {
                        AddEntry(result, current);
                        current.Clear();
                        continue;
                    }

                    current.Add(line.TrimEnd());
                }
            }

            AddEntry(result, current);
            return result;
        }

        private static void AddEntry(List<EvidenceDefinition> result, List<string> lines)
        {
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
            {
                lines.RemoveAt(0);
            }

            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[lines.Count - 1]))
            {
                lines.RemoveAt(lines.Count - 1);
            }

            if (lines.Count == 0)
            {
                return;
            }

            string text = string.Join("\n", lines.ToArray()).Trim();
            if (text.Length == 0)
            {
                return;
            }

            result.Add(new EvidenceDefinition(result.Count + 1, text));
        }

        private static void EnsureDefaultFile(string path)
        {
            if (File.Exists(path))
            {
                return;
            }

            try
            {
                string directory = TryGetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                StringBuilder builder = new StringBuilder();
                builder.AppendLine("# 律法左手证据候选文件");
                builder.AppendLine("# 格式：一条证据一段；空行或单独一行 --- 分隔。");
                builder.AppendLine("# 这里不要写真假标记，插件每局会从候选中抽取5条，再随机指定2条为假证据。");
                builder.AppendLine();

                for (int index = 0; index < DefaultEvidenceTexts.Length; index++)
                {
                    if (index > 0)
                    {
                        builder.AppendLine("---");
                    }

                    builder.AppendLine(DefaultEvidenceTexts[index]);
                }

                File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
            }
            catch (Exception exception)
            {
                Logger.Warn("Failed to create default evidence file at " + path + ": " + exception.Message);
            }
        }

        private static bool IsRootedPath(string path)
        {
            try
            {
                return Path.IsPathRooted(path);
            }
            catch
            {
                return false;
            }
        }

        private static string TryCombinePath(string directory, string relativePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                {
                    return relativePath;
                }

                return Path.Combine(directory, relativePath);
            }
            catch
            {
                return relativePath;
            }
        }

        private static string TryGetDirectoryName(string path)
        {
            try
            {
                return Path.GetDirectoryName(path);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static List<EvidenceDefinition> BuildDefaults()
        {
            List<EvidenceDefinition> defaults = new List<EvidenceDefinition>();
            for (int index = 0; index < DefaultEvidenceTexts.Length; index++)
            {
                defaults.Add(new EvidenceDefinition(index + 1, DefaultEvidenceTexts[index]));
            }

            return defaults;
        }
    }
}
