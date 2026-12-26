# Context & Usage HUD (Antigravity Plugin)

[English](#english) · [简体中文](#简体中文)

<p align="center">
  <img src="../../docs/images/hud-context-popover.png" width="800" alt="Context & Usage HUD Dark and Light Preview" />
</p>

---

<a id="english"></a>
## English

A sleek frosted-glass floating top-bar HUD plugin for **Antigravity Desktop (Windows)** showing live conversation context-window occupancy and clickable `5H / 7D` model quota telemetry — without occupying chat sidebar width or modifying any Antigravity client binaries.

### Features

- **Translucent Top-Bar Capsule**: Anchors cleanly to the left of Antigravity's top-right `⋮` button, supports horizontal drag repositioning with persistent memory, and auto-hides when Antigravity is minimized or unfocused.
- **Dual Glowing Progress Rings**:
  - **Left Context Ring**: Incrementally reads local `transcript.jsonl` (`input_tokens + cache_read_tokens + cache_creation_tokens`), formats unified 1-decimal percentages, and shifts color smoothly (`<60%` rose/violet, `60–80%` amber, `>80%` coral warning).
  - **Right Quota Ring + `[5H | 7D]`**: Click to switch between `5H` and `7D` windows instantly without stealing keyboard focus.
- **Dual-Mode Quota Integration**:
  - **Official `agy` CLI (Auto-Detected)**: Calls `agy usage --json` (60s cache + stale-while-revalidate) to display real remaining percentages & exact reset countdowns for both **Gemini** and **Claude / GPT** pools, automatically highlighting the pool matching your active chat model.
  - **Local Fallback**: Works out-of-the-box with zero config using local `5H / 7D` token aggregation and customizable reference budgets.
- **Rich Dropdown Popover**:
  - Dual cache hit rates (**Latest Turn** vs. **Session Cumulative Weighted**) + live **5-minute prompt-cache warm countdown**.
  - Learned **compaction ceiling headroom** from your local `CHECKPOINT` history + one-click `/compact` copy.
  - Switchable context denominator (**`Auto / 256K / 200K`**), dark/light frosted themes, per-model usage bars, and recent-conversation quick switcher.

### Build & Install (From Source)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

---

<a id="简体中文"></a>
## 简体中文

一款面向 **Antigravity 桌面端（Windows）** 的极简毛玻璃顶栏悬浮胶囊插件，实时显示当前对话上下文占用量与可一键切换的 `5H / 7D` 模型额度，不占用聊天宽度，不修改 Antigravity 客户端任何文件。

### 核心特性

- **顶栏透明悬浮胶囊**：自动贴合在 Antigravity 顶栏右侧 `⋮` 按钮左侧，支持按住左右拖拽微调位置并持久记忆；最小化或切到其他窗口时自动隐藏，且不抢占输入框焦点。
- **双发光矢量进度环**：
  - **左侧上下文环**：增量解析本地 `transcript.jsonl` 精确 `input_tokens + cache_read_tokens + cache_creation_tokens`，顶栏与浮层统一 1 位小数精度，按当前模型自动匹配窗口上限（超 `60%` 琥珀预警、超 `80%` 珊瑚红告警）。
  - **右侧配额环 + `[5H | 7D]`**：单击即切 `5H` 与 `7D` 窗口。
- **官方配额 + 本地双模融合**：
  - 安装官方 Antigravity CLI（`agy`）并登录后，后台自动同步 `agy usage --json`（60 秒缓存 + 抖动容错），实时展示 **Gemini 池**与 **Claude / GPT 池**的官方剩余百分比与重置倒计时，并自动匹配当前对话所用模型池。
  - 未安装 `agy` 时零配置开箱即用，精准汇总本地 `5H / 7D` Token 消耗与自定义参考预算。
- **毛玻璃下拉详情浮层**：
  - 同时展示 **本轮缓存命中率** 与 **累计加权缓存命中率**，附实时 **5 分钟缓存保温倒计时**。
  - 自动从本地历史 `CHECKPOINT` 学习同模型参考压缩线并提示余量，支持一键复制 `/compact`、切换分母（**`自动 / 256K / 200K`**）、深浅色玻璃主题、各模型消耗排行与最近对话快切。

### 源码编译与安装

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```
