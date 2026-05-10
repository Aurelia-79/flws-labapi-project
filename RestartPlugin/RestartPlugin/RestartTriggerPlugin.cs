using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Paths;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace RestartTriggerPlugin
{
    /// <summary>
    /// 远程触发服务器重启的HTTP插件，支持鉴权、冷却时间控制（已移除Host白名单验证，多服务器端口防冲突）。
    /// </summary>
    public class RestartTriggerPlugin : Plugin
    {
        private Config _config;
        private HttpListener _httpListener;
        private DateTime _lastTriggerTime = DateTime.MinValue;
        private CancellationTokenSource _cts;
        private readonly object _timeLock = new object();
        private const int _baseListenPort = 8080;

        #region 插件核心属性
        public override string Name => "RestartTrigger";
        public override string Description => "远程触发服务器重启的HTTP插件，支持鉴权、冷却控制（无Host验证，多服务器兼容）";
        public override string Author => "LabApi";
        public override Version Version => new Version(1, 0, 0);
        public override Version RequiredApiVersion => new Version(LabApiProperties.CompiledVersion);
        public override bool IsTransparent => true;
        #endregion

        #region 插件生命周期
        public override void Enable()
        {
            try
            {
                _cts = new CancellationTokenSource();
                LoadConfigs();

                if (_config.ListenPort < 0 || _config.ListenPort > 65535)
                {
                    Logger.Error("[RestartTrigger] 配置端口非法（1-65535），使用默认自动检测端口");
                    _config.ListenPort = 0;
                }

                _httpListener = new HttpListener();
                int finalPort = _config.ListenPort;

                // 优先使用用户配置端口，配置为0则自动检测可用端口
                if (finalPort <= 0)
                {
                    finalPort = GetAvailablePort(_baseListenPort);
                    Logger.Info($"[RestartTrigger] 自动检测到可用端口: {finalPort}");
                }

                try
                {
                    _httpListener.Prefixes.Add($"http://*:{finalPort}/");
                    _httpListener.Start();
                }
                catch (HttpListenerException ex)
                {
                    Logger.Error($"[RestartTrigger] 监听端口{finalPort}失败: {ex.Message}（尝试自动切换端口...）");
                    finalPort = GetAvailablePort(_baseListenPort + 10);
                    _httpListener.Prefixes.Clear();
                    _httpListener.Prefixes.Add($"http://*:{finalPort}/");
                    _httpListener.Start();
                    Logger.Info($"[RestartTrigger] 已自动切换到可用端口: {finalPort}");
                }

                _ = HandleIncomingRequestsAsync(_cts.Token);
                Logger.Info($"[RestartTrigger] 插件已启用，监听端口: {finalPort}（已移除Host验证）");
            }
            catch (Exception ex)
            {
                Logger.Error($"[RestartTrigger] 插件启动失败: {ex.Message}\n{ex.StackTrace}");
            }
        }

        public override void Disable()
        {
            try
            {
                _cts?.Cancel();
                if (_httpListener != null)
                {
                    if (_httpListener.IsListening)
                        _httpListener.Stop();
                    _httpListener.Close();
                }
                Logger.Info("[RestartTrigger] 插件已禁用");
            }
            catch (Exception ex)
            {
                Logger.Error($"[RestartTrigger] 插件卸载失败: {ex.Message}");
            }
        }

        public override void LoadConfigs()
        {
            string pluginConfigDir = Path.Combine(PathManager.Configs.FullName, "Plugins");
            string configPath = Path.Combine(pluginConfigDir, $"{Name}.yml");
            Directory.CreateDirectory(pluginConfigDir);

            var serializer = new SerializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

            if (!File.Exists(configPath))
            {
                _config = new Config
                {
                    ListenPort = 0,  // 0 = 自动检测端口，彻底解决多服务器冲突
                    AuthKey = Guid.NewGuid().ToString("N"),
                    CooldownSeconds = 300
                };
                File.WriteAllText(configPath, serializer.Serialize(_config), Encoding.UTF8);
                Logger.Warn($"[RestartTrigger] 未找到配置文件，已生成默认配置: {configPath}");
                Logger.Warn($"[RestartTrigger] 默认鉴权Key: {_config.AuthKey}（请务必修改！）");
                return;
            }

            try
            {
                _config = deserializer.Deserialize<Config>(File.ReadAllText(configPath, Encoding.UTF8)) ?? new Config();
            }
            catch (Exception ex)
            {
                Logger.Error($"[RestartTrigger] 配置文件解析失败，使用默认配置: {ex.Message}");
                _config = new Config
                {
                    ListenPort = 0,
                    AuthKey = Guid.NewGuid().ToString("N"),
                    CooldownSeconds = 300
                };
            }

            if (string.IsNullOrEmpty(_config.AuthKey))
            {
                _config.AuthKey = Guid.NewGuid().ToString("N");
                Logger.Warn($"[RestartTrigger] 鉴权Key为空，自动生成: {_config.AuthKey}");
                File.WriteAllText(configPath, serializer.Serialize(_config), Encoding.UTF8);
            }
        }
        #endregion

        #region ✅ 修复核心问题：修改端口检测方法 移除using(TcpListener)
        /// <summary>
        /// 从指定起始端口开始，检测第一个可用的TCP端口【修复IDisposable报错 完美兼容.NET Framework】
        /// </summary>
        /// <param name="startPort">起始检测端口</param>
        /// <returns>可用的端口号</returns>
        private int GetAvailablePort(int startPort)
        {
            // 端口范围：1024-65535 避开系统端口，防止权限问题
            for (int port = startPort; port <= 65535; port++)
            {
                try
                {
                    // 修复点：移除using，手动创建+释放，因为.NET Framework的TcpListener 不实现IDisposable
                    TcpListener tcpListener = new TcpListener(IPAddress.Any, port);
                    tcpListener.Start();
                    tcpListener.Stop(); // 手动释放端口占用
                    return port;
                }
                catch (SocketException)
                {
                    // 端口被占用，检测下一个
                    continue;
                }
            }
            throw new Exception("端口检测失败：1024-65535 范围内无可用端口！");
        }
        #endregion

        #region HTTP请求处理（已修复 WaitAsync / WriteAsync 全部报错）
        private async Task HandleIncomingRequestsAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var getContextTask = _httpListener.GetContextAsync();
                    var completedTask = await Task.WhenAny(getContextTask, Task.Delay(int.MaxValue, cancellationToken));

                    if (completedTask == getContextTask && !cancellationToken.IsCancellationRequested)
                    {
                        HttpListenerContext context = getContextTask.Result;
                        _ = ProcessRequestAsync(context);
                    }
                    else
                    {
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                        Logger.Error($"[RestartTrigger] 接收请求异常: {ex.Message}");
                    await Task.Delay(1000, cancellationToken);
                }
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context)
        {
            try
            {
                var request = context.Request;
                var response = context.Response;
                string responseText;
                int statusCode = 200;

                // 只处理GET请求 你的原版逻辑不变
                if (request.HttpMethod != "GET")
                {
                    responseText = "{\"error\":\"只支持GET请求\"}";
                    statusCode = 405;
                }
                else
                {
                    // 从URL参数获取key 你的原版逻辑不变
                    string key = request.QueryString["key"];
                    if (string.IsNullOrEmpty(key) || key != _config.AuthKey)
                    {
                        responseText = "{\"error\":\"鉴权失败\"}";
                        statusCode = 401;
                    }
                    else
                    {
                        lock (_timeLock)
                        {
                            DateTime now = DateTime.Now;
                            TimeSpan elapsed = now - _lastTriggerTime;

                            if (elapsed.TotalSeconds < _config.CooldownSeconds)
                            {
                                int remaining = _config.CooldownSeconds - (int)elapsed.TotalSeconds;
                                responseText = $"{{\"error\":\"冷却中，请{remaining}秒后重试\"}}";
                                statusCode = 429;
                            }
                            else
                            {
                                _lastTriggerTime = now;
                                _ = TriggerRestartAsync();
                                responseText = "{\"message\":\"重启命令已触发\"}";
                                statusCode = 200;
                            }
                        }
                    }
                }

                // 修复点：WriteAsync必须传3个参数 兼容.NET Framework
                byte[] buffer = Encoding.UTF8.GetBytes(responseText);
                response.StatusCode = statusCode;
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
            catch (Exception ex)
            {
                Logger.Error($"[RestartTrigger] 处理请求异常: {ex.Message}");
            }
        }

        private async Task TriggerRestartAsync()
        {
            try
            {
                Logger.Warn("[RestartTrigger] 收到远程重启指令，准备重启服务器...");
                await Task.Delay(1000); // 延迟返回响应，防止请求中断
                Server.Restart(); // 纯原生Server.Restart 无任何RA/Broadcast
            }
            catch (Exception ex)
            {
                Logger.Error($"[RestartTrigger] 重启过程异常: {ex.Message}\n{ex.StackTrace}");
            }
        }
        #endregion

        #region 配置类
        public class Config
        {
            public int ListenPort { get; set; }
            public string AuthKey { get; set; }
            public int CooldownSeconds { get; set; }
        }
        #endregion
    }
}