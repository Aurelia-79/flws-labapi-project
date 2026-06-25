using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Loader.Features.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace PlayerJoinLeaveLogger
{
    internal class PlayerJoinLeaveLogger : Plugin
    {
        public override string Name => "PlayerJoinLeaveLogger";
        public override string Description => "记录玩家进出服务器并保存日志";
        public override string Author => "Bot79";
        public override Version Version => new Version(1, 0, 3);
        public override Version RequiredApiVersion => new Version(LabApiProperties.CompiledVersion);

        private PluginConfig _config;
        private readonly Dictionary<string, string> _joinTimeCache = new Dictionary<string, string>();
        private LastLoginStore _lastLoginStore;
        private string _pluginConfigDirectory; // 最终确定的配置目录

        public override void Enable()
        {
            // 1. 初始化并找到配置目录
            _pluginConfigDirectory = GetOrCreatePluginConfigDirectory();

            // 2. 加载配置
            LoadConfig();
            LoadLastLoginStore();

            // 3. 注册事件
            PlayerEvents.Joined += OnPlayerJoined;
            PlayerEvents.Left += OnPlayerLeft;

            // 4. 启动信息打印
            Logger.Info($"[{Name}] ========================================");
            Logger.Info($"[{Name}] 插件加载成功！");
            Logger.Info($"[{Name}] 工作目录: {_pluginConfigDirectory}");
            Logger.Info($"[{Name}] ========================================");
        }

        public override void Disable()
        {
            PlayerEvents.Joined -= OnPlayerJoined;
            PlayerEvents.Left -= OnPlayerLeft;
            _joinTimeCache.Clear();
            SaveLastLoginStore();
            Logger.Info($"[{Name}] 插件已卸载。");
        }

        // --- 核心逻辑：智能查找配置目录 ---
        private string GetOrCreatePluginConfigDirectory()
        {
            // 1. 定位到 LabAPI 的 configs 根目录
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string labApiConfigsRoot = Path.Combine(appData, "SCP Secret Laboratory", "LabAPI", "configs");

            if (!Directory.Exists(labApiConfigsRoot))
            {
                Logger.Warn($"[{Name}] 未找到 LabAPI 配置根目录，将在插件旁生成配置。");
                return Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            }

            // 2. 遍历所有端口号文件夹，寻找已存在的插件文件夹
            string[] portDirs = Directory.GetDirectories(labApiConfigsRoot);

            foreach (string portDir in portDirs)
            {
                string targetDir = Path.Combine(portDir, Name);
                if (Directory.Exists(targetDir))
                {
                    Logger.Info($"[{Name}] 在端口文件夹 {Path.GetFileName(portDir)} 中找到现有配置目录。");
                    return targetDir;
                }
            }

            // 3. 如果没找到，选择第一个端口号文件夹并创建新的
            if (portDirs.Length > 0)
            {
                string firstPortDir = portDirs.First();
                string newPluginDir = Path.Combine(firstPortDir, Name);
                Directory.CreateDirectory(newPluginDir);
                Logger.Info($"[{Name}] 未找到现有配置，已在端口文件夹 {Path.GetFileName(firstPortDir)} 中创建新目录。");
                return newPluginDir;
            }

            // 4. 兜底：如果 configs 下是空的（极端情况）
            Logger.Warn($"[{Name}] configs 目录下没有端口文件夹，将在桌面生成配置。");
            return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        private void LoadConfig()
        {
            string configPath = Path.Combine(_pluginConfigDirectory, "config.yml");
            try
            {
                if (File.Exists(configPath))
                {
                    var deserializer = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
                    _config = deserializer.Deserialize<PluginConfig>(File.ReadAllText(configPath));
                    Logger.Info($"[{Name}] 配置文件加载成功。");
                }
                else
                {
                    _config = new PluginConfig();
                    SaveConfig(configPath);
                    Logger.Info($"[{Name}] 已生成默认配置文件: {configPath}");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"[{Name}] 配置加载失败: {ex.Message}");
                _config = new PluginConfig();
            }
        }

        private void SaveConfig(string path)
        {
            var serializer = new SerializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
            File.WriteAllText(path, serializer.Serialize(_config));
        }

        private void LoadLastLoginStore()
        {
            try
            {
                string storePath = Path.Combine(_pluginConfigDirectory, "last_login_store.json");
                _lastLoginStore = new LastLoginStore(storePath);
                _lastLoginStore.Load();
            }
            catch (Exception ex)
            {
                Logger.Error($"[{Name}] 上次登录时间存储加载失败: {ex.Message}");
                _lastLoginStore = new LastLoginStore(Path.Combine(_pluginConfigDirectory ?? string.Empty, "last_login_store.json"));
            }
        }

        private void SaveLastLoginStore()
        {
            if (_lastLoginStore == null)
            {
                return;
            }

            try
            {
                _lastLoginStore.Save();
            }
            catch (Exception ex)
            {
                Logger.Error($"[{Name}] 上次登录时间存储保存失败: {ex.Message}");
            }
        }

        // --- 事件处理逻辑 ---
        private void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            string timeNow = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            string userId = NormalizeUserId(ev.Player.UserId);
            string userName = GetSafePlayerName(ev.Player.DisplayName);
            string previousLoginTime = string.IsNullOrWhiteSpace(userId) || _lastLoginStore == null
                ? string.Empty
                : _lastLoginStore.GetLastLogin(userId);
            string joinFormat = _config != null ? _config.JoinFormat : new PluginConfig().JoinFormat;

            string msg = joinFormat
                .Replace("[username]", userName)
                .Replace("[Steam64ID]", userId)
                .Replace("[Time]", timeNow);

            Logger.Info(msg);
            if (!string.IsNullOrEmpty(userId))
            {
                _joinTimeCache[userId] = timeNow;
                if (_lastLoginStore != null)
                {
                    _lastLoginStore.SetLastLogin(userId, timeNow);
                    SaveLastLoginStore();
                }
            }

            TextChatBridge.SendToAll($"玩家 {userName} 进入了服务器，上次登录的时间是 {FormatLastLoginForChat(previousLoginTime)}");

            WriteToLog(msg);
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            string leaveTime = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            string userId = NormalizeUserId(ev.Player.UserId);
            string userName = GetSafePlayerName(ev.Player.DisplayName);

            string lastJoinTime = "未知";
            if (!string.IsNullOrEmpty(userId))
            {
                _joinTimeCache.TryGetValue(userId, out lastJoinTime);
                lastJoinTime = string.IsNullOrEmpty(lastJoinTime) ? "未知" : lastJoinTime;
            }

            string leaveFormat = _config != null ? _config.LeaveFormat : new PluginConfig().LeaveFormat;

            string msg = leaveFormat
                .Replace("[username]", userName)
                .Replace("[Steam64ID]", userId)
                .Replace("[LeaveTime]", leaveTime)
                .Replace("[JoinTime]", lastJoinTime);

            Logger.Info(msg);
            TextChatBridge.SendToAll($"玩家 {userName} 离开了服务器");
            WriteToLog(msg);

            if (!string.IsNullOrEmpty(userId) && _joinTimeCache.ContainsKey(userId))
                _joinTimeCache.Remove(userId);
        }

        // --- 修复后的日志写入方法 (无权限问题) ---
        private void WriteToLog(string content)
        {
            try
            {
                string baseDirectory = _pluginConfigDirectory;
                if (string.IsNullOrWhiteSpace(baseDirectory))
                {
                    baseDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                }

                if (string.IsNullOrWhiteSpace(baseDirectory))
                {
                    baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                }

                Directory.CreateDirectory(baseDirectory);

                // 强制把日志放在配置目录下，确保有权限
                string safeLogPath = Path.Combine(baseDirectory, "player_join_leave_log.txt");

                // 直接追加写入
                string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {content}{Environment.NewLine}";
                File.AppendAllText(safeLogPath, logLine);
            }
            catch (Exception ex)
            {
                Logger.Error($"[{Name}] 无法写入日志: {ex.Message}");
            }
        }

        private static string NormalizeUserId(string userId)
        {
            return string.IsNullOrWhiteSpace(userId) ? "未知" : userId.Replace("@steam", "");
        }

        private static string GetSafePlayerName(string displayName)
        {
            return string.IsNullOrWhiteSpace(displayName) ? "未知玩家" : displayName;
        }

        private static string FormatLastLoginForChat(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "未知" : value;
        }
    }

    public class PluginConfig
    {
        public string JoinFormat { get; set; } = "玩家 [username]，Steam64ID=[Steam64ID] 于 [Time] 加入了 该服务器";
        public string LeaveFormat { get; set; } = "玩家 [username]，Steam64ID=[Steam64ID] 于 [LeaveTime] 退出了 该服务器，其最后上线时间为 [JoinTime]";
    }
}
