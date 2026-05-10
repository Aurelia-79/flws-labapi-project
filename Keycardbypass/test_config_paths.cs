using System;
using System.IO;

namespace KeycardbypassTest
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("测试 Keycardbypass 配置文件路径逻辑");
            Console.WriteLine("=====================================");
            
            // 模拟 PathManager.Configs.FullName 的路径
            string basePath = @"C:\Users\Administrator\AppData\Roaming\SCP Secret Laboratory\LabAPI\configs";
            Console.WriteLine($"基础配置路径: {basePath}");
            
            // 检查目录是否存在
            if (!Directory.Exists(basePath))
            {
                Console.WriteLine($"目录不存在，将创建: {basePath}");
                Directory.CreateDirectory(basePath);
            }
            
            // 创建一些示例端口目录
            string[] ports = { "7777", "8888", "9999" };
            foreach (var port in ports)
            {
                string portDir = Path.Combine(basePath, port);
                if (!Directory.Exists(portDir))
                {
                    Console.WriteLine($"创建端口目录: {portDir}");
                    Directory.CreateDirectory(portDir);
                }
                
                // 创建 Keycardbypass 子目录
                string pluginDir = Path.Combine(portDir, "Keycardbypass");
                if (!Directory.Exists(pluginDir))
                {
                    Console.WriteLine($"创建插件目录: {pluginDir}");
                    Directory.CreateDirectory(pluginDir);
                }
                
                // 创建配置文件
                string configFile = Path.Combine(pluginDir, "config.yml");
                if (!File.Exists(configFile))
                {
                    Console.WriteLine($"创建配置文件: {configFile}");
                    string defaultConfig = @"# KeycardBypass 配置文件
isPluginEnabled: true
allowBackpackKeycardOpen: true
allowCheckpointBypass: false
allowHeavyDoorBypass: false
allowEscapeDoorBypass: false
sendHintOnSuccess: true
sendHintOnFail: false
debugMode: false
allowScpToUse: false
hideHintsForAdmin: true
hintSuccess: '背包钥匙卡已验证，门已解锁！'
hintNoKeycard: '你没有对应权限的钥匙卡。'";
                    File.WriteAllText(configFile, defaultConfig);
                }
                
                Console.WriteLine($"端口 {port} 配置完成");
                Console.WriteLine($"  目录: {portDir}");
                Console.WriteLine($"  插件目录: {pluginDir}");
                Console.WriteLine($"  配置文件: {configFile}");
                Console.WriteLine();
            }
            
            Console.WriteLine("测试完成！");
            Console.WriteLine("按任意键退出...");
            Console.ReadKey();
        }
    }
}