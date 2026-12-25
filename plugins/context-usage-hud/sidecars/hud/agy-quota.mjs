/**
 * Official Antigravity CLI (`agy usage --json`) adapter.
 * Parses the exact `agy usage --json` schema (`command.data.groups[]`),
 * providing per-pool (Gemini Models vs Claude/GPT) 5H and 7D remaining
 * percentages and reset countdowns, with automatic pool selection for the
 * active conversation's model and graceful fallback to local stats if absent.
 */
import { execFile } from 'node:child_process';
import { existsSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';

const CACHE_TTL_MS = 60 * 1000;
const NOT_FOUND_RECHECK_MS = 5 * 60 * 1000;
const SHELL_META_RE = /[\r\n\0&|;<>^%!"`]/;

function isSafePath(p) {
  return typeof p === 'string' && p.length > 0 && !SHELL_META_RE.test(p);
}

function findAgyBinary() {
  const envBin = isSafePath(process.env.AGY_BIN) ? process.env.AGY_BIN : '';
  const candidates = [
    envBin,
    join(homedir(), 'AppData', 'Local', 'agy', 'bin', 'agy.exe'),
    join(homedir(), '.local', 'bin', 'agy.exe'),
    join(homedir(), '.gemini', 'antigravity', 'bin', 'agy.exe'),
    join(homedir(), 'AppData', 'Local', 'Programs', 'antigravity-cli', 'agy.exe'),
    join(homedir(), 'AppData', 'Roaming', 'npm', 'agy.cmd'),
  ].filter(Boolean);

  for (const c of candidates) {
    try {
      if (isSafePath(c) && existsSync(c)) return c;
    } catch {}
  }
  return 'agy';
}

function clampPct(v) {
  const n = Number(v);
  if (!Number.isFinite(n)) return null;
  if (n >= 0 && n <= 1) return Math.round(n * 1000) / 10;
  return Math.max(0, Math.min(100, Math.round(n * 10) / 10));
}

function formatResetCountdown(resetVal) {
  if (!resetVal) return '';
  if (typeof resetVal === 'string') {
    const ms = Date.parse(resetVal);
    if (Number.isFinite(ms)) {
      const diff = ms - Date.now();
      if (diff <= 0) return '即将重置';
      const mins = Math.ceil(diff / 60000);
      if (mins < 60) return `${mins}m 后重置`;
      const hrs = Math.floor(mins / 60);
      const remM = mins % 60;
      if (hrs < 24) return remM > 0 ? `${hrs}h${remM}m 后重置` : `${hrs}h 后重置`;
      const days = Math.floor(hrs / 24);
      const remH = hrs % 24;
      return remH > 0 ? `${days}d${remH}h 后重置` : `${days}d 后重置`;
    }
    return resetVal;
  }
  return '';
}

function extractBucket(obj) {
  if (!obj || typeof obj !== 'object') return null;
  const remaining = clampPct(
    obj.remaining_fraction ??
      obj.remainingFraction ??
      obj.remaining_percent ??
      obj.remainingPercent ??
      obj.remaining,
  );
  const used = clampPct(
    obj.used_fraction ?? obj.usedFraction ?? obj.used_percent ?? obj.usedPercent ?? obj.used,
  );
  const resetIso = obj.reset_time ?? obj.resetTime ?? obj.reset_at ?? obj.resetAt ?? '';
  const resetText = formatResetCountdown(resetIso || obj.resets_in || obj.resetsIn);
  if (remaining === null && used === null) return null;
  const rem = remaining !== null ? remaining : Math.max(0, Math.round((100 - used) * 10) / 10);
  const use = used !== null ? used : Math.max(0, Math.round((100 - rem) * 10) / 10);
  return {
    remainingPercent: rem,
    usedPercent: use,
    resetTime: typeof resetIso === 'string' ? resetIso : '',
    resetText,
  };
}

function shortGroupLabel(name) {
  const low = String(name || '').toLowerCase();
  if (low.includes('gemini')) return 'Gemini 池';
  if (low.includes('claude') || low.includes('gpt') || low.includes('3p')) return 'Claude / GPT 池';
  return String(name || '模型池').trim();
}

function parseAgyUsageJson(rawText) {
  const data = JSON.parse(rawText);
  const cmdData = data?.command?.data || data?.usage || data?.quota || data || {};
  const rawGroups = Array.isArray(cmdData.groups) ? cmdData.groups : [];

  const groups = [];
  for (const g of rawGroups) {
    if (!g || typeof g !== 'object') continue;
    const gName = String(g.name || '').trim();
    const low = gName.toLowerCase();
    const isThirdParty = low.includes('claude') || low.includes('gpt') || low.includes('3p') || low.includes('partner');
    const buckets = Array.isArray(g.buckets) ? g.buckets : [];

    let w5 = null;
    let w7 = null;
    for (const b of buckets) {
      if (!b || typeof b !== 'object') continue;
      const tag = String(b.window || b.id || b.name || '').toLowerCase();
      const parsed = extractBucket(b);
      if (!parsed) continue;
      if (!w5 && (tag === '5h' || tag.includes('5h') || tag.includes('five hour') || tag.includes('short'))) {
        w5 = parsed;
      } else if (!w7 && (tag === 'weekly' || tag.includes('week') || tag.includes('7d'))) {
        w7 = parsed;
      }
    }

    if (w5 || w7) {
      groups.push({
        id: isThirdParty ? 'third_party' : 'gemini',
        name: gName || (isThirdParty ? 'Claude and GPT models' : 'Gemini Models'),
        shortName: shortGroupLabel(gName),
        isThirdParty,
        fiveHour: w5,
        sevenDay: w7,
      });
    }
  }

  if (groups.length > 0) {
    const primary = groups.find((g) => !g.isThirdParty) || groups[0];
    return {
      planName: String(cmdData.plan || cmdData.planName || cmdData.tier || '').trim(),
      groups,
      primaryWindows: {
        '5h': primary.fiveHour,
        '7d': primary.sevenDay,
      },
    };
  }

  // Fallback for alternative flat schemas
  const w5 = extractBucket(cmdData['5h'] || cmdData.fiveHour || cmdData.five_hour);
  const w7 = extractBucket(cmdData['7d'] || cmdData.weekly || cmdData.sevenDay || cmdData.seven_day);
  if (!w5 && !w7) return null;
  return {
    planName: String(cmdData.plan || cmdData.planName || '').trim(),
    groups: [
      {
        id: 'default',
        name: 'Account Quota',
        shortName: '账户配额',
        isThirdParty: false,
        fiveHour: w5,
        sevenDay: w7,
      },
    ],
    primaryWindows: { '5h': w5, '7d': w7 },
  };
}

export class AgyQuotaClient {
  constructor() {
    this.state = {
      available: false,
      status: 'checking',
      planName: '',
      activeGroupName: '',
      windows: { '5h': null, '7d': null },
      groups: [],
      updatedAt: 0,
      message: '',
    };
    this.inFlight = false;
    this.lastAttemptMs = 0;
  }

  // Dynamically refresh relative reset countdown text and match pool to active conversation model
  getStateForModel(modelRaw) {
    this.maybeRefresh(false);
    if (!this.state.available || !this.state.groups.length) {
      return this.state;
    }

    const low = String(modelRaw || '').toLowerCase();
    const wantsThirdParty = low.includes('claude') || low.includes('gpt') || low.includes('openai');

    const refreshedGroups = this.state.groups.map((g) => ({
      ...g,
      fiveHour: g.fiveHour
        ? {
            ...g.fiveHour,
            resetText: g.fiveHour.resetTime ? formatResetCountdown(g.fiveHour.resetTime) : g.fiveHour.resetText,
          }
        : null,
      sevenDay: g.sevenDay
        ? {
            ...g.sevenDay,
            resetText: g.sevenDay.resetTime ? formatResetCountdown(g.sevenDay.resetTime) : g.sevenDay.resetText,
          }
        : null,
    }));

    const matched =
      refreshedGroups.find((g) => g.isThirdParty === wantsThirdParty) ||
      refreshedGroups.find((g) => !g.isThirdParty) ||
      refreshedGroups[0];

    return {
      ...this.state,
      activeGroupName: matched ? matched.shortName : '',
      windows: {
        '5h': matched ? matched.fiveHour : null,
        '7d': matched ? matched.sevenDay : null,
      },
      groups: refreshedGroups,
    };
  }

  refreshNow() {
    return this.maybeRefresh(true);
  }

  maybeRefresh(force) {
    if (this.inFlight) return;
    const now = Date.now();
    const ttl = this.state.status === 'not_installed' ? NOT_FOUND_RECHECK_MS : CACHE_TTL_MS;
    if (!force && this.lastAttemptMs > 0 && now - this.lastAttemptMs < ttl) return;

    this.inFlight = true;
    this.lastAttemptMs = now;
    const bin = findAgyBinary();
    const isCmd = process.platform === 'win32' && /\.(cmd|bat)$/i.test(bin);
    const file = isCmd ? 'cmd.exe' : bin;
    const args = isCmd ? ['/c', bin, 'usage', '--json'] : ['usage', '--json'];

    execFile(file, args, { encoding: 'utf-8', timeout: 20000, windowsHide: true }, (err, stdout, stderr) => {
      this.inFlight = false;
      if (err) {
        if (err.code === 'ENOENT') {
          this.state = {
            available: false,
            status: 'not_installed',
            planName: '',
            activeGroupName: '',
            windows: { '5h': null, '7d': null },
            groups: [],
            updatedAt: Date.now(),
            message: '未检测到 agy CLI，当前展示本地精确 Token 统计',
          };
          return;
        }
        const combined = `${stderr || ''} ${stdout || ''} ${err.message || ''}`.toLowerCase();
        const isAuth = combined.includes('auth') || combined.includes('sign in') || combined.includes('login');
        // Keep last good official quota snapshot on transient network/timeout glitches
        if (!isAuth && this.state.available && this.state.groups.length > 0) {
          this.state = {
            ...this.state,
            message: '使用最近一次官方配额快照（网络波动暂未刷新）',
          };
          return;
        }
        this.state = {
          available: false,
          status: isAuth ? 'not_authenticated' : 'error',
          planName: '',
          activeGroupName: '',
          windows: { '5h': null, '7d': null },
          groups: [],
          updatedAt: Date.now(),
          message: isAuth ? '检测到 agy CLI 但尚未登录，请运行 agy login' : 'agy usage 查询暂不可用，已回退本地统计',
        };
        return;
      }

      try {
        const parsed = parseAgyUsageJson(stdout.trim());
        if (parsed) {
          this.state = {
            available: true,
            status: 'ready',
            planName: parsed.planName || '',
            activeGroupName: parsed.groups[0]?.shortName || '',
            windows: parsed.primaryWindows,
            groups: parsed.groups,
            updatedAt: Date.now(),
            message: '已接入官方 agy CLI 实时配额',
          };
          return;
        }
      } catch {
        // Fall through
      }

      this.state = {
        available: false,
        status: 'error',
        planName: '',
        activeGroupName: '',
        windows: { '5h': null, '7d': null },
        groups: [],
        updatedAt: Date.now(),
        message: 'agy 输出格式未包含 5H/7D 配额，当前展示本地统计',
      };
    });
  }
}
