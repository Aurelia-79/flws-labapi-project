using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using LabLogger = LabApi.Features.Console.Logger;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;
using LabServer = LabApi.Features.Wrappers.Server;

namespace SCPRemoteTester
{
    internal sealed class HttpServer
    {
        private readonly Config _config;
        private readonly DummyManager _dummies;
        private HttpListener _listener;

        public HttpServer(Config config, DummyManager dummies)
        {
            _config = config;
            _dummies = dummies;
        }

        public void Start()
        {
            _listener = new HttpListener();
            string host = string.IsNullOrWhiteSpace(_config.ListenHost) ? "0.0.0.0" : _config.ListenHost;
            // HttpListener 不支持 0.0.0.0，需要用 +（所有接口）或 *（所有主机名）
            string prefixHost = host == "0.0.0.0" ? "+" : host;
            string url = $"http://{prefixHost}:{_config.ListenPort}/";
            _listener.Prefixes.Add(url);
            _listener.Start();
            Task.Run(ListenLoop);
            LabLogger.Info($"[SCPRemoteTester] HTTP 服务已启动: {host}:{_config.ListenPort}");
        }

        public void Stop()
        {
            try
            {
                if (_listener?.IsListening == true)
                {
                    _listener.Stop();
                    _listener.Close();
                }
            }
            catch { }
            _listener = null;
            LabLogger.Info("[SCPRemoteTester] HTTP 服务已停止");
        }

        private async Task ListenLoop()
        {
            while (_listener?.IsListening == true)
            {
                try
                {
                    var ctx = await _listener.GetContextAsync();
                    _ = Task.Run(() => Handle(ctx));
                }
                catch { break; }
            }
        }

        private void Handle(HttpListenerContext ctx)
        {
            try
            {
                if (!CheckAuth(ctx.Request))
                {
                    WriteJson(ctx.Response, 401, "{\"error\":\"unauthorized\"}");
                    return;
                }

                string path = ctx.Request.Url.AbsolutePath.TrimEnd('/');
                if (path == "") path = "/";

                if (ctx.Request.HttpMethod == "GET")
                    HandleGet(ctx, path);
                else if (ctx.Request.HttpMethod == "POST")
                    HandlePost(ctx, path);
                else
                    WriteJson(ctx.Response, 405, "{\"error\":\"method not allowed\"}");
            }
            catch (Exception ex)
            {
                WriteJson(ctx.Response, 500, $"{{\"error\":\"{EscapeJson(ex.Message)}\"}}");
            }
        }

        private bool CheckAuth(HttpListenerRequest req)
        {
            string token = _config.AuthToken ?? "";
            string sent = req.Headers["X-Auth-Token"];
            return !string.IsNullOrWhiteSpace(token) && token != "change-me"
                && string.Equals(token, sent, StringComparison.Ordinal);
        }

        // ─── GET ────────────────────────────────────────────

        private void HandleGet(HttpListenerContext ctx, string path)
        {
            switch (path)
            {
                case "/":
                case "/status":
                    WriteJson(ctx.Response, 200, BuildStatus());
                    return;
                case "/dummies":
                    WriteJson(ctx.Response, 200, BuildDummies());
                    return;
                default:
                    WriteJson(ctx.Response, 404, "{\"error\":\"not found\"}");
                    return;
            }
        }

        // ─── POST ───────────────────────────────────────────

        private void HandlePost(HttpListenerContext ctx, string path)
        {
            string body = ReadBody(ctx.Request);
            Dictionary<string, string> args = ParseSimpleBody(body);

            switch (path)
            {
                case "/ra":
                    WriteJson(ctx.Response, 200, BuildRaResult(args));
                    return;
                case "/spawn":
                    WriteJson(ctx.Response, 200, BuildSpawnResult(args));
                    return;
                case "/despawn":
                    WriteJson(ctx.Response, 200, BuildDespawnResult(args));
                    return;
                case "/rnr":
                    ForceRestartRound();
                    WriteJson(ctx.Response, 200, "{\"ok\":true,\"action\":\"rnr\"}");
                    return;
                default:
                    WriteJson(ctx.Response, 404, "{\"error\":\"not found\"}");
                    return;
            }
        }

        // ─── Actions ────────────────────────────────────────

        private string BuildRaResult(Dictionary<string, string> args)
        {
            string cmd = args.TryGetValue("command", out var v) ? v : "";
            if (string.IsNullOrWhiteSpace(cmd))
                return "{\"ok\":false,\"error\":\"command is empty\"}";

            string output;
            try
            {
                // 通过 RemoteAdmin.CommandProcessor.ProcessQuery 执行 RA 命令
                var type = Type.GetType("RemoteAdmin.CommandProcessor, Assembly-CSharp");
                var method = type?.GetMethod("ProcessQuery", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (method != null)
                {
                    object result = method.Invoke(null, new object[] { cmd, ServerConsole.Scs });
                    output = Convert.ToString(result);
                }
                else
                {
                    output = ServerConsole.EnterCommand(cmd, ServerConsole.Scs);
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
            }

            return $"{{\"ok\":true,\"command\":\"{EscapeJson(cmd)}\",\"output\":\"{EscapeJson(output)}\"}}";
        }

        private string BuildSpawnResult(Dictionary<string, string> args)
        {
            int count = int.TryParse(args.TryGetValue("count", out var c) ? c : "", out var cnt) ? Math.Min(cnt, 50) : 1;
            string namePrefix = args.TryGetValue("name", out var n) ? n : "bot";

            RoleTypeId role = RoleTypeId.ClassD;
            if (args.TryGetValue("role", out var r) && !string.IsNullOrWhiteSpace(r))
            {
                try { role = (RoleTypeId)Enum.Parse(typeof(RoleTypeId), r, true); }
                catch { role = RoleTypeId.ClassD; }
            }

            var (ids, error) = _dummies.Spawn(count, role, namePrefix);
            if (error != null)
                return $"{{\"ok\":false,\"error\":\"{EscapeJson(error)}\",\"spawned\":{ids.Count}}}";

            var idList = string.Join(",", ids);
            return $"{{\"ok\":true,\"spawned\":{ids.Count},\"ids\":[{idList}],\"role\":\"{role}\",\"dummy_count\":{_dummies.Count}}}";
        }

        private string BuildDespawnResult(Dictionary<string, string> args)
        {
            if (args.TryGetValue("id", out var idStr) && int.TryParse(idStr, out var id))
            {
                bool ok = _dummies.Despawn(id);
                return $"{{\"ok\":{JsonBool(ok)},\"despawned_id\":{id},\"dummy_count\":{_dummies.Count}}}";
            }
            else
            {
                _dummies.DespawnAll();
                return $"{{\"ok\":true,\"despawned\":\"all\",\"dummy_count\":{_dummies.Count}}}";
            }
        }

        private void ForceRestartRound()
        {
            try
            {
                var type = Type.GetType("RoundRestart, Assembly-CSharp");
                var method = type?.GetMethod("ChangeLevel", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                method?.Invoke(null, new object[] { true, true, -1 });
            }
            catch
            {
                // 反射失败则通过控制台执行 rnr
                ServerConsole.EnterCommand("rnr", ServerConsole.Scs);
            }
        }

        // ─── JSON builders ──────────────────────────────────

        private string BuildStatus()
        {
            var p = System.Diagnostics.Process.GetCurrentProcess();
            double rndSec = Math.Round(Round.Duration.TotalSeconds, 1);
            double memMb = Math.Round(p.WorkingSet64 / 1024.0 / 1024.0, 1);

            return "{"
                + $"\"server_name\":\"{EscapeJson(GetServerName())}\","
                + $"\"players\":{Player.List.Count()},"
                + $"\"dummies\":{_dummies.Count},"
                + $"\"round_in_progress\":{JsonBool(Round.IsRoundInProgress)},"
                + $"\"round_time_seconds\":{rndSec},"
                + $"\"memory_mb\":{memMb}"
                + "}";
        }

        private string BuildDummies()
        {
            var items = new List<string>();
            foreach (var (id, hub, name, role) in _dummies.GetAll())
            {
                var pos = hub.transform.position;
                items.Add("{"
                    + $"\"id\":{id},"
                    + $"\"name\":\"{EscapeJson(name)}\","
                    + $"\"role\":\"{role}\","
                    + $"\"position\":\"{pos.x:F1},{pos.y:F1},{pos.z:F1}\""
                    + "}");
            }
            return $"{{\"dummies\":[{string.Join(",", items)}],\"count\":{_dummies.Count}}}";
        }

        // ─── Helpers ────────────────────────────────────────

        private static string ReadBody(HttpListenerRequest req)
        {
            if (!req.HasEntityBody) return "";
            using (var sr = new StreamReader(req.InputStream, req.ContentEncoding ?? Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private static Dictionary<string, string> ParseSimpleBody(string body)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(body)) return dict;

            // 简单 JSON 解析：匹配 "key":"value"
            var matches = System.Text.RegularExpressions.Regex.Matches(
                body, "\"(?<k>[^\"]+)\"\\s*:\\s*\"(?<v>[^\"]*)\"");
            foreach (System.Text.RegularExpressions.Match m in matches)
                dict[m.Groups["k"].Value] = m.Groups["v"].Value;

            // 也匹配 "key":数字
            var numMatches = System.Text.RegularExpressions.Regex.Matches(
                body, "\"(?<k>[^\"]+)\"\\s*:\\s*(?<v>-?\\d+)");
            foreach (System.Text.RegularExpressions.Match m in numMatches)
            {
                if (!dict.ContainsKey(m.Groups["k"].Value))
                    dict[m.Groups["k"].Value] = m.Groups["v"].Value;
            }

            return dict;
        }

        private static void WriteJson(HttpListenerResponse resp, int code, string json)
        {
            byte[] data = Encoding.UTF8.GetBytes(json);
            resp.StatusCode = code;
            resp.ContentType = "application/json; charset=utf-8";
            resp.ContentLength64 = data.Length;
            resp.Headers.Add("Access-Control-Allow-Origin", "*");
            resp.OutputStream.Write(data, 0, data.Length);
            resp.OutputStream.Close();
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"")
                    .Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        private static string JsonBool(bool b) => b ? "true" : "false";

        private static string GetServerName()
        {
            try
            {
                var field = typeof(ServerConsole).GetField("ServerName", BindingFlags.Public | BindingFlags.Static);
                return Convert.ToString(field?.GetValue(null)) ?? "SCP:SL";
            }
            catch { return "SCP:SL"; }
        }
    }
}
