using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommandSystem;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using RemoteAdmin;
using LabServer = LabApi.Features.Wrappers.Server;

namespace SeeNoEvilServerBridge
{
    internal sealed class BridgeHttpServer
    {
        private readonly BridgeConfig _config;
        private HttpListener _listener;
        private CancellationTokenSource _cts;

        public BridgeHttpServer(BridgeConfig config)
        {
            _config = config;
        }

        public string Start()
        {
            string host = string.IsNullOrWhiteSpace(_config.ListenHost) ? "0.0.0.0" : _config.ListenHost.Trim();
            int port = _config.ListenPort <= 0 ? 17251 : _config.ListenPort;
            string prefixHost = host == "0.0.0.0" ? "*" : host;
            string publicHost = prefixHost == "*" ? "0.0.0.0" : prefixHost;
            string listenUrl = string.Format("http://{0}:{1}/", publicHost, port);

            _cts = new CancellationTokenSource();
            _listener = new HttpListener();
            _listener.Prefixes.Add(string.Format("http://{0}:{1}/", prefixHost, port));
            _listener.Start();
            Task.Run(() => ListenLoop(_cts.Token));
            Logger.Info(string.Format("[SeeNoEvilBridge] HTTP listener started on {0}", listenUrl));
            return listenUrl;
        }

        public void Stop()
        {
            try
            {
                if (_cts != null)
                {
                    _cts.Cancel();
                    _cts.Dispose();
                    _cts = null;
                }

                if (_listener != null)
                {
                    if (_listener.IsListening)
                    {
                        _listener.Stop();
                    }
                    _listener.Close();
                    _listener = null;
                }
                Logger.Info("[SeeNoEvilBridge] HTTP listener stopped.");
            }
            catch (Exception ex)
            {
                Logger.Warn("[SeeNoEvilBridge] Stop failed: " + ex.Message);
            }
        }

        private async Task ListenLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    HttpListenerContext context = await _listener.GetContextAsync();
                    _ = Task.Run(() => ProcessRequest(context));
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                    {
                        Logger.Warn("[SeeNoEvilBridge] Request accept failed: " + ex.Message);
                    }
                }
            }
        }

        private void ProcessRequest(HttpListenerContext context)
        {
            try
            {
                if (!IsAuthorized(context.Request))
                {
                    WriteJson(context.Response, 401, new Dictionary<string, object> { ["detail"] = "Unauthorized" });
                    return;
                }

                string path = context.Request.Url.AbsolutePath.TrimEnd('/');
                if (string.IsNullOrEmpty(path))
                {
                    path = "/";
                }

                if (context.Request.HttpMethod == "GET")
                {
                    HandleGet(context, path);
                    return;
                }

                if (context.Request.HttpMethod == "POST")
                {
                    HandlePost(context, path);
                    return;
                }

                WriteJson(context.Response, 405, new Dictionary<string, object> { ["detail"] = "Method not allowed" });
            }
            catch (Exception ex)
            {
                Logger.Error("[SeeNoEvilBridge] Request failed: " + ex);
                WriteJson(context.Response, 500, new Dictionary<string, object> { ["detail"] = ex.Message });
            }
        }

        private void HandleGet(HttpListenerContext context, string path)
        {
            switch (path)
            {
                case "/":
                case "/status":
                    WriteJson(context.Response, 200, BuildStatus());
                    return;
                case "/players":
                    WriteJson(context.Response, 200, BuildPlayers());
                    return;
                case "/logs":
                    WriteJson(context.Response, 200, BuildLogs(GetInt(context.Request.QueryString["lines"], 200, 1, _config.MaxLogLines)));
                    return;
                case "/chat":
                    WriteJson(context.Response, 200, BuildChat(GetInt(context.Request.QueryString["limit"], 100, 1, 500)));
                    return;
                case "/emergency":
                    WriteJson(context.Response, 200, BuildEmergency());
                    return;
                default:
                    WriteJson(context.Response, 404, new Dictionary<string, object> { ["detail"] = "Not found" });
                    return;
            }
        }

        private void HandlePost(HttpListenerContext context, string path)
        {
            Dictionary<string, object> payload = ReadBody(context.Request);
            switch (path)
            {
                case "/ra":
                    WriteJson(context.Response, 200, RunRa(GetString(payload, "command")));
                    return;
                case "/actions/restart":
                    WriteJson(context.Response, 200, RunDelayed("restart", "Server.Restart", () => LabServer.Restart()));
                    return;
                case "/actions/rnr":
                    WriteJson(context.Response, 200, RunRa("rnr"));
                    return;
                case "/actions/shutdown":
                    WriteJson(context.Response, 200, RunDelayed("shutdown", "exit", () => ExecuteServerConsoleCommand("exit")));
                    return;
                default:
                    WriteJson(context.Response, 404, new Dictionary<string, object> { ["detail"] = "Not found" });
                    return;
            }
        }

        private bool IsAuthorized(HttpListenerRequest request)
        {
            string expected = _config.BridgeToken ?? string.Empty;
            if (string.IsNullOrWhiteSpace(expected) || expected == "change-this-bridge-token")
            {
                Logger.Warn("[SeeNoEvilBridge] BridgeToken is not changed from default.");
            }

            string actual = request.Headers["X-Bridge-Token"];
            return !string.IsNullOrEmpty(expected) && string.Equals(actual, expected, StringComparison.Ordinal);
        }

        private Dictionary<string, object> BuildStatus()
        {
            Process process = Process.GetCurrentProcess();
            double roundSeconds = Round.Duration.TotalSeconds;
            double workingSetMb = ToMegabytes(process.WorkingSet64);
            double privateMb = ToMegabytes(process.PrivateMemorySize64);
            double gcMb = ToMegabytes(GC.GetTotalMemory(false));
            if (workingSetMb <= 0)
            {
                workingSetMb = gcMb;
            }
            if (privateMb <= 0)
            {
                privateMb = gcMb;
            }
            return new Dictionary<string, object>
            {
                ["available"] = true,
                ["server_name"] = GetServerName(),
                ["online_count"] = Player.ReadyList.Count(),
                ["max_players"] = GetMaxPlayers(),
                ["round_in_progress"] = Round.IsRoundInProgress,
                ["round_time_seconds"] = Math.Round(roundSeconds, 1),
                ["round_time_text"] = FormatSeconds(roundSeconds),
                ["memory_working_set_mb"] = Math.Round(workingSetMb, 1),
                ["memory_private_mb"] = Math.Round(privateMb, 1),
                ["memory_gc_mb"] = Math.Round(gcMb, 1),
                ["started_at"] = process.StartTime.ToUniversalTime().ToString("O"),
                ["updated_at"] = DateTime.UtcNow.ToString("O"),
            };
        }

        private Dictionary<string, object> BuildPlayers()
        {
            List<Dictionary<string, object>> players = new List<Dictionary<string, object>>();
            foreach (Player player in Player.ReadyList)
            {
                if (player == null)
                {
                    continue;
                }

                string group = GetAdminGroup(player);
                string userId = player.UserId ?? string.Empty;
                players.Add(new Dictionary<string, object>
                {
                    ["nickname"] = player.Nickname ?? string.Empty,
                    ["player_id"] = player.PlayerId,
                    ["user_id"] = userId,
                    ["steam64"] = ExtractSteam64(userId),
                    ["role"] = player.Role.ToString(),
                    ["team"] = player.Team.ToString(),
                    ["is_admin"] = player.RemoteAdminAccess || !string.IsNullOrWhiteSpace(group),
                    ["admin_group"] = string.IsNullOrWhiteSpace(group) ? null : group,
                });
            }

            return new Dictionary<string, object>
            {
                ["available"] = true,
                ["count"] = players.Count,
                ["players"] = players,
                ["updated_at"] = DateTime.UtcNow.ToString("O"),
            };
        }

        private Dictionary<string, object> BuildLogs(int lineCount)
        {
            string[] consoleLines = ConsoleLogCapture.GetLastLines(lineCount);
            if (consoleLines.Length > 0)
            {
                return new Dictionary<string, object>
                {
                    ["available"] = true,
                    ["path"] = "runtime-console-buffer",
                    ["lines"] = consoleLines,
                    ["message"] = "ok",
                };
            }

            string path = ResolveLogPath();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return new Dictionary<string, object>
                {
                    ["available"] = false,
                    ["path"] = path,
                    ["lines"] = new string[0],
                    ["message"] = "Log file was not found. Set logFilePath in plugin config.",
                };
            }

            return new Dictionary<string, object>
            {
                ["available"] = true,
                ["path"] = path,
                ["lines"] = ReadLastLines(path, lineCount),
                ["message"] = "ok",
            };
        }

        private Dictionary<string, object> BuildChat(int limit)
        {
            Type type = FindType("TextChatMeow.MessagesList");
            if (type == null)
            {
                return new Dictionary<string, object>
                {
                    ["available"] = false,
                    ["messages"] = new object[0],
                    ["message"] = "TextChatMeow is not loaded.",
                };
            }

            FieldInfo field = type.GetField("MessageList", BindingFlags.NonPublic | BindingFlags.Static);
            IEnumerable list = field != null ? field.GetValue(null) as IEnumerable : null;
            if (list == null)
            {
                return new Dictionary<string, object>
                {
                    ["available"] = false,
                    ["messages"] = new object[0],
                    ["message"] = "TextChatMeow message cache was not found.",
                };
            }

            List<Dictionary<string, object>> messages = new List<Dictionary<string, object>>();
            foreach (object item in list)
            {
                if (item == null)
                {
                    continue;
                }

                messages.Add(new Dictionary<string, object>
                {
                    ["time_sent"] = GetPropertyValue(item, "TimeSent", DateTime.MinValue) is DateTime time ? time.ToUniversalTime().ToString("O") : string.Empty,
                    ["type"] = Convert.ToString(GetPropertyValue(item, "Type", string.Empty)),
                    ["sender_nickname"] = Convert.ToString(GetPropertyValue(item, "SenderNickname", string.Empty)),
                    ["sender_role"] = Convert.ToString(GetPropertyValue(item, "SenderRoleType", string.Empty)),
                    ["text"] = Convert.ToString(GetPropertyValue(item, "Text", string.Empty)),
                });

                if (messages.Count >= limit)
                {
                    break;
                }
            }

            return new Dictionary<string, object>
            {
                ["available"] = true,
                ["messages"] = messages,
                ["message"] = "ok",
            };
        }

        private Dictionary<string, object> BuildEmergency()
        {
            Type pluginType = FindType("FinalEmergencyEscapePlugin.EmergencyEscapePlugin");
            object plugin = pluginType != null
                ? pluginType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
                : null;
            object controller = plugin != null
                ? pluginType.GetProperty("Controller", BindingFlags.Public | BindingFlags.Instance)?.GetValue(plugin)
                : null;
            if (plugin == null || controller == null)
            {
                return new Dictionary<string, object>
                {
                    ["available"] = false,
                    ["plugin_loaded"] = false,
                    ["has_started_this_round"] = false,
                    ["is_active"] = false,
                    ["started_at_round_seconds"] = 0,
                    ["started_at_round_time_text"] = string.Empty,
                    ["message"] = "FinalEmergencyEscapePlugin is not loaded.",
                };
            }

            bool active = Convert.ToBoolean(GetPropertyValue(controller, "IsEmergencyEscapeActive", false));
            bool started = Convert.ToBoolean(GetPropertyValue(controller, "HasEmergencyEscapeStartedThisRound", false));
            double startedAt = Convert.ToDouble(GetFieldValue(controller, "_emergencyStartedAtSeconds", 0d));
            return new Dictionary<string, object>
            {
                ["available"] = true,
                ["plugin_loaded"] = true,
                ["has_started_this_round"] = started,
                ["is_active"] = active,
                ["started_at_round_seconds"] = Math.Round(startedAt, 1),
                ["started_at_round_time_text"] = started ? FormatSeconds(startedAt) : string.Empty,
                ["message"] = active ? "Emergency escape is active." : (started ? "Emergency escape has started this round." : "Emergency escape has not started this round."),
            };
        }

        private Dictionary<string, object> RunRa(string command)
        {
            string text = (command ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return ActionResult(false, "RA command is empty.", string.Empty);
            }

            string output;
            try
            {
                output = InvokeRemoteAdminQuery(text);
            }
            catch (Exception ex)
            {
                output = ExecuteServerConsoleCommand(text);
                if (string.IsNullOrWhiteSpace(output))
                {
                    output = ex.Message;
                }
            }

            return ActionResult(true, "Command executed: " + text, output);
        }

        private Dictionary<string, object> RunDelayed(string action, string output, Action operation)
        {
            Task.Run(async () =>
            {
                await Task.Delay(Math.Max(0, _config.DangerousActionDelayMilliseconds));
                operation();
            });
            return ActionResult(true, action + " scheduled.", output);
        }

        private string ExecuteServerConsoleCommand(string command)
        {
            try
            {
                ServerConsole console = ServerConsole.Singleton;
                if (console == null)
                {
                    return "ServerConsole.Singleton is null.";
                }
                return ServerConsole.EnterCommand(command, ServerConsole.Scs);
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private string InvokeRemoteAdminQuery(string command)
        {
            Type type = FindType("RemoteAdmin.CommandProcessor");
            MethodInfo method = type?.GetMethod("ProcessQuery", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (method == null)
            {
                return ExecuteServerConsoleCommand(command);
            }

            object result = method.Invoke(null, new object[] { command, ServerConsole.Scs });
            return Convert.ToString(result) ?? string.Empty;
        }

        private Dictionary<string, object> ActionResult(bool success, string message, string output)
        {
            return new Dictionary<string, object>
            {
                ["success"] = success,
                ["message"] = message,
                ["output"] = output ?? string.Empty,
                ["command_id"] = Guid.NewGuid().ToString("N"),
                ["executed_at"] = DateTime.UtcNow.ToString("O"),
            };
        }

        private Dictionary<string, object> ReadBody(HttpListenerRequest request)
        {
            if (!request.HasEntityBody)
            {
                return new Dictionary<string, object>();
            }

            using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                string raw = reader.ReadToEnd();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return new Dictionary<string, object>();
                }

                return ParseSimpleJsonObject(raw);
            }
        }

        private void WriteJson(HttpListenerResponse response, int statusCode, object payload)
        {
            string body = SimpleJson.Serialize(payload);
            byte[] buffer = Encoding.UTF8.GetBytes(body);
            response.StatusCode = statusCode;
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = buffer.Length;
            response.Headers["Access-Control-Allow-Origin"] = "*";
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }

        private static int GetInt(string value, int fallback, int min, int max)
        {
            if (!int.TryParse(value, out int parsed))
            {
                parsed = fallback;
            }

            if (parsed < min)
            {
                return min;
            }

            if (parsed > max)
            {
                return max;
            }

            return parsed;
        }

        private static string GetString(Dictionary<string, object> payload, string key)
        {
            return payload != null && payload.TryGetValue(key, out object value) ? Convert.ToString(value) : string.Empty;
        }

        private static Dictionary<string, object> ParseSimpleJsonObject(string raw)
        {
            Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return values;
            }

            MatchCollection matches = Regex.Matches(raw, "\"(?<key>[^\"\\\\]*(?:\\\\.[^\"\\\\]*)*)\"\\s*:\\s*(\"(?<value>[^\"\\\\]*(?:\\\\.[^\"\\\\]*)*)\"|null|true|false|-?\\d+(?:\\.\\d+)?)");
            foreach (Match match in matches)
            {
                string key = UnescapeJson(match.Groups["key"].Value);
                string token = match.Groups["value"].Success ? match.Groups["value"].Value : match.Value.Split(new[] { ':' }, 2)[1].Trim();
                if (string.Equals(token, "null", StringComparison.OrdinalIgnoreCase))
                {
                    values[key] = null;
                }
                else if (string.Equals(token, "true", StringComparison.OrdinalIgnoreCase))
                {
                    values[key] = true;
                }
                else if (string.Equals(token, "false", StringComparison.OrdinalIgnoreCase))
                {
                    values[key] = false;
                }
                else if (match.Groups["value"].Success)
                {
                    values[key] = UnescapeJson(token);
                }
                else
                {
                    values[key] = token;
                }
            }

            return values;
        }

        private static string UnescapeJson(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\")
                .Replace("\\/", "/")
                .Replace("\\b", "\b")
                .Replace("\\f", "\f")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Replace("\\t", "\t");
        }

        private static string FormatSeconds(double seconds)
        {
            if (seconds < 0)
            {
                seconds = 0;
            }

            TimeSpan span = TimeSpan.FromSeconds(seconds);
            return span.TotalHours >= 1
                ? string.Format("{0:D2}:{1:D2}:{2:D2}", (int)span.TotalHours, span.Minutes, span.Seconds)
                : string.Format("{0:D2}:{1:D2}", span.Minutes, span.Seconds);
        }

        private static string ExtractSteam64(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return string.Empty;
            }

            int at = userId.IndexOf('@');
            return at > 0 ? userId.Substring(0, at) : userId;
        }

        private static double ToMegabytes(long bytes)
        {
            return bytes <= 0 ? 0 : bytes / 1024d / 1024d;
        }

        private string GetServerName()
        {
            try
            {
                FieldInfo field = typeof(ServerConsole).GetField("ServerName", BindingFlags.Public | BindingFlags.Static);
                return Convert.ToString(field?.GetValue(null)) ?? "SCP:SL Server";
            }
            catch
            {
                return "SCP:SL Server";
            }
        }

        private int GetMaxPlayers()
        {
            try
            {
                Type type = FindType("CustomNetworkManager");
                FieldInfo field = type?.GetField("slots", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                object value = field?.GetValue(null);
                return value == null ? 0 : Convert.ToInt32(value);
            }
            catch
            {
                return 0;
            }
        }

        private string GetAdminGroup(Player player)
        {
            try
            {
                object hub = player.ReferenceHub;
                object serverRoles = hub.GetType().GetField("serverRoles", BindingFlags.Public | BindingFlags.Instance)?.GetValue(hub);
                object group = serverRoles?.GetType().GetProperty("Group", BindingFlags.Public | BindingFlags.Instance)?.GetValue(serverRoles);
                if (group == null)
                {
                    return string.Empty;
                }

                object badge = group.GetType().GetProperty("BadgeText")?.GetValue(group);
                if (badge == null)
                {
                    badge = group.GetType().GetField("BadgeText")?.GetValue(group);
                }
                return Convert.ToString(badge) ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private string ResolveLogPath()
        {
            if (!string.IsNullOrWhiteSpace(_config.LogFilePath))
            {
                return _config.LogFilePath;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] roots =
            {
                Path.Combine(baseDir, "logs"),
                Path.Combine(baseDir, "Logs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SCP Secret Laboratory", "LabAPI", "logs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SCP Secret Laboratory", "logs"),
            };

            foreach (string root in roots)
            {
                if (!Directory.Exists(root))
                {
                    continue;
                }

                FileInfo file = new DirectoryInfo(root)
                    .GetFiles("*.log", SearchOption.AllDirectories)
                    .OrderByDescending(item => item.LastWriteTimeUtc)
                    .FirstOrDefault();
                if (file != null)
                {
                    return file.FullName;
                }
            }

            return string.Empty;
        }

        private static string[] ReadLastLines(string path, int count)
        {
            Queue<string> queue = new Queue<string>();
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                while (!reader.EndOfStream)
                {
                    queue.Enqueue(reader.ReadLine() ?? string.Empty);
                    while (queue.Count > count)
                    {
                        queue.Dequeue();
                    }
                }
            }

            return queue.ToArray();
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static object GetPropertyValue(object instance, string name, object fallback)
        {
            try
            {
                return instance.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(instance) ?? fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private static object GetFieldValue(object instance, string name, object fallback)
        {
            try
            {
                return instance.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(instance) ?? fallback;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
