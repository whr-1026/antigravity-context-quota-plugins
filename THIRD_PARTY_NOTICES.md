# Third-Party Notices & Attributions / 第三方素材署名与致谢

[English](#english) · [简体中文](#简体中文)

---

<a id="english"></a>
## English

### 1. Character Sprite Artwork (`CC BY-NC-SA 4.0`)

- **File**: `plugins/gemini-quota-buddy/sidecars/buddy/overlay/assets/gemini-chibi.png`
- **Attribution**:
  - Derivative AI-assisted chibi illustration: **ApprenTice** (`Apprentice-Geo/AI-Fanworks`)
  - Original character design reference: **ZipZipPipe**
  - Catalog & provenance index: **HABAI182** (`HABAI182/ai-girls-atlas`)
- **Upstream Source**:
  - Original file: [`Apprentice-Geo/AI-Fanworks` — `ApprenTice/AI-Girls-and-Chibis/Gemini-Chibi.png`](https://github.com/Apprentice-Geo/AI-Fanworks/blob/ee1f5176710f3bcfd60ee5cb0af00f77ed96748e/ApprenTice/AI-Girls-and-Chibis/Gemini-Chibi.png) (commit `ee1f5176710f3bcfd60ee5cb0af00f77ed96748e`)
  - Upstream license statement: [`ApprenTice/AI-Girls-and-Chibis/README.md`](https://github.com/Apprentice-Geo/AI-Fanworks/blob/ee1f5176710f3bcfd60ee5cb0af00f77ed96748e/ApprenTice/AI-Girls-and-Chibis/README.md)
  - Provenance catalog: [`HABAI182/ai-girls-atlas` — `THIRD_PARTY_NOTICES.md`](https://github.com/HABAI182/ai-girls-atlas/blob/main/THIRD_PARTY_NOTICES.md)
- **License**: **Creative Commons Attribution-NonCommercial-ShareAlike 4.0 International (`CC-BY-NC-SA-4.0`)**
  - License text: https://creativecommons.org/licenses/by-nc-sa/4.0/
  - **Non-Commercial**: You may not use this artwork for commercial purposes.
  - **ShareAlike**: Derivatives of this image must remain under `CC-BY-NC-SA-4.0`.
  - This file is **excluded** from the repository's MIT License.
- **Modifications Made**: Transparent background removal, edge defringing, ground-shadow cleanup, and downsampling for crisp high-DPI desktop overlay rendering.

### 2. Metrics Specification Acknowledgement

- **`plugins/context-usage-hud`**: Context-window metric conventions (including `cache_creation_tokens`, 1-decimal unified percentage formatting, dual turn vs. session weighted cache hit rate, 5-minute prompt-cache warm countdown, learned historical `CHECKPOINT` compaction baseline, and switchable `Auto / 256K / 200K` denominator) were designed in alignment with the public metrics specification of [`elviscjn-cjn/antigravity-context-viewer`](https://github.com/elviscjn-cjn/antigravity-context-viewer). All source code in this repository is written cleanly from scratch.

---

<a id="简体中文"></a>
## 简体中文

### 1. 猫娘角色立绘素材（`CC BY-NC-SA 4.0`）

- **文件位置**：`plugins/gemini-quota-buddy/sidecars/buddy/overlay/assets/gemini-chibi.png`
- **完整署名**：
  - AI 辅助 Q 版派生图作者：**ApprenTice**（`Apprentice-Geo/AI-Fanworks`）
  - 原角色设计参考：**ZipZipPipe**
  - 来源与逐文件许可整理：**HABAI182**（`HABAI182/ai-girls-atlas`）
- **上游来源**：
  - 原图文件：[`Apprentice-Geo/AI-Fanworks` — `ApprenTice/AI-Girls-and-Chibis/Gemini-Chibi.png`](https://github.com/Apprentice-Geo/AI-Fanworks/blob/ee1f5176710f3bcfd60ee5cb0af00f77ed96748e/ApprenTice/AI-Girls-and-Chibis/Gemini-Chibi.png)（提交 `ee1f5176710f3bcfd60ee5cb0af00f77ed96748e`）
  - 上游许可声明：[`ApprenTice/AI-Girls-and-Chibis/README.md`](https://github.com/Apprentice-Geo/AI-Fanworks/blob/ee1f5176710f3bcfd60ee5cb0af00f77ed96748e/ApprenTice/AI-Girls-and-Chibis/README.md)
  - 逐文件许可目录：[`HABAI182/ai-girls-atlas` — `THIRD_PARTY_NOTICES.md`](https://github.com/HABAI182/ai-girls-atlas/blob/main/THIRD_PARTY_NOTICES.md)
- **许可协议**：**知识共享 署名-非商业性使用-相同方式共享 4.0 国际（`CC-BY-NC-SA-4.0`）**
  - 协议全文：https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans
  - **非商业性使用**：不得将该图像用于商业用途。
  - **相同方式共享**：基于该图像的再创作或修改必须继续以 `CC-BY-NC-SA-4.0` 共享。
  - 本仓库根目录的 MIT 许可**不覆盖**该图像文件。
- **本仓库所做处理**：在原图基础上进行了透明背景抠图、边缘去紫边净化、脚底投影清理与高 DPI 缩放适配，以适配深浅色玻璃桌面悬浮窗。

### 2. 上下文指标口径致谢

- **`plugins/context-usage-hud`**：上下文统计口径（含 `cache_creation_tokens` 完整口径、统一 1 位小数百分比、本轮/累计加权双缓存命中率、5 分钟缓存保温倒计时、基于本地历史 `CHECKPOINT` 学习参考压缩线及 `自动 / 256K / 200K` 分母切换）参考对齐了 [`elviscjn-cjn/antigravity-context-viewer`](https://github.com/elviscjn-cjn/antigravity-context-viewer) 的公开指标规范；本仓库全部代码均为从零独立编写。
