/**
 * Lightweight 5H / 7D model-usage ledger & AI activity detector
 * (quota & token consumption + working/idle animation pulse only; NO context window UI).
 */
import { closeSync, existsSync, fstatSync, openSync, readdirSync, readSync, statSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, dirname, isAbsolute, join, resolve as resolvePath } from 'node:path';

const FIVE_HOURS_MS = 5 * 60 * 60 * 1000;
const SEVEN_DAYS_MS = 7 * 24 * 60 * 60 * 1000;
const ID_RE = /^[0-9a-f-]{8,}$/i;

function resolveAppDataDir() {
  const override = process.env.ANTIGRAVITY_SIDECAR_APP_DATA_DIR;
  if (override && isAbsolute(override) && existsSync(join(override, 'brain'))) {
    return resolvePath(override);
  }
  const execData = process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR;
  if (execData) {
    for (let d = execData; d !== dirname(d); d = dirname(d)) {
      if (basename(d) === 'sidecar_data') {
        const candidate = dirname(d);
        if (existsSync(join(candidate, 'brain'))) return candidate;
      }
    }
  }
  return join(homedir(), '.gemini', 'antigravity');
}

function describeModel(rawModel) {
  const id = String(rawModel || '').trim().toLowerCase();
  if (id.includes('orchestrator')) return { family: 'orchestrator', label: 'Orchestrator', color: '#f2c68a' };
  if (id.includes('neon')) return { family: 'gemini-4-neon', label: 'Gemini 4 Neon', color: '#f09bb0' };
  if (id.includes('carbon')) return { family: 'gemini-4-carbon', label: 'Gemini 4 Carbon', color: '#c084fc' };
  if (id.includes('hydrogen')) return { family: 'gemini-4-hydrogen', label: 'Gemini 4 Hydrogen', color: '#7dd3fc' };
  if (id.includes('helium')) return { family: 'gemini-helium', label: 'Gemini Helium', color: '#9ad1b4' };
  if (id.includes('claude-opus')) return { family: 'claude-opus', label: 'Claude Opus', color: '#fb923c' };
  if (id.includes('claude-sonnet')) return { family: 'claude-sonnet', label: 'Claude Sonnet', color: '#f59e0b' };
  if (id.includes('claude')) return { family: 'claude', label: 'Claude', color: '#fb923c' };
  if (id.includes('gemini')) return { family: 'gemini', label: 'Gemini', color: '#7dd3fc' };
  return { family: id || 'unknown', label: rawModel || 'Unknown', color: '#c8b4b8' };
}

function formatCompact(n) {
  const v = Math.max(0, Number(n) || 0);
  if (v >= 100000000) return `${(v / 1000000).toFixed(0)}M`;
  if (v >= 10000000) return `${(v / 1000000).toFixed(1).replace(/\.0$/, '')}M`;
  if (v >= 1000000) return `${(v / 1000000).toFixed(2).replace(/\.?0+$/, '')}M`;
  if (v >= 100000) return `${Math.round(v / 1000)}K`;
  if (v >= 1000) return `${(v / 1000).toFixed(1).replace(/\.0$/, '')}K`;
  return `${Math.round(v)}`;
}

export class UsageLedger {
  constructor() {
    this.brainDir = join(resolveAppDataDir(), 'brain');
    this.cache = new Map();
  }

  scan(config) {
    let entries;
    try {
      entries = readdirSync(this.brainDir, { withFileTypes: true });
    } catch {
      return {
        latestModel: '',
        activity: { state: 'idle', lastPlannerMs: 0, lastUserInputMs: 0, plannerCount: 0 },
        '5h': this._empty(config.budget5hTokens),
        '7d': this._empty(config.budget7dTokens),
      };
    }

    const seen = new Set();
    for (const ent of entries) {
      if (!ent.isDirectory() || !ID_RE.test(ent.name)) continue;
      const p = join(this.brainDir, ent.name, '.system_generated', 'logs', 'transcript.jsonl');
      let st;
      try { st = statSync(p); } catch { continue; }
      if (!st.isFile()) continue;
      seen.add(ent.name);
      this._updateFile(ent.name, p, st);
    }
    for (const k of this.cache.keys()) {
      if (!seen.has(k)) this.cache.delete(k);
    }

    const now = Date.now();
    let latestTs = 0;
    let latestModel = '';
    let latestPlannerMs = 0;
    let latestUserInputMs = 0;
    let latestFileTouchMs = 0;
    let plannerCount = 0;

    const records = [...this.cache.values()];
    for (const r of records) {
      plannerCount += r.events.length;
      if (r.lastTs > latestTs && r.lastModel) {
        latestTs = r.lastTs;
        latestModel = r.lastModel;
      }
      if (r.lastPlannerMs > latestPlannerMs) latestPlannerMs = r.lastPlannerMs;
      if (r.lastUserInputMs > latestUserInputMs) latestUserInputMs = r.lastUserInputMs;
      if (r.mtimeMs > latestFileTouchMs) latestFileTouchMs = r.mtimeMs;
    }

    // Determine lightweight AI working pulse without inspecting/exposing any chat content
    const waitingForReply = latestUserInputMs > latestPlannerMs && (now - latestUserInputMs) < 90000;
    const recentStreamPulse = (now - latestFileTouchMs) < 6000 || (now - latestPlannerMs) < 5500;
    const aiState = (waitingForReply || recentStreamPulse) ? 'working' : 'idle';

    return {
      latestModel,
      activity: {
        state: aiState,
        lastPlannerMs: latestPlannerMs,
        lastUserInputMs: latestUserInputMs,
        plannerCount,
      },
      '5h': this._agg(records, now - FIVE_HOURS_MS, config.budget5hTokens),
      '7d': this._agg(records, now - SEVEN_DAYS_MS, config.budget7dTokens),
    };
  }

  _empty(budget) {
    return {
      totalTokens: 0,
      activeTokens: 0,
      totalFormatted: '0',
      activeFormatted: '0',
      budgetFormatted: formatCompact(budget),
      budgetPercent: 0,
      cacheHitRate: 0,
      requests: 0,
      models: [],
    };
  }

  _updateFile(id, path, st) {
    let rec = this.cache.get(id);
    const same = rec && rec.ino === st.ino && st.size >= rec.readOffset;
    if (same && rec.size === st.size && rec.mtimeMs === st.mtimeMs) return;
    if (!same) {
      rec = {
        id, ino: 0, size: 0, mtimeMs: 0, readOffset: 0, remainder: '',
        lastTs: 0, lastPlannerMs: 0, lastUserInputMs: 0, lastModel: '', events: [],
      };
      this.cache.set(id, rec);
    }

    let fd = -1;
    try {
      fd = openSync(path, 'r');
      const fst = fstatSync(fd);
      if (fst.size < rec.readOffset) {
        rec = {
          id, ino: 0, size: 0, mtimeMs: 0, readOffset: 0, remainder: '',
          lastTs: 0, lastPlannerMs: 0, lastUserInputMs: 0, lastModel: '', events: [],
        };
        this.cache.set(id, rec);
      }
      const toRead = fst.size - rec.readOffset;
      if (toRead > 0) {
        const buf = Buffer.allocUnsafe(Math.min(256 * 1024, toRead));
        let pos = rec.readOffset;
        let leftover = rec.remainder;
        while (pos < fst.size) {
          const n = readSync(fd, buf, 0, Math.min(buf.length, fst.size - pos), pos);
          if (n <= 0) break;
          pos += n;
          const lines = (leftover + buf.toString('utf-8', 0, n)).split('\n');
          leftover = lines.pop() ?? '';
          for (const raw of lines) {
            const isPlanner = raw.includes('"PLANNER_RESPONSE"');
            const isUser = !isPlanner && raw.includes('"USER_INPUT"');
            if (!isPlanner && !isUser) continue;
            try {
              const o = JSON.parse(raw);
              const ts = Date.parse(o.created_at || '') || fst.mtimeMs;
              if (o.type === 'USER_INPUT') {
                if (ts > rec.lastUserInputMs) rec.lastUserInputMs = ts;
                continue;
              }
              if (o.type !== 'PLANNER_RESPONSE') continue;
              const input = Math.max(0, Number(o.input_tokens) || 0);
              const cacheRead = Math.max(0, Number(o.cache_read_tokens) || 0);
              const cw = Math.max(0, Number(o.cache_creation_tokens ?? o.cache_creation_input_tokens ?? 0) || 0);
              const output = Math.max(0, Number(o.output_tokens) || 0);
              const model = typeof o.model === 'string' ? o.model : '';
              if (ts > rec.lastPlannerMs) rec.lastPlannerMs = ts;
              if (model && ts >= rec.lastTs) {
                rec.lastTs = ts;
                rec.lastModel = model;
              }
              if (input + cacheRead + cw + output > 0) {
                rec.events.push({ ts, model: model || rec.lastModel || 'unknown', input: input + cw, cacheRead, output });
              }
            } catch {}
          }
        }
        rec.readOffset = pos;
        rec.remainder = leftover;
      }
      rec.ino = fst.ino;
      rec.size = fst.size;
      rec.mtimeMs = fst.mtimeMs;
    } catch {} finally {
      if (fd >= 0) try { closeSync(fd); } catch {}
    }
  }

  _agg(records, sinceMs, budgetTokens) {
    let inputTokens = 0;
    let cacheReadTokens = 0;
    let outputTokens = 0;
    let requests = 0;
    const byFamily = new Map();

    for (const r of records) {
      if (r.mtimeMs < sinceMs && r.lastTs < sinceMs) continue;
      for (const ev of r.events) {
        if (ev.ts < sinceMs) continue;
        inputTokens += ev.input;
        cacheReadTokens += ev.cacheRead;
        outputTokens += ev.output;
        requests += 1;
        const info = describeModel(ev.model);
        let b = byFamily.get(info.family);
        if (!b) {
          b = { family: info.family, label: info.label, color: info.color, totalTokens: 0, activeTokens: 0, requests: 0 };
          byFamily.set(info.family, b);
        }
        b.totalTokens += ev.input + ev.cacheRead + ev.output;
        b.activeTokens += ev.input + ev.output;
        b.requests += 1;
      }
    }

    const totalTokens = inputTokens + cacheReadTokens + outputTokens;
    const activeTokens = inputTokens + outputTokens;
    const denom = inputTokens + cacheReadTokens;
    const cacheHitRate = denom > 0 ? Math.round((cacheReadTokens / denom) * 100) : 0;
    const budgetPercent = budgetTokens > 0 ? Math.min(100, Number(((totalTokens / budgetTokens) * 100).toFixed(1))) : 0;

    const models = [...byFamily.values()]
      .sort((a, b) => b.totalTokens - a.totalTokens)
      .slice(0, 5)
      .map((m) => ({
        ...m,
        sharePercent: totalTokens > 0 ? Math.round((m.totalTokens / totalTokens) * 100) : 0,
        totalFormatted: formatCompact(m.totalTokens),
        activeFormatted: formatCompact(m.activeTokens),
      }));

    return {
      totalTokens,
      activeTokens,
      totalFormatted: formatCompact(totalTokens),
      activeFormatted: formatCompact(activeTokens),
      budgetFormatted: formatCompact(budgetTokens),
      budgetPercent,
      cacheHitRate,
      requests,
      models,
    };
  }
}
