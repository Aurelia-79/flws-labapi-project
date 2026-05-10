using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SyntaxTest
{
    // 模拟 Properties 基类
    public class Properties
    {
        public bool IsEnabled { get; set; }
        public static Properties CreateDefault() => new Properties();
    }

    // 模拟 KeycardBypassConfig 类
    public class KeycardBypassConfig : Properties
    {
        public bool IsPluginEnabled { get; set; } = true;
        public bool AllowBackpackKeycardOpen { get; set; } = true;
        public bool AllowCheckpointBypass { get; set; } = false;
        public bool AllowHeavyDoorBypass { get; set; } = false;
        public bool AllowEscapeDoorBypass { get; set; } = false;
        public bool SendHintOnSuccess { get; set; } = true;
        public bool SendHintOnFail { get; set; } = false;
        public bool DebugMode { get; set; } = false;
        public bool AllowScpToUse { get; set; } = false;
        public bool HideHintsForAdmin { get; set; } = true;
        public string HintSuccess { get; set; } = "背包钥匙卡已验证，门已解锁！";
        public string HintNoKeycard { get; set; } = "你没有对应权限的钥匙卡。";

        public new static KeycardBypassConfig CreateDefault()
        {
            return new KeycardBypassConfig();
        }
    }

    class Program
    {
        static void Main()
        {
            Console.WriteLine("语法测试开始...");
            
            // 测试字典创建
            var configPaths = new Dictionary<string, string>();
            var portConfigs = new Dictionary<string, KeycardBypassConfig>();
            
            Console.WriteLine("字典创建成功");
            
            // 测试配置文件创建
            var config = KeycardBypassConfig.CreateDefault();
            Console.WriteLine($"配置文件创建成功: IsPluginEnabled = {config.IsPluginEnabled}");
            
            // 测试路径操作
            string testPath = Path.Combine("test", "config.yml");
            Console.WriteLine($"路径组合测试: {testPath}");
            
            // 测试字符串插值
            string name = "TestPlugin";
            Console.WriteLine($"[{name}] 测试日志输出");
            
            Console.WriteLine("语法测试完成 - 所有基本语法检查通过！");
        }
    }
}