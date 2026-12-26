/**
 * Persistent settings store for Gemini Quota Buddy.
 */
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';

export const DEFAULT_CONFIG = {
  theme: 'dark',              // 'dark' | 'light'
  poolMode: 'auto',           // 'auto' | 'gemini' | 'third_party'
  scale: 'md',                // 'sm' | 'md' | 'lg'
  particleMode: 'snow',       // 'snow' | 'stardust' | 'sakura' | 'off'
  accessory: 'halo',          // 'halo' | 'crown' | 'ribbon' | 'glasses' | 'none'
  nightSleepMode: 'auto',     // 'auto' (Beijing UTC+8 23:30-06:00) | 'on' | 'off'
  aiActivityFx: true,         // react to AI working / finished state
  offsetX: 0,                 // horizontal drag offset in DIPs
  offsetY: 0,                 // vertical drag offset in DIPs
  hidden: false,
  showBubble: true,
  budget5hTokens: 25000000,
  budget7dTokens: 200000000,
};

export function resolveDataDir() {
  if (process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR) {
    return process.env.ANTIGRAVITY_EXECUTABLE_DATA_DIR;
  }
  return join(homedir(), '.gemini', 'antigravity', 'sidecar_data', 'gemini-quota-buddy', 'data');
}

export class ConfigStore {
  constructor(dataDir = resolveDataDir()) {
    this.dataDir = dataDir;
    this.filePath = join(dataDir, 'buddy-settings.json');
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
    } catch {}
  }

  _sanitize(raw) {
    const out = { ...DEFAULT_CONFIG };
    out.theme = raw.theme === 'light' ? 'light' : 'dark';
    out.poolMode = (raw.poolMode === 'gemini' || raw.poolMode === 'third_party') ? raw.poolMode : 'auto';
    out.scale = (raw.scale === 'sm' || raw.scale === 'lg') ? raw.scale : 'md';
    out.particleMode = (raw.particleMode === 'stardust' || raw.particleMode === 'sakura' || raw.particleMode === 'off')
      ? raw.particleMode
      : 'snow';
    out.accessory = (raw.accessory === 'crown' || raw.accessory === 'ribbon' || raw.accessory === 'glasses' || raw.accessory === 'none')
      ? raw.accessory
      : 'halo';
    out.nightSleepMode = (raw.nightSleepMode === 'on' || raw.nightSleepMode === 'off') ? raw.nightSleepMode : 'auto';
    out.aiActivityFx = raw.aiActivityFx !== false;
    const ox = Number(raw.offsetX);
    out.offsetX = Number.isFinite(ox) ? Math.max(-1600, Math.min(1600, Math.round(ox))) : 0;
    const oy = Number(raw.offsetY);
    out.offsetY = Number.isFinite(oy) ? Math.max(-1000, Math.min(400, Math.round(oy))) : 0;
    out.hidden = Boolean(raw.hidden);
    out.showBubble = raw.showBubble !== false;
    const b5 = Number(raw.budget5hTokens);
    out.budget5hTokens = Number.isFinite(b5) && b5 >= 100000 ? Math.round(b5) : DEFAULT_CONFIG.budget5hTokens;
    const b7 = Number(raw.budget7dTokens);
    out.budget7dTokens = Number.isFinite(b7) && b7 >= 500000 ? Math.round(b7) : DEFAULT_CONFIG.budget7dTokens;
    return out;
  }
}
