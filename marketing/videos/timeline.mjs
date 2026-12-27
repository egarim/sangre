// Measure each narration file and write src/timeline.json: where every scene starts and how long it is, in frames.
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
const fps = 30, gap = 0.9, tail = 2.2;
let at = 0; const scenes = readFileSync('narration.lines', 'utf8').trim().split('\n').map(l => { const [name, text] = l.split('|');
  const s = +execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', `../../artifacts/takes/narration/${name}.wav`]);
  const scene = { name, text, from: at, frames: Math.ceil((s + gap) * fps) }; at += scene.frames; return scene; });
scenes.at(-1).frames += tail * fps; at += tail * fps;
writeFileSync('src/timeline.json', JSON.stringify({ fps, total: at, scenes }, null, 1));
console.log(`${scenes.length} scenes, ${(at / fps).toFixed(1)} s`);
