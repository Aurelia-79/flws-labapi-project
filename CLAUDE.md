# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 语言要求

所有回复、思考过程、子 agent 的回复、制定的 plan、向用户提出的问题，**全部使用中文**回答。

## 行为准则

以下准则偏向谨慎而非速度。对于琐碎任务可以灵活判断。

### 先思考，再编码

不要假设，不要隐藏困惑，明确说出权衡。

实现之前：
- 明确声明你的假设。如果不确定，就提问。
- 如果存在多种解释，全部列出——不要默默选择一种。
- 如果有更简单的方案，说出来。必要时反驳需求。
- 如果有不清楚的地方，停下来，指出哪里困惑，然后提问。

### 简洁优先

用最少代码解决问题，不做投机性的内容：
- 不添加未被要求的特性。
- 不为一次性代码引入抽象层。
- 不添加未被要求的"灵活性"或"可配置性"。
- 不为不可能发生的场景添加错误处理。
- 如果你写了 200 行代码，而 50 行就够用了，重写它。

自问："资深工程师会说这过于复杂吗？"——如果答案是"是"，就简化。

### 外科手术式修改

只修改必须改的部分，只清理你自己的烂摊子。

编辑已有代码时：
- 不要"改进"相邻的代码、注释或格式。
- 不要重构没坏的东西。
- 匹配现有风格，即使你本会用不同的写法。
- 如果你注意到无关的死代码，提出来——不要直接删除。

当你的改动留下孤儿时：
- 删除你的改动导致不再使用的导入/变量/函数。
- 不要删除原有的死代码，除非明确要求。

检验标准：每一行改动都应该能直接追溯到用户的请求。

### 目标驱动的执行

定义成功标准，循环迭代直到验证通过。

将任务转化为可验证的目标：
- "添加验证" → "为非法输入编写测试，然后让测试通过"
- "修复 bug" → "编写一个能复现 bug 的测试，然后让测试通过"
- "重构 X" → "确保测试在重构前后都通过"

对于多步骤任务，给出简要计划：
```
[步骤] → 验证: [检查项]
[步骤] → 验证: [检查项]
[步骤] → 验证: [检查项]
```

强成功标准让你能够独立循环迭代。弱标准（"让它能跑"）则需要不断确认。

这些准则生效的标志是：diff 中的多余改动减少、因过度复杂导致的重写减少、澄清性问题在实现之前而非犯错之后被提出。

## Overview

Monorepo of **17 SCP: Secret Laboratory server plugins** built on the **LabAPI** framework (Northwood.LabAPI, v1.1.2–v1.1.6.1). All plugins are C# class libraries targeting **.NET Framework 4.8 / x64**. There is no shared solution; each plugin is compiled independently via its own `.csproj`.

## Build system

**Two `.csproj` formats coexist:**

| Format | Projects |
|--------|----------|
| **Old-style** (ToolsVersion=15.0, `packages.config`, `packages/` NuGet refs) | Fakesquat, HammerDawnSec, Omaga1, FinalEmergencyEscapePlugin, Keycardbypass, PlayerJoinLeaveLog, PlayerKillNumbers, QuickResponseTeam, RedRightHandAlpha1, RestartPlugin, WarnPlugin, scp008 |
| **SDK-style** (`<Project Sdk="Microsoft.NET.Sdk">`, `<PackageReference>`) | TextChatMeow-main, LevelPlugin, SeeNoEvilServerBridge, LabApiexpr |

**Required dependencies** (found under `Dependencies/` folders or SCP:SL server install):
- `Assembly-CSharp.dll`, `Assembly-CSharp-firstpass.dll` — SCP:SL game assemblies
- `CommandSystem.Core.dll`, `Mirror.dll`, `NorthwoodLib.dll`, `UnityEngine.CoreModule.dll` — server engine
- `LabApi.dll` — plugin framework
- `HintServiceMeow.dll` — optional, for on-screen HUD
- `AudioApi.dll` / `AudioPlayerApi.dll` — optional, for audio playback
- `YamlDotNet` — config serialization (via NuGet)

**Build commands** (run from each plugin's directory, using `powershell.exe -Command` to escape):
```bash
# Old-style projects
dotnet msbuild <Project>.csproj -p:Configuration=Release -p:Platform=x64
# SDK-style projects
dotnet build -c Release
```
**Deploy:** copy `bin\x64\Release\*.dll` to `C:\Users\xiang\Desktop\labapi-dll\`.

**SCP:SL API surface inquiry:** The `LabApiexpr` project analyzes `LabApi.dll` and `HintServiceMeow-LabAPI.dll` to dump namespaces, classes, methods, and properties into text files. Run it from its directory with `dotnet run`.

## Common plugin architecture pattern

Most plugins follow this structure (look at many working plugins for reference):
1. **Plugin.cs** — Main entry point. Extends `Plugin<TConfig>`, sets `Name`/`Version`/`RequiredApiVersion`, and registers event handlers in `Enable()`. Often creates a Unity `GameObject` with a `MonoBehaviour` controller for per-frame logic.
2. **Config** — YAML-serializable POCO (via YamlDotNet, typically `CamelCaseNamingConvention`). Config file name is set via `ConfigFileName` property override.
3. **Event handlers** — Subscribe to lifecycle events from `LabApi.Events.Handlers.PlayerEvents`, `ServerEvents`, `WarheadEvents`, etc. Always clean up in `Disable()`.
4. **Controller** — A `MonoBehaviour` added to a `GameObject` (with `HideFlags.HideAndDontSave`) for coroutine-based or per-frame logic. Common pattern: create controller in `Enable()`, destroy it in `Disable()`.
5. **LabAPI APIs used across plugins:**
   - `LabApi.Features.Wrappers.Player` — the main player wrapper (use instead of raw `ReferenceHub`)
   - `LabApi.Features.Wrappers.Round` — round state queries
   - `LabApi.Features.Wrappers.Pickup` — item spawning
   - `Player.SetRole()`, `Player.Scale`, `Player.Health`, `Player.CustomInfo`
   - `LabApi.Features.Console.Logger` — logging (often aliased as `LabLogger`)
   - `Cassie.Message()`, `VoiceDummy` — server-side audio/cassie announcements

## Notable shared subsystems

- **HintServiceMeow** — On-screen HUD for players. Used by: TextChatMeow, LevelPlugin, Fakesquat, Omaga1, scp008, QuickResponseTeam, RedRightHandAlpha1, PlayerKillNumbers. The bridge class is `PlayerDisplay` / `HintServiceMeow.Core.Utilities.PlayerDisplay`. The availability of HSM is optional — plugins check before using it.
- **AudioApi / VoiceDummy** — Server-side voice/audio playback. Used by: HammerDawnSec, scp008, QuickResponseTeam, RedRightHandAlpha1.
- **AudioPlayerApi** — Advanced per-player audio. Used by: FinalEmergencyEscapePlugin.

## Project-specific notes

### High-complexity / recently active
- **TextChatMeow** — Largest codebase: chat message models, DisplayManager (MEC coroutine-driven UI refresh), command handling (proximity/team/radio/public chat), and translations. Recently migrated from self-contained to LabAPI.
- **WarnPlugin** — Full discipline system: warning records, low-credibility tracking with D-Class restrictions (health caps, pickup limits, wave respawn blocking), custom info overlays.
- **LevelPlugin (SeeNoEvil)** — Player XP/stats progression, CDK redemption codes, support wave blocking, HUD settings service.
- **scp008** — Infection plugin using SCP-1853 item. Chain zombie conversion logic with Beta-7 auto-spawn.
- **NineTailFox** — Nine-Tailed Fox custom squad. NTF roles (NtfCaptain/Sergeant/Private), `RoleSpawnFlags.None` + `FinalizeSpawn` coroutine for custom inventory. Sniper weapon restrictions (ChamberMax=5, 5s cooldown, banned attachments/reload). SSS keybind bridge for skill slots. **Caution:** NtfController.cs was fully rewritten 2025-06-24 after encoding corruption; do not use PowerShell on UTF-8 C# files with Chinese strings — use Python scripts instead.
- **Omaga1** — Law Left Hand (O-1) spawn + O4 Commander suspect selection. Now triggers HammerDown via reflection, no longer owns hammer spawning code. CASSIE intercepted at plugin level (`ServerEvents.CassieAnnouncing` → `IsAllowed = false`).
- **HammerDawnSec** — **Active plugin** (was passive role library). Custom role system (`CustomRole` abstract base class with `AddRole`/`RemoveRole`, headlight tracking, per-role subclasses: Commander/Sergeant/Private). Now handles spawning independently via `HammerDownController` with CASSIE interception. Omaga1 calls it via reflection (`HammerDownPlugin.TriggerWaveSpawn`). Own RA command: `hammer_force` (subcommands: `force`, `status`). See § Special Team Architecture.

### Five special-team plugins (unified architecture)

Five plugins spawn custom MTF replacement teams: **NineTailFox**, **HammerDawnSec**, **Omaga1** (Law Left Hand), **QuickResponseTeam**, **RedRightHandAlpha1**. All now share:

- **Independent spawning** — no game wave interception. Directly pick dead/spectator/Dummy players from `Player.ReadyList` + `Player.DummyList`.
- **Entry delay pattern** — CASSIE/audio/broadcast first → `yield return new WaitForSecondsRealtime(3f)` → then `player.SetRole(RoleChangeReason.Respawn, RoleSpawnFlags.None)` to trigger spawn animation.
- **Dummy support** — `Player.ReadyList.Concat(Player.DummyList.Where(p => p != null)).Distinct()` as candidate pool.
- **Unified RA commands** — `{prefix}_force` with subcommands: `force` (spawn wave), `<role>` `<player>` (spawn single), `status` (show state).
- **Role display names** — set via `player.CustomInfo` in `FinalizeSpawn` coroutine (e.g., `"律法左手-指挥官 (Ω-1)"`).

| Plugin | RA command | Roles | Notes |
|--------|-----------|-------|-------|
| NineTailFox | `ntf_force` (alias `ntf`, `ntff`) | Commander, CombatExpert, Sniper, Soldier | Sniper: 5-round mag, 5s fire cooldown, no attachments/reloads |
| HammerDawnSec | `hammer_force` (alias `hammer`, `hf`) | Commander, Sergeant, Private | CASSIE interceptor; Omaga1 triggers via reflection |
| Omaga1 | `llh_force` (alias `llh`, `llhforce`) | Law Commander/Law Sergeant/Law Private | Also triggers HammerDown indirectly; now only Law Left Hand |
| QuickResponseTeam | `qrt_force` (alias `qrt`, `qrtf`) | QRT Commander/Operative/Private | |
| RedRightHandAlpha1 | `rrha1_force` (alias `rrha1`, `alpha1`) | Alpha-1 Commander/Operative/Private | |

### Simpler / single-purpose
- **Fakesquat** — Player-triggered fake crouch (scale manipulation + movement speed lock).
- **PlayerJoinLeaveLog** — Logs player join/leave events to file and broadcasts via TextChat.
- **PlayerKillNumbers** — Top-3 kill leaderboard on player HUD.
- **RestartPlugin** — HTTP GET endpoint to trigger server restart (with auth key + cooldown).
- **Keycardbypass** — Multi-port config system for backpack-based keycard door access.

### Infrastructure
- **SeeNoEvilServerBridge** — HTTP bridge between SCP:SL server and external management system. Listens on configurable port, exposes server state.
- **scpsl-mcp-server** — Python MCP server over stdio that provides code reading/searching/editing/commit for 5 reference repos under `C:\Users\xiang\Desktop\文档`: LabAPI, HintServiceMeow, AudioApi, AudioPlayerApi, Deathmatch.

## Encoding & file editing

- **NEVER use PowerShell to edit UTF-8 C# files with Chinese strings** — `Set-Content -Encoding utf8` corrupts multi-byte characters. Always use Python (`write_file` or `python -c "..."; open(path,'w',encoding='utf-8').write(...)`) for edits involving Chinese text.
- `write_file` tool can write directly to `C:\Users\xiang\source\repos\` paths.
- After editing, always compile with `dotnet msbuild` and fix all errors before proceeding.
- Player wrapper API evolution: prefer `FirearmItem` over deprecated `Item`, use `RoleSpawnFlags.None` (not `Escape`), `Player.EnableEffect<Ensnared>()` for freezing.

## NuGet package paths

Old-style projects reference NuGet packages via `<HintPath>..\packages\Northwood.LabAPI.X.X.X\lib\net48\LabApi.dll</HintPath>`. The packages directory is at the top level (shared between plugins). Run `nuget restore <project>/packages.config -PackagesDirectory ..\packages` from a project directory to restore packages.

## LabAPI version matrix

| Version | Projects using it |
|---------|-------------------|
| 1.1.2 | RestartPlugin |
| 1.1.4 | HammerDawnSec (oldest) |
| 1.1.5 | LevelPlugin |
| 1.1.6.1 | Most plugins (Fakesquat, FinalEmergencyEscape, Keycardbypass, PlayerJoinLeaveLog, PlayerKillNumbers, Omaga1, WarnPlugin, scp008, QuickResponseTeam, RedRightHandAlpha1) |

When editing, use `LabApi.Features.LabApiProperties.CompiledVersion` for `RequiredApiVersion` (the standard pattern), but note that each plugin hardcodes the NuGet version in its `.csproj`.

## Source control hygiene

- The root has no `.gitignore`. Only `TextChatMeow-main` and `LabApiexpr` have local `.gitignore` files.
- Binaries (`.dll`, `.pdb`) and build artifacts (`.cache`, `.trn`) are tracked in git and appear in the working tree as modified — do not commit these.
- A stale git worktree exists at `.claude/worktrees/objective-dirac-b9f39d/` with a project called `ItemCleanup` not present in the main working tree.
