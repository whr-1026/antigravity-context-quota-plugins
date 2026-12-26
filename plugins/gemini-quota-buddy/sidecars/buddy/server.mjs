/**
 * Gemini Quota Buddy Sidecar Server.
 * - Serves complete 5H/7D official quota pools + local model consumption ledger (NO context display).
 * - Spawns and supervises the native WPF Gemini Catgirl companion (`overlay/gemini-buddy.exe`).
 */
import { spawn } from 'node:child_process';
import { randomBytes, timingSafeEqual } from 'node:crypto';
import { existsSync } from 'node:fs';
import { createServer } from 'node:http';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { AgyQuotaClient } from './agy-quota.mjs';
import { ConfigStore } from './config-store.mjs';
import { UsageLedger } from './usage-ledger.mjs';

const __dirname = dirname(fileURLToPath(import.meta.url));
const HEADLESS = process.argv.includes('--headless');
const TOKEN = randomBytes(24).toString('hex');

const configStore = new ConfigStore();
const agyQuota = new AgyQuotaClient();
const ledger = new UsageLedger();

// Initial async quota fetch right at startup
agyQuota.refreshNow();

function buildSnapshot() {
  const config = configStore.get();
  const usage = ledger.scan(config);
  const quota = agyQuota.getState(config.poolMode, usage.latestModel);

  return {
    timestamp: Date.now(),
    config,
    quota,
    activity: usage.activity,
    usage: {
      '5h': usage['5h'],
      '7d': usage['7d'],
    },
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
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Cache-Control': 'no-store',
    'X-Content-Type-Options': 'nosniff',
    'Content-Security-Policy': "default-src 'none'",
  });
  res.end(JSON.stringify(obj));
}

const server = createServer(async (req, res) => {
  if (!isLoopbackHostHeader(req.headers.host)) {
    return sendJson(res, 403, { error: 'forbidden_host' });
  }

  const url = new URL(req.url || '/', 'http://127.0.0.1');

  if (url.pathname === '/healthz' && req.method === 'GET') {
    return sendJson(res, 200, { ok: true, pid: process.pid });
  }

  const authHeader = Array.isArray(req.headers['x-buddy-token'])
    ? req.headers['x-buddy-token'][0]
    : req.headers['x-buddy-token'];
  if (!isValidToken(authHeader, TOKEN)) {
    return sendJson(res, 401, { error: 'unauthorized' });
  }

  if (url.pathname === '/api/snapshot' && req.method === 'GET') {
    return sendJson(res, 200, buildSnapshot());
  }

  if (url.pathname === '/api/settings' && req.method === 'POST') {
    const body = await readJsonBody(req);
    if (!body) return sendJson(res, 400, { error: 'invalid_json' });
    const updated = configStore.update(body);
    return sendJson(res, 200, { ok: true, config: updated });
  }

  if (url.pathname === '/api/refresh' && req.method === 'POST') {
    agyQuota.refreshNow();
    return sendJson(res, 200, buildSnapshot());
  }

  return sendJson(res, 404, { error: 'not_found' });
});

let overlayChild = null;
let shuttingDown = false;
let restartTimer = null;

function launchOverlay(port) {
  if (HEADLESS || shuttingDown || process.platform !== 'win32') return;
  const exePath = join(__dirname, 'overlay', 'gemini-buddy.exe');
  if (!existsSync(exePath)) {
    console.error(`[gemini-quota-buddy] Overlay binary not found at ${exePath}`);
    return;
  }

  console.log(`[gemini-quota-buddy] Launching Gemini Catgirl Buddy on loopback port ${port}`);
  overlayChild = spawn(
    exePath,
    ['--port', String(port), '--parent-pid', String(process.pid)],
    {
      cwd: join(__dirname, 'overlay'),
      env: { ...process.env, BUDDY_TOKEN: TOKEN },
      stdio: 'ignore',
      windowsHide: false,
    },
  );

  overlayChild.on('exit', (code) => {
    overlayChild = null;
    if (shuttingDown) return;
    if (code === 42) {
      console.log('[gemini-quota-buddy] Overlay exited by user request.');
      return;
    }
    restartTimer = setTimeout(() => launchOverlay(port), 3000);
  });

  overlayChild.on('error', (err) => {
    console.error(`[gemini-quota-buddy] Failed to launch overlay: ${err.message}`);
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

const listenPort = Number(process.env.BUDDY_PORT || 0);
server.listen(listenPort, '127.0.0.1', () => {
  const addr = server.address();
  const port = typeof addr === 'object' && addr ? addr.port : listenPort;
  console.log(`[gemini-quota-buddy] Sidecar listening on http://127.0.0.1:${port} (headless=${HEADLESS})`);
  if (HEADLESS) console.log(`[gemini-quota-buddy] Debug token: ${TOKEN}`);
  launchOverlay(port);
});
