/**
 * Conversation metadata, title lookup, and active-conversation matcher.
 * Combines:
 *  1) Official ConversationService/ListConversations (when LS env is available)
 *  2) Official agentapi get-conversation-metadata (bundled in sidecar PATH)
 *  3) Hook-recorded active_conversation.json (written by hooks.json)
 *  4) Windows Antigravity title parsing ("<Title> - <Project> - Antigravity")
 */
import { execFile } from 'node:child_process';
import { existsSync, readFileSync, statSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, join } from 'node:path';

const LS_REFRESH_MS = 15000;
const AGENTAPI_CONCURRENCY = 3;
const CONV_ID_RE = /^[0-9a-f-]{8,64}$/i;
const SHELL_META_RE = /[\r\n\0&|;<>^%!"`]/;

function isLoopbackAddress(addr) {
  try {
    const u = new URL(`http://${String(addr || '').trim()}`);
    const h = u.hostname.toLowerCase();
    return h === '127.0.0.1' || h === 'localhost' || h === '[::1]' || h === '::1';
  } catch {
    return false;
  }
}

function workspaceNameFromUri(uri) {
  if (!uri || typeof uri !== 'string') return '';
  try {
    const decoded = decodeURIComponent(uri.replace(/^file:\/+/i, '')).replace(/[\\/]+$/, '');
    return basename(decoded);
  } catch {
    return basename(uri.replace(/[\\/]+$/, ''));
  }
}

const HOME_TITLES = new Set([
  'antigravity',
  'new conversation',
  'new chat',
  '新建对话',
  '新对话',
  'home',
  'welcome',
]);

export function parseAntigravityWindowTitle(rawTitle) {
  const s = String(rawTitle || '').trim();
  if (!s) return { raw: '', convTitle: '', projectName: '', isHome: false };
  // Strip trailing " - Antigravity" (or " — Antigravity")
  const stripped = s.replace(/\s+[-—]\s+Antigravity$/i, '').trim();
  if (!stripped || HOME_TITLES.has(stripped.toLowerCase())) {
    return { raw: s, convTitle: '', projectName: '', isHome: true };
  }
  const idx = stripped.lastIndexOf(' - ');
  if (idx > 0) {
    const conv = stripped.slice(0, idx).trim();
    const proj = stripped.slice(idx + 3).trim();
    if (HOME_TITLES.has(conv.toLowerCase())) {
      return { raw: s, convTitle: '', projectName: proj, isHome: true };
    }
    return { raw: s, convTitle: conv, projectName: proj, isHome: false };
  }
  return { raw: s, convTitle: stripped, projectName: '', isHome: false };
}

function normalizeMatch(s) {
  return String(s || '').trim().toLowerCase().replace(/\s+/g, ' ');
}

export class ConversationResolver {
  constructor() {
    this.lsMap = new Map(); // convId -> { title, summary, runState, updateTime }
    this.lastLsFetchMs = 0;
    this.lsInFlight = false;

    this.metaCache = new Map(); // convId -> { workspaceName, parentConversationId, fetchedAt }
    this.metaQueue = [];
    this.metaActive = 0;

    this.activeHookPath = join(homedir(), '.gemini', 'antigravity', 'sidecar_data', 'context-usage-hud', 'active_conversation.json');
    this.activeHookCache = { mtimeMs: 0, data: null };
    this.wasHomeScreen = false;
    this.homeEnteredAtMs = 0;
  }

  readActiveHook() {
    try {
      if (!existsSync(this.activeHookPath)) return null;
      const st = statSync(this.activeHookPath);
      if (st.mtimeMs === this.activeHookCache.mtimeMs) return this.activeHookCache.data;
      const parsed = JSON.parse(readFileSync(this.activeHookPath, 'utf-8'));
      this.activeHookCache = { mtimeMs: st.mtimeMs, data: parsed };
      return parsed;
    } catch {
      return null;
    }
  }

  maybeRefreshLsTitles() {
    const addr = process.env.ANTIGRAVITY_LS_ADDRESS;
    const csrf = process.env.ANTIGRAVITY_CSRF_TOKEN;
    if (!addr || !csrf || !isLoopbackAddress(addr)) return Promise.resolve();
    const now = Date.now();
    if (this.lsPromise) return this.lsPromise;
    if (now - this.lastLsFetchMs < LS_REFRESH_MS) return Promise.resolve();

    const host = addr.replace(/^localhost:/i, '127.0.0.1:');
    this.lsPromise = fetch(`http://${host}/product.v1.ConversationService/ListConversations`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Connect-Protocol-Version': '1',
        'x-antigravity-csrf-token': csrf,
      },
      body: JSON.stringify({ pageSize: 100, includeArchived: true }),
      signal: AbortSignal.timeout(4000),
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (data && Array.isArray(data.conversations)) {
          for (const c of data.conversations) {
            if (!c || !c.id) continue;
            this.lsMap.set(c.id, {
              title: c.annotations?.title || '',
              summary: c.state?.summary || '',
              runState: c.state?.runState || '',
              updateTime: c.state?.updateTime || '',
            });
          }
        }
      })
      .catch(() => {})
      .finally(() => {
        this.lastLsFetchMs = Date.now();
        this.lsPromise = null;
      });
    return this.lsPromise;
  }

  ensureMetadata(convIds) {
    for (const id of convIds) {
      if (!id || this.metaCache.has(id)) continue;
      this.metaCache.set(id, { pending: true, workspaceName: '', parentConversationId: '', title: '' });
      this.metaQueue.push(id);
    }
    this._drainMetaQueue();
  }

  _drainMetaQueue() {
    while (this.metaActive < AGENTAPI_CONCURRENCY && this.metaQueue.length > 0) {
      const id = this.metaQueue.shift();
      this.metaActive += 1;
      this._fetchAgentApiMetadata(id)
        .then((meta) => {
          this.metaCache.set(id, meta);
        })
        .catch(() => {
          this.metaCache.set(id, { workspaceName: '', parentConversationId: '', title: '', fetchedAt: Date.now() });
        })
        .finally(() => {
          this.metaActive -= 1;
          this._drainMetaQueue();
        });
    }
  }

  _fetchAgentApiMetadata(convId) {
    return new Promise((resolve) => {
      if (!CONV_ID_RE.test(String(convId || ''))) {
        return resolve({ workspaceName: '', parentConversationId: '', title: '', fetchedAt: Date.now() });
      }
      const rawExe = process.env.ANTIGRAVITY_AGENTAPI_EXE;
      const exe = rawExe && !SHELL_META_RE.test(rawExe) && existsSync(rawExe) ? rawExe : '';
      const defaultBat = join(homedir(), '.gemini', 'antigravity', 'bin', 'agentapi.bat');
      let file = exe || (existsSync(defaultBat) ? defaultBat : 'agentapi');
      let args = [...(exe ? ['agentapi'] : []), 'get-conversation-metadata', convId];
      // On Windows, .bat files must run through cmd /c
      if (process.platform === 'win32' && /\.bat$/i.test(file)) {
        if (SHELL_META_RE.test(file)) {
          return resolve({ workspaceName: '', parentConversationId: '', title: '', fetchedAt: Date.now() });
        }
        args = ['/c', file, ...args];
        file = 'cmd.exe';
      }
      execFile(file, args, { encoding: 'utf-8', timeout: 4000, windowsHide: true }, (err, stdout) => {
        if (err || !stdout) {
          return resolve({ workspaceName: '', parentConversationId: '', title: '', fetchedAt: Date.now() });
        }
        try {
          const parsed = JSON.parse(stdout);
          const md = parsed?.response?.conversationMetadata?.metadata || parsed?.metadata || parsed || {};
          const wsArr = Array.isArray(md.workspaces) ? md.workspaces : [];
          const uri = wsArr[0]?.workspaceFolderAbsoluteUri || (Array.isArray(md.workspaceUris) ? md.workspaceUris[0] : '');
          resolve({
            workspaceName: workspaceNameFromUri(uri),
            parentConversationId: typeof md.parentConversationId === 'string' ? md.parentConversationId : '',
            title: md.title || md.summary || parsed?.title || '',
            fetchedAt: Date.now(),
          });
        } catch {
          resolve({ workspaceName: '', parentConversationId: '', title: '', fetchedAt: Date.now() });
        }
      });
    });
  }

  enrich(records) {
    this.maybeRefreshLsTitles();
    // Lazily enrich the top 25 most recent transcripts via agentapi
    this.ensureMetadata(records.slice(0, 25).map((r) => r.id));

    return records.map((rec) => {
      const ls = this.lsMap.get(rec.id);
      const meta = this.metaCache.get(rec.id);
      const title =
        (ls && (ls.title || ls.summary)) ||
        (meta && meta.title) ||
        rec.firstUserSnippet ||
        rec.id.slice(0, 8);
      const workspaceName = (meta && meta.workspaceName) || '';
      const isSubagent = Boolean(meta && meta.parentConversationId);
      const runState = (ls && ls.runState) || '';
      return {
        rec,
        id: rec.id,
        title,
        workspaceName,
        isSubagent,
        runState,
      };
    });
  }

  resolveActive(enriched, windowTitle, config, configStore) {
    const topLevel = enriched.filter((e) => !e.isSubagent);
    const pool = topLevel.length > 0 ? topLevel : enriched;
    if (pool.length === 0) return { active: null, matchSource: 'none' };

    const parsedWin = parseAntigravityWindowTitle(windowTitle);

    // 1. Respect manual pin while on the same window title; auto-unpin if user switched chat in Antigravity!
    if (config.pinnedConversationId) {
      if (parsedWin.raw && config.pinnedForWindowTitle && parsedWin.raw !== config.pinnedForWindowTitle) {
        configStore.update({ pinnedConversationId: '', pinnedForWindowTitle: '' });
      } else {
        const found = enriched.find((e) => e.id === config.pinnedConversationId);
        if (found) return { active: found, matchSource: 'pinned' };
      }
    }

    // 2. Match exact or prefix conversation title from Windows OS window title ("<Title> - <Project> - Antigravity")
    if (parsedWin.convTitle) {
      const target = normalizeMatch(parsedWin.convTitle);
      const exact = pool.find((e) => normalizeMatch(e.title) === target);
      if (exact) {
        this.wasHomeScreen = false;
        return { active: exact, matchSource: 'window_title_exact' };
      }

      // Prefix / substring match (handles truncated titles with "...")
      const cleanTarget = target.replace(/\.{2,}$|…$/, '').trim();
      if (cleanTarget.length >= 2) {
        const partial = pool.find((e) => {
          const t = normalizeMatch(e.title);
          return t.startsWith(cleanTarget) || cleanTarget.startsWith(t);
        });
        if (partial) {
          this.wasHomeScreen = false;
          return { active: partial, matchSource: 'window_title_prefix' };
        }
      }
    }

    // 2.5. Detect empty Home / "+ New Conversation" screen so HUD resets cleanly to 0% · 0
    // (Covers bare "Antigravity", "New conversation - Antigravity", or bare "<WorkspaceName> - Antigravity" with no chat title)
    const isWorkspaceOnlyTitle =
      !parsedWin.isHome &&
      !parsedWin.projectName &&
      Boolean(parsedWin.convTitle) &&
      pool.some((e) => e.workspaceName && normalizeMatch(e.workspaceName) === normalizeMatch(parsedWin.convTitle));

    const onHomeScreen = Boolean(parsedWin.raw) && (parsedWin.isHome || isWorkspaceOnlyTitle);
    if (onHomeScreen) {
      if (!this.wasHomeScreen) {
        this.wasHomeScreen = true;
        this.homeEnteredAtMs = Date.now();
      }
      // Allow a brand-new conversation started AFTER entering the home screen (before Antigravity assigns a title)
      const freshHook = this.readActiveHook();
      if (freshHook && freshHook.conversationId && Number(freshHook.updatedAt) > this.homeEnteredAtMs) {
        const hookEntry = pool.find((e) => e.id === freshHook.conversationId);
        if (hookEntry) return { active: hookEntry, matchSource: 'hook_new_chat' };
      }
      return { active: null, matchSource: 'new_chat' };
    }
    this.wasHomeScreen = false;

    // 3. Match active hook signal if recent or workspace matches window project name
    const hook = this.readActiveHook();
    if (hook && hook.conversationId) {
      const hookEntry = pool.find((e) => e.id === hook.conversationId);
      if (hookEntry) {
        const projMatches =
          !parsedWin.projectName ||
          !hook.workspaceName ||
          normalizeMatch(hook.workspaceName) === normalizeMatch(parsedWin.projectName);
        if (projMatches) {
          return { active: hookEntry, matchSource: 'hook' };
        }
      }
    }

    // 4. Match project name from window title to most recently active conversation in that workspace
    if (parsedWin.projectName) {
      const targetProj = normalizeMatch(parsedWin.projectName);
      const projMatch = pool.find((e) => normalizeMatch(e.workspaceName) === targetProj);
      if (projMatch) return { active: projMatch, matchSource: 'window_project' };
    }

    // 5. Fallback: most recently updated top-level conversation
    return { active: pool[0], matchSource: 'recent' };
  }
}
