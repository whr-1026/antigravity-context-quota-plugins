/**
 * Incremental O(delta) transcript telemetry engine.
 * Reads ~/.gemini/antigravity/brain/<conv>/.system_generated/logs/transcript.jsonl
 * Aligned with antigravity-context-viewer METRICS_SPECIFICATION:
 *  - Exact context = input_tokens + cache_read_tokens + cache_creation_tokens
 *  - 1-decimal percentage formatting (<100% non-int keeps 1dp; int strips .0; <0.05% shows <0.1%)
 *  - Dual cache hit rates: latest-turn vs session cumulative weighted (never averaged)
 *  - 5-minute prompt-cache warm TTL timestamp
 *  - Learned auto-compaction ceiling (median of last 5 real CHECKPOINTs per model family)
 *  - Switchable context denominator mode: 'auto' (model limit) | '256k' | '200k'
 */
import { closeSync, existsSync, fstatSync, openSync, readdirSync, readSync, statSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, dirname, isAbsolute, join, resolve as resolvePath } from 'node:path';

const FIVE_HOURS_MS = 5 * 60 * 60 * 1000;
const SEVEN_DAYS_MS = 7 * 24 * 60 * 60 * 1000;
const CACHE_TTL_MS = 5 * 60 * 1000;
const ID_RE = /^[0-9a-f-]{8,}$/i;

export function resolveAppDataDir() {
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

export function describeModel(rawModel) {
  const id = String(rawModel || '').trim().toLowerCase();
  if (!id) {
    return {
      raw: '',
      family: 'unknown',
      label: 'Unknown',
      tier: '',
      color: '#9a8488',
      contextLimit: 1048576,
    };
  }

  let tier = '';
  if (id.includes('xhigh')) tier = 'Extra';
  else if (id.includes('-high')) tier = 'High';
  else if (id.includes('-medium')) tier = 'Medium';
  else if (id.includes('-low')) tier = 'Low';

  if (id.includes('orchestrator')) {
    return { raw: rawModel, family: 'orchestrator', label: 'Orchestrator', tier, color: '#f2c68a', contextLimit: 1048576 };
  }
  if (id.includes('neon')) {
    return { raw: rawModel, family: 'gemini-4-neon', label: 'Gemini 4 Neon', tier, color: '#f09bb0', contextLimit: 1048576 };
  }
  if (id.includes('carbon')) {
    return { raw: rawModel, family: 'gemini-4-carbon', label: 'Gemini 4 Carbon', tier, color: '#c084fc', contextLimit: 1048576 };
  }
  if (id.includes('hydrogen')) {
    return { raw: rawModel, family: 'gemini-4-hydrogen', label: 'Gemini 4 Hydrogen', tier, color: '#7dd3fc', contextLimit: 1048576 };
  }
  if (id.includes('helium')) {
    return { raw: rawModel, family: 'gemini-helium', label: 'Gemini Helium', tier, color: '#9ad1b4', contextLimit: 1048576 };
  }
  if (id.includes('argon')) {
    return { raw: rawModel, family: 'gemini-4-argon', label: 'Gemini 4 Argon', tier, color: '#a5b4fc', contextLimit: 1048576 };
  }
  if (id.includes('claude-opus')) {
    return { raw: rawModel, family: 'claude-opus', label: 'Claude Opus', tier, color: '#fb923c', contextLimit: 200000 };
  }
  if (id.includes('claude-sonnet')) {
    return { raw: rawModel, family: 'claude-sonnet', label: 'Claude Sonnet', tier, color: '#f59e0b', contextLimit: 200000 };
  }
  if (id.includes('claude')) {
    return { raw: rawModel, family: 'claude', label: 'Claude', tier, color: '#fb923c', contextLimit: 200000 };
  }
  if (id.includes('gemini-3')) {
    return { raw: rawModel, family: 'gemini-3', label: 'Gemini 3', tier, color: '#67e8f9', contextLimit: 1048576 };
  }
  if (id.includes('gemini')) {
    return { raw: rawModel, family: 'gemini', label: 'Gemini', tier, color: '#7dd3fc', contextLimit: 1048576 };
  }
  return { raw: rawModel, family: id, label: rawModel, tier, color: '#c8b4b8', contextLimit: 1048576 };
}

export function formatTokensCompact(n) {
  const v = Math.max(0, Number(n) || 0);
  if (Math.abs(v - 1048576) <= 1024) return '1M';
  if (Math.abs(v - 256000) <= 512) return '256K';
  if (Math.abs(v - 200000) <= 512) return '200K';
  if (v >= 100000000) return `${(v / 1000000).toFixed(0)}M`;
  if (v >= 10000000) return `${(v / 1000000).toFixed(1).replace(/\.0$/, '')}M`;
  if (v >= 1000000) return `${(v / 1000000).toFixed(2).replace(/\.?0+$/, '')}M`;
  if (v >= 100000) return `${Math.round(v / 1000)}K`;
  if (v >= 10000) return `${(v / 1000).toFixed(1).replace(/\.0$/, '')}K`;
  if (v >= 1000) return `${(v / 1000).toFixed(1).replace(/\.0$/, '')}K`;
  return `${Math.round(v)}`;
}

// Aligned with antigravity-context-viewer formatContextUsedPercent:
// < 100% non-int keeps 1 decimal (e.g. 13.6%); integers drop .0; < 0.05% shows <0.1%
export function formatPercent1dp(rawPct) {
  const n = Number(rawPct);
  if (!Number.isFinite(n) || n < 0) return '—';
  const clamped = Math.min(100, Math.max(0, n));
  if (clamped === 0) return '0%';
  const rounded1 = Math.round(clamped * 10) / 10;
  if (rounded1 === 0) return '<0.1%';
  if (rounded1 >= 100) return '100%';
  if (Number.isInteger(rounded1)) return `${rounded1}%`;
  return `${rounded1.toFixed(1)}%`;
}

function cleanUserSnippet(content) {
  if (typeof content !== 'string' || !content) return '';
  const m = /<USER_REQUEST>\s*([\s\S]*?)\s*<\/USER_REQUEST>/i.exec(content);
  const raw = m ? m[1] : content;
  return raw.replace(/\s+/g, ' ').trim().slice(0, 64);
}

function parseTimestampMs(iso) {
  if (!iso || typeof iso !== 'string') return 0;
  const ms = Date.parse(iso);
  return Number.isFinite(ms) ? ms : 0;
}

function median(nums) {
  if (!nums.length) return 0;
  const sorted = [...nums].sort((a, b) => a - b);
  const mid = Math.floor(sorted.length / 2);
  return sorted.length % 2 === 1
    ? sorted[mid]
    : Math.round((sorted[mid - 1] + sorted[mid]) / 2);
}

export class TelemetryEngine {
  constructor(appDataDir = resolveAppDataDir()) {
    this.appDataDir = appDataDir;
    this.brainDir = join(appDataDir, 'brain');
    this.cache = new Map(); // convId -> CachedTranscript
  }

  scanAll() {
    let entries;
    try {
      entries = readdirSync(this.brainDir, { withFileTypes: true });
    } catch {
      return [];
    }

    const seen = new Set();
    for (const ent of entries) {
      if (!ent.isDirectory()) continue;
      const convId = ent.name;
      if (!ID_RE.test(convId)) continue;
      const transcriptPath = join(this.brainDir, convId, '.system_generated', 'logs', 'transcript.jsonl');
      let st;
      try {
        st = statSync(transcriptPath);
      } catch {
        continue;
      }
      if (!st.isFile()) continue;
      seen.add(convId);
      this._updateConversation(convId, transcriptPath, st);
    }

    for (const key of this.cache.keys()) {
      if (!seen.has(key)) this.cache.delete(key);
    }

    const list = [];
    for (const rec of this.cache.values()) {
      list.push(rec);
    }
    list.sort((a, b) => (b.lastActivityMs || b.mtimeMs) - (a.lastActivityMs || a.mtimeMs));
    return list;
  }

  _createEmpty(convId, path) {
    return {
      id: convId,
      path,
      ino: 0,
      size: 0,
      mtimeMs: 0,
      readOffset: 0,
      remainder: '',
      firstUserSnippet: '',
      hasUserInput: false,
      lastActivityMs: 0,
      lastPlannerTsMs: 0,
      lastModel: '',
      lastInputTokens: 0,
      lastCacheReadTokens: 0,
      lastCacheCreationTokens: 0,
      lastOutputTokens: 0,
      totalInputTokens: 0,
      totalCacheReadTokens: 0,
      totalCacheCreationTokens: 0,
      totalOutputTokens: 0,
      requestCount: 0,
      checkpointCount: 0,
      checkpointSamples: [], // { ts, family, tokens }
      events: [], // { ts, model, input, cacheRead, cacheCreation, output }
    };
  }

  _updateConversation(convId, path, st) {
    let rec = this.cache.get(convId);
    const sameFile = rec && rec.ino === st.ino && st.size >= rec.readOffset;
    if (sameFile && rec.size === st.size && rec.mtimeMs === st.mtimeMs) {
      return;
    }
    if (!sameFile) {
      rec = this._createEmpty(convId, path);
      this.cache.set(convId, rec);
    }

    let fd = -1;
    try {
      fd = openSync(path, 'r');
      const fst = fstatSync(fd);
      if (fst.size < rec.readOffset) {
        rec = this._createEmpty(convId, path);
        this.cache.set(convId, rec);
      }
      const toRead = fst.size - rec.readOffset;
      if (toRead <= 0) {
        rec.size = fst.size;
        rec.mtimeMs = fst.mtimeMs;
        rec.ino = fst.ino;
        return;
      }

      const CHUNK_SIZE = 256 * 1024;
      let pos = rec.readOffset;
      let leftover = rec.remainder;
      const buf = Buffer.allocUnsafe(Math.min(CHUNK_SIZE, toRead));

      while (pos < fst.size) {
        const want = Math.min(buf.length, fst.size - pos);
        const n = readSync(fd, buf, 0, want, pos);
        if (n <= 0) break;
        pos += n;
        const text = leftover + buf.toString('utf-8', 0, n);
        const lines = text.split('\n');
        leftover = lines.pop() ?? '';
        for (const line of lines) {
          this._processLine(rec, line);
        }
      }

      rec.readOffset = pos;
      rec.remainder = leftover;
      rec.size = fst.size;
      rec.mtimeMs = fst.mtimeMs;
      rec.ino = fst.ino;
      if (!rec.lastActivityMs) rec.lastActivityMs = fst.mtimeMs;
    } catch {
      // Ignore transient lock/read issues
    } finally {
      if (fd >= 0) {
        try { closeSync(fd); } catch {}
      }
    }
  }

  _processLine(rec, rawLine) {
    const line = rawLine.trim();
    if (!line || line[0] !== '{') return;

    const isPlanner = line.includes('"PLANNER_RESPONSE"');
    const isCheckpoint = !isPlanner && line.includes('"CHECKPOINT"');
    const isFirstUser = !isPlanner && !isCheckpoint && !rec.firstUserSnippet && line.includes('"USER_INPUT"');
    if (!isPlanner && !isCheckpoint && !isFirstUser) return;

    let obj;
    try {
      obj = JSON.parse(line);
    } catch {
      return;
    }

    const ts = parseTimestampMs(obj.created_at);
    if (ts > rec.lastActivityMs) rec.lastActivityMs = ts;

    if (obj.type === 'USER_INPUT') {
      rec.hasUserInput = true;
      if (!rec.firstUserSnippet && typeof obj.content === 'string') {
        rec.firstUserSnippet = cleanUserSnippet(obj.content);
      }
      return;
    }

    if (obj.type === 'CHECKPOINT') {
      rec.checkpointCount += 1;
      const beforeTokens = rec.lastInputTokens + rec.lastCacheReadTokens + rec.lastCacheCreationTokens;
      if (beforeTokens >= 80000 && rec.lastModel) {
        const info = describeModel(rec.lastModel);
        rec.checkpointSamples.push({
          ts: ts || rec.lastPlannerTsMs || Date.now(),
          family: info.family,
          tokens: beforeTokens,
        });
      }
      return;
    }

    if (obj.type === 'PLANNER_RESPONSE') {
      const input = Math.max(0, Number(obj.input_tokens) || 0);
      const cacheRead = Math.max(0, Number(obj.cache_read_tokens) || 0);
      const cacheCreation = Math.max(
        0,
        Number(obj.cache_creation_tokens ?? obj.cache_creation_input_tokens ?? obj.cache_write_tokens ?? 0) || 0,
      );
      const output = Math.max(0, Number(obj.output_tokens) || 0);
      const model = typeof obj.model === 'string' ? obj.model : '';

      if (model) rec.lastModel = model;
      if (input > 0 || cacheRead > 0 || cacheCreation > 0 || output > 0) {
        rec.lastInputTokens = input;
        rec.lastCacheReadTokens = cacheRead;
        rec.lastCacheCreationTokens = cacheCreation;
        rec.lastOutputTokens = output;
        rec.lastPlannerTsMs = ts || rec.mtimeMs || Date.now();
        rec.totalInputTokens += input;
        rec.totalCacheReadTokens += cacheRead;
        rec.totalCacheCreationTokens += cacheCreation;
        rec.totalOutputTokens += output;
        rec.requestCount += 1;
        rec.events.push({
          ts: rec.lastPlannerTsMs,
          model: model || rec.lastModel || 'unknown',
          input,
          cacheRead,
          cacheCreation,
          output,
        });
      }
    }
  }

  learnCompactionBaselines(records) {
    const byFamily = new Map();
    const allSamples = [];
    for (const rec of records) {
      for (const s of rec.checkpointSamples) {
        allSamples.push(s);
        let arr = byFamily.get(s.family);
        if (!arr) {
          arr = [];
          byFamily.set(s.family, arr);
        }
        arr.push(s);
      }
    }
    const result = { byFamily: new Map(), global: 0 };
    for (const [fam, arr] of byFamily.entries()) {
      arr.sort((a, b) => b.ts - a.ts);
      const recent5 = arr.slice(0, 5).map((x) => x.tokens);
      result.byFamily.set(fam, median(recent5));
    }
    allSamples.sort((a, b) => b.ts - a.ts);
    if (allSamples.length > 0) {
      result.global = median(allSamples.slice(0, 5).map((x) => x.tokens));
    }
    return result;
  }

  summarizeConversation(rec, config = null, compactionBaselines = null, nowMs = Date.now()) {
    const limitMode = (config && (config.contextLimitMode === '256k' || config.contextLimitMode === '200k'))
      ? config.contextLimitMode
      : 'auto';

    if (!rec) {
      const defLimit = limitMode === '256k' ? 256000 : (limitMode === '200k' ? 200000 : 1048576);
      return {
        id: '',
        modelRaw: '',
        modelLabel: 'No Active Chat',
        modelShort: 'No Active Chat',
        modelTier: '',
        modelColor: '#9a8488',
        contextTokens: 0,
        contextLimit: defLimit,
        contextPercent: 0,
        contextPercentText: '0%',
        contextFormatted: '0',
        limitFormatted: formatTokensCompact(defLimit),
        contextLimitMode: limitMode,
        lastInputTokens: 0,
        lastCacheReadTokens: 0,
        lastCacheCreationTokens: 0,
        lastOutputTokens: 0,
        cacheHitRate: -1,
        turnCacheHitText: '—',
        sessionCacheHitRate: -1,
        sessionCacheHitText: '—',
        cacheWarmRemainingSec: 0,
        lastPlannerTsMs: 0,
        compactionLineTokens: 0,
        compactionLineFormatted: '',
        distanceToCompactionTokens: 0,
        distanceToCompactionFormatted: '',
        totalInputTokens: 0,
        totalCacheReadTokens: 0,
        totalOutputTokens: 0,
        requestCount: 0,
        checkpointCount: 0,
        lastActivityMs: 0,
      };
    }

    const info = describeModel(rec.lastModel);
    const contextTokens = rec.lastInputTokens + rec.lastCacheReadTokens + rec.lastCacheCreationTokens;

    let contextLimit = info.contextLimit;
    if (info.family.startsWith('claude') && contextTokens > 200000) {
      contextLimit = 1000000;
    }
    if (limitMode === '256k') contextLimit = 256000;
    else if (limitMode === '200k') contextLimit = 200000;

    const rawPct = contextLimit > 0 ? Math.min(100, (contextTokens / contextLimit) * 100) : 0;
    const contextPercent = Math.round(rawPct * 10) / 10;

    // Dual cache metrics (aligned with METRICS_SPECIFICATION.md)
    const turnDenom = rec.lastInputTokens + rec.lastCacheCreationTokens + rec.lastCacheReadTokens;
    const turnHitRaw = turnDenom > 0 ? (rec.lastCacheReadTokens / turnDenom) * 100 : -1;
    const turnCacheHitRate = turnHitRaw >= 0 ? Math.round(turnHitRaw * 10) / 10 : -1;

    const sessDenom = rec.totalInputTokens + rec.totalCacheCreationTokens + rec.totalCacheReadTokens;
    const sessHitRaw = sessDenom > 0 ? (rec.totalCacheReadTokens / sessDenom) * 100 : -1;
    const sessionCacheHitRate = sessHitRaw >= 0 ? Math.round(sessHitRaw * 10) / 10 : -1;

    // 5-minute prompt cache warm countdown
    const elapsedSincePlanner = rec.lastPlannerTsMs > 0 ? Math.max(0, nowMs - rec.lastPlannerTsMs) : CACHE_TTL_MS;
    const cacheWarmRemainingSec = rec.lastPlannerTsMs > 0 && elapsedSincePlanner < CACHE_TTL_MS
      ? Math.ceil((CACHE_TTL_MS - elapsedSincePlanner) / 1000)
      : 0;

    // Learned compaction line from user's real CHECKPOINT history
    let compactionLineTokens = 0;
    if (compactionBaselines) {
      compactionLineTokens = compactionBaselines.byFamily.get(info.family) || compactionBaselines.global || 0;
    }
    if (compactionLineTokens > contextLimit && limitMode !== 'auto') {
      compactionLineTokens = contextLimit;
    }
    const distanceToCompactionTokens = compactionLineTokens > 0
      ? Math.max(0, compactionLineTokens - contextTokens)
      : 0;

    return {
      id: rec.id,
      modelRaw: rec.lastModel,
      modelLabel: info.tier ? `${info.label} (${info.tier})` : info.label,
      modelShort: info.label,
      modelTier: info.tier,
      modelColor: info.color,
      contextTokens,
      contextLimit,
      contextPercent,
      contextPercentText: formatPercent1dp(rawPct),
      contextFormatted: formatTokensCompact(contextTokens),
      limitFormatted: formatTokensCompact(contextLimit),
      contextLimitMode: limitMode,
      lastInputTokens: rec.lastInputTokens,
      lastCacheReadTokens: rec.lastCacheReadTokens,
      lastCacheCreationTokens: rec.lastCacheCreationTokens,
      lastOutputTokens: rec.lastOutputTokens,
      cacheHitRate: turnCacheHitRate >= 0 ? Math.round(turnCacheHitRate) : -1,
      turnCacheHitText: turnCacheHitRate >= 0 ? formatPercent1dp(turnCacheHitRate) : '—',
      sessionCacheHitRate: sessionCacheHitRate >= 0 ? Math.round(sessionCacheHitRate) : -1,
      sessionCacheHitText: sessionCacheHitRate >= 0 ? formatPercent1dp(sessionCacheHitRate) : '—',
      cacheWarmRemainingSec,
      lastPlannerTsMs: rec.lastPlannerTsMs,
      compactionLineTokens,
      compactionLineFormatted: compactionLineTokens > 0 ? formatTokensCompact(compactionLineTokens) : '',
      distanceToCompactionTokens,
      distanceToCompactionFormatted: compactionLineTokens > 0 ? formatTokensCompact(distanceToCompactionTokens) : '',
      totalInputTokens: rec.totalInputTokens,
      totalCacheReadTokens: rec.totalCacheReadTokens,
      totalOutputTokens: rec.totalOutputTokens,
      requestCount: rec.requestCount,
      checkpointCount: rec.checkpointCount,
      lastActivityMs: rec.lastActivityMs || rec.mtimeMs,
    };
  }

  aggregateWindows(records, config, nowMs = Date.now()) {
    return {
      '5h': this._aggregateSingleWindow(records, nowMs - FIVE_HOURS_MS, config.budget5hTokens),
      '7d': this._aggregateSingleWindow(records, nowMs - SEVEN_DAYS_MS, config.budget7dTokens),
    };
  }

  _aggregateSingleWindow(records, sinceMs, budgetTokens) {
    let inputTokens = 0;
    let cacheReadTokens = 0;
    let cacheCreationTokens = 0;
    let outputTokens = 0;
    let requests = 0;
    const byFamily = new Map();

    for (const rec of records) {
      if ((rec.lastActivityMs || rec.mtimeMs) < sinceMs) continue;
      for (const ev of rec.events) {
        if (ev.ts < sinceMs) continue;
        const cw = ev.cacheCreation || 0;
        inputTokens += ev.input;
        cacheReadTokens += ev.cacheRead;
        cacheCreationTokens += cw;
        outputTokens += ev.output;
        requests += 1;

        const info = describeModel(ev.model);
        let bucket = byFamily.get(info.family);
        if (!bucket) {
          bucket = {
            family: info.family,
            label: info.label,
            color: info.color,
            inputTokens: 0,
            cacheReadTokens: 0,
            outputTokens: 0,
            totalTokens: 0,
            requests: 0,
          };
          byFamily.set(info.family, bucket);
        }
        bucket.inputTokens += ev.input + cw;
        bucket.cacheReadTokens += ev.cacheRead;
        bucket.outputTokens += ev.output;
        bucket.totalTokens += ev.input + cw + ev.cacheRead + ev.output;
        bucket.requests += 1;
      }
    }

    const totalTokens = inputTokens + cacheCreationTokens + cacheReadTokens + outputTokens;
    const activeTokens = inputTokens + cacheCreationTokens + outputTokens;
    const promptTotal = inputTokens + cacheCreationTokens + cacheReadTokens;
    const cacheHitRate = promptTotal > 0 ? Math.round((cacheReadTokens / promptTotal) * 100) : 0;
    const budgetPercent = budgetTokens > 0 ? Math.min(100, (totalTokens / budgetTokens) * 100) : 0;

    const models = [...byFamily.values()]
      .sort((a, b) => b.totalTokens - a.totalTokens)
      .map((m) => ({
        ...m,
        sharePercent: totalTokens > 0 ? Math.round((m.totalTokens / totalTokens) * 100) : 0,
        totalFormatted: formatTokensCompact(m.totalTokens),
        activeFormatted: formatTokensCompact(m.inputTokens + m.outputTokens),
      }));

    return {
      inputTokens,
      cacheReadTokens,
      outputTokens,
      totalTokens,
      activeTokens,
      totalFormatted: formatTokensCompact(totalTokens),
      activeFormatted: formatTokensCompact(activeTokens),
      budgetTokens,
      budgetFormatted: formatTokensCompact(budgetTokens),
      budgetPercent: Number(budgetPercent.toFixed(1)),
      cacheHitRate,
      requests,
      models,
    };
  }
}
