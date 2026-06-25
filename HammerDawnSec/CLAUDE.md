# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 语言要求

所有回复、思考过程、代码注释、向用户提出的问题，**全部使用中文**。

## 项目概述

HammerDawnSec 是 **Omaga1（律法左手）的附属插件**，提供 **Nu-7 "落锤"** 机动特遣队的角色定义和技能系统。插件本身不再独立拦截波次或暴露 RA 命令——波次调度和角色分配完全由 Omaga1 的 `LawLeftHandController` 通过反射调用 `CustomRole.AddRole()` 来驱动。基于 LabAPI v1.1.4。

## 构建命令

旧式 .csproj（.NET Framework 4.8 / x64）：

```bash
cd HammerDawnSec
msbuild HammerDawnSec.csproj /p:Configuration=Release /p:Platform=x64
```

恢复 NuGet 包：
```bash
cd HammerDawnSec
nuget restore packages.config -PackagesDirectory ..\packages
```

## 架构

### Plugin.cs
`HammerDawn` 继承 `Plugin<Config>`。`Enable()` 只设置 `__Instance`，不注册任何事件——所有启用逻辑由 Omaga1 调用。`__Instance` 静态字段供角色子类获取 Config。

### CustomRole.cs — 角色生命周期基类
抽象基类，定义 Add/Remove 角色流程：
- `AddRole(player)` → 设置 RoleTypeId、MaxHealth、Health、CustomInfo，创建头顶点光源，订阅事件
- `RemoveRole(player)` → 移除光源，清除 CustomInfo，强制转 Spectator
- `TrackedPlayers` 静态字典（`uint networkId → CustomRole`）供 Omaga1 通过反射查询落锤成员
- `HeadLightFollower` — 内嵌 MonoBehaviour，每帧将点光源跟随玩家位置

### Roles/ — 三个具体角色

| 角色 | RoleTypeId | 技能 |
|------|-----------|------|
| **Commander** | NtfCaptain | 丢弃初始对讲机 → ParticleDisruptor + 可配置 AHP（一次性） |
| **Sergeant** | NtfSergeant | 丢弃初始对讲机 → 范围 Flashed 致盲（仅 SCP/Chaos，有 CD） |
| **Private** | NtfPrivate | 被动：可配置最大生命值 + 生成时获得 HE 手雷 |

技能实现：通过 `PlayerEvents.DroppingItem` 拦截，`ev.IsAllowed = false` 阻止丢弃，然后用 `player.RemoveItem()` 消耗对讲机。

### Config.cs
仅保留角色/技能/头灯相关配置：
- Commander AHP 量
- Sergeant 技能 CD / 半径 / 致盲时长
- Private 最大生命值
- 头顶点光源开关、颜色（HEX）、高度偏移、强度、范围

## 关键依赖

| 依赖 | 来源 |
|------|------|
| LabApi.dll v1.1.4 | NuGet |
| YamlDotNet v16.3.0 | NuGet |
| Assembly-CSharp.dll、Mirror.dll、UnityEngine.CoreModule.dll | SCP:SL 服务器安装目录 |

## 与 Omaga1 的关系

HammerDawnSec 是纯角色库。Omaga1 的 `LawLeftHandController` 通过以下方式使用它：
- 直接 `new Commander()` / `new Sergeant()` / `new Private()` 然后调用 `.AddRole(player)`
- 通过反射访问 `CustomRole.TrackedPlayers` 判断玩家是否属于落锤阵营（`IsExternalHammerDawnMember`）

两套插件中的落锤技能实现是**平行的**——Omaga1 在 `HandlePlayerDroppingItem` 中有自己的落锤技能处理，不走 HammerDawnSec 的 Commander/Sergeant 事件。HammerDawnSec 的角色事件仅在 Omaga1 未加载或直接由其他代码调用 `AddRole` 时才生效。

## 注意事项

- `CustomRole.SubscribeEvents()` 中 `PlayerEvents.ChangingRole` 使用匿名 lambda 订阅，**无法被取消订阅**——潜在资源泄漏，但因为同一委托实例在每次 `AddRole` 时重新 `+=`，多次调用会累积。
- 角色丢弃对讲机技能依赖 `ev.IsAllowed = false` 阻止实际丢弃，再通过 `player.RemoveItem(radio)` 清理物品。
- 头顶点光源系统创建真实 Unity GameObject + Light 组件 + MonoBehaviour 逐帧跟随，性能敏感。
