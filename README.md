<div align="center">

<img src="plugins/context-usage-hud/assets/logo.svg" width="58" alt="Context & Usage HUD Logo" />
&nbsp;&nbsp;&nbsp;&nbsp;
<img src="plugins/gemini-quota-buddy/assets/logo.svg" width="58" alt="Gemini Quota Buddy Logo" />

# Antigravity Context & Quota Plugins

**Live Context Window Top-Bar HUD & Gemini Catgirl 5H/7D Quota Companion for Antigravity Desktop (Windows)**

**面向 Antigravity 桌面端（Windows）的顶栏上下文/用量悬浮 HUD 与 Gemini 猫娘（哈吉米）5H/7D 额度伙伴插件套装**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?logo=windows)](#english)
[![Code License](https://img.shields.io/badge/Code%20License-MIT-2ea44f)](LICENSE)
[![Artwork License](https://img.shields.io/badge/Sprite%20Artwork-CC%20BY--NC--SA%204.0-f59e0b)](THIRD_PARTY_NOTICES.md)
[![Zero Client Patch](https://img.shields.io/badge/Antigravity%20Binary-Zero%20Modification-8b5cf6)](SECURITY.md)

[English](#english) · [简体中文](#简体中文) · [Visual Showcase / 效果预览](#visual-showcase) · [Quick Install / 一键安装](#quick-install) · [Security / 安全架构](SECURITY.md)

<br />

<img src="docs/images/hero-showcase.png" width="900" alt="Antigravity Context & Quota Plugins Hero Showcase" />

</div>

---

<a id="visual-showcase"></a>
## Visual Showcase / 全景效果展示

### 1. Gemini Quota Buddy — 6 Live States, Vector Accessories & 60 FPS Effects / 哈吉米 6 大核心状态与矢量饰品
<p align="center">
  <img src="docs/images/hajimi-effects-gallery.png" width="880" alt="Gemini Quota Buddy 6 Live States and Accessories Gallery" />
</p>

### 2. Gemini Quota Buddy — Right-Click Dual-Pool Quota Panel (Dark & Light) / 右键双模型池完整 5H/7D 额度面板
<p align="center">
  <img src="docs/images/buddy-quota-panel.png" width="840" alt="Gemini Quota Buddy Right-Click Dual-Pool Quota Panel in Dark and Light Themes" />
</p>

### 3. Context & Usage HUD — Floating Top-Bar Capsule & Context Popover (Dark & Light) / 顶栏悬浮胶囊与上下文详情浮层
<p align="center">
  <img src="docs/images/hud-context-popover.png" width="840" alt="Context & Usage HUD Floating Pill and Dropdown Popover in Dark and Light Themes" />
</p>

---

<a id="english"></a>
## English

### Two Decoupled Plugins, Built for Everyday Flow

Install either plugin independently or run both side-by-side — **zero modification to Antigravity binaries or ASAR archives**, powered purely by official plugin `sidecar.json` + `hooks.json` and native Windows WPF overlays (`WS_EX_NOACTIVATE` never steals focus from your composer).

| Plugin | Placement | Default Look | Key Highlights |
| :--- | :--- | :--- | :--- |
| **[Context & Usage HUD](plugins/context-usage-hud/)** (`context-usage-hud`) | Top title bar (left of `⋮`) | Sleek translucent glass capsule (`Context % · Tokens \| Quota % [5H \| 7D]`) | Exact `input + cache_read + cache_creation` context occupancy, **dual turn vs. session cache hit rate**, live **5-min prompt-cache warm countdown**, **learned `CHECKPOINT` compaction headroom**, switchable `Auto / 256K / 200K` denominator, one-click `/compact`, and recent chat switcher |
| **[Gemini Quota Buddy](plugins/gemini-quota-buddy/)** (`gemini-quota-buddy`) | Top-right snow ledge of chat composer | Standalone animated chibi **Gemini Catgirl** (zero hover text clutter) | **Quota-only** companion (no context clutter). **Left-click** for pure 60 FPS spring interaction (jelly bounce, headpat/double-click 360° love-burst spin, picked-up drag swing); **Right-click** to pop up **both** official model pools (**Gemini** + **Claude / GPT**) with complete `5H` & `7D` progress bars, 0ms instant accessory/particle/size switching & one-click hide |

### Standout Features

- **Real Official `5H / 7D` Dual-Pool Quotas (`agy` CLI)**: Auto-detects official Antigravity CLI (`agy usage --json`) and syncs real remaining percentages & exact reset countdowns for both **Gemini Models** and **Claude and GPT models** pools (with stale-while-revalidate protection + zero-config local `transcript.jsonl` fallback).
- **Lively AI Activity Sync (Auto-On)**: When AI starts thinking/working, a vivid **dual-ring counter-rotating Gemini prism** lights up beside Hajimi with rising cyan-gold sparks, rhythmic bopping, and periodic cute encouragement quotes; once the reply completes, she performs a **360° celebratory spin-hop**, bursts 14 hearts & stars, and announces completion!
- **Beijing Time (`UTC+8 23:00–05:00`) Late-Night Sleepy & Rest Reminder (Auto-On)**: Strictly follows Beijing Time regardless of system timezone — gently nods off with a glowing crescent moon & floating `Zzz`, and pops sweet rotating rest reminder quotes with live Beijing Time whenever you work late at night.
- **4 Anatomically-Aligned Vector Accessories & Ambient Particles**: Switch with **0ms instant response** between **Celestial Halo**, **Starlight Mini Crown**, **Rose-Gold Ear Ribbon**, **Starlight Sunglasses**, or **None**, paired with **Snow**, **Stardust**, **Sakura**, or **Off**.
- **Zero-Dependency 3-Second Source Build**: No `.exe` committed to Git. Built cleanly from auditable C# source using Windows' built-in `.NET Framework 4.x csc.exe` (no .NET SDK needed).

<a id="quick-install"></a>
### Quick Install (From Source · Windows 10/11)

1. *(Optional, Recommended for Official 5H/7D % Quotas)* Install official Antigravity CLI (`agy`):
   ```powershell
   irm https://antigravity.google/cli/install.ps1 | iex
   agy usage --json
   ```
2. Clone and run the one-command zero-dependency installer:
   ```powershell
   git clone https://github.com/whr-1026/antigravity-context-quota-plugins.git
   cd antigravity-context-quota-plugins

   # Build & install BOTH plugins into ~/.gemini/config/plugins/
   powershell -ExecutionPolicy Bypass -File .\install-all.ps1

   # Or install only one:
   powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin hud
   powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin buddy
   ```

### Security & License

- **100% Local & Hardened**: Loopback `127.0.0.1` ephemeral port, per-run 192-bit bearer token passed via child process environment variable (never CLI args), `crypto.timingSafeEqual`, `Host` DNS-rebinding guard, zero telemetry. Details in [SECURITY.md](SECURITY.md).
- **Code License**: [MIT License](LICENSE).
- **Sprite Artwork (`gemini-chibi.png`)**: Adapted (transparent cutout) from `Apprentice-Geo/AI-Fanworks` (ApprenTice; character design reference by ZipZipPipe; indexed by `HABAI182/ai-girls-atlas`) under **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)** (Non-Commercial, ShareAlike). See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

---

<a id="简体中文"></a>
## 简体中文

### 两款完全解耦的 Antigravity 桌面插件

可按需单装或双开，**全程零修改 Antigravity 客户端文件与 ASAR 包**，基于官方 `sidecar.json` + `hooks.json` 与 Windows 原生 WPF 透明悬浮窗（`WS_EX_NOACTIVATE` 绝不抢占聊天输入焦点）。

| 插件 | 界面位置 | 默认形态 | 核心亮点 |
| :--- | :--- | :--- | :--- |
| **[Context & Usage HUD](plugins/context-usage-hud/)**（`context-usage-hud`） | 顶部标题栏 `⋮` 左侧 | 暗夜毛玻璃悬浮胶囊（`上下文% · Token \| 额度% [5H \| 7D]`） | 精确计入 `input + cache_read + cache_creation`、**本轮/累计加权双缓存命中率**、**5 分钟缓存保温倒计时**、**本地 `CHECKPOINT` 自动学习压缩线余量**、`自动 / 256K / 200K` 分母切换、一键复制 `/compact` 与最近对话快切 |
| **[Gemini Quota Buddy](plugins/gemini-quota-buddy/)**（`gemini-quota-buddy`） | 聊天输入框右上角雪边 | **纯单独 Q 版 Gemini 猫娘（哈吉米）**，悬停零白框文字遮挡 | **纯额度伙伴（不显示上下文）**。**左键**纯 60 FPS 弹簧互动（单击 Q 弹、摸头/双击 360° 爱心转圈、拖拽拎起晃悠）；**右键**展开**双官方模型池（Gemini + Claude / GPT）**完整 `5H / 7D` 进度条面板，支持 0ms 秒切饰品/粒子/体型与一键暂时关闭 |

### 特色功能一览

- **接入官方 `agy` CLI 真实双池 `5H / 7D` 配额**：自动同步 **Gemini 池** 与 **Claude / GPT 池** 的真实剩余百分比与精确重置倒计时；未安装 `agy` 时零配置回退本地 `transcript.jsonl` 精确统计。
- **超有存在感的 AI 干活联动（默认自动开启）**：AI 开始思考/生成时，哈吉米身旁浮现**高亮双层反向旋转星棱光环**、持续飘出青金色“思考火花”、身体进入欢快敲字节奏，并每隔 ~12 秒自动说一句可爱鼓励台词；回复完成瞬间立刻触发 **360° 庆祝转圈大跳 + 14 颗爱心星光爆发 + 娇羞腮红 + 报喜台词**！
- **严格北京时间（`UTC+8 23:00–05:00`）深夜困困与护眼提醒（默认自动开启）**：不受系统时区影响，深夜自动切入慢呼吸打瞌睡待机（月牙 + `Zzz`）；该时段使用 Antigravity、触发对话或点击猫娘时，轮播弹出附带实时北京时间的软萌休息提醒。
- **4 款贴合 Q 版五官角度的精美矢量饰品 + 3 套氛围粒子**：面板内 **0ms 零延迟**秒切 **星光光环 / 星辰小皇冠 / 玫瑰蝴蝶结 / 星光小墨镜 / 原版无饰品**，自由搭配 **细雪 / 星尘 / 樱花 / 关** 与 **深色 / 浅色毛玻璃主题**。
- **纯净源码 · 3 秒零依赖本地编译**：仓库不提交任何 `.exe`，一键脚本调用 Windows 系统内置 `.NET Framework 4.x csc.exe` 从可审计源码直接编译安装。

### 一键源码编译安装（Windows 10 / 11）

```powershell
# 1.（可选，强烈推荐）安装官方 agy CLI 以展示真实 5H / 7D 剩余配额%
irm https://antigravity.google/cli/install.ps1 | iex
agy usage --json

# 2. 克隆仓库并一键源码编译安装两款插件到 ~/.gemini/config/plugins/
git clone https://github.com/whr-1026/antigravity-context-quota-plugins.git
cd antigravity-context-quota-plugins
powershell -ExecutionPolicy Bypass -File .\install-all.ps1

# 或按需只安装其中一款：
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin hud
powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin buddy
```

### 安全与许可声明

- **纯本地加固安全架构**：回环 `127.0.0.1` 随机端口、子进程环境变量传递一次性 192-bit 鉴权 Token（绝不出现在命令行参数中）、`timingSafeEqual` 常量比对、`Host` 防 DNS Rebinding 白名单、零遥测零上传。详见 [SECURITY.md](SECURITY.md)。
- **原创代码、脚本与文档**：[MIT License](LICENSE)。
- **猫娘角色立绘（`gemini-chibi.png`）**：基于 `Apprentice-Geo/AI-Fanworks`（ApprenTice；原角色参考 ZipZipPipe；`HABAI182/ai-girls-atlas` 收录）原图透明抠图适配，遵守 **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)**（署名-非商业性使用-相同方式共享），详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
