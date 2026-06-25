@echo off
chcp 65001 >nul
echo 正在启动 SCP:SL 源码仓库 MCP 服务器...
python "%~dp0server.py"
pause
