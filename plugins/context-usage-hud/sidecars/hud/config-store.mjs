/**
 * Persistent JSON settings store for Context & Usage HUD.
 */
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';

export const DEFAULT_CONFIG = {
  windowMode: '5h',          // '5h' | '7d'
  theme: 'dark',             // 'dark' | 'light'
  offsetX: 0,                // horizontal drag adjustment in DIPs from default right anchor
  contextLimitMode: 'auto',  // 'auto' (model physical limit) | '256k' | '200k'
  budget5hTokens: 25000000,  // 25M default 5h local token budget reference
  budget7dTokens: 200000000, // 200M default 7d local token budget reference
  pinnedConversationId: '',  // empty => auto-follow active window
  pinnedForWindowTitle: '',  // auto-clears pin when Antigravity window title changes
  hidden: false,
};

export function resolveDataDir() {
  if (process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR) {
    return process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR;
  }
  return join(homedir(), '.gemini', 'antigravity', 'sidecar_data', 'context-usage-hud', 'data');
}

export class ConfigStore {
  constructor(dataDir = resolveDataDir()) {
    this.dataDir = dataDir;
    this.filePath = join(dataDir, 'hud-settings.json');
    this.config = { ...DEFAULT_CONFIG };
    this.load();
  }

  load() {
    try {
      if (!existsSync(this.filePath)) return;
      const parsed = JSON.parse(readFileSync(this.filePath, 'utf-8'));
      if (parsed && typeof parsed === 'object') {
        this.config = this._sanitize({ ...DEFAULT_CONFIG, ...parsed });
      }
    } catch {
      this.config = { ...DEFAULT_CONFIG };
    }
  }

  get() {
    return { ...this.config };
  }

  update(patch) {
    if (!patch || typeof patch !== 'object') return this.get();
    this.config = this._sanitize({ ...this.config, ...patch });
    this.save();
    return this.get();
  }

  save() {
    try {
      mkdirSync(this.dataDir, { recursive: true });
      const tmp = `${this.filePath}.${process.pid}.tmp`;
      writeFileSync(tmp, JSON.stringify(this.config, null, 2), 'utf-8');
      try {
        renameSync(tmp, this.filePath);
      } catch {
        writeFileSync(this.filePath, JSON.stringify(this.config, null, 2), 'utf-8');
      }
    } catch {
      // Ignore transient write errors
    }
  }

  _sanitize(raw) {
    const out = { ...DEFAULT_CONFIG };
    out.windowMode = raw.windowMode === '7d' ? '7d' : '5h';
    out.theme = raw.theme === 'light' ? 'light' : 'dark';
    out.contextLimitMode = (raw.contextLimitMode === '256k' || raw.contextLimitMode === '200k') ? raw.contextLimitMode : 'auto';
    const ox = Number(raw.offsetX);
    out.offsetX = Number.isFinite(ox) ? Math.max(-1600, Math.min(600, Math.round(ox))) : 0;
    const b5 = Number(raw.budget5hTokens);
    out.budget5hTokens = Number.isFinite(b5) && b5 >= 100000 ? Math.round(b5) : DEFAULT_CONFIG.budget5hTokens;
    const b7 = Number(raw.budget7dTokens);
    out.budget7dTokens = Number.isFinite(b7) && b7 >= 500000 ? Math.round(b7) : DEFAULT_CONFIG.budget7dTokens;
    out.pinnedConversationId = typeof raw.pinnedConversationId === 'string' ? raw.pinnedConversationId.trim() : '';
    out.pinnedForWindowTitle = typeof raw.pinnedForWindowTitle === 'string' ? raw.pinnedForWindowTitle : '';
    out.hidden = Boolean(raw.hidden);
    return out;
  }
}
