# Security Architecture & Policy / 安全架构与策略

[English](#english) · [简体中文](#简体中文)

---

<a id="english"></a>
## English

### Security Design Principles

Both plugins (`context-usage-hud` and `gemini-quota-buddy`) are designed as **strictly local, non-invasive, zero-telemetry** Antigravity desktop plugins:

1. **Zero Client Binary / ASAR Modification**: Uses only official Antigravity plugin entrypoints (`plugin.json`, `sidecar.json`, `hooks.json`) and a standalone Windows WPF overlay window. Never patches or injects into `Antigravity.exe` or ASAR archives.
2. **Loopback-Only Local API with Hardened Auth**:
   - Sidecar HTTP servers bind strictly to `127.0.0.1` on an OS-assigned ephemeral port (`port = 0`) with **no CORS wildcard headers**.
   - Incoming requests validate the `Host` header against loopback addresses (`127.0.0.1`, `localhost`, `[::1]`) to mitigate DNS rebinding attacks.
   - Each run generates a fresh 192-bit random bearer token (`crypto.randomBytes(24)`), passed to the child overlay process via **process environment variable** (`HUD_TOKEN` / `BUDDY_TOKEN`) — **never via command-line arguments** and immediately cleared from the overlay process environment after reading.
   - Authentication accepts **HTTP request headers only** (`x-hud-token` / `x-buddy-token`), never URL query parameters, and validates tokens using `crypto.timingSafeEqual`.
   - JSON POST bodies are capped at 64 KB with immediate stream destruction on overflow.
3. **Read-Only Local Data & Credential Isolation**:
   - Reads only local Antigravity transcripts (`~/.gemini/antigravity/brain/*/transcript.jsonl`) in read-only mode to aggregate token telemetry.
   - Official quota data is queried exclusively via the official `agy usage --json` CLI using `child_process.execFile` (no shell interpolation, strict path & ID validation).
   - Never reads, persists, or transmits OAuth credentials, API keys, cookies, or CSRF tokens to disk or any external network endpoint.
   - When reading conversation titles via `ANTIGRAVITY_LS_ADDRESS`, the host is verified to be a loopback address before attaching `x-antigravity-csrf-token`.
4. **Source-Only Distribution**:
   - No prebuilt `.exe` binaries are committed to Git. Users compile directly from auditable C# source using Windows' built-in `.NET Framework 4.x csc.exe` via `install-all.ps1`.

### Reporting a Vulnerability

If you discover a security vulnerability, please open a private security advisory on GitHub or contact the maintainer rather than posting exploit details publicly.

---

<a id="简体中文"></a>
## 简体中文

### 安全设计原则

本仓库两款插件（`context-usage-hud` 与 `gemini-quota-buddy`）严格遵循**纯本地、零侵入、零遥测**原则：

1. **绝不修改客户端文件或 ASAR**：仅通过 Antigravity 官方插件机制（`plugin.json`、`sidecar.json`、`hooks.json`）配合独立 Windows WPF 透明悬浮窗实现，不注入进程、不篡改 `Antigravity.exe` 或任何内置包。
2. **回环隔离与强化的本地鉴权**：
   - 本地 Sidecar HTTP 服务仅监听 `127.0.0.1` 随机临时端口，不开启通配 CORS。
   - 严格校验 `Host` 请求头白名单（仅允许 `127.0.0.1` / `localhost` / `[::1]`），防御 DNS Rebinding。
   - 每次启动生成 192-bit 随机一次性 Token（`crypto.randomBytes(24)`），通过**子进程环境变量**（`HUD_TOKEN` / `BUDDY_TOKEN`）传递给悬浮窗并在读取后立即清除，**不暴露在进程命令行参数中**。
   - 仅接受请求头鉴权（`x-hud-token` / `x-buddy-token`），禁用 URL Query 传参，并使用 `crypto.timingSafeEqual` 常量时间比对；POST 请求体超过 64 KB 立即断开连接。
3. **只读本地日志与零凭据落盘**：
   - 仅以只读方式增量扫描本地 `transcript.jsonl` 统计 Token 用量。
   - 官方剩余额度仅通过 `execFile` 调用官方 `agy usage --json` 获取（无 Shell 拼接，严格校验可执行路径与对话 ID 格式）。
   - 不读取、不落盘、不上传任何 OAuth 凭据、API Key、Cookie 或对话隐私内容；访问本地 `ANTIGRAVITY_LS_ADDRESS` 前强制校验其为回环地址。
4. **纯源码分发**：
   - 源码仓库不提交任何预编译 `.exe` 二进制文件；运行 `install-all.ps1` 即可调用 Windows 系统自带的 `.NET Framework 4.x csc.exe` 从可审计源码 3 秒本地编译安装。

### 漏洞反馈

如发现任何安全隐患，请通过 GitHub Security Advisory 私密提交，避免在公开 Issue 中直接披露利用细节。
