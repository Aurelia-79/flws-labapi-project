#!/usr/bin/env python3
"""
SCP:SL 源码仓库 MCP 服务器
提供 LabAPI、HintServiceMeow、AudioApi、AudioPlayerApi、Deathmatch 等
SCP:SL 插件开发核心仓库的代码查阅、搜索、编辑和 Git 操作功能。

协议：MCP (Model Context Protocol) over stdio
传输：JSON-RPC 2.0
"""

import json
import sys
import os
import subprocess
import fnmatch
import traceback
from pathlib import Path

# ============================================================
# 配置
# ============================================================

REPOS_BASE = r"C:\Users\xiang\Desktop\文档"

REPOS = {
    "labapi": {
        "path": os.path.join(REPOS_BASE, "LabAPI-master"),
        "description": "SCP:SL LabAPI 核心库 — 事件、API、命令系统",
        "language": "C#",
    },
    "hintservicemeow": {
        "path": os.path.join(REPOS_BASE, "HintServiceMeow-main"),
        "description": "HintServiceMeow — 玩家 HUD/提示显示系统",
        "language": "C#",
    },
    "audioapi": {
        "path": os.path.join(REPOS_BASE, "AudioApi-main"),
        "description": "AudioApi — 音频播放 API",
        "language": "C#",
    },
    "audioplayerapi": {
        "path": os.path.join(REPOS_BASE, "AudioPlayerApi-master"),
        "description": "AudioPlayerApi — 高级音频播放器",
        "language": "C#",
    },
    "deathmatch": {
        "path": os.path.join(REPOS_BASE, "Deathmatch-master-fork"),
        "description": "Deathmatch — 死亡竞赛游戏模式插件",
        "language": "C#",
    },
}

# 资源 URI 前缀
RESOURCE_PREFIX = "repo"

# 文件扩展名 -> MIME 类型映射
MIME_MAP = {
    ".cs": "text/x-csharp",
    ".csproj": "text/xml",
    ".sln": "text/plain",
    ".md": "text/markdown",
    ".txt": "text/plain",
    ".json": "application/json",
    ".xml": "text/xml",
    ".yaml": "text/yaml",
    ".yml": "text/yaml",
    ".toml": "text/toml",
    ".props": "text/xml",
    ".ruleset": "text/xml",
    ".config": "text/xml",
    ".sh": "text/x-shellscript",
    ".bat": "text/x-bat",
    ".ps1": "text/x-powershell",
    ".gitignore": "text/plain",
    ".gitattributes": "text/plain",
    ".png": "image/png",
    ".jpg": "image/jpeg",
    ".jpeg": "image/jpeg",
    ".svg": "image/svg+xml",
}

EXCLUDE_PATTERNS = [
    "bin/", "obj/", ".git/", ".vs/", "node_modules/",
    "packages/", "__pycache__/", "*.dll", "*.exe", "*.pdb",
]

# SERVER_INFO
SERVER_INFO = {
    "name": "scpsl-source-repos",
    "version": "1.0.0",
}

# ============================================================
# MCP 协议实现
# ============================================================

class McpServer:
    """MCP 协议服务器 — 处理 JSON-RPC 请求并发送响应"""

    def __init__(self):
        self.request_id = None
        self.initialized = False

    def log(self, msg):
        """日志输出到 stderr（stdout 是 MCP 传输通道）"""
        print(f"[MCP] {msg}", file=sys.stderr, flush=True)

    def send_response(self, response):
        """发送 JSON-RPC 响应到 stdout"""
        line = json.dumps(response, ensure_ascii=False)
        sys.stdout.write(line + "\n")
        sys.stdout.flush()

    def send_error(self, code, message, data=None):
        """发送 JSON-RPC 错误响应"""
        error = {"code": code, "message": message}
        if data is not None:
            error["data"] = data
        self.send_response({
            "jsonrpc": "2.0",
            "id": self.request_id,
            "error": error,
        })

    def send_result(self, result):
        """发送 JSON-RPC 成功响应"""
        self.send_response({
            "jsonrpc": "2.0",
            "id": self.request_id,
            "result": result,
        })

    # ---- 工具处理函数 ----

    def handle_initialize(self, params):
        """处理 initialize 请求"""
        self.initialized = True
        return {
            "protocolVersion": "2024-11-05",
            "capabilities": {
                "resources": {
                    "subscribe": False,
                    "listChanged": False,
                },
                "tools": {},
            },
            "serverInfo": SERVER_INFO,
        }

    def handle_list_resources(self, params):
        """列出所有可用资源（每个仓库的文件树）"""
        resources = []
        for repo_name, repo_info in REPOS.items():
            repo_path = repo_info["path"]
            if not os.path.isdir(repo_path):
                continue
            for root, dirs, files in os.walk(repo_path):
                # 跳过排除目录
                rel_root = os.path.relpath(root, repo_path)
                dirs[:] = [d for d in dirs if not self._is_excluded(os.path.join(rel_root, d))]
                for f in files:
                    rel_path = os.path.join(rel_root, f)
                    if self._is_excluded(rel_path):
                        continue
                    abs_path = os.path.join(root, f)
                    uri = f"{RESOURCE_PREFIX}://{repo_name}/{rel_path}"
                    ext = os.path.splitext(f)[1].lower()
                    mime = MIME_MAP.get(ext, "application/octet-stream")
                    resources.append({
                        "uri": uri,
                        "mimeType": mime,
                        "name": f"{repo_name}/{rel_path}",
                        "description": f"{repo_info['description']} — {rel_path}",
                    })
        return {"resources": resources}

    def handle_read_resource(self, params):
        """读取指定资源的内容"""
        uri = params.get("uri", "")
        if not uri.startswith(f"{RESOURCE_PREFIX}://"):
            return self._resource_error(uri, "无效的 URI 格式")

        path_part = uri[len(f"{RESOURCE_PREFIX}://"):]
        if "/" not in path_part:
            return self._resource_error(uri, "URI 格式错误，需要 repo://name/path")

        repo_name, file_rel_path = path_part.split("/", 1)
        if repo_name not in REPOS:
            return self._resource_error(uri, f"未知仓库: {repo_name}")

        repo_path = REPOS[repo_name]["path"]
        abs_path = os.path.join(repo_path, file_rel_path)

        if not os.path.exists(abs_path):
            return self._resource_error(uri, f"文件不存在: {file_rel_path}")
        if not os.path.isfile(abs_path):
            return self._resource_error(uri, f"路径不是文件: {file_rel_path}")
        if self._is_excluded(file_rel_path):
            return self._resource_error(uri, "文件已被排除")

        ext = os.path.splitext(file_rel_path)[1].lower()
        mime = MIME_MAP.get(ext, "application/octet-stream")

        try:
            if mime.startswith("text/") or mime.startswith("image/svg"):
                with open(abs_path, "r", encoding="utf-8", errors="replace") as f:
                    content = f.read()
                return {
                    "contents": [
                        {
                            "uri": uri,
                            "mimeType": mime,
                            "text": content,
                        }
                    ]
                }
            else:
                # 二进制文件 — 返回 base64
                import base64
                with open(abs_path, "rb") as f:
                    content = base64.b64encode(f.read()).decode("ascii")
                return {
                    "contents": [
                        {
                            "uri": uri,
                            "mimeType": mime,
                            "blob": content,
                        }
                    ]
                }
        except Exception as e:
            return self._resource_error(uri, f"读取失败: {str(e)}")

    def _resource_error(self, uri, msg):
        return {"contents": [{"uri": uri, "mimeType": "text/plain", "text": f"错误: {msg}"}]}

    def handle_list_tools(self, params):
        """列出可用工具"""
        return {
            "tools": [
                {
                    "name": "list_repos",
                    "description": "列出所有可用的源码仓库及其基本信息",
                    "inputSchema": {"type": "object", "properties": {}, "required": []},
                },
                {
                    "name": "search_code",
                    "description": "在所有或指定仓库中搜索代码（grep 搜索）",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "pattern": {
                                "type": "string",
                                "description": "搜索模式（支持正则表达式）",
                            },
                            "repo": {
                                "type": "string",
                                "description": "可选：限定搜索的仓库名（留空搜索全部仓库）",
                            },
                            "file_pattern": {
                                "type": "string",
                                "description": "可选：文件匹配模式，如 *.cs",
                            },
                            "max_results": {
                                "type": "integer",
                                "description": "最大返回结果数（默认 50）",
                            },
                        },
                        "required": ["pattern"],
                    },
                },
                {
                    "name": "list_files",
                    "description": "列出指定仓库中的文件和目录",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名（labapi, hintservicemeow, audioapi, audioplayerapi, deathmatch）",
                            },
                            "path": {
                                "type": "string",
                                "description": "可选：相对路径，留空列出根目录",
                            },
                            "depth": {
                                "type": "integer",
                                "description": "可选：递归深度（默认 1，设为 0 不限）",
                            },
                        },
                        "required": ["repo"],
                    },
                },
                {
                    "name": "read_file",
                    "description": "读取仓库中的文件内容",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                            "path": {
                                "type": "string",
                                "description": "文件路径（相对于仓库根目录）",
                            },
                        },
                        "required": ["repo", "path"],
                    },
                },
                {
                    "name": "edit_file",
                    "description": "编辑（覆盖写入）仓库中的文件。先用 read_file 读取现有内容，确认后再编辑",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                            "path": {
                                "type": "string",
                                "description": "文件路径（相对于仓库根目录）",
                            },
                            "content": {
                                "type": "string",
                                "description": "写入的新内容",
                            },
                        },
                        "required": ["repo", "path", "content"],
                    },
                },
                {
                    "name": "git_status",
                    "description": "查看指定仓库的 Git 状态",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                        },
                        "required": ["repo"],
                    },
                },
                {
                    "name": "git_diff",
                    "description": "查看指定仓库的未暂存变更",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                            "staged": {
                                "type": "boolean",
                                "description": "是否显示已暂存的变更（默认 false）",
                            },
                        },
                        "required": ["repo"],
                    },
                },
                {
                    "name": "git_commit",
                    "description": "添加并提交仓库中的所有变更",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                            "message": {
                                "type": "string",
                                "description": "提交信息",
                            },
                            "files": {
                                "type": "array",
                                "items": {"type": "string"},
                                "description": "可选：仅提交特定文件（相对于仓库根目录的路径列表）",
                            },
                        },
                        "required": ["repo", "message"],
                    },
                },
                {
                    "name": "git_log",
                    "description": "查看指定仓库的最近提交历史",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "repo": {
                                "type": "string",
                                "description": "仓库名",
                            },
                            "count": {
                                "type": "integer",
                                "description": "可选：显示最近几条提交（默认 10）",
                            },
                        },
                        "required": ["repo"],
                    },
                },
            ]
        }

    def _is_excluded(self, rel_path):
        """检查路径是否应该被排除"""
        rel_path = rel_path.replace("\\", "/")
        for pattern in EXCLUDE_PATTERNS:
            if pattern.endswith("/"):
                if pattern in rel_path or rel_path.startswith(pattern):
                    return True
            elif fnmatch.fnmatch(rel_path, pattern):
                return True
            elif fnmatch.fnmatch(os.path.basename(rel_path), pattern):
                return True
        return False

    def _get_repo_path(self, repo_name):
        """获取仓库的绝对路径"""
        if repo_name not in REPOS:
            return None
        return REPOS[repo_name]["path"]

    def _run_git(self, repo_path, args):
        """在指定仓库中运行 Git 命令"""
        try:
            result = subprocess.run(
                ["git"] + args,
                cwd=repo_path,
                capture_output=True,
                text=True,
                timeout=30,
            )
            return result
        except subprocess.TimeoutExpired:
            return None
        except FileNotFoundError:
            return None

    # ---- 工具调用 ----

    def handle_tool_call(self, params):
        """调用指定工具"""
        tool_name = params.get("name", "")
        arguments = params.get("arguments", {})

        handlers = {
            "list_repos": self._tool_list_repos,
            "search_code": self._tool_search_code,
            "list_files": self._tool_list_files,
            "read_file": self._tool_read_file,
            "edit_file": self._tool_edit_file,
            "git_status": self._tool_git_status,
            "git_diff": self._tool_git_diff,
            "git_commit": self._tool_git_commit,
            "git_log": self._tool_git_log,
        }

        handler = handlers.get(tool_name)
        if not handler:
            return {"isError": True, "content": [{"type": "text", "text": f"未知工具: {tool_name}"}]}

        try:
            result = handler(arguments)
            return result
        except Exception as e:
            self.log(f"工具 {tool_name} 执行错误: {traceback.format_exc()}")
            return {"isError": True, "content": [{"type": "text", "text": f"错误: {str(e)}"}]}

    def _tool_list_repos(self, args):
        """列出所有仓库"""
        lines = []
        for name, info in REPOS.items():
            exists = "✓" if os.path.isdir(info["path"]) else "✗"
            lines.append(f"## {name}")
            lines.append(f"  - 路径: {info['path']}")
            lines.append(f"  - 语言: {info['language']}")
            lines.append(f"  - 说明: {info['description']}")
            lines.append(f"  - 状态: {exists}")
            lines.append("")
        return {
            "content": [{"type": "text", "text": "\n".join(lines)}],
        }

    def _tool_search_code(self, args):
        """在所有或指定仓库中搜索代码"""
        pattern = args.get("pattern", "")
        repo_name = args.get("repo", None)
        file_pattern = args.get("file_pattern", None)
        max_results = args.get("max_results", 50)

        if not pattern:
            return {"isError": True, "content": [{"type": "text", "text": "请提供搜索模式"}]}

        repos_to_search = {repo_name: REPOS[repo_name]} if repo_name and repo_name in REPOS else REPOS

        results = []
        for rname, rinfo in repos_to_search.items():
            rpath = rinfo["path"]
            if not os.path.isdir(rpath):
                continue

            # 使用 grep -rn 进行搜索
            cmd = ["grep", "-rnI", "--include=" + (file_pattern or "*.cs"), pattern, rpath]
            try:
                output = subprocess.check_output(cmd, cwd=rpath, stderr=subprocess.DEVNULL, timeout=30)
                lines = output.decode("utf-8", errors="replace").splitlines()
                for line in lines:
                    if len(results) >= max_results:
                        break
                    # 解析 grep 输出: filename:line:content
                    parts = line.split(":", 2)
                    if len(parts) == 3:
                        rel_path = os.path.relpath(os.path.join(rpath, parts[0]), rpath)
                        results.append(f"[{rname}] {rel_path}:{parts[1]}\n  {parts[2].strip()}")
                    else:
                        results.append(f"[{rname}] {line}")
                if len(results) >= max_results:
                    break
            except subprocess.CalledProcessError:
                continue
            except subprocess.TimeoutExpired:
                results.append(f"[{rname}] 搜索超时")

        if not results:
            return {
                "content": [{"type": "text", "text": "未找到匹配结果"}],
            }

        text = f"找到 {len(results)} 个匹配结果（显示前 {min(len(results), max_results)} 个）：\n\n"
        text += "\n".join(results[:max_results])
        return {
            "content": [{"type": "text", "text": text}],
        }

    def _tool_list_files(self, args):
        """列出仓库中的文件和目录"""
        repo_name = args.get("repo", "")
        rel_path = args.get("path", "")
        depth = args.get("depth", 1)

        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}，可用仓库: {', '.join(REPOS.keys())}"}]}
        if not os.path.isdir(repo_path):
            return {"isError": True, "content": [{"type": "text", "text": f"仓库路径不存在: {repo_path}"}]}

        target_path = os.path.join(repo_path, rel_path) if rel_path else repo_path
        if not os.path.isdir(target_path):
            return {"isError": True, "content": [{"type": "text", "text": f"路径不存在: {rel_path or '/'}"}]}

        lines = [f"# {repo_name}/{rel_path or ''}\n"]
        self._list_dir_tree(target_path, repo_path, lines, 0, depth if depth > 0 else None)

        return {
            "content": [{"type": "text", "text": "\n".join(lines)}],
        }

    def _list_dir_tree(self, dir_path, base_path, lines, current_depth, max_depth):
        """递归列出目录树"""
        if max_depth is not None and current_depth > max_depth:
            return
        try:
            entries = sorted(os.listdir(dir_path), key=lambda x: (not os.path.isdir(os.path.join(dir_path, x)), x.lower()))
        except PermissionError:
            return

        for entry in entries:
            full_path = os.path.join(dir_path, entry)
            rel_path = os.path.relpath(full_path, base_path)
            if self._is_excluded(rel_path):
                continue

            indent = "  " * current_depth
            if os.path.isdir(full_path):
                lines.append(f"{indent}📁 {entry}/")
                self._list_dir_tree(full_path, base_path, lines, current_depth + 1, max_depth)
            else:
                size = os.path.getsize(full_path)
                size_str = self._format_size(size)
                lines.append(f"{indent}📄 {entry}  ({size_str})")

    def _format_size(self, size):
        for unit in ["B", "KB", "MB"]:
            if size < 1024:
                return f"{size:.1f}{unit}"
            size /= 1024
        return f"{size:.1f}GB"

    def _tool_read_file(self, args):
        """读取文件内容"""
        repo_name = args.get("repo", "")
        file_path = args.get("path", "")

        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        abs_path = os.path.join(repo_path, file_path)
        if not os.path.isfile(abs_path):
            return {"isError": True, "content": [{"type": "text", "text": f"文件不存在: {file_path}"}]}
        if self._is_excluded(file_path):
            return {"isError": True, "content": [{"type": "text", "text": f"文件被排除: {file_path}"}]}

        try:
            with open(abs_path, "r", encoding="utf-8", errors="replace") as f:
                content = f.read()
            return {
                "content": [{"type": "text", "text": content}],
            }
        except Exception as e:
            return {"isError": True, "content": [{"type": "text", "text": f"读取失败: {str(e)}"}]}

    def _tool_edit_file(self, args):
        """编辑（覆写）文件"""
        repo_name = args.get("repo", "")
        file_path = args.get("path", "")
        content = args.get("content", "")

        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        abs_path = os.path.join(repo_path, file_path)
        if self._is_excluded(file_path):
            return {"isError": True, "content": [{"type": "text", "text": f"文件被排除: {file_path}"}]}

        # 确保目录存在
        os.makedirs(os.path.dirname(abs_path), exist_ok=True)

        try:
            with open(abs_path, "w", encoding="utf-8") as f:
                f.write(content)
            return {
                "content": [{"type": "text", "text": f"已写入 {file_path}（{len(content.encode('utf-8'))} 字节）"}],
            }
        except Exception as e:
            return {"isError": True, "content": [{"type": "text", "text": f"写入失败: {str(e)}"}]}

    def _tool_git_status(self, args):
        """检查 Git 状态"""
        repo_name = args.get("repo", "")
        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        result = self._run_git(repo_path, ["status"])
        if result is None:
            return {"isError": True, "content": [{"type": "text", "text": "Git 不可用或命令超时"}]}
        if result.returncode != 0:
            return {"isError": True, "content": [{"type": "text", "text": f"Git 错误: {result.stderr}"}]}

        return {
            "content": [{"type": "text", "text": result.stdout}],
        }

    def _tool_git_diff(self, args):
        """查看 Git 差异"""
        repo_name = args.get("repo", "")
        staged = args.get("staged", False)
        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        cmd = ["diff"]
        if staged:
            cmd.append("--staged")
        cmd.append("--")
        result = self._run_git(repo_path, cmd)
        if result is None:
            return {"isError": True, "content": [{"type": "text", "text": "Git 不可用或命令超时"}]}

        text = result.stdout or "没有变更"
        return {
            "content": [{"type": "text", "text": text}],
        }

    def _tool_git_commit(self, args):
        """提交变更"""
        repo_name = args.get("repo", "")
        message = args.get("message", "")
        files = args.get("files", None)

        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        if files:
            for f in files:
                self._run_git(repo_path, ["add", "--", f])
        else:
            self._run_git(repo_path, ["add", "-A"])

        result = self._run_git(repo_path, ["commit", "-m", message])
        if result is None:
            return {"isError": True, "content": [{"type": "text", "text": "Git 不可用或命令超时"}]}
        if result.returncode != 0:
            return {"isError": True, "content": [{"type": "text", "text": f"提交失败: {result.stderr or result.stdout}"}]}

        return {
            "content": [{"type": "text", "text": f"提交成功:\n{result.stdout}"}],
        }

    def _tool_git_log(self, args):
        """查看提交历史"""
        repo_name = args.get("repo", "")
        count = args.get("count", 10)

        repo_path = self._get_repo_path(repo_name)
        if not repo_path:
            return {"isError": True, "content": [{"type": "text", "text": f"未知仓库: {repo_name}"}]}

        result = self._run_git(repo_path, ["log", f"--max-count={count}", "--oneline", "--decorate"])
        if result is None:
            return {"isError": True, "content": [{"type": "text", "text": "Git 不可用或命令超时"}]}
        if result.returncode != 0:
            return {"isError": True, "content": [{"type": "text", "text": f"Git 错误: {result.stderr}"}]}

        text = result.stdout or "没有提交记录"
        return {
            "content": [{"type": "text", "text": text}],
        }

    # ---- 主循环 ----

    def process_message(self, message):
        """处理一条 JSON-RPC 消息"""
        if "method" not in message:
            self.send_error(-32600, "缺少 method 字段")
            return

        method = message["method"]
        params = message.get("params", {})
        self.request_id = message.get("id")

        handlers = {
            "initialize": self.handle_initialize,
            "resources/list": self.handle_list_resources,
            "resources/read": self.handle_read_resource,
            "tools/list": self.handle_list_tools,
            "tools/call": self.handle_tool_call,
        }

        handler = handlers.get(method)
        if handler is None:
            # 通知类方法不需要响应
            if method.startswith("notifications/"):
                # 特殊处理
                if method == "notifications/initialized":
                    self.initialized = True
                return
            self.send_error(-32601, f"未知方法: {method}")
            return

        # 没有 ID 的请求忽略（通知）
        if self.request_id is None and method not in ("notifications/initialized",):
            return

        try:
            result = handler(params)
            if self.request_id is not None:
                self.send_result(result)
        except Exception as e:
            self.log(f"处理方法 {method} 异常: {traceback.format_exc()}")
            if self.request_id is not None:
                self.send_error(-32603, f"内部错误: {str(e)}")

    def run(self):
        """主循环：从 stdin 读取 JSON-RPC 消息"""
        self.log("MCP 服务器启动 — 等待请求...")
        try:
            for line in sys.stdin:
                line = line.strip()
                if not line:
                    continue
                try:
                    message = json.loads(line)
                    self.process_message(message)
                except json.JSONDecodeError as e:
                    self.log(f"JSON 解析错误: {e}")
                    # 尝试找到 ID
                    self.send_error(-32700, f"JSON 解析错误: {str(e)}")
        except EOFError:
            self.log("stdin 已关闭")
        except KeyboardInterrupt:
            self.log("服务器关闭")
        finally:
            self.log("MCP 服务器终止")


# ============================================================
# 入口
# ============================================================

if __name__ == "__main__":
    server = McpServer()
    server.run()
