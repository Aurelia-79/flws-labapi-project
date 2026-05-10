using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Paths;
using LabApi.Features.Console;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using Keycardbypass.Handlers;

namespace Keycardbypass
{
    /// <summary>
    /// KeycardBypass 鎻掍欢涓荤被 - 鏀寔澶氱鍙ｉ厤缃枃浠?    /// </summary>
    public class Keycardbypass : Plugin<KeycardBypassConfig>
    {
        public override string Name => "KeycardBypass";
        public override string Description => "鍏佽鐜╁浣跨敤鑳屽寘涓殑閽ュ寵鍗℃潈闄愭潵鎵撳紑瀵瑰簲鐨勯棬绂併€?;
        public override string Author => "YourName";
        public override Version Version => new Version(1, 0, 0);
        public override Version RequiredApiVersion => LabApi.Features.LabApiProperties.CurrentVersion;
        public override bool IsTransparent => true;

        // 瀛樺偍鎵€鏈夌鍙ｇ殑閰嶇疆鏂囦欢璺緞鍜岄厤缃?        private Dictionary<string, string> _configPaths = new Dictionary<string, string>();
        private Dictionary<string, KeycardBypassConfig> _portConfigs = new Dictionary<string, KeycardBypassConfig>();
        
        // 闂ㄧ澶勭悊鍣?        private DoorHandler _doorHandler;

        /// <summary>
        /// 鎻掍欢鍚敤鏃惰皟鐢?        /// </summary>
        public override void Enable()
        {
            try
            {
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] KeycardBypass 鎻掍欢寮€濮嬪姞杞?..");
                Logger.Info($"[{Name}] 鐗堟湰: {Version}");
                Logger.Info($"[{Name}] =========================================");
                
                // 鍔犺浇鎵€鏈夌鍙ｇ殑閰嶇疆鏂囦欢
                LoadAllPortConfigs();

                // 鍒濆鍖栭棬绂佸鐞嗗櫒
                InitializeDoorHandler();

                // 杈撳嚭鍔犺浇鎴愬姛鐨勯厤缃枃浠朵俊鎭?                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 閰嶇疆鏂囦欢鍔犺浇瀹屾垚锛?);
                Logger.Info($"[{Name}] 鎴愬姛鍔犺浇 {_configPaths.Count} 涓鍙ｇ殑閰嶇疆鏂囦欢:");
                
                // 缁熻淇℃伅
                int enabledPorts = 0;
                int disabledPorts = 0;
                
                foreach (var kvp in _configPaths)
                {
                    string portName = kvp.Key;
                    string configPath = kvp.Value;
                    bool fileExists = File.Exists(configPath);
                    
                    Logger.Info($"[{Name}] 鈹屸攢 绔彛: {portName}");
                    Logger.Info($"[{Name}] 鈹? 閰嶇疆鏂囦欢: {configPath}");
                    Logger.Info($"[{Name}] 鈹? 鐘舵€? {(fileExists ? "鉁?鍔犺浇鎴愬姛" : "鉁?鏂囦欢涓嶅瓨鍦?)}");
                    
                    if (_portConfigs.TryGetValue(portName, out var portConfig))
                    {
                        Logger.Info($"[{Name}] 鈹? 鎻掍欢鍚敤: {(portConfig.IsPluginEnabled ? "鉁?宸插惎鐢? : "鉁?宸茬鐢?)}");
                        
                        if (portConfig.IsPluginEnabled)
                            enabledPorts++;
                        else
                            disabledPorts++;
                    }
                    Logger.Info($"[{Name}] 鈹斺攢鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€");
                }
                
                // 鏄剧ず缁熻淇℃伅
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鍔犺浇缁熻:");
                Logger.Info($"[{Name}]   鈥?鎬荤鍙ｆ暟: {_configPaths.Count}");
                Logger.Info($"[{Name}]   鈥?宸插惎鐢ㄧ鍙? {enabledPorts}");
                Logger.Info($"[{Name}]   鈥?宸茬鐢ㄧ鍙? {disabledPorts}");
                Logger.Info($"[{Name}] =========================================");
                
                // 鏄剧ず姣忎釜绔彛鐨勮缁嗛厤缃?                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 璇︾粏閰嶇疆淇℃伅:");
                
                foreach (var kvp in _portConfigs)
                {
                    string portName = kvp.Key;
                    var portConfig = kvp.Value;
                    
                    Logger.Info($"[{Name}] 鈹屸攢 绔彛 {portName} 閰嶇疆璇︽儏:");
                    Logger.Info($"[{Name}] 鈹? 鈥?鎻掍欢鎬诲紑鍏? {(portConfig.IsPluginEnabled ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?鑳屽寘閽ュ寵鍗″紑闂? {(portConfig.AllowBackpackKeycardOpen ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?妫€鏌ョ偣闂˙ypass: {(portConfig.AllowCheckpointBypass ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?閲嶅瀷闂˙ypass: {(portConfig.AllowHeavyDoorBypass ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?鎾ょ鍖洪棬Bypass: {(portConfig.AllowEscapeDoorBypass ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?鎴愬姛鎻愮ず: {(portConfig.SendHintOnSuccess ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?澶辫触鎻愮ず: {(portConfig.SendHintOnFail ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?璋冭瘯妯″紡: {(portConfig.DebugMode ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?SCP鍙娇鐢? {(portConfig.AllowScpToUse ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?瀵圭鐞嗗憳闅愯棌鎻愮ず: {(portConfig.HideHintsForAdmin ? "鉁?鍚敤" : "鉁?绂佺敤")}");
                    Logger.Info($"[{Name}] 鈹? 鈥?鎴愬姛鎻愮ず娑堟伅: \"{portConfig.HintSuccess}\"");
                    Logger.Info($"[{Name}] 鈹? 鈥?鏃犻挜鍖欏崱鎻愮ず: \"{portConfig.HintNoKeycard}\"");
                    Logger.Info($"[{Name}] 鈹斺攢鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€");
                }
                
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鉁?鎻掍欢鍔犺浇鎴愬姛锛?);
                Logger.Info($"[{Name}]   鐗堟湰: {Version}");
                Logger.Info($"[{Name}]   浣滆€? {Author}");
                Logger.Info($"[{Name}]   鎻忚堪: {Description}");
                Logger.Info($"[{Name}] =========================================");
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鉁?鎻掍欢鍔犺浇澶辫触!");
                Logger.Info($"[{Name}] 閿欒: {ex.Message}");
                Logger.Info($"[{Name}] 鍫嗘爤璺熻釜: {ex.StackTrace}");
                Logger.Info($"[{Name}] =========================================");
            }
        }

        /// <summary>
        /// 鎻掍欢绂佺敤鏃惰皟鐢?        /// </summary>
        public override void Disable()
        {
            try
            {
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] KeycardBypass 鎻掍欢寮€濮嬬鐢?..");
                Logger.Info($"[{Name}] 鐗堟湰: {Version}");
                Logger.Info($"[{Name}] =========================================");
                
                // 鏄剧ず褰撳墠鐘舵€佺粺璁?                int totalPorts = _configPaths.Count;
                int enabledPorts = 0;
                
                foreach (var config in _portConfigs.Values)
                {
                    if (config.IsPluginEnabled)
                        enabledPorts++;
                }
                
                Logger.Info($"[{Name}] 褰撳墠鐘舵€佺粺璁?");
                Logger.Info($"[{Name}]   鈥?鎬婚厤缃鍙? {totalPorts}");
                Logger.Info($"[{Name}]   鈥?鍚敤涓鍙? {enabledPorts}");
                Logger.Info($"[{Name}]   鈥?绂佺敤涓鍙? {totalPorts - enabledPorts}");
                
                // 娓呯悊闂ㄧ澶勭悊鍣?                CleanupDoorHandler();
                
                // 淇濆瓨鎵€鏈夐厤缃紙濡傛灉闇€瑕侊級
                if (totalPorts > 0)
                {
                    Logger.Info($"[{Name}] 姝ｅ湪淇濆瓨閰嶇疆鏂囦欢...");
                    SaveAllConfigs();
                }
                
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鉁?鎻掍欢宸叉垚鍔熺鐢ㄣ€?);
                Logger.Info($"[{Name}]   杩愯鏃堕棿: [鍙坊鍔犺繍琛屾椂闂寸粺璁");
                Logger.Info($"[{Name}] =========================================");
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鉁?鎻掍欢绂佺敤杩囩▼涓彂鐢熼敊璇?");
                Logger.Info($"[{Name}] 閿欒淇℃伅: {ex.Message}");
                Logger.Info($"[{Name}] 鍫嗘爤璺熻釜: {ex.StackTrace}");
                Logger.Info($"[{Name}] =========================================");
            }
        }

        /// <summary>
        /// 鍔犺浇鎵€鏈夌鍙ｇ殑閰嶇疆鏂囦欢
        /// </summary>
        public override void LoadConfigs()
        {
            // 杩欎釜鏂规硶浼氳鍩虹被璋冪敤锛屼絾鎴戜滑浣跨敤鑷繁鐨?LoadAllPortConfigs 鏂规硶
            LoadAllPortConfigs();
        }

        /// <summary>
        /// 鍔犺浇鎵€鏈夌鍙ｇ殑閰嶇疆鏂囦欢
        /// </summary>
        private void LoadAllPortConfigs()
        {
            try
            {
                // 鑾峰彇 LabAPI 閰嶇疆鐩綍
                // PathManager.Configs.FullName 搴旇鎸囧悜绫讳技: C:\Users\Administrator\AppData\Roaming\SCP Secret Laboratory\LabAPI\configs
                string configsDir = PathManager.Configs.FullName;
                
                Logger.Info($"[{Name}] 閰嶇疆鐩綍: {configsDir}");
                
                if (!Directory.Exists(configsDir))
                {
                    Logger.Info($"[{Name}] 璀﹀憡: 閰嶇疆鐩綍涓嶅瓨鍦紝姝ｅ湪鍒涘缓...");
                    Directory.CreateDirectory(configsDir);
                }

                // 鑾峰彇鎵€鏈夌鍙ｅ彿鏂囦欢澶?                var portDirectories = Directory.GetDirectories(configsDir);
                Logger.Info($"[{Name}] 鎵弿閰嶇疆鐩綍: {configsDir}");
                Logger.Info($"[{Name}] 鎵惧埌 {portDirectories.Length} 涓鍙ｉ厤缃洰褰?);
                
                // 鏄剧ず鎵惧埌鐨勭鍙ｇ洰褰?                if (portDirectories.Length > 0)
                {
                    Logger.Info($"[{Name}] 鍙戠幇鐨勭鍙ｇ洰褰?");
                    foreach (var portDir in portDirectories)
                    {
                        string portName = Path.GetFileName(portDir);
                        bool isNumericPort = int.TryParse(portName, out int portNumber);
                        string status = isNumericPort ? "鏈夋晥绔彛" : "闈炵鍙ｇ洰褰?;
                        
                        Logger.Info($"[{Name}]   鈥?{portName} ({status})");
                    }
                }

                // 濡傛灉娌℃湁绔彛鐩綍锛屽垱寤轰竴涓ず渚嬬鍙ｇ洰褰?                if (portDirectories.Length == 0)
                {
                    Logger.Info($"[{Name}] 鏈壘鍒扮鍙ｇ洰褰曪紝鍒涘缓绀轰緥绔彛鐩綍 7777");
                    string samplePortDir = Path.Combine(configsDir, "7777");
                    Directory.CreateDirectory(samplePortDir);
                    Logger.Info($"[{Name}] 宸插垱寤虹洰褰? {samplePortDir}");
                    portDirectories = new[] { samplePortDir };
                }

                // 閬嶅巻姣忎釜绔彛鐩綍
                int processedPorts = 0;
                int skippedPorts = 0;
                
                foreach (var portDir in portDirectories)
                {
                    string portName = Path.GetFileName(portDir);
                    
                    // 妫€鏌ユ槸鍚︽槸鏈夋晥鐨勭鍙ｅ彿锛堢函鏁板瓧锛?                    if (!int.TryParse(portName, out int portNumber))
                    {
                        Logger.Info($"[{Name}] 璺宠繃闈炵鍙ｇ洰褰? {portName}");
                        skippedPorts++;
                        continue;
                    }

                    Logger.Info($"[{Name}] 澶勭悊绔彛 {portName}:");
                    Logger.Info($"[{Name}]   鐩綍璺緞: {portDir}");
                    
                    // 鍒涘缓 Keycardbypass 瀛愮洰褰?                    string pluginConfigDir = Path.Combine(portDir, "Keycardbypass");
                    bool dirCreated = !Directory.Exists(pluginConfigDir);
                    Directory.CreateDirectory(pluginConfigDir);
                    
                    Logger.Info($"[{Name}]   鎻掍欢鐩綍: {pluginConfigDir}");
                    Logger.Info($"[{Name}]   鐩綍鐘舵€? {(dirCreated ? "鏂板垱寤? : "宸插瓨鍦?)}");

                    // 閰嶇疆鏂囦欢璺緞
                    string configPath = Path.Combine(pluginConfigDir, "config.yml");
                    _configPaths[portName] = configPath;
                    
                    Logger.Info($"[{Name}]   閰嶇疆鏂囦欢: {configPath}");

                    // 鍔犺浇鎴栧垱寤洪厤缃枃浠?                    Logger.Info($"[{Name}]   寮€濮嬪姞杞介厤缃枃浠?..");
                    var portConfig = LoadOrCreateConfigForPort(portName, configPath);
                    _portConfigs[portName] = portConfig;
                    
                    processedPorts++;
                    Logger.Info($"[{Name}]   绔彛 {portName} 澶勭悊瀹屾垚");
                    Logger.Info($"[{Name}]   鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€鈹€");
                }
                
                Logger.Info($"[{Name}] 绔彛澶勭悊缁熻:");
                Logger.Info($"[{Name}]   鈥?鎬荤洰褰曟暟: {portDirectories.Length}");
                Logger.Info($"[{Name}]   鈥?澶勭悊绔彛鏁? {processedPorts}");
                Logger.Info($"[{Name}]   鈥?璺宠繃鐩綍鏁? {skippedPorts}");

                // 璁剧疆褰撳墠閰嶇疆涓虹涓€涓鍙ｇ殑閰嶇疆锛堝鏋滄湁鐨勮瘽锛?                if (_portConfigs.Count > 0)
                {
                    foreach (var portName in _portConfigs.Keys)
                    {
                        Config = _portConfigs[portName];
                        break;
                    }
                }
                else
                {
                    Logger.Info($"[{Name}] 鏈壘鍒颁换浣曠鍙ｉ厤缃洰褰曪紝浣跨敤榛樿閰嶇疆");
                    Config = KeycardBypassConfig.CreateDefault();
                }
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 鉁?鍔犺浇绔彛閰嶇疆鏂囦欢澶辫触!");
                Logger.Info($"[{Name}] 閿欒绫诲瀷: {ex.GetType().Name}");
                Logger.Info($"[{Name}] 閿欒淇℃伅: {ex.Message}");
                Logger.Info($"[{Name}] 閿欒浣嶇疆: {ex.TargetSite?.Name}");
                Logger.Info($"[{Name}] 鍫嗘爤璺熻釜:");
                Logger.Info($"[{Name}] {ex.StackTrace}");
                Logger.Info($"[{Name}] =========================================");
                Logger.Info($"[{Name}] 浣跨敤榛樿閰嶇疆缁х画杩愯...");
                Config = KeycardBypassConfig.CreateDefault();
            }
        }

        /// <summary>
        /// 涓烘寚瀹氱鍙ｅ姞杞芥垨鍒涘缓閰嶇疆鏂囦欢
        /// </summary>
        private KeycardBypassConfig LoadOrCreateConfigForPort(string portName, string configPath)
        {
            try
            {
                var serializer = new SerializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();
                var deserializer = new DeserializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();

                // 濡傛灉閰嶇疆鏂囦欢涓嶅瓨鍦紝鍒涘缓榛樿閰嶇疆
                if (!File.Exists(configPath))
                {
                    var defaultConfig = KeycardBypassConfig.CreateDefault();
                    string yamlContent = serializer.Serialize(defaultConfig);
                    File.WriteAllText(configPath, yamlContent, Encoding.UTF8);
                    
                    Logger.Info($"[{Name}] 绔彛 {portName}: 鍒涘缓榛樿閰嶇疆鏂囦欢");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢璺緞: {configPath}");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 鏂囦欢澶у皬: {Encoding.UTF8.GetByteCount(yamlContent)} 瀛楄妭");
                    
                    // 鏄剧ず榛樿閰嶇疆鎽樿
                    Logger.Info($"[{Name}] 绔彛 {portName}: 榛樿閰嶇疆鎽樿:");
                    Logger.Info($"[{Name}]    鈥?鎻掍欢鍚敤: {(defaultConfig.IsPluginEnabled ? "鏄? : "鍚?)}");
                    Logger.Info($"[{Name}]    鈥?鑳屽寘閽ュ寵鍗″紑闂? {(defaultConfig.AllowBackpackKeycardOpen ? "鏄? : "鍚?)}");
                    
                    return defaultConfig;
                }

                // 璇诲彇鐜版湁閰嶇疆鏂囦欢
                try
                {
                    string fileContent = File.ReadAllText(configPath, Encoding.UTF8);
                    var config = deserializer.Deserialize<KeycardBypassConfig>(fileContent) ?? KeycardBypassConfig.CreateDefault();
                    
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢璇诲彇鎴愬姛");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢璺緞: {configPath}");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 鏂囦欢澶у皬: {Encoding.UTF8.GetByteCount(fileContent)} 瀛楄妭");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 鏈€鍚庝慨鏀规椂闂? {File.GetLastWriteTime(configPath):yyyy-MM-dd HH:mm:ss}");
                    
                    return config;
                }
                catch (Exception ex)
                {
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢瑙ｆ瀽澶辫触锛屼娇鐢ㄩ粯璁ら厤缃?);
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閿欒淇℃伅: {ex.Message}");
                    Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢璺緞: {configPath}");
                    
                    return KeycardBypassConfig.CreateDefault();
                }
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] 绔彛 {portName}: 閰嶇疆鏂囦欢澶勭悊澶辫触: {ex.Message}");
                return KeycardBypassConfig.CreateDefault();
            }
        }

        /// <summary>
        /// 鑾峰彇鎸囧畾绔彛鐨勯厤缃?        /// </summary>
        public KeycardBypassConfig GetConfigForPort(string portName)
        {
            if (_portConfigs.TryGetValue(portName, out var config))
            {
                return config;
            }
            return KeycardBypassConfig.CreateDefault();
        }

        /// <summary>
        /// 淇濆瓨褰撳墠閰嶇疆鍒版墍鏈夌鍙?        /// </summary>
        public void SaveAllConfigs()
        {
            try
            {
                var serializer = new SerializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();

                foreach (var kvp in _configPaths)
                {
                    try
                    {
                        if (_portConfigs.TryGetValue(kvp.Key, out var portConfig))
                        {
                            File.WriteAllText(kvp.Value, serializer.Serialize(portConfig), Encoding.UTF8);
                            Logger.Info($"[{Name}] 绔彛 {kvp.Key}: 閰嶇疆鏂囦欢宸蹭繚瀛? {kvp.Value}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Info($"[{Name}] 绔彛 {kvp.Key}: 閰嶇疆鏂囦欢淇濆瓨澶辫触: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] 淇濆瓨鎵€鏈夐厤缃枃浠跺け璐? {ex.Message}");
            }
        }

        /// <summary>
        /// 鍒濆鍖栭棬绂佸鐞嗗櫒
        /// </summary>
        private void InitializeDoorHandler()
        {
            try
            {
                _doorHandler = new DoorHandler(this);
                _doorHandler.RegisterEvents();
                Logger.Info($"[{Name}] 闂ㄧ鍔熻兘宸插惎鐢?- 鐜╁鍙互浣跨敤鑳屽寘涓殑閽ュ寵鍗″紑闂?);
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] 鍒濆鍖栭棬绂佸鐞嗗櫒澶辫触: {ex.Message}");
                // 灏濊瘯鑾峰彇绗竴涓鍙ｇ殑閰嶇疆鏉ユ鏌ヨ皟璇曟ā寮?                try
                {
                    var firstConfig = GetFirstPortConfig();
                    if (firstConfig != null && firstConfig.DebugMode)
                    {
                        Logger.Info($"[{Name}] [DEBUG] 鍫嗘爤璺熻釜: {ex.StackTrace}");
                    }
                }
                catch
                {
                    // 濡傛灉鑾峰彇閰嶇疆澶辫触锛屽彧璁板綍鍩烘湰閿欒
                }
            }
        }

        /// <summary>
        /// 鑾峰彇鎵€鏈夌鍙ｅ垪琛?        /// </summary>
        public List<string> GetAllPorts()
        {
            return new List<string>(_portConfigs.Keys);
        }

        /// <summary>
        /// 鑾峰彇绗竴涓鍙ｇ殑閰嶇疆
        /// </summary>
        private KeycardBypassConfig GetFirstPortConfig()
        {
            if (_portConfigs.Count > 0)
            {
                foreach (var config in _portConfigs.Values)
                {
                    return config;
                }
            }
            return null;
        }

        /// <summary>
        /// 娓呯悊闂ㄧ澶勭悊鍣?        /// </summary>
        private void CleanupDoorHandler()
        {
            try
            {
                if (_doorHandler != null)
                {
                    _doorHandler.UnregisterEvents();
                    Logger.Info($"[{Name}] 闂ㄧ鍔熻兘宸茬鐢?);
                }
            }
            catch (Exception ex)
            {
                Logger.Info($"[{Name}] 娓呯悊闂ㄧ澶勭悊鍣ㄥけ璐? {ex.Message}");
            }
        }
    }
}
