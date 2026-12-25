/**
 * Ultra-fast synchronous lifecycle hook handler for Context & Usage HUD.
 * Records only non-sensitive conversation tracking metadata (conversationId,
 * modelName, transcriptPath, workspace name, timestamp) so the HUD sidecar
 * immediately locks onto the active conversation without touching secrets.
 */
import { mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, join } from 'node:path';

function getSharedStateDir() {
  return join(homedir(), '.gemini', 'antigravity', 'sidecar_data', 'context-usage-hud');
}

function main() {
  try {
    let raw = '';
    try {
      raw = readFileSync(0, 'utf-8');
    } catch {
      raw = '';
    }
    const cleaned = raw.replace(/^\uFEFF/, '').trim();
    if (cleaned) {
      const payload = JSON.parse(cleaned);
      const convId = typeof payload.conversationId === 'string' ? payload.conversationId.trim() : '';
      if (/^[0-9a-f-]{8,64}$/i.test(convId)) {
        const dir = getSharedStateDir();
        mkdirSync(dir, { recursive: true });
        const wsList = Array.isArray(payload.workspacePaths) ? payload.workspacePaths : [];
        const wsPath = wsList[0] || payload.cwd || '';
        const record = {
          conversationId: convId,
          modelName: typeof payload.modelName === 'string' ? payload.modelName : '',
          workspaceName: wsPath ? basename(wsPath.replace(/[\\/]+$/, '')) : '',
          hookEventName: typeof payload.hookEventName === 'string' ? payload.hookEventName : '',
          updatedAt: Date.now(),
        };
        const target = join(dir, 'active_conversation.json');
        const tmp = `${target}.${process.pid}.tmp`;
        writeFileSync(tmp, JSON.stringify(record), 'utf-8');
        try {
          renameSync(tmp, target);
        } catch {
          writeFileSync(target, JSON.stringify(record), 'utf-8');
        }
      }
    }
  } catch {
    // Always fail open and never disrupt agent execution.
  }
  process.stdout.write('{}\n');
}

main();
