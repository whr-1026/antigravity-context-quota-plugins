# Gemini Quota Buddy（Gemini 猫娘额度伙伴）

[English](#english) · [简体中文](#简体中文)

<p align="center">
  <img src="../../docs/images/hajimi-effects-gallery.png" width="820" alt="Gemini Quota Buddy 6 Live States and Accessories" />
</p>

<p align="center">
  <img src="../../docs/images/buddy-quota-panel.png" width="780" alt="Gemini Quota Buddy Dual-Pool Quota Panel Dark and Light" />
</p>

---

<a id="english"></a>
## English

An adorable animated chibi **Gemini Catgirl** desktop companion plugin for **Antigravity Desktop (Windows)**, perched cleanly on the top-right ledge of your chat composer box. Focused **strictly on complete 5H / 7D model quota progress bars** (no context window clutter).

### Features

- **Minimal Standalone Default**: Only the animated transparent chibi Gemini Catgirl perches on the top-right edge of your chat composer — never blocks input text or steals keyboard focus.
- **Clean Separation of Controls**:
  - **Hover**: Pure visual response (gentle tilt, rosy blush, glowing aura) — **zero tooltip/text clutter**.
  - **Left-Click**: Pure interaction only — jelly squash-and-stretch bounce, headpat rub / double-click 360° love-burst Easter egg, and picked-up velocity swing when dragged.
  - **Right-Click**: Pops up the upward-floating frosted glass panel showing **both** official model pools (**Gemini Pool** & **Claude / GPT Pool**) with complete `5H` + `7D` progress bars, zero-latency accessory/particle/sleep/size toggles, and a one-click **Temporarily Hide** button (restorable anytime from the tray icon).
- **Quota-Reactive Expressions**:
  - `>50%`: Lavender-cyan starry aura & twin orbiting Gemini sparkles.
  - `25–50%`: Warm amber glow + animated glossy anime sweatdrop.
  - `<=25%`: Pulsing coral aura + subtle low-battery badge & gentle shiver warning.
  - **Quota Reset Celebration**: Starlight firework burst when your 5H quota refills.
- **Atmosphere, AI Activity Sync & Beijing Time Sleepy Mode**:
  - Toggleable ambient particles: **Snow** (default), **Stardust**, **Sakura**, or **Off**.
  - **AI Activity Reaction (Auto-On)**: Spinning Gemini prism orb while AI is actively working, plus a happy sparkle hop when a reply completes.
  - **Beijing Time (UTC+8 `23:00–05:00`) Late-Night Sleepy Mode (Auto-On)**: Automatically enters cozy sleepy breathing with floating crescent moon & `Zzz`, and pops adorable Beijing-time rest reminder messages whenever you use Antigravity or interact with her late at night.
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
- **左右键彻底分工 · 悬停零文字遮挡**：
  - **悬停**：仅呈现微歪头、害羞腮红与星光增强，**无任何白框提示文字遮挡**。
  - **左键（纯互动）**：单击 Q 弹果冻蹦跳闪星、头顶左右抚摸/双击触发 360° 开心转圈与爱心爆发彩蛋、按住拖拽呈现“被拎起”惯性晃悠与弹性落地。
  - **右键（查看额度与设置）**：弹出毛玻璃双模型池面板，一屏看全 **Gemini 池**与 **Claude / GPT 池** 的完整 `5H / 7D` 剩余进度条与重置倒计时，支持零延迟秒切饰品/粒子/北京时间深夜困困/AI 联动/体型，以及一键**暂时关闭显示猫娘**（右下角托盘图标可随时恢复）。
- **实时 5H 额度状态联动**：
  - `>50%`：柔紫星光环绕 + 双四芒星轨道微闪。
  - `25–50%`：暖琥珀光晕 + 动态亮面汗滴。
  - `<=25%`：珊瑚红脉冲光晕 + 迷你低电量徽章与轻微发抖提醒。
  - **配额重置庆祝**：检测到 5H 配额重置满血时绽放星光烟花 + 庆祝气泡。
- **氛围粒子 · AI 干活联动 · 北京时间深夜困困模式**：
  - 氛围粒子可一键切换：**细雪（默认）** / **星尘** / **樱花** / **关闭**。
  - **AI 干活状态联动（自动开启）**：检测到模型正在响应时浮现旋转双星棱标，回复完成时开心轻跳闪星。
  - **北京时间（UTC+8）深夜困困与休息提醒（自动开启）**：严格按 **北京时间 `23:00 – 05:00`** 自动切入慢呼吸打瞌睡状态，伴随月牙与飘浮 `Zzz`；在该时段使用 Antigravity、触发对话或与猫娘互动时，自动弹出多条附带实时北京时间的软萌休息提醒。
- **4 款精美矢量饰品随心换**：支持在右键菜单或展开浮层一键切换 **星光光环 / 星辰小皇冠 / 玫瑰蝴蝶结 / 星光墨镜 / 原版无饰品**，以及小/中/大体型与深浅玻璃主题。

### 源码编译与安装

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-and-install.ps1
```

### 立绘许可声明

角色素材 `sidecars/buddy/overlay/assets/gemini-chibi.png` 基于 `Apprentice-Geo/AI-Fanworks`（ApprenTice；原角色设计参考 ZipZipPipe；`HABAI182/ai-girls-atlas` 收录）原图制作透明抠图，遵守 **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans)**（署名-非商业性使用-相同方式共享），详见根目录 [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md)。
