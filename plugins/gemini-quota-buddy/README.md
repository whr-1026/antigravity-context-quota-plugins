# Gemini Quota Buddy（Gemini 猫娘额度伙伴）

[English](#english) · [简体中文](#简体中文)

---

<a id="english"></a>
## English

An adorable animated chibi **Gemini Catgirl** desktop companion plugin for **Antigravity Desktop (Windows)**, perched cleanly on the top-right ledge of your chat composer box. Focused **strictly on complete 5H / 7D model quota progress bars** (no context window clutter).

### Features

- **Minimal Standalone Default**: Only the animated transparent chibi Gemini Catgirl perches on the top-right edge of your chat composer — never blocks input text or steals keyboard focus.
- **Click to Reveal Dual Official Model Pools**: Left-click the catgirl to pop up an upward-floating frosted glass quota panel showing **both** official model pools side-by-side (**Gemini Pool** & **Claude / GPT Pool**) with full `5H` + `7D` remaining progress bars, exact reset countdowns, and a switchable `5H / 7D` per-model local token breakdown.
- **Rich 60 FPS Interactive Physics**:
  - Jelly squash-and-stretch bounce on click, hover lean-in with rosy cheek blush, and picked-up velocity swing + bouncy landing when dragged.
  - **Headpat / Double-Click Easter Egg**: Rub the cursor gently across her head (or double-click / right-click "Pat Head") for a joyful 360° spin-hop, pastel heart & star burst, and rotating cute quotes.
- **Quota-Reactive Expressions**:
  - `>50%`: Lavender-cyan starry aura & twin orbiting Gemini sparkles.
  - `25–50%`: Warm amber glow + animated glossy anime sweatdrop.
  - `<=25%`: Pulsing coral aura + subtle low-battery badge & gentle shiver warning.
  - **Quota Reset Celebration**: Starlight firework burst when your 5H quota refills.
- **Atmosphere, AI Activity Sync & Beijing Time Sleepy Mode**:
  - Toggleable ambient particles: **Snow** (default), **Stardust**, **Sakura**, or **Off**.
  - **AI Activity Reaction**: Spinning Gemini prism orb while AI is actively working, plus a happy sparkle hop when a reply completes.
  - **Beijing Time (UTC+8) Late-Night Sleepy Mode**: Automatically enters cozy sleepy breathing with floating crescent moon & `Zzz` between `23:30–06:00` Beijing Time (clicking wakes her gently; also supports manual preview/off).
- **Exquisite Vector Accessories**: Switch anytime via right-click menu or popover chips between **Celestial Halo**, **Starlight Mini Crown**, **Rose-Gold Ear Ribbon**, **Starlight Sunglasses**, or **None**, plus `S / M / L` size and dark/light glass themes.

### Build & Install (From Source)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

### Artwork Notice

The character sprite `sidecars/buddy/overlay/assets/gemini-chibi.png` is adapted (transparent background cutout) from `Apprentice-Geo/AI-Fanworks` (ApprenTice; character design reference by ZipZipPipe; cataloged by `HABAI182/ai-girls-atlas`) and is distributed under **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/)** (Non-Commercial, ShareAlike). See root [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md).

---

<a id="简体中文"></a>
## 简体中文

一款专为 **Antigravity 桌面端（Windows）** 打造的软萌大头 Q 版 **Gemini 猫娘（哈吉米）** 智能额度伙伴插件，小巧趴在聊天输入框右上角边缘，**只专注展示完整 5H / 7D 模型额度进度条与重置倒计时，不显示上下文**。

### 核心特性

- **默认纯单独模型（零干扰）**：平时只在输入框右上角边缘保留透明高清 Q 版 Gemini 猫娘本体，完全不遮挡输入文字、不抢占焦点。
- **点击交互展开双模型池完整额度**：左键点击猫娘向上滑出毛玻璃配额面板，一屏看全 **Gemini 池**与 **Claude / GPT 池** 的完整 `5H` / `7D` 剩余进度条与重置倒计时，下方附可切换 `5H / 7D` 的本地各模型消耗明细。
- **60 FPS 弹簧物理交互**：
  - 点击 Q 弹果冻压扁回弹、鼠标悬停歪头与害羞腮红、按住拖拽时“被拎起”惯性晃悠 + 松手弹性落地。
  - **摸头 / 双击彩蛋**：用鼠标在头顶轻轻左右抚摸（或双击 / 右键「摸摸头」），触发开心 360° 转圈蹦跳、粉色爱心星光爆发与随机萌系台词气泡。
- **实时 5H 额度状态联动**：
  - `>50%`：柔紫星光环绕 + 双四芒星轨道微闪。
  - `25–50%`：暖琥珀光晕 + 动态亮面汗滴。
  - `<=25%`：珊瑚红脉冲光晕 + 迷你低电量徽章与轻微发抖提醒。
  - **配额重置庆祝**：检测到 5H 配额重置满血时绽放星光烟花 + 庆祝气泡。
- **氛围粒子 · AI 干活联动 · 北京时间深夜困困模式**：
  - 氛围粒子可一键切换：**细雪（默认）** / **星尘** / **樱花** / **关闭**。
  - **AI 干活状态联动**：检测到模型正在响应时浮现旋转双星棱标，回复完成时开心轻跳闪星。
  - **北京时间（UTC+8）深夜困困模式**：严格按 **北京时间 `23:30 – 06:00`** 自动切入慢呼吸打瞌睡状态，伴随月牙与飘浮 `Zzz`（点击可温柔叫醒；也支持右键/面板随时预览或关闭）。
- **4 款精美矢量饰品随心换**：支持在右键菜单或展开浮层一键切换 **星光光环 / 星辰小皇冠 / 玫瑰蝴蝶结 / 星光墨镜 / 原版无饰品**，以及小/中/大体型与深浅玻璃主题。

### 源码编译与安装

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

### 立绘许可声明

角色素材 `sidecars/buddy/overlay/assets/gemini-chibi.png` 基于 `Apprentice-Geo/AI-Fanworks`（ApprenTice；原角色设计参考 ZipZipPipe；`HABAI182/ai-girls-atlas` 收录）原图制作透明抠图，遵守 **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)**（署名-非商业性使用-相同方式共享），详见根目录 [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md)。
