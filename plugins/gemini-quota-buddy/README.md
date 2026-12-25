# Gemini Quota Buddy（Gemini 猫娘额度伙伴）

[English](#english) · [简体中文](#简体中文)

---

<a id="english"></a>
## English

An adorable chibi **Gemini Catgirl** desktop companion plugin for **Antigravity Desktop (Windows)**, perched cleanly on the top-right ledge of your chat composer box. Focused **strictly on complete 5H / 7D model quota progress bars** (no context window clutter).

### Features

- **Minimal Standalone Default**: By default, only the animated transparent chibi Gemini Catgirl perches cleanly on the top-right edge of your chat input box — with gentle breathing motion, twinkling 4-point sparkles, and a subtle quota-aware aura glow that never blocks input text or steals keyboard focus.
- **Click to Reveal Dual Official Model Pools**: Left-click the catgirl to pop up an upward-floating frosted glass quota panel showing **both** official model pools side-by-side:
  - **Gemini Pool** (`5H` + `7D` remaining progress bars & exact reset countdowns)
  - **Claude / GPT Pool** (`5H` + `7D` remaining progress bars & exact reset countdowns)
  - Plus a switchable `5H / 7D` local per-model token consumption breakdown underneath.
- **2D Drag & Customization**: Drag the catgirl anywhere around your composer (position persists automatically), right-click or use the system tray to reset position, pick `S / M / L` size, or toggle dark/light glass themes. Automatically follows Antigravity and hides when switching to other windows.

### Build & Install (From Source)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

### Artwork Notice

The character sprite `sidecars/buddy/overlay/assets/gemini-chibi.png` is adapted (transparent background cutout) from `Apprentice-Geo/AI-Fanworks` (ApprenTice; character design reference by ZipZipPipe; cataloged by `HABAI182/ai-girls-atlas`) and is distributed under **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)** (Non-Commercial, ShareAlike). See root [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md).

---

<a id="简体中文"></a>
## 简体中文

一款专为 **Antigravity 桌面端（Windows）** 打造的软萌大头 Q 版 **Gemini 猫娘** 智能额度伙伴插件，小巧趴在聊天输入框右上角边缘，**只专注展示完整 5H / 7D 模型额度进度条与重置倒计时，不显示上下文**。

### 核心特性

- **默认纯单独模型（零干扰）**：平时只在输入框右上角边缘保留透明高清的 Q 版 Gemini 猫娘本体（附柔和呼吸微浮、双闪烁四芒星与随剩余额度自动变色的星光光环），完全不遮挡输入文字、不抢占焦点。
- **点击交互展开双模型池完整额度**：左键点击猫娘，上方滑出毛玻璃配额面板，一屏看全两个官方模型池的完整进度条与重置倒计时：
  - **Gemini 池**：完整 `5H` 与 `7D` 剩余额度进度条 + 精确重置倒计时
  - **Claude / GPT 池**：完整 `5H` 与 `7D` 剩余额度进度条 + 精确重置倒计时
  - 下方附可切换 `5H / 7D` 的本地各模型消耗明细排行。
- **自由拖拽与个性化**：按住猫娘可 2D 自由微调落位并持久记忆；右键或托盘支持一键复位、切换「小 / 中 / 大」体型与深浅色毛玻璃主题；随 Antigravity 自动启停，切到其他窗口自动隐藏。

### 源码编译与安装

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

### 立绘许可声明

角色素材 `sidecars/buddy/overlay/assets/gemini-chibi.png` 基于 `Apprentice-Geo/AI-Fanworks`（ApprenTice；原角色设计参考 ZipZipPipe；`HABAI182/ai-girls-atlas` 收录）原图制作透明抠图，遵守 **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)**（署名-非商业性使用-相同方式共享），详见根目录 [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md)。
