/**
 * Context & Usage HUD Sidecar Server.
 * - Serves local loopback JSON API for live conversation context & 5h/7d model usage.
 * - Spawns and supervises the native Windows WPF glass overlay (`overlay/hud-overlay.exe`).
 * - Ensures clean process termination on exit (no orphan overlay windows).
 */
import { spawn } from 'node:child_process';
import { randomBytes, timingSafeEqual } from 'node:crypto';
import { existsSync } from 'node:fs';
import { createServer } from 'node:http';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { AgyQuotaClient } from './agy-quota.mjs';
import { ConfigStore } from './config-store.mjs';
import { TelemetryEngine } from './telemetry.mjs';
import { ConversationResolver } from './titles.mjs';

const __dirname = dirname(fileURLToPath(import.meta.url));
const HEADLESS = process.argv.includes('--headless');
const TOKEN = randomBytes(24).toString('hex');

const configStore = new ConfigStore();
const telemetry = new TelemetryEngine();
const resolver = new ConversationResolver();
const agyQuota = new AgyQuotaClient();

// Kick off initial background probes
agyQuota.maybeRefresh(true);
resolver.maybeRefreshLsTitles();

function buildSnapshot(windowTitle) {
  const config = configStore.get();
  const records = telemetry.scanAll();
  const enriched = resolver.enrich(records);
  const { active, matchSource } = resolver.resolveActive(enriched, windowTitle, config, configStore);

  const activeSummary = telemetry.summarizeConversation(active ? active.rec : null, config, telemetry.learnCompactionBaselines(records));
  const windows = telemetry.aggregateWindows(records, config);
  const official = agyQuota.getStateForModel(activeSummary.modelRaw);

  const recentConversations = enriched
    .filter((e) => !e.isSubagent && (e.rec.requestCount > 0 || e.rec.hasUserInput))
    .slice(0, 10)
    .map((e) => {
      const s = telemetry.summarizeConversation(e.rec, config);
      return {
        id: e.id,
        title: e.title,
        workspaceName: e.workspaceName,
        modelShort: s.modelShort || s.modelLabel,
        contextPercent: s.contextPercent,
        contextPercentText: s.contextPercentText,
        contextFormatted: s.contextFormatted,
        limitFormatted: s.limitFormatted,
        isActive: Boolean(active && active.id === e.id),
      };
    });

  return {
    timestamp: Date.now(),
    config: configStore.get(),
    activeConversation: {
      ...activeSummary,
      modelLabel: active ? activeSummary.modelLabel : (matchSource === 'new_chat' ? '等待发送消息' : activeSummary.modelLabel),
      title: active ? active.title : (matchSource === 'new_chat' ? '新对话' : '等待活跃对话'),
      workspaceName: active ? active.workspaceName : '',
      matchSource,
      isPinned: Boolean(configStore.get().pinnedConversationId),
    },
    usage: windows,
    officialQuota: official,
    recentConversations,
  };
}

function isLoopbackHostHeader(hostHeader) {
  const h = String(hostHeader || '').trim().toLowerCase();
  return /^(127\.0\.0\.1|localhost|\[::1\])(:\d{1,5})?$/.test(h);
}

function isValidToken(provided, expected) {
  if (typeof provided !== 'string' || !provided || !expected) return false;
  const a = Buffer.from(provided, 'utf-8');
  const b = Buffer.from(expected, 'utf-8');
  if (a.length !== b.length) return false;
  return timingSafeEqual(a, b);
}

function readJsonBody(req) {
  return new Promise((resolve) => {
    let body = '';
    let byteLen = 0;
    let done = false;
    const finish = (val) => {
      if (done) return;
      done = true;
      resolve(val);
    };
    req.setEncoding('utf-8');
    req.on('data', (chunk) => {
      if (done) return;
      byteLen += Buffer.byteLength(chunk, 'utf-8');
      if (byteLen > 64 * 1024) {
        req.destroy();
        return finish(null);
      }
      body += chunk;
    });
    req.on('end', () => {
      try {
        finish(body ? JSON.parse(body) : {});
      } catch {
        finish(null);
      }
    });
    req.on('error', () => finish(null));
  });
}

function sendJson(res, status, obj) {
  const payload = JSON.stringify(obj);
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Cache-Control': 'no-store',
    'X-Content-Type-Options': 'nosniff',
    'Content-Security-Policy': "default-src 'none'",
  });
  res.end(payload);
}

const server = createServer(async (req, res) => {
  if (!isLoopbackHostHeader(req.headers.host)) {
    return sendJson(res, 403, { error: 'forbidden_host' });
  }

  const url = new URL(req.url || '/', 'http://127.0.0.1');

  // Health probe without token only returns minimal ok status
  if (url.pathname === '/healthz' && req.method === 'GET') {
    return sendJson(res, 200, { ok: true, pid: process.pid });
  }

  // All data/mutation routes require the per-run token via request header only
  const authHeader = Array.isArray(req.headers['x-hud-token'])
    ? req.headers['x-hud-token'][0]
    : req.headers['x-hud-token'];
  if (!isValidToken(authHeader, TOKEN)) {
    return sendJson(res, 401, { error: 'unauthorized' });
  }

  if (url.pathname === '/api/snapshot' && req.method === 'GET') {
    const windowTitle = url.searchParams.get('windowTitle') || '';
    return sendJson(res, 200, buildSnapshot(windowTitle));
  }

  if (url.pathname === '/api/settings' && req.method === 'POST') {
    const body = await readJsonBody(req);
    if (!body) return sendJson(res, 400, { error: 'invalid_json' });
    const updated = configStore.update(body);
    return sendJson(res, 200, { ok: true, config: updated });
  }

  if (url.pathname === '/api/refresh' && req.method === 'POST') {
    agyQuota.refreshNow();
    const windowTitle = url.searchParams.get('windowTitle') || '';
    return sendJson(res, 200, buildSnapshot(windowTitle));
  }

  return sendJson(res, 404, { error: 'not_found' });
});

let overlayChild = null;
let shuttingDown = false;
let restartTimer = null;

function launchOverlay(port) {
  if (HEADLESS || shuttingDown) return;
  if (process.platform !== 'win32') {
    console.log('[context-usage-hud] Non-Windows platform detected; overlay disabled.');
    return;
  }

  const exePath = join(__dirname, 'overlay', 'hud-overlay.exe');
  if (!existsSync(exePath)) {
    console.error(`[context-usage-hud] Overlay binary not found at ${exePath}`);
    return;
  }

  console.log(`[context-usage-hud] Launching overlay on loopback port ${port}`);
  overlayChild = spawn(
    exePath,
    ['--port', String(port), '--parent-pid', String(process.pid)],
    {
      cwd: join(__dirname, 'overlay'),
      env: { ...process.env, HUD_TOKEN: TOKEN },
      stdio: 'ignore',
      windowsHide: false,
    },
  );

  overlayChild.on('exit', (code) => {
    overlayChild = null;
    if (shuttingDown) return;
    // Exit code 42 means user explicitly clicked "退出悬浮窗" in the tray menu
    if (code === 42) {
      console.log('[context-usage-hud] Overlay exited by user request.');
      return;
    }
    console.log(`[context-usage-hud] Overlay exited (code=${code}); restarting in 3s...`);
    restartTimer = setTimeout(() => launchOverlay(port), 3000);
  });

  overlayChild.on('error', (err) => {
    console.error(`[context-usage-hud] Failed to launch overlay: ${err.message}`);
    overlayChild = null;
  });
}

function shutdown() {
  if (shuttingDown) return;
  shuttingDown = true;
  if (restartTimer) clearTimeout(restartTimer);
  if (overlayChild && !overlayChild.killed) {
    try { overlayChild.kill(); } catch {}
  }
  try { server.close(); } catch {}
  process.exit(0);
}

process.on('SIGTERM', shutdown);
process.on('SIGINT', shutdown);
process.on('exit', () => {
  if (overlayChild && !overlayChild.killed) {
    try { overlayChild.kill(); } catch {}
  }
});

// Listen on loopback with ephemeral port (or fixed override for local debugging)
const listenPort = Number(process.env.HUD_PORT || 0);
server.listen(listenPort, '127.0.0.1', () => {
  const addr = server.address();
  const port = typeof addr === 'object' && addr ? addr.port : listenPort;
  console.log(`[context-usage-hud] Sidecar listening on http://127.0.0.1:${port} (headless=${HEADLESS})`);
  if (HEADLESS) {
    console.log(`[context-usage-hud] Debug token: ${TOKEN}`);
  }
  launchOverlay(port);
});
