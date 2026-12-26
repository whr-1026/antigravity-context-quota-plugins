<div align="center">

<img src="plugins/context-usage-hud/assets/logo.svg" width="56" alt="Context & Usage HUD Logo" />
&nbsp;&nbsp;&nbsp;&nbsp;
<img src="plugins/gemini-quota-buddy/assets/logo.svg" width="56" alt="Gemini Quota Buddy Logo" />

# Antigravity Context & Quota Plugins

**Live Context Window Top-Bar HUD & Gemini Catgirl 5H/7D Quota Companion for Antigravity Desktop (Windows)**

**面向 Antigravity 桌面端（Windows）的顶栏上下文/用量悬浮 HUD 与 Gemini 猫娘 5H/7D 额度伙伴插件套装**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?logo=windows)](#english)
[![Code License](https://img.shields.io/badge/Code%20License-MIT-2ea44f)](LICENSE)
[![Artwork License](https://img.shields.io/badge/Sprite%20Artwork-CC%20BY--NC--SA%204.0-f59e0b)](THIRD_PARTY_NOTICES.md)
[![Zero Client Patch](https://img.shields.io/badge/Antigravity%20Binary-Zero%20Modification-8b5cf6)](SECURITY.md)

[English](#english) · [简体中文](#简体中文) · [Security / 安全架构](SECURITY.md) · [Third-Party Notices / 第三方许可](THIRD_PARTY_NOTICES.md)

</div>

---

<a id="english"></a>
## English

### Overview

This repository provides **two independent, decoupled Windows plugins** for **Google Antigravity Desktop** — install either one or run both side-by-side without modifying any Antigravity client files or ASAR bundles:

| Plugin | Placement | Default Appearance | Core Features |
| :--- | :--- | :--- | :--- |
| **[Context & Usage HUD](plugins/context-usage-hud/)** (`context-usage-hud`) | Top title bar (left of `⋮`) | Compact translucent glass capsule (`Context % · Tokens \| Quota % [5H \| 7D]`) | Live exact context window occupancy, dual turn/session cache hit rate, 5-min prompt-cache warm countdown, learned compaction baseline, switchable `Auto / 256K / 200K` denominator, clickable `5H / 7D` quota toggle & glass dropdown popover |
| **[Gemini Quota Buddy](plugins/gemini-quota-buddy/)** (`gemini-quota-buddy`) | Top-right ledge of chat composer | Standalone animated chibi **Gemini Catgirl** companion (clean, zero hover text) | **Quota-only** companion (no context clutter). **Left-click** for pure interaction (jelly bounce, headpat spin, drag swing); **Right-click** to pop up the frosted glass panel showing **both** official model pools (**Gemini Pool** & **Claude / GPT Pool**) with full `5H` & `7D` progress bars, instant look/particle toggles & temporary hide |

### Highlights

- **Zero Client Patching**: Powered solely by official Antigravity plugin `sidecar.json` + `hooks.json` and native Windows WPF transparent overlays (`WS_EX_NOACTIVATE` — never steals focus from your chat box).
- **Real Official 5H / 7D Quotas (`agy` CLI)**: Automatically detects the official Antigravity CLI (`agy usage --json`) and syncs real remaining quota percentages & exact reset countdowns for both **Gemini Models** and **Claude and GPT models** pools (with stale-while-revalidate protection and graceful local `transcript.jsonl` fallback if `agy` is not installed).
- **Exact Context Telemetry (`context-usage-hud`)**: Incrementally parses `O(delta)` updates from local `transcript.jsonl` (`input_tokens + cache_read_tokens + cache_creation_tokens`), automatically tracks the active conversation across chats, learns historical `CHECKPOINT` compaction ceilings per model family, and shows a live 5-minute prompt-cache warm countdown.
- **Standalone Catgirl Companion (`gemini-quota-buddy`)**: 60 FPS spring squash-and-stretch physics, headpat/double-click love-burst Easter eggs, drag swing & bounce landing, quota-reactive visuals (sweatdrop `<50%`, low-battery shiver `<=25%`, starlight reset firework), toggleable vector accessories (Halo / Crown / Ribbon / Sunglasses), ambient Snow / Stardust / Sakura particles, AI working prism orbit, and **Beijing Time (UTC+8 `23:00–05:00`)** auto late-night sleepy `Zzz` mode with cute rest reminders.
- **Zero-Dependency Source Build (~3 seconds)**: No `.exe` binaries committed to Git. Built cleanly from source using Windows' built-in `.NET Framework 4.x csc.exe` (no .NET SDK required).

### Prerequisites

- **Windows 10 / 11** (64-bit, built-in `.NET Framework 4.x`)
- **Antigravity Desktop** (provides bundled Node runtime automatically for plugin sidecars)
- **Optional (Recommended for Official 5H/7D % Quotas)**: Official Antigravity CLI (`agy`)
  ```powershell
  irm https://antigravity.google/cli/install.ps1 | iex
  agy usage --json
  ```

### Quick Install (From Source)

Clone the repository and run the one-line installer in PowerShell:

```powershell
git clone https://github.com/whr-1026/antigravity-context-quota-plugins.git
cd antigravity-context-quota-plugins

# Build & install BOTH plugins into ~/.gemini/config/plugins/
powershell -ExecutionPolicy Bypass -File .\install-all.ps1
```

Install only one plugin if preferred:

```powershell
# Only Context & Usage HUD
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin hud

# Only Gemini Quota Buddy
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin buddy
```

Both plugins are automatically discovered and managed inside Antigravity's **Plugins** panel (`context-usage-hud` and `gemini-quota-buddy`).

### Repository Layout

```text
├── README.md                              # Bilingual overview (EN / 中文)
├── LICENSE                                # MIT License (code/scripts/docs) + artwork boundary
├── THIRD_PARTY_NOTICES.md                 # CC BY-NC-SA 4.0 sprite attribution & references
├── SECURITY.md                            # Local-only security architecture & hardening details
├── install-all.ps1                        # One-command zero-dependency build & install script
└── plugins/
    ├── context-usage-hud/                 # Top-bar Context & 5H/7D Usage HUD plugin
    └── gemini-quota-buddy/                # Standalone Gemini Catgirl 5H/7D Quota Buddy plugin
```

### Security & Privacy

- 100% local loopback (`127.0.0.1`), ephemeral port, per-run 192-bit token passed via child process environment variable (never CLI args) and verified with `crypto.timingSafeEqual`, plus `Host` header DNS-rebinding protection.
- Zero external telemetry, zero credential writes, zero modification to Antigravity binaries. Read full details in [SECURITY.md](SECURITY.md).

### License & Attribution

- **Source code, scripts, SVG icons, and documentation**: [MIT License](LICENSE).
- **Gemini Catgirl sprite (`gemini-chibi.png`)**: Derived with transparent background removal from `Apprentice-Geo/AI-Fanworks` (ApprenTice; character design reference by ZipZipPipe; indexed by `HABAI182/ai-girls-atlas`) under **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)** (Non-Commercial, ShareAlike). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

---

<a id="简体中文"></a>
## 简体中文

### 项目简介

本仓库包含两款**完全独立、可自由按需组合启停**的 **Google Antigravity 桌面端（Windows）** 插件，全程不修改客户端任何文件或 ASAR 安装包：

| 插件 | 界面位置 | 默认形态 | 核心能力 |
| :--- | :--- | :--- | :--- |
| **[Context & Usage HUD](plugins/context-usage-hud/)**（`context-usage-hud`） | 顶部标题栏 `⋮` 左侧 | 暗夜毛玻璃悬浮胶囊（`上下文% · Token \| 额度% [5H \| 7D]`） | 实时精确上下文窗口占比、本轮/累计加权双缓存命中率、5 分钟缓存保温倒计时、历史压缩线余量预测、一键切换 `自动 / 256K / 200K` 分母、秒切 `5H / 7D` 与下拉详情浮层 |
| **[Gemini Quota Buddy](plugins/gemini-quota-buddy/)**（`gemini-quota-buddy`） | 聊天输入框右上角边缘 | **纯单独 Q 版 Gemini 猫娘**趴在输入框雪边（悬停零文字遮挡） | **纯额度展示（不显示上下文）**。**左键**纯互动（Q 弹蹦跳、摸头转圈彩蛋、拖拽拎起晃悠）；**右键**展开双模型池完整 `5H / 7D` 进度条与零延迟饰品/粒子设置面板（含一键暂时关闭显示） |

### 核心特性

- **零侵入官方插件机制**：完全基于 Antigravity 官方 `sidecar.json` + `hooks.json` 与 Windows 原生 WPF 透明悬浮窗（`WS_EX_NOACTIVATE` 不抢占聊天输入焦点，切换或最小化 Antigravity 时自动隐藏）。
- **接入官方 `agy` CLI 真实双池配额**：自动检测本机 `agy usage --json`，实时同步 **Gemini 池** 与 **Claude / GPT 池** 的真实 `5H / 7D` 剩余百分比与精确重置倒计时；未安装 `agy` 时自动平滑回退至本地 `transcript.jsonl` 精确 Token 统计。
- **对齐精细化上下文口径（`context-usage-hud`）**：增量解析本地 `transcript.jsonl`（完整计入 `input_tokens + cache_read_tokens + cache_creation_tokens`），自动跟随当前窗口对话，基于本地历史 `CHECKPOINT` 自动学习同模型参考压缩线，并提供一键复制 `/compact` 与最近对话快切。
- **Codex 风格 Gemini 猫娘伙伴（`gemini-quota-buddy`）**：默认仅保留单独猫娘，内置 **60 FPS 弹簧果冻物理**、摸头/双击爱心彩蛋、拖拽拎起晃悠与落地回弹、随 5H 额度联动的汗滴/低电发抖/重置星光烟花、4 款精致矢量饰品（星光光环 / 星辰小皇冠 / 玫瑰蝴蝶结 / 星光墨镜）、细雪/星尘/樱花氛围粒子、AI 干活旋转星棱，以及**自动开启的 AI 干活旋转星棱与北京时间（UTC+8 `23:00–05:00`）深夜困困 `Zzz` 及可爱休息提醒**；右键本体展开双模型池完整 `5H / 7D` 进度条面板。
- **纯净源码 · 3 秒零依赖本地编译**：仓库不提交任何预编译 `.exe`，运行脚本自动调用 Windows 内置 `.NET Framework 4.x csc.exe` 从源码编译并安装，无需额外安装 .NET SDK。

### 环境要求

- **Windows 10 / 11**（64 位，系统自带 `.NET Framework 4.x`）
- **Antigravity 桌面端**（插件 Sidecar 自动使用内置 Node 运行时）
- **可选（强烈推荐，用于显示官方真实 `5H / 7D` 剩余百分比与倒计时）**：安装官方 Antigravity CLI（`agy`）
  ```powershell
  irm https://antigravity.google/cli/install.ps1 | iex
  agy usage --json
  ```

### 一键源码编译安装

```powershell
git clone https://github.com/whr-1026/antigravity-context-quota-plugins.git
cd antigravity-context-quota-plugins

# 一键编译并同时安装两款插件到 ~/.gemini/config/plugins/
powershell -ExecutionPolicy Bypass -File .\install-all.ps1
```

也可以按需只安装其中一款：

```powershell
# 仅安装顶栏上下文与用量 HUD
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin hud

# 仅安装 Gemini 猫娘额度伙伴
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin buddy
```

安装完成后即可在 Antigravity 左侧 **插件（Plugins）** 中分别管理 `context-usage-hud` 与 `gemini-quota-buddy` 的启用与关闭。

### 安全与隐私保障

- 本地 HTTP 接口仅绑定 `127.0.0.1` 随机端口，采用子进程环境变量传递一次性 192-bit 鉴权 Token（不出现在命令行参数中）、仅请求头 + `timingSafeEqual` 校验、`Host` 白名单防 DNS Rebinding。
- 零遥测、零外部数据上传、零凭据落盘、零修改客户端文件。完整安全审计与架构说明见 [SECURITY.md](SECURITY.md)。

### 许可协议与素材署名

- **原创源码、构建脚本、SVG 图标与文档**：采用 [MIT License](LICENSE)。
- **Gemini 猫娘立绘（`gemini-chibi.png`）**：基于 `Apprentice-Geo/AI-Fanworks`（ApprenTice；角色原型参考 ZipZipPipe；`HABAI182/ai-girls-atlas` 收录）原图做透明抠图适配，保留原署名并严格遵守 **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)**（署名-非商业性使用-相同方式共享），不包含在上述 MIT 授权范围内。详情见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
